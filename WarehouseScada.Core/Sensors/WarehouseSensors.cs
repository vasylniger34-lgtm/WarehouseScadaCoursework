namespace WarehouseScada.Core.Sensors;

public sealed class StorageTemperatureSensor()
    : Sensor("Температура основної зони", "°C", 10.0, 25.0, 18.5);

public sealed class ColdZoneTemperatureSensor()
    : Sensor("Температура холодильної зони", "°C", 2.0, 8.0, 4.5);

public sealed class HumiditySensor()
    : Sensor("Відносна вологість повітря", "%", 35.0, 65.0, 48.0);

public sealed class LightingSensor()
    : Sensor("Освітленість робочої зони", "lx", 100.0, 500.0, 320.0);

public sealed class RackLoadSensor()
    : Sensor("Завантаженість стелажів", "%", 0.0, 100.0, 64.0);

public sealed class ConveyorSpeedSensor()
    : Sensor("Швидкість сортувального конвеєра", "м/с", 0.0, 2.5, 1.4);

public sealed class Co2LevelSensor()
    : Sensor("Концентрація CO2", "ppm", 400.0, 1200.0, 620.0);

public sealed class GateStatusSensor : Sensor
{
    private static readonly Random Rng = new();

    public GateStatusSensor()
        : base("Стан вантажних воріт", "state", 0.0, 1.0, 0.0) { }

    public override double ReadValue()
    {
        if (Rng.NextDouble() < 0.25)
        {
            Value = Value == 0.0 ? 1.0 : 0.0;
        }
        return Value;
    }
}
