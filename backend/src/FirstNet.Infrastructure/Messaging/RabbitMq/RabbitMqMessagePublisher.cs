using FirstNet.Application.Common.Exceptions;
using FirstNet.Domain;
using System.Text.Json;
using FirstNet.Application.Ports;
using RabbitMQ.Client;
namespace FirstNet.Infrastructure.Messaging.RabbitMq;

public sealed class RabbitMqMessagePublisher(RabbitMqConnection connection, RabbitMqOptions options) : IMessagePublisher
{
    public async Task PublishAsync(Message message, CancellationToken cancellationToken = default)
    {
        try
        {
            var broker = await connection.GetAsync(cancellationToken);
            // Canal aislado por envío para que publicaciones concurrentes no se mezclen.
            var confirmations = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
            await using var channel = await broker.CreateChannelAsync(confirmations, cancellationToken);
            await RabbitMqConnection.DeclareQueuesAsync(channel, options, cancellationToken);
            var properties = new BasicProperties
            {
                Persistent = true, MessageId = message.Id.ToString(), ContentType = "application/json"
            };
            await channel.BasicPublishAsync("", options.QueueName, mandatory: true, basicProperties: properties,
                body: JsonSerializer.SerializeToUtf8Bytes(message), cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { throw new MessagingUnavailableException(); }
    }
}
