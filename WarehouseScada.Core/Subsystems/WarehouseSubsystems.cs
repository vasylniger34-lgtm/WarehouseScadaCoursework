namespace WarehouseScada.Core.Subsystems;

public sealed class ClimateControlSystem
{
    public bool IsCoolingActive { get; private set; }
    public bool IsColdUnitActive { get; private set; }

    public string Update(double storageTemp, double coldTemp)
    {
        IsCoolingActive = storageTemp > 21.0;
        IsColdUnitActive = coldTemp > 5.5;
        return $"Клімат: основна={(IsCoolingActive ? "ОХОЛОДЖЕННЯ" : "НОРМА")}, холод={(IsColdUnitActive ? "АГРЕГАТ ВКЛ" : "ОЧІКУВАННЯ")}";
    }
}

public sealed class VentilationSystem
{
    public int FanPowerPercent { get; private set; }

    public string Update(double co2Ppm, double humidity)
    {
        FanPowerPercent = co2Ppm > 900 || humidity > 58.0 ? 90 : co2Ppm > 700 ? 55 : 25;
        return $"Вентиляція: потужність={FanPowerPercent}%";
    }
}

public sealed class LightingControlSystem
{
    public bool IsLightingOn { get; private set; }

    public string Update(double illuminanceLx)
    {
        IsLightingOn = illuminanceLx < 250.0;
        return $"Освітлення: {(IsLightingOn ? "УВІМКНЕНО" : "ВИМКНЕНО")}";
    }
}

public sealed class ConveyorControlSystem
{
    public double TargetSpeed { get; private set; } = 1.5;

    public string Update(double rackLoadPercent, double currentSpeed)
    {
        TargetSpeed = rackLoadPercent > 90.0 ? 0.0 : 1.5;
        return $"Конвеєр: поточна={currentSpeed:F2} м/с, уставка={TargetSpeed:F2} м/с";
    }
}

public sealed class GateControlSystem
{
    public bool IsGateOpen { get; private set; }
    public bool AlarmActive { get; private set; }

    public string Update(double gateState, double storageTemp)
    {
        IsGateOpen = gateState >= 0.5;
        AlarmActive = IsGateOpen && storageTemp > 22.0;
        return $"Ворота: {(IsGateOpen ? "ВІДЧИНЕНО" : "ЗАЧИНЕНО")}, тривога={(AlarmActive ? "ТАК" : "НІ")}";
    }
}
