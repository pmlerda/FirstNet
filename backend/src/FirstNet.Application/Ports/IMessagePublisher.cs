using FirstNet.Domain;
namespace FirstNet.Application.Ports;

public interface IMessagePublisher
{
    Task PublishAsync(Message message, CancellationToken cancellationToken = default);
}
