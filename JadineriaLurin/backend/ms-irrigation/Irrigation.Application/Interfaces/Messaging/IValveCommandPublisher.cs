using Irrigation.Application.Messaging;

namespace Irrigation.Application.Interfaces.Messaging;

public interface IValveCommandPublisher
{
    Task PublishOpenAsync(ValveCommandMessage command, CancellationToken cancellationToken = default);

    Task PublishCloseAsync(ValveCommandMessage command, CancellationToken cancellationToken = default);
}
