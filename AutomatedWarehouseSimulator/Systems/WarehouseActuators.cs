namespace AutomatedWarehouseSimulator.Systems;

public sealed class VentilationActuator : IActuator
{
    public bool IsOn { get; private set; }
    public void TurnOn() { IsOn = true; Console.WriteLine("VentilationActuator turned on."); }
    public void TurnOff() { IsOn = false; Console.WriteLine("VentilationActuator turned off."); }
}

public sealed class CoolingActuator : IActuator
{
    public bool IsOn { get; private set; }
    public void TurnOn() { IsOn = true; Console.WriteLine("CoolingActuator turned on."); }
    public void TurnOff() { IsOn = false; Console.WriteLine("CoolingActuator turned off."); }
}

public sealed class ConveyorActuator : IActuator
{
    public bool IsOn { get; private set; }
    public void TurnOn() { IsOn = true; Console.WriteLine("ConveyorActuator turned on."); }
    public void TurnOff() { IsOn = false; Console.WriteLine("ConveyorActuator turned off."); }
}
