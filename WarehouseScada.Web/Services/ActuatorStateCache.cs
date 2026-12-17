using System.Collections.Concurrent;
using WarehouseScada.Core.Entities;

namespace WarehouseScada.Web.Services;

public sealed class ActuatorStateCache
{
    private readonly ConcurrentDictionary<string, ActuatorState> _states = new();

    public void Update(ActuatorState state) => _states[state.Topic] = state;

    public IReadOnlyList<ActuatorState> GetAll() => _states.Values.OrderBy(s => s.Topic).ToList();
}
