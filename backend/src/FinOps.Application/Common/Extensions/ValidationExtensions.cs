using FluentValidation;
using FluentValidation.Results;
using FinOps.Shared.Exceptions;

namespace FinOps.Application.Common.Extensions;

/// <summary>
/// The single bridge from FluentValidation to the application's error contract. Used by the API
/// validation filter and by any service that validates a nested payload.
/// </summary>
public static class ValidationExtensions
{
    public static void ThrowIfInvalid(this ValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsValid)
        {
            return;
        }

        throw new ValidationFailedException(ToErrorDictionary(result));
    }

    public static async Task ValidateAndThrowAsync<T>(
        this IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(validator);

        var result = await validator.ValidateAsync(instance, cancellationToken).ConfigureAwait(false);
        result.ThrowIfInvalid();
    }

    public static IDictionary<string, string[]> ToErrorDictionary(ValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        // Group by the camel-cased key, not the raw property name: two rules on the same field
        // can report different casings ("Lines" and "lines"), and they must merge rather than
        // collide into a duplicate key.
        return result.Errors
            .GroupBy(failure => ToCamelCase(failure.PropertyName), StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray(),
                StringComparer.Ordinal);
    }

    private static string ToCamelCase(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return propertyName;
        }

        var segments = propertyName.Split('.');
        var camelCased = segments.Select(segment =>
            segment.Length == 0 ? segment : char.ToLowerInvariant(segment[0]) + segment[1..]);

        return string.Join('.', camelCased);
    }
}
