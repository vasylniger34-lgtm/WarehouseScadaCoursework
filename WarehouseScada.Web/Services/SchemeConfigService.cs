using WarehouseScada.Core;
using WarehouseScada.Core.Entities;

namespace WarehouseScada.Web.Services;

public sealed class SchemeConfigService
{
    private readonly List<ActuatorView> _actuators =
    [
        new ActuatorView
        {
            Id = "ventilation",
            Name = "Вентиляція",
            Topic = "warehouse/1/actuators/ventilation/state",
            CommandTopic = "warehouse/1/commands/actuators/ventilation",
            SetpointTopic = "warehouse/1/commands/setpoints/ventilation",
            Kind = "fan",
            X = 755,
            Y = 325,
            OnLevel = 650,
            OffLevel = 550,
            OnWhenAbove = true,
            MinRange = 300,
            MaxRange = 1500,
            Unit = "ppm"
        },
        new ActuatorView
        {
            Id = "cooling",
            Name = "Охолодження",
            Topic = "warehouse/1/actuators/cooling/state",
            CommandTopic = "warehouse/1/commands/actuators/cooling",
            SetpointTopic = "warehouse/1/commands/setpoints/cooling",
            Kind = "water",
            X = 755,
            Y = 195,
            OnLevel = 4.8,
            OffLevel = 3.8,
            OnWhenAbove = true,
            MinRange = -10,
            MaxRange = 25,
            Unit = "°C"
        },
        new ActuatorView
        {
            Id = "conveyor",
            Name = "Конвеєр",
            Topic = "warehouse/1/actuators/conveyor/state",
            CommandTopic = "warehouse/1/commands/actuators/conveyor",
            SetpointTopic = "warehouse/1/commands/setpoints/conveyor",
            Kind = "fan",
            X = 395,
            Y = 365,
            OnLevel = 85,
            OffLevel = 92,
            OnWhenAbove = false,
            MinRange = 0,
            MaxRange = 100,
            Unit = "%"
        }
    ];

    public IReadOnlyList<ActuatorView> GetActuators() => _actuators;
    public ActuatorView? GetActuatorById(string id) =>
        _actuators.FirstOrDefault(a => a.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    private readonly List<SensorView> _sensors =
    [
        new SensorView { Name = "Температура основної зони", Topic = "warehouse/1/sensors/storage/temperature", X = 70, Y = 140, Max = 19.0 },
        new SensorView { Name = "Вологість повітря", Topic = "warehouse/1/sensors/storage/humidity", X = 230, Y = 140, Max = 52.0 },
        new SensorView { Name = "Освітленість", Topic = "warehouse/1/sensors/storage/illuminance", X = 395, Y = 140, Max = 420.0 },
        new SensorView { Name = "Завантаженість стелажів", Topic = "warehouse/1/sensors/racks/load", X = 70, Y = 265, Max = 75.0 },
        new SensorView { Name = "Швидкість конвеєра", Topic = "warehouse/1/sensors/conveyor/speed", X = 230, Y = 365, Max = 2.0 },
        new SensorView { Name = "Холодильна камера", Topic = "warehouse/1/sensors/coldzone/temperature", X = 615, Y = 140, Max = 5.0 },
        new SensorView { Name = "Концентрація CO2", Topic = "warehouse/1/sensors/air/co2", X = 615, Y = 335, Max = 700.0 },
        new SensorView { Name = "Стан воріт рампи", Topic = "warehouse/1/sensors/gate/status", X = 615, Y = 425, Max = 0.5 }
    ];

    public IReadOnlyList<SensorView> GetSensors() => _sensors;

    public bool UpdateMax(string topic, double max)
    {
        foreach (var sensor in _sensors)
        {
            if (sensor.Topic == topic)
            {
                sensor.Max = max;
                return true;
            }
        }
        return false;
    }

    public bool UpdateActuatorSetpoints(string id, double onLevel, double offLevel)
    {
        var act = GetActuatorById(id);
        if (act is null) return false;
        act.OnLevel = onLevel;
        act.OffLevel = offLevel;
        return true;
    }
}
