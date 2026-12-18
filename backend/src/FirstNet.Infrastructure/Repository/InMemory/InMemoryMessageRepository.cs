using FirstNet.Domain;
using FirstNet.Application.Ports;
namespace FirstNet.Infrastructure.Repository.InMemory;

// Bandeja de demostración: acotada a 100 mensajes y vacía al reiniciar la API.
public sealed class InMemoryMessageRepository : IMessageRepository
{
    private readonly object gate = new();
    private readonly List<Message> messages = [];

    public void Add(Message message)
    {
        lock (gate)
        {
            if (messages.Any(item => item.Id == message.Id)) return;
            messages.Add(message);
            if (messages.Count > 100) messages.RemoveAt(0);
        }
    }

    public IReadOnlyList<Message> ReadSentFor(string username)
    {
        lock (gate)
            return messages.Where(item => string.Equals(item.Sender, username, StringComparison.Ordinal)).Reverse().ToArray();
    }

    public IReadOnlyList<Message> ReadReceivedFor(string username)
    {
        lock (gate)
            return messages.Where(item => !string.Equals(item.Sender, username, StringComparison.Ordinal)).Reverse().ToArray();
    }
}
