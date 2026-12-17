using WarehouseScada.Core.Entities;

namespace WarehouseScada.Web.Services;

public interface IMqttCommandPublisher
{
    Task<bool> PublishActuatorCommandAsync(string topic, ActuatorCommand command, CancellationToken ct = default);
    Task<bool> PublishSetpointCommandAsync(string topic, SetpointCommand command, CancellationToken ct = default);
    Task<bool> PublishScenarioCommandAsync(ScenarioCommand command, CancellationToken ct = default);
}
