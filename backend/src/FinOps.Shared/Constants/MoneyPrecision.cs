namespace FinOps.Shared.Constants;

/// <summary>Monetary precision required by BR-010. Never use float or double for money.</summary>
public static class MoneyPrecision
{
    public const int Precision = 18;
    public const int Scale = 2;

    public static decimal Round(decimal value)
    {
        return Math.Round(value, Scale, MidpointRounding.AwayFromZero);
    }
}
