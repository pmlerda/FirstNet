using FirstNet.Application.Messaging;
namespace FirstNet.Application.Ports;

public interface IMessagePublisher
{
    Task PublishAsync(DemoMessage message, CancellationToken cancellationToken = default);
}
