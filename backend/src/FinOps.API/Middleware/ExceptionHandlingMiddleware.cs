using System.Text.Json;
using FinOps.Domain.Accounting;

namespace FinOps.API.Middleware;

/// <summary>
/// The single place failures become responses. Every error leaves the API in the same shape, and
/// no stack trace or internal detail reaches the client (BRD section 9.1).
/// </summary>
internal sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await WriteErrorResponseAsync(context, exception);
        }
    }

    private async Task WriteErrorResponseAsync(HttpContext context, Exception exception)
    {
        var traceId = context.TraceIdentifier;
        var response = BuildResponse(exception, traceId);

        if (response.Status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled failure. TraceId {TraceId}.", traceId);
        }
        else
        {
            _logger.LogInformation(
                "Request refused: {Title} ({Code}). TraceId {TraceId}.",
                response.Title,
                response.Code,
                traceId);
        }

        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = response.Status;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, SerializerOptions));
    }

    private static ApiErrorResponse BuildResponse(Exception exception, string traceId)
    {
        return exception switch
        {
            ValidationFailedException validation => new ApiErrorResponse
            {
                Title = validation.Message,
                Code = validation.ErrorCode,
                Status = validation.StatusCode,
                TraceId = traceId,
                Errors = validation.Errors
            },
            SelfApprovalNotAllowed selfApproval => FromFinOpsException(selfApproval, traceId),
            FinOpsException known => FromFinOpsException(known, traceId),
            OperationCanceledException => new ApiErrorResponse
            {
                Title = "The request was cancelled.",
                Code = ErrorCodes.Unexpected,
                Status = StatusCodes.Status499ClientClosedRequest,
                TraceId = traceId
            },
            _ => new ApiErrorResponse
            {
                Title = ErrorMessages.For(ErrorMessages.UnexpectedFailure, traceId),
                Code = ErrorCodes.Unexpected,
                Status = StatusCodes.Status500InternalServerError,
                TraceId = traceId
            }
        };
    }

    private static ApiErrorResponse FromFinOpsException(FinOpsException exception, string traceId)
    {
        return new ApiErrorResponse
        {
            Title = exception.Message,
            Code = exception.ErrorCode,
            Status = exception.StatusCode,
            TraceId = traceId
        };
    }
}
