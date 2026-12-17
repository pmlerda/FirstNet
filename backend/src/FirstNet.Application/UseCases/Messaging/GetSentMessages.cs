using FirstNet.Domain;
using FirstNet.Application.Ports;
namespace FirstNet.Application.UseCases.Messaging;

public sealed class GetSentMessages(IMessageRepository messages)
{
    public IReadOnlyList<Message> Execute(string username) => messages.ReadSentFor(username);
}
