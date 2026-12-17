using FirstNet.Application.Common.Exceptions;
using FirstNet.Application.Ports;
using FirstNet.Domain;
namespace FirstNet.Infrastructure.Messaging.Disabled;

public sealed class DisabledMessagePublisher : IMessagePublisher
{
    public Task PublishAsync(Message message, CancellationToken cancellationToken = default) =>
        throw new MessagingUnavailableException();
}
