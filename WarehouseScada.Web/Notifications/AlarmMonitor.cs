using WarehouseScada.Core;
using WarehouseScada.Web.Data;
using WarehouseScada.Web.Services;

namespace WarehouseScada.Web.Notifications;

public class AlarmMonitor
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(5);
    private readonly SchemeConfigService _scheme;
    private readonly NotificationService _notifications;
    private readonly IServiceScopeFactory? _scopeFactory;
    private readonly Dictionary<string, AlarmState> _states = new();
    private readonly object _lock = new();

    public AlarmMonitor(
        SchemeConfigService scheme,
        NotificationService notifications,
        IServiceScopeFactory? scopeFactory = null)
    {
        _scheme = scheme;
        _notifications = notifications;
        _scopeFactory = scopeFactory;
    }

    public async Task CheckAsync(SensorReading reading)
    {
        SensorView? sensor = FindSensor(reading.Topic);
        if (sensor is null) return;

        string? message = null;
        string? auditDetails = null;
        lock (_lock)
        {
            AlarmState state = GetState(reading.Topic);
            bool exceeded = reading.Value > sensor.Max;
            string time = DateTime.Now.ToString("HH:mm:ss");

            if (exceeded)
            {
                state.Active = true;
                DateTime now = DateTime.UtcNow;
                if (!state.AlarmSent && now - state.LastAlarmSentUtc >= Cooldown)
                {
                    state.AlarmSent = true;
                    state.LastAlarmSentUtc = now;
                    message = $"АВАРІЯ {time}\n{sensor.Name}: {reading.Value:F1} {reading.Unit} (поріг {sensor.Max})";
                    auditDetails = $"АВАРІЯ: {reading.Value:F2} {reading.Unit} > {sensor.Max}";
                }
            }
            else if (state.Active)
            {
                state.Active = false;
                if (state.AlarmSent)
                {
                    state.AlarmSent = false;
                    message = $"НОРМА {time}\n{sensor.Name}: {reading.Value:F1} {reading.Unit} (поріг {sensor.Max})";
                    auditDetails = $"НОРМА: {reading.Value:F2} {reading.Unit} <= {sensor.Max}";
                }
            }
        }

        if (message is not null)
        {
            await _notifications.SendAsync(message);
            if (auditDetails is not null && _scopeFactory is not null)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    db.ControlAuditEvents.Add(new ControlAuditEvent
                    {
                        OccurredAtUtc = DateTimeOffset.UtcNow,
                        Category = "Alarm",
                        Actor = "AlarmMonitor",
                        Target = sensor.Name,
                        Details = auditDetails
                    });
                    await db.SaveChangesAsync();
                }
                catch
                {
                    // Avoid crashing telemetry loop on audit log write failure.
                }
            }
        }
    }

    private SensorView? FindSensor(string topic) =>
        _scheme.GetSensors().FirstOrDefault(s => s.Topic == topic);

    private AlarmState GetState(string topic)
    {
        if (!_states.TryGetValue(topic, out var state))
        {
            state = new AlarmState();
            _states[topic] = state;
        }
        return state;
    }

    private sealed class AlarmState
    {
        public bool Active { get; set; }
        public bool AlarmSent { get; set; }
        public DateTime LastAlarmSentUtc { get; set; } = DateTime.MinValue;
    }
}
