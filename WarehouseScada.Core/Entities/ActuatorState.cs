namespace WarehouseScada.Core.Entities;

public class ActuatorState
{
    public string Topic { get; set; } = "";
    public bool IsOn { get; set; }
    public string Mode { get; set; } = "AUTO";
    public double OnLevel { get; set; }
    public double OffLevel { get; set; }
    public string Reason { get; set; } = "";
    public DateTimeOffset ChangedAtUtc { get; set; }
}
