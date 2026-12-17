namespace WarehouseScada.Core;

public sealed class SensorView
{
    public string Name { get; set; } = "";
    public string Topic { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public double Max { get; set; }
}
