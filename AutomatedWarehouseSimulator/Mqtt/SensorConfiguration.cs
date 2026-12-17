using WarehouseScada.Core.Sensors;

namespace AutomatedWarehouseSimulator.Mqtt;

public sealed record SensorConfiguration(
    Sensor Sensor,
    string Topic,
    string Unit);
