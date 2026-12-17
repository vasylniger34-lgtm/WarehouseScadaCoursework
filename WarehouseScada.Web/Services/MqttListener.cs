using System.Buffers;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using MQTTnet;
using WarehouseScada.Core;
using WarehouseScada.Core.Entities;
using WarehouseScada.Web.Data;
using WarehouseScada.Web.Notifications;

namespace WarehouseScada.Web.Services;

public sealed class MqttListener : BackgroundService, IMqttCommandPublisher
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly TimeSpan AutoSaveInterval = TimeSpan.FromSeconds(10);

    private readonly LiveValueCache _cache;
    private readonly ActuatorStateCache _actuatorCache;
    private readonly AlarmMonitor _alarms;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<MqttListener> _logger;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _lastSaved = new();
    private IMqttClient? _client;

    private sealed record MqttPayload(double Value, string Unit, DateTimeOffset MeasuredAtUtc);
    private sealed record ActuatorPayload(bool IsOn, string? Mode, double OnLevel, double OffLevel, string Reason, DateTimeOffset ChangedAtUtc);

    public MqttListener(
        LiveValueCache cache,
        ActuatorStateCache actuatorCache,
        AlarmMonitor alarms,
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<MqttListener> logger)
    {
        _cache = cache;
        _actuatorCache = actuatorCache;
        _alarms = alarms;
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    public Task<bool> PublishActuatorCommandAsync(string topic, ActuatorCommand command, CancellationToken ct = default) =>
        PublishJsonAsync(topic, command, ct);

    public Task<bool> PublishSetpointCommandAsync(string topic, SetpointCommand command, CancellationToken ct = default) =>
        PublishJsonAsync(topic, command, ct);

    public Task<bool> PublishScenarioCommandAsync(ScenarioCommand command, CancellationToken ct = default) =>
        PublishJsonAsync("warehouse/1/commands/sim/scenario", command, ct);

    private async Task<bool> PublishJsonAsync<T>(string topic, T payload, CancellationToken ct)
    {
        var client = _client;
        if (client is null || !client.IsConnected)
        {
            _logger.LogWarning("Cannot publish MQTT command to {Topic}: client is not connected.", topic);
            return false;
        }

        string json = JsonSerializer.Serialize(payload);
        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(json)
            .Build();

        await client.PublishAsync(message, ct);
        return true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string host = _config["Mqtt:Host"] ?? "127.0.0.1";
        int port = int.TryParse(_config["Mqtt:Port"], out int p) ? p : 1883;
        string topicFilter = _config["Mqtt:TopicFilter"] ?? "warehouse/1/sensors/#";
        string actuatorFilter = _config["Mqtt:ActuatorTopicFilter"] ?? "warehouse/1/actuators/#";

        var factory = new MqttClientFactory();
        using var client = factory.CreateMqttClient();
        _client = client;

        client.ApplicationMessageReceivedAsync += async e =>
        {
            try
            {
                string topic = e.ApplicationMessage.Topic;
                string json = Encoding.UTF8.GetString(e.ApplicationMessage.Payload.ToArray());

                if (topic.Contains("/actuators/"))
                {
                    var actPayload = JsonSerializer.Deserialize<ActuatorPayload>(json, JsonOptions);
                    if (actPayload is not null)
                    {
                        _actuatorCache.Update(new ActuatorState
                        {
                            Topic = topic,
                            IsOn = actPayload.IsOn,
                            Mode = string.IsNullOrWhiteSpace(actPayload.Mode) ? "AUTO" : actPayload.Mode,
                            OnLevel = actPayload.OnLevel,
                            OffLevel = actPayload.OffLevel,
                            Reason = actPayload.Reason,
                            ChangedAtUtc = actPayload.ChangedAtUtc
                        });
                    }
                    return;
                }

                var data = JsonSerializer.Deserialize<MqttPayload>(json, JsonOptions);
                if (data is not null)
                {
                    var reading = new SensorReading(topic, data.Value, data.Unit, data.MeasuredAtUtc);
                    _cache.Update(reading);
                    await _alarms.CheckAsync(reading);
                    await TryAutoSaveAsync(reading, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse MQTT message on topic {Topic}", e.ApplicationMessage.Topic);
            }
        };

        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(host, port)
            .WithClientId($"warehouse-web-{Guid.NewGuid():N}"[..20])
            .Build();

        var subscribeOptions = factory.CreateSubscribeOptionsBuilder()
            .WithTopicFilter(topicFilter)
            .WithTopicFilter(actuatorFilter)
            .Build();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!client.IsConnected)
                {
                    await client.ConnectAsync(options, stoppingToken);
                    await client.SubscribeAsync(subscribeOptions, stoppingToken);
                    _logger.LogInformation("Connected to MQTT broker at {Host}:{Port} ({Filter}, {ActuatorFilter})", host, port, topicFilter, actuatorFilter);
                }
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "MQTT connection failed, retrying in 5s...");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task TryAutoSaveAsync(SensorReading reading, CancellationToken ct)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (_lastSaved.TryGetValue(reading.Topic, out var prev) && now - prev < AutoSaveInterval)
        {
            return;
        }
        _lastSaved[reading.Topic] = now;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.SensorSamples.Add(new SensorSample
            {
                Topic = reading.Topic,
                Value = reading.Value,
                Unit = reading.Unit,
                MeasuredAtUtc = reading.MeasuredAtUtc,
                SavedBy = "auto-mqtt"
            });
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Auto-save reading skipped for {Topic}", reading.Topic);
        }
    }
}
