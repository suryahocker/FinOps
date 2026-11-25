using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Fiscal.Dtos;
using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Fiscal;

/// <summary>
/// Fiscal years and accounting periods (FR-CFG-002, FR-CFG-003). Creating a year generates its
/// twelve periods, so there is no period-maintenance screen.
/// </summary>
internal sealed class FiscalService : IFiscalService
{
    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditWriter _auditWriter;

    public FiscalService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        ICurrentUser currentUser,
        IDateTimeProvider dateTimeProvider,
        IAuditWriter auditWriter)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
        _auditWriter = auditWriter;
    }

    public async Task<IReadOnlyList<FiscalYearDto>> ListYearsAsync(CancellationToken cancellationToken)
    {
        return await ProjectYears(_dbContext.FiscalYears.AsNoTracking().OrderByDescending(year => year.Year))
            .ToListAsync(cancellationToken);
    }

    public async Task<FiscalYearDto> GetYearAsync(int fiscalYearId, CancellationToken cancellationToken)
    {
        // The filter is applied to the entity query, before projection: EF cannot translate a
        // predicate written against the DTO.
        var filtered = _dbContext.FiscalYears
            .AsNoTracking()
            .Where(year => year.Id == fiscalYearId);

        var year = await ProjectYears(filtered).FirstOrDefaultAsync(cancellationToken);

        return Guard.AgainstMissingEntity(year, "Fiscal year", fiscalYearId);
    }

    public async Task<FiscalYearDto> CreateYearAsync(
        CreateFiscalYearRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var companyId = await _companyService.GetCompanyIdAsync(cancellationToken);
        var alreadyExists = await _dbContext.FiscalYears
            .AsNoTracking()
            .AnyAsync(year => year.CompanyId == companyId && year.Year == request.Year, cancellationToken);

        Guard.AgainstConflict(
            alreadyExists,
            ErrorMessages.For(ErrorMessages.FiscalYearAlreadyExists, request.Year));

        var startMonth = await _dbContext.Companies
            .AsNoTracking()
            .Where(company => company.Id == companyId)
            .Select(company => company.FiscalYearStartMonth)
            .FirstAsync(cancellationToken);

        var fiscalYear = FiscalYear.CreateWithMonthlyPeriods(companyId, request.Year, startMonth);

        await _unitOfWork.Repository<FiscalYear>().AddAsync(fiscalYear, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetYearAsync(fiscalYear.Id, cancellationToken);
    }

    public Task<IReadOnlyList<FiscalPeriodDto>> ListPeriodsAsync(
        int fiscalYearId,
        CancellationToken cancellationToken)
    {
        var filtered = _dbContext.FiscalPeriods
            .AsNoTracking()
            .Where(period => period.FiscalYearId == fiscalYearId)
            .OrderBy(period => period.PeriodNumber);

        return MapPeriodsAsync(filtered, cancellationToken);
    }

    public async Task<FiscalPeriodDto?> GetCurrentPeriodAsync(CancellationToken cancellationToken)
    {
        var today = _dateTimeProvider.Today;

        var filtered = _dbContext.FiscalPeriods
            .AsNoTracking()
            .Where(period => period.StartDate <= today && period.EndDate >= today);

        var periods = await MapPeriodsAsync(filtered, cancellationToken);

        return periods.Count == 0 ? null : periods[0];
    }

    public async Task<FiscalPeriodDto> ClosePeriodAsync(int periodId, CancellationToken cancellationToken)
    {
        var period = await LoadPeriodForUpdateAsync(periodId, cancellationToken);

        period.Close(_currentUser.RequireUserId(), _dateTimeProvider.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.PeriodClosed,
            nameof(FiscalPeriod),
            period.Id.ToEntityId(),
            $"Period {period.Label} was closed.",
            cancellationToken);

        return await GetPeriodAsync(period.Id, cancellationToken);
    }

    public async Task<FiscalPeriodDto> ReopenPeriodAsync(
        int periodId,
        ReopenPeriodRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var period = await LoadPeriodForUpdateAsync(periodId, cancellationToken);

        period.Reopen();
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.PeriodReopened,
            nameof(FiscalPeriod),
            period.Id.ToEntityId(),
            $"Period {period.Label} was reopened. Reason: {request.Reason}",
            cancellationToken);

        return await GetPeriodAsync(period.Id, cancellationToken);
    }

    private async Task<FiscalPeriodDto> GetPeriodAsync(int periodId, CancellationToken cancellationToken)
    {
        var filtered = _dbContext.FiscalPeriods
            .AsNoTracking()
            .Where(period => period.Id == periodId);

        var periods = await MapPeriodsAsync(filtered, cancellationToken);

        return periods.Count == 0
            ? throw new NotFoundException("Accounting period", periodId)
            : periods[0];
    }

    private async Task<FiscalPeriod> LoadPeriodForUpdateAsync(int periodId, CancellationToken cancellationToken)
    {
        var period = await _dbContext.FiscalPeriods
            .Include(candidate => candidate.FiscalYear)
            .FirstOrDefaultAsync(candidate => candidate.Id == periodId, cancellationToken);

        return Guard.AgainstMissingEntity(period, "Accounting period", periodId);
    }

    private static IQueryable<FiscalYearDto> ProjectYears(IQueryable<FiscalYear> source)
    {
        return source.Select(year => new FiscalYearDto(
            year.Id,
            year.Year,
            year.StartDate,
            year.EndDate,
            year.Periods.Count(period => period.Status == FiscalPeriodStatus.Open),
            year.Periods.Count(period => period.Status == FiscalPeriodStatus.Closed)));
    }

    /// <summary>
    /// Reads the flat columns in the database and builds the display label in memory: composing
    /// a string from a number is not worth pushing into SQL.
    /// </summary>
    private static async Task<IReadOnlyList<FiscalPeriodDto>> MapPeriodsAsync(
        IQueryable<FiscalPeriod> source,
        CancellationToken cancellationToken)
    {
        var rows = await source
            .Select(period => new
            {
                period.Id,
                period.FiscalYearId,
                Year = period.FiscalYear!.Year,
                period.PeriodNumber,
                period.StartDate,
                period.EndDate,
                period.Status,
                period.ClosedBy,
                period.ClosedAtUtc
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new FiscalPeriodDto(
                row.Id,
                row.FiscalYearId,
                row.Year,
                row.PeriodNumber,
                $"{row.Year} / {row.PeriodNumber:00}",
                row.StartDate,
                row.EndDate,
                row.Status,
                row.ClosedBy,
                row.ClosedAtUtc))
            .ToList();
    }
}
