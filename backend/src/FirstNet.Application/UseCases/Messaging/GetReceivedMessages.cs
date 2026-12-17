using FirstNet.Domain;
using FirstNet.Application.Ports;
namespace FirstNet.Application.UseCases.Messaging;

public sealed class GetReceivedMessages(IMessageRepository messages)
{
    public IReadOnlyList<Message> Execute(string username) => messages.ReadReceivedFor(username);
}
