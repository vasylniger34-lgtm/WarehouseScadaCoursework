using WarehouseScada.Core.Sensors;
using WarehouseScada.Core.Subsystems;

namespace WarehouseScada.Core;

public sealed class WarehouseComplex
{
    public StorageTemperatureSensor StorageTemperature { get; } = new();
    public ColdZoneTemperatureSensor ColdZoneTemperature { get; } = new();
    public HumiditySensor Humidity { get; } = new();
    public LightingSensor Lighting { get; } = new();
    public RackLoadSensor RackLoad { get; } = new();
    public ConveyorSpeedSensor ConveyorSpeed { get; } = new();
    public Co2LevelSensor Co2Level { get; } = new();
    public GateStatusSensor GateStatus { get; } = new();

    public ClimateControlSystem Climate { get; } = new();
    public VentilationSystem Ventilation { get; } = new();
    public LightingControlSystem LightingControl { get; } = new();
    public ConveyorControlSystem Conveyor { get; } = new();
    public GateControlSystem GateControl { get; } = new();

    public IReadOnlyList<Sensor> Sensors =>
    [
        StorageTemperature,
        ColdZoneTemperature,
        Humidity,
        Lighting,
        RackLoad,
        ConveyorSpeed,
        Co2Level,
        GateStatus
    ];

    public IReadOnlyList<string> RunCycle()
    {
        foreach (var sensor in Sensors)
        {
            sensor.ReadValue();
        }

        return
        [
            Climate.Update(StorageTemperature.Value, ColdZoneTemperature.Value),
            Ventilation.Update(Co2Level.Value, Humidity.Value),
            LightingControl.Update(Lighting.Value),
            Conveyor.Update(RackLoad.Value, ConveyorSpeed.Value),
            GateControl.Update(GateStatus.Value, StorageTemperature.Value)
        ];
    }

    public void ApplyScenario(string scenario)
    {
        switch (scenario?.Trim().ToUpperInvariant())
        {
            case "ALARM_CO2":
                Co2Level.ForceValue(820.0);
                break;
            case "ALARM_COLD":
                ColdZoneTemperature.ForceValue(7.8);
                break;
            case "NORMAL":
                if (Co2Level.Value > 620.0) Co2Level.ForceValue(480.0);
                if (ColdZoneTemperature.Value > 4.5) ColdZoneTemperature.ForceValue(3.2);
                if (StorageTemperature.Value > 18.0) StorageTemperature.ForceValue(15.5);
                break;
        }
    }
}
