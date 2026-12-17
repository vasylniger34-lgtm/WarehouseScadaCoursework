using System.Collections.Concurrent;

namespace WarehouseScada.Web.Services;

public sealed record SensorReading(
    string Topic,
    double Value,
    string Unit,
    DateTimeOffset MeasuredAtUtc);

public sealed class LiveValueCache
{
    private readonly ConcurrentDictionary<string, SensorReading> _values = new();

    public void Update(SensorReading reading) => _values[reading.Topic] = reading;

    public IReadOnlyList<SensorReading> GetAll() =>
        _values.Values.OrderBy(v => v.Topic).ToList();
}
