using System.Text.Json;
using FirstNet.Application.Messaging;
using FirstNet.Application.Ports;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
namespace FirstNet.Infrastructure.Messaging.RabbitMq;

public sealed class RabbitMqConsumer(RabbitMqConnection connection, RabbitMqOptions options, IMessageRepository messageRepository,
    ILogger<RabbitMqConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var broker = await connection.GetAsync(stoppingToken);
                await using var channel = await broker.CreateChannelAsync(cancellationToken: stoppingToken);
                await RabbitMqConnection.DeclareQueuesAsync(channel, options, stoppingToken);
                await channel.BasicQosAsync(0, 10, false, stoppingToken);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, delivery) =>
                {
                    try
                    {
                        // Deserializar dentro del callback: la memoria del cuerpo solo vive durante su ejecución.
                        var message = JsonSerializer.Deserialize<DemoMessage>(delivery.Body.Span);
                        if (message is null || message.Id == Guid.Empty || string.IsNullOrWhiteSpace(message.Text) ||
                            message.Text.Length > 1000 || string.IsNullOrWhiteSpace(message.Sender) || message.Sender.Length > 100)
                            throw new JsonException();
                        messageRepository.Add(message);
                        await channel.BasicAckAsync(delivery.DeliveryTag, false, stoppingToken);
                        logger.LogInformation("Mensaje {MessageId} consumido.", message.Id);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
                    catch (JsonException)
                    {
                        await channel.BasicNackAsync(delivery.DeliveryTag, false, false, stoppingToken);
                        logger.LogWarning("Mensaje inválido enviado a la cola de fallidos.");
                    }
                    catch (Exception)
                    {
                        // Un reintento; si vuelve a fallar, pasa a la cola de fallidos.
                        await channel.BasicNackAsync(delivery.DeliveryTag, false, !delivery.Redelivered, stoppingToken);
                        logger.LogWarning("No se pudo procesar un mensaje; se aplicó la política de reintento.");
                    }
                };
                await channel.BasicConsumeAsync(options.QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
                logger.LogInformation("Consumidor RabbitMQ activo.");
                while (!stoppingToken.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    if (!channel.IsOpen) throw new InvalidOperationException();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception)
            {
                // No incluir excepciones/URI que puedan revelar credenciales.
                logger.LogWarning("RabbitMQ no está disponible. Se reintentará la conexión.");
                try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            }
        }
    }
}
