using FirstNet.Domain;
namespace FirstNet.Application.Ports;

public interface IMessageRepository
{
    void Add(Message message);
    IReadOnlyList<Message> ReadSentFor(string username);
    IReadOnlyList<Message> ReadReceivedFor(string username);
}
