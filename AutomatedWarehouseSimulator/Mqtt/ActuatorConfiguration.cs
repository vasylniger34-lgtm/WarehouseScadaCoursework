using AutomatedWarehouseSimulator.Systems;
using WarehouseScada.Core.Control;
using WarehouseScada.Core.Entities;
using WarehouseScada.Core.Sensors;

namespace AutomatedWarehouseSimulator.Mqtt;

public sealed class ActuatorConfiguration
{
    public string Id { get; }
    public string Name { get; }
    public IActuator Actuator { get; }
    public Sensor ControlSensor { get; }
    public string Topic { get; }
    public string CommandTopic { get; }
    public string SetpointTopic { get; }
    public double OnLevel { get; private set; }
    public double OffLevel { get; private set; }
    public bool OnWhenAbove { get; }
    public string Mode { get; private set; } = "AUTO";
    public bool? PublishedState { get; set; }

    public ActuatorConfiguration(
        string id,
        string name,
        IActuator actuator,
        Sensor controlSensor,
        string topic,
        string commandTopic,
        string setpointTopic,
        double onLevel,
        double offLevel,
        bool onWhenAbove)
    {
        Id = id;
        Name = name;
        Actuator = actuator;
        ControlSensor = controlSensor;
        Topic = topic;
        CommandTopic = commandTopic;
        SetpointTopic = setpointTopic;
        OnLevel = onLevel;
        OffLevel = offLevel;
        OnWhenAbove = onWhenAbove;
    }

    public string? Evaluate()
    {
        if (Mode == "MANUAL")
        {
            return null;
        }

        double value = ControlSensor.Value;
        bool next = HysteresisEvaluator.Evaluate(Actuator.IsOn, value, OnLevel, OffLevel, OnWhenAbove);
        if (next && !Actuator.IsOn)
        {
            Actuator.TurnOn();
            return $"AUTO: {ControlSensor.Name} = {Math.Round(value, 1)} ({(OnWhenAbove ? ">=" : "<=")} {OnLevel})";
        }
        if (!next && Actuator.IsOn)
        {
            Actuator.TurnOff();
            return $"AUTO: {ControlSensor.Name} = {Math.Round(value, 1)} (норма {OffLevel})";
        }
        return null;
    }

    public string ApplyCommand(ActuatorCommand cmd)
    {
        string normalized = (cmd.Mode ?? "AUTO").Trim().ToUpperInvariant();
        if (normalized == "MANUAL")
        {
            Mode = "MANUAL";
            bool turnOn = cmd.IsOn ?? Actuator.IsOn;
            if (turnOn)
            {
                Actuator.TurnOn();
            }
            else
            {
                Actuator.TurnOff();
            }
            return $"MANUAL ({cmd.IssuedBy}): {(turnOn ? "УВІМК" : "ВИМК")}";
        }

        Mode = "AUTO";
        string? autoReason = Evaluate();
        return autoReason ?? $"AUTO ({cmd.IssuedBy}): поточний стан {(Actuator.IsOn ? "УВІМК" : "ВИМК")}";
    }

    public string ApplySetpoint(SetpointCommand cmd)
    {
        OnLevel = cmd.OnLevel;
        OffLevel = cmd.OffLevel;
        if (Mode == "AUTO")
        {
            Evaluate();
        }
        return $"SETPOINT ({cmd.IssuedBy}): On={OnLevel}, Off={OffLevel}";
    }
}
