namespace WarehouseScada.Core.Control;

public static class HysteresisEvaluator
{
    public static bool Evaluate(bool currentIsOn, double value, double onLevel, double offLevel, bool onWhenAbove)
    {
        if (!currentIsOn && ShouldTurnOn(value, onLevel, onWhenAbove))
        {
            return true;
        }
        if (currentIsOn && ShouldTurnOff(value, offLevel, onWhenAbove))
        {
            return false;
        }
        return currentIsOn;
    }

    public static (bool IsValid, string? Error) ValidateSetpoints(
        double onLevel,
        double offLevel,
        bool onWhenAbove,
        double minAllowed,
        double maxAllowed)
    {
        if (double.IsNaN(onLevel) || double.IsNaN(offLevel) ||
            double.IsInfinity(onLevel) || double.IsInfinity(offLevel))
        {
            return (false, "Уставки повинні бути коректними числами.");
        }

        if (onLevel < minAllowed || onLevel > maxAllowed || offLevel < minAllowed || offLevel > maxAllowed)
        {
            return (false, $"Уставки повинні бути в діапазоні [{minAllowed}; {maxAllowed}].");
        }

        if (onWhenAbove && onLevel <= offLevel)
        {
            return (false, "Для режиму ввімкнення вище порогу рівень увімкнення (OnLevel) має бути більшим за рівень вимкнення (OffLevel).");
        }

        if (!onWhenAbove && onLevel >= offLevel)
        {
            return (false, "Для режиму ввімкнення нижче порогу рівень увімкнення (OnLevel) має бути меншим за рівень вимкнення (OffLevel).");
        }

        return (true, null);
    }

    private static bool ShouldTurnOn(double value, double onLevel, bool onWhenAbove) =>
        onWhenAbove ? value >= onLevel : value <= onLevel;

    private static bool ShouldTurnOff(double value, double offLevel, bool onWhenAbove) =>
        onWhenAbove ? value <= offLevel : value >= offLevel;
}
