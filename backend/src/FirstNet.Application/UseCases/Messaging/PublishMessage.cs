using FirstNet.Domain;
using FirstNet.Application.Ports;
namespace FirstNet.Application.UseCases.Messaging;

public sealed class PublishMessage(IMessagePublisher publisher)
{
    public async Task<Message> ExecuteAsync(string? text, string sender, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1000)
            throw new ArgumentException("Escribí un mensaje de entre 1 y 1000 caracteres.");
        if (string.IsNullOrWhiteSpace(sender) || sender.Length > 100)
            throw new ArgumentException("El remitente no es válido.");
        var message = new Message(Guid.NewGuid(), text.Trim(), sender, DateTimeOffset.UtcNow);
        await publisher.PublishAsync(message, cancellationToken);
        return message;
    }
}
