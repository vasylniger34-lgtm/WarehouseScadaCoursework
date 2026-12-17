namespace WarehouseScada.Core.Entities;

public class ActuatorView
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Topic { get; set; } = "";
    public string CommandTopic { get; set; } = "";
    public string SetpointTopic { get; set; } = "";
    public string Kind { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public double OnLevel { get; set; }
    public double OffLevel { get; set; }
    public bool OnWhenAbove { get; set; } = true;
    public double MinRange { get; set; }
    public double MaxRange { get; set; } = 1000;
    public string Unit { get; set; } = "";
}
