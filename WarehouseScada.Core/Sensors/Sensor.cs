namespace WarehouseScada.Core.Sensors;

public abstract class Sensor
{
    private static readonly Random Rng = new();

    public string Name { get; }
    public string Unit { get; }
    public double MinValue { get; }
    public double MaxValue { get; }
    public double Value { get; protected set; }

    protected Sensor(string name, string unit, double minValue, double maxValue, double initialValue)
    {
        Name = name;
        Unit = unit;
        MinValue = minValue;
        MaxValue = maxValue;
        Value = initialValue;
    }

    public virtual double ReadValue()
    {
        double delta = (Rng.NextDouble() - 0.5) * (MaxValue - MinValue) * 0.12;
        Value = Math.Clamp(Math.Round(Value + delta, 2), MinValue, MaxValue);
        return Value;
    }

    public void ForceValue(double value)
    {
        Value = Math.Clamp(Math.Round(value, 2), MinValue, MaxValue);
    }
}
