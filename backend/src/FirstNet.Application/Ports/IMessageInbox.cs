using FirstNet.Application.Messaging;
namespace FirstNet.Application.Ports;

public interface IMessageInbox
{
    void Add(DemoMessage message);
    IReadOnlyList<ReceivedMessage> ReadSentFor(string username);
    IReadOnlyList<ReceivedMessage> ReadReceivedFor(string username);
}
