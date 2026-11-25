using System.Runtime.CompilerServices;
using FinOps.Shared.Exceptions;
using FinOps.Shared.Messages;

namespace FinOps.Shared;

/// <summary>
/// Null and range checks used across all layers. Centralised so argument validation reads the
/// same everywhere and never degenerates into an unexplained NullReferenceException.
/// </summary>
public static class Guard
{
    public static T AgainstNull<T>(T? value, [CallerArgumentExpression("value")] string? parameterName = null)
        where T : class =>
        value ?? throw new ArgumentNullException(parameterName);

    public static string AgainstNullOrWhiteSpace(string? value, [CallerArgumentExpression("value")] string? parameterName = null)
    {
        return  string.IsNullOrWhiteSpace(value) ? throw new ArgumentException(ValidationMessages.For(ValidationMessages.Required, parameterName ?? "value"), parameterName) : value.Trim();
    }

    public static T AgainstMissingEntity<T>(T? entity, string entityName, object key)
        where T : class =>
        entity ?? throw new NotFoundException(entityName, key);

    public static decimal AgainstNegative(
        decimal value,
        [CallerArgumentExpression("value")] string? parameterName = null) =>
        value < 0
            ? throw new BusinessRuleException(ValidationMessages.For(ValidationMessages.NotNegative, parameterName ?? "value"))
            : value;

    public static void AgainstBrokenRule(bool isBroken, string message)
    {
        if (isBroken)
        {
            throw new BusinessRuleException(message);
        }
    }

    public static void AgainstConflict(bool isConflict, string message)
    {
        if (isConflict)
        {
            throw new ConflictException(message);
        }
    }
}
