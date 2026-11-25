using FinOps.API.Extensions;
using FinOps.API.Middleware;
using FinOps.Application;
using FinOps.Infrastructure;
using FinOps.Infrastructure.Persistence;
using FinOps.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplicationServices()
    .AddInfrastructure(builder.Configuration)
    .AddApiServices(builder.Configuration);

var app = builder.Build();

// The exception middleware is first so it can convert anything thrown further down the pipeline.
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "FinOps API v1"));

    await ApplyMigrationsAndSeedAsync(app);
}

app.UseHttpsRedirection();
app.UseCors(FinOps.Shared.Constants.ConfigurationKeys.CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/" + FinOps.Shared.Constants.ApiRoutes.Health).AllowAnonymous();

await app.RunAsync();

/// <summary>
/// Applies pending migrations and seeds reference data. Development only: a deployed environment
/// applies migrations through the pipeline, under review.
/// </summary>
static async Task ApplyMigrationsAndSeedAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();

    var dbContext = scope.ServiceProvider.GetRequiredService<FinOpsDbContext>();
    await dbContext.Database.MigrateAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<DbSeeder>();
    await seeder.SeedAsync();
}

/// <summary>
/// Exposed so WebApplicationFactory can boot the real application in integration tests.
/// </summary>
public partial class Program
{
}
