using AutomatedWarehouseSimulator.Mqtt;
using AutomatedWarehouseSimulator.Systems;
using WarehouseScada.Core.Entities;
using WarehouseScada.Core.Sensors;

namespace WarehouseScada.Tests;

public class ActuatorControlTests
{
    private static ActuatorConfiguration CreateVentilationConfig(out Co2LevelSensor co2)
    {
        co2 = new Co2LevelSensor();
        return new ActuatorConfiguration(
            "ventilation",
            "Вентиляція",
            new VentilationActuator(),
            co2,
            "warehouse/1/actuators/ventilation/state",
            "warehouse/1/commands/actuators/ventilation",
            "warehouse/1/commands/setpoints/ventilation",
            onLevel: 650,
            offLevel: 550,
            onWhenAbove: true);
    }

    [Fact]
    public void ManualOverride_BlocksAutoHysteresis_UntilReturnedToAuto()
    {
        var cfg = CreateVentilationConfig(out var co2);
        co2.ForceValue(450);

        // Manual ON even though CO2 is low
        cfg.ApplyCommand(new ActuatorCommand("MANUAL", true, "operator", DateTimeOffset.UtcNow));
        Assert.Equal("MANUAL", cfg.Mode);
        Assert.True(cfg.Actuator.IsOn);

        // Auto cycle must not turn it off while in MANUAL
        Assert.Null(cfg.Evaluate());
        Assert.True(cfg.Actuator.IsOn);

        // Return to AUTO -> turns OFF because CO2 (450) <= offLevel (550)
        cfg.ApplyCommand(new ActuatorCommand("AUTO", null, "operator", DateTimeOffset.UtcNow));
        Assert.Equal("AUTO", cfg.Mode);
        Assert.False(cfg.Actuator.IsOn);
    }

    [Fact]
    public void ApplySetpoint_UpdatesThresholdsImmediately()
    {
        var cfg = CreateVentilationConfig(out var co2);
        co2.ForceValue(610);

        Assert.False(cfg.Actuator.IsOn);
        cfg.ApplySetpoint(new SetpointCommand(600, 500, "tech", DateTimeOffset.UtcNow));

        Assert.Equal(600, cfg.OnLevel);
        Assert.Equal(500, cfg.OffLevel);
        Assert.True(cfg.Actuator.IsOn);
    }
}
