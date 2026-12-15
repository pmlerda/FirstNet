using FirstNet.Application.Messaging;
using FirstNet.Application.Ports;
namespace FirstNet.Infrastructure.Messaging;

// Bandeja de demostración: acotada a 100 mensajes y vacía al reiniciar la API.
public sealed class InMemoryMessageInbox : IMessageInbox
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

    public IReadOnlyList<ReceivedMessage> ReadFor(string sender)
    {
        lock (gate)
            return messages.Where(item => string.Equals(item.Message.Sender, sender, StringComparison.Ordinal)).Reverse().ToArray();
    }
}
