using FirstNet.Application.Messaging;
using FirstNet.Application.Ports;
namespace FirstNet.Infrastructure.Repository.InMemory;

// Bandeja de demostración: acotada a 100 mensajes y vacía al reiniciar la API.
public sealed class InMemoryMessageRepository : IMessageRepository
{
    private readonly object gate = new();
    private readonly List<ReceivedMessage> messages = [];

    public void Add(DemoMessage message)
    {
        lock (gate)
        {
            if (messages.Any(item => item.Message.Id == message.Id)) return;
            messages.Add(new(message, DateTimeOffset.UtcNow));
            if (messages.Count > 100) messages.RemoveAt(0);
        }
    }

    public IReadOnlyList<ReceivedMessage> ReadSentFor(string username)
    {
        lock (gate)
            return messages.Where(item => string.Equals(item.Message.Sender, username, StringComparison.Ordinal)).Reverse().ToArray();
    }

    public IReadOnlyList<ReceivedMessage> ReadReceivedFor(string username)
    {
        lock (gate)
            return messages.Where(item => !string.Equals(item.Message.Sender, username, StringComparison.Ordinal)).Reverse().ToArray();
    }
}
