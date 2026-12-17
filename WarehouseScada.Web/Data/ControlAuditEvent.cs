namespace WarehouseScada.Web.Data;

public class ControlAuditEvent
{
    public int Id { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string Category { get; set; } = "";
    public string Actor { get; set; } = "";
    public string Target { get; set; } = "";
    public string Details { get; set; } = "";
}
