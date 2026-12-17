using System.Buffers;
using System.Text;
using System.Text.Json;
using AutomatedWarehouseSimulator.Mqtt;
using AutomatedWarehouseSimulator.Systems;
using MQTTnet;
using WarehouseScada.Core;
using WarehouseScada.Core.Entities;

Console.OutputEncoding = Encoding.UTF8;

int maxCycles = 10;
bool continuous = args.Contains("--continuous");
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--cycles" && int.TryParse(args[i + 1], out int parsed))
    {
        maxCycles = parsed;
    }
}

var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var sync = new object();
string currentScenario = "NORMAL";

var warehouse = new WarehouseComplex();
var sensorConfigs = new List<SensorConfiguration>
{
    new(warehouse.StorageTemperature, "warehouse/1/sensors/storage/temperature", "°C"),
    new(warehouse.ColdZoneTemperature, "warehouse/1/sensors/coldzone/temperature", "°C"),
    new(warehouse.Humidity, "warehouse/1/sensors/storage/humidity", "%"),
    new(warehouse.Lighting, "warehouse/1/sensors/storage/illuminance", "lx"),
    new(warehouse.RackLoad, "warehouse/1/sensors/racks/load", "%"),
    new(warehouse.ConveyorSpeed, "warehouse/1/sensors/conveyor/speed", "m/s"),
    new(warehouse.Co2Level, "warehouse/1/sensors/air/co2", "ppm"),
    new(warehouse.GateStatus, "warehouse/1/sensors/gate/status", "state")
};

var actuatorConfigs = new List<ActuatorConfiguration>
{
    new("ventilation", "Вентиляція", new VentilationActuator(), warehouse.Co2Level,
        "warehouse/1/actuators/ventilation/state",
        "warehouse/1/commands/actuators/ventilation",
        "warehouse/1/commands/setpoints/ventilation",
        onLevel: 650, offLevel: 550, onWhenAbove: true),
    new("cooling", "Охолодження", new CoolingActuator(), warehouse.ColdZoneTemperature,
        "warehouse/1/actuators/cooling/state",
        "warehouse/1/commands/actuators/cooling",
        "warehouse/1/commands/setpoints/cooling",
        onLevel: 4.8, offLevel: 3.8, onWhenAbove: true),
    new("conveyor", "Конвеєр", new ConveyorActuator(), warehouse.RackLoad,
        "warehouse/1/actuators/conveyor/state",
        "warehouse/1/commands/actuators/conveyor",
        "warehouse/1/commands/setpoints/conveyor",
        onLevel: 85, offLevel: 92, onWhenAbove: false)
};

var factory = new MqttClientFactory();
using var mqttClient = factory.CreateMqttClient();

async Task PublishActuatorStateAsync(ActuatorConfiguration act, string reason)
{
    string payload = JsonSerializer.Serialize(new
    {
        isOn = act.Actuator.IsOn,
        mode = act.Mode,
        onLevel = act.OnLevel,
        offLevel = act.OffLevel,
        reason,
        changedAtUtc = DateTimeOffset.UtcNow
    });

    var message = new MqttApplicationMessageBuilder()
        .WithTopic(act.Topic)
        .WithPayload(payload)
        .WithRetainFlag()
        .Build();

    await mqttClient.PublishAsync(message);
    act.PublishedState = act.Actuator.IsOn;
    Console.WriteLine($"  Published {act.Topic} -> {payload}");
}

mqttClient.ApplicationMessageReceivedAsync += async e =>
{
    try
    {
        string topic = e.ApplicationMessage.Topic;
        string json = Encoding.UTF8.GetString(e.ApplicationMessage.Payload.ToArray());

        if (topic == "warehouse/1/commands/sim/scenario")
        {
            var cmd = JsonSerializer.Deserialize<ScenarioCommand>(json, jsonOptions);
            if (cmd is not null)
            {
                lock (sync)
                {
                    currentScenario = cmd.Scenario.Trim().ToUpperInvariant();
                    warehouse.ApplyScenario(currentScenario);
                }
                Console.WriteLine($"[CMD] Scenario -> {currentScenario} (by {cmd.IssuedBy})");
            }
            return;
        }

        foreach (var act in actuatorConfigs)
        {
            if (topic == act.CommandTopic)
            {
                var cmd = JsonSerializer.Deserialize<ActuatorCommand>(json, jsonOptions);
                if (cmd is not null)
                {
                    string reason;
                    lock (sync)
                    {
                        reason = act.ApplyCommand(cmd);
                    }
                    Console.WriteLine($"[CMD] {act.Name}: {reason}");
                    await PublishActuatorStateAsync(act, reason);
                }
                return;
            }

            if (topic == act.SetpointTopic)
            {
                var cmd = JsonSerializer.Deserialize<SetpointCommand>(json, jsonOptions);
                if (cmd is not null)
                {
                    string reason;
                    lock (sync)
                    {
                        reason = act.ApplySetpoint(cmd);
                    }
                    Console.WriteLine($"[SETPOINT] {act.Name}: {reason}");
                    await PublishActuatorStateAsync(act, reason);
                }
                return;
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[ERR] Command parse failed: {ex.Message}");
    }
};

var options = new MqttClientOptionsBuilder()
    .WithTcpServer("127.0.0.1", 1883)
    .WithClientId($"warehouse-sim-{Guid.NewGuid():N}"[..20])
    .Build();

await mqttClient.ConnectAsync(options);
var subscribeOptions = factory.CreateSubscribeOptionsBuilder()
    .WithTopicFilter("warehouse/1/commands/actuators/+")
    .WithTopicFilter("warehouse/1/commands/setpoints/+")
    .WithTopicFilter("warehouse/1/commands/sim/scenario")
    .Build();
await mqttClient.SubscribeAsync(subscribeOptions);
Console.WriteLine("Connected to MQTT broker at 127.0.0.1:1883 (subscribed to commands)");

int iteration = 0;
while (continuous || iteration < maxCycles)
{
    iteration++;
    Console.WriteLine($"\n--- Цикл публікації {iteration} ({DateTime.Now:HH:mm:ss}) [{currentScenario}] ---");
    lock (sync)
    {
        warehouse.RunCycle();
        warehouse.ApplyScenario(currentScenario);
    }

    foreach (var cfg in sensorConfigs)
    {
        string payload = JsonSerializer.Serialize(new
        {
            value = Math.Round(cfg.Sensor.Value, 2),
            unit = cfg.Unit,
            measuredAtUtc = DateTimeOffset.UtcNow
        });

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(cfg.Topic)
            .WithPayload(payload)
            .Build();

        await mqttClient.PublishAsync(message);
        Console.WriteLine($"  Published -> {cfg.Topic} {payload}");
    }

    foreach (var act in actuatorConfigs)
    {
        string? reason;
        bool isOn;
        bool forceInitial;
        lock (sync)
        {
            reason = act.Evaluate();
            isOn = act.Actuator.IsOn;
            forceInitial = act.PublishedState is null;
        }

        if (reason is null && !forceInitial && act.PublishedState == isOn)
        {
            continue;
        }

        await PublishActuatorStateAsync(act, reason ?? "initial state");
    }

    if (continuous || iteration < maxCycles)
    {
        await Task.Delay(TimeSpan.FromSeconds(2));
    }
}

await mqttClient.DisconnectAsync();
