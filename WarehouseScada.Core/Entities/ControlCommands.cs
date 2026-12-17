namespace WarehouseScada.Core.Entities;

public sealed record ActuatorCommand(string Mode, bool? IsOn, string IssuedBy, DateTimeOffset IssuedAtUtc);

public sealed record SetpointCommand(double OnLevel, double OffLevel, string IssuedBy, DateTimeOffset IssuedAtUtc);

public sealed record ScenarioCommand(string Scenario, string IssuedBy, DateTimeOffset IssuedAtUtc);
