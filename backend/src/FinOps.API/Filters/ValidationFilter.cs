using FinOps.Application.Common.Extensions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FinOps.API.Filters;

/// <summary>
/// The single validation entry point for the whole API: every action argument that has a
/// FluentValidation validator is validated before the action runs, and failures are reported in
/// one format from one message source.
/// </summary>
internal sealed class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _serviceProvider;

    public ValidationFilter(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            await ValidateArgumentAsync(argument, context.HttpContext.RequestAborted);
        }

        await next();
    }

    private async Task ValidateArgumentAsync(object argument, CancellationToken cancellationToken)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());

        if (_serviceProvider.GetService(validatorType) is not IValidator validator)
        {
            return;
        }

        var validationContext = new ValidationContext<object>(argument);
        var result = await validator.ValidateAsync(validationContext, cancellationToken);

        result.ThrowIfInvalid();
    }
}
