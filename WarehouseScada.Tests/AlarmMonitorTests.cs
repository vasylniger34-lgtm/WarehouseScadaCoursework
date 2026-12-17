using WarehouseScada.Core;
using WarehouseScada.Web.Notifications;
using WarehouseScada.Web.Services;

namespace WarehouseScada.Tests;

public class AlarmMonitorTests
{
    private sealed class FakeChannel : INotificationChannel
    {
        public string Name => "Fake";
        public bool IsConfigured => true;
        public List<string> Messages { get; } = [];

        public Task<bool> SendAsync(string message)
        {
            Messages.Add(message);
            return Task.FromResult(true);
        }
    }

    [Fact]
    public async Task CheckAsync_SendsOnlyOnAlarmAndRecoveryTransitions()
    {
        var channel = new FakeChannel();
        var notifications = new NotificationService([channel]);
        var scheme = new SchemeConfigService();
        var monitor = new AlarmMonitor(scheme, notifications);
        string topic = "warehouse/1/sensors/air/co2";

        // Normal -> 0 messages
        await monitor.CheckAsync(new SensorReading(topic, 500, "ppm", DateTimeOffset.UtcNow));
        Assert.Empty(channel.Messages);

        // Exceed (> 700) -> 1 АВАРІЯ
        await monitor.CheckAsync(new SensorReading(topic, 820, "ppm", DateTimeOffset.UtcNow));
        Assert.Single(channel.Messages);
        Assert.StartsWith("АВАРІЯ", channel.Messages[0]);

        // Still exceeding -> no duplicate
        await monitor.CheckAsync(new SensorReading(topic, 840, "ppm", DateTimeOffset.UtcNow));
        Assert.Single(channel.Messages);

        // Back to normal -> 1 НОРМА
        await monitor.CheckAsync(new SensorReading(topic, 480, "ppm", DateTimeOffset.UtcNow));
        Assert.Equal(2, channel.Messages.Count);
        Assert.StartsWith("НОРМА", channel.Messages[1]);
    }
}
