using FirstNet.Application.UseCases.Messaging;
using FirstNet.Domain;
using FirstNet.Infrastructure.Repository.InMemory;
using System.Text;
using FirstNet.Infrastructure.Messaging.RabbitMq;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using Xunit;
namespace FirstNet.IntegrationTests;

public sealed class RabbitMqFactAttribute : FactAttribute
{
    public RabbitMqFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("FIRSTNET_TEST_RABBITMQ")))
            Skip = "Definí FIRSTNET_TEST_RABBITMQ para probar publicación y consumo con un broker real.";
    }
}

public sealed class RabbitMqIntegrationTests
{
    [RabbitMqFact]
    public async Task Real_broker_confirms_consumption_acknowledges_and_dead_letters_invalid_messages()
    {
        var url = Environment.GetEnvironmentVariable("FIRSTNET_TEST_RABBITMQ")!;
        var options = new RabbitMqOptions { QueueName = "firstnet_tests_" + Guid.NewGuid().ToString("N") };
        await using var connection = new RabbitMqConnection(url);
        var inbox = new InMemoryMessageRepository();
        using var consumer = new RabbitMqConsumer(connection, options, inbox, NullLogger<RabbitMqConsumer>.Instance);
        var broker = await connection.GetAsync(CancellationToken.None);
        await using var inspection = await broker.CreateChannelAsync();
        try
        {
            await consumer.StartAsync(CancellationToken.None);
            var publisher = new RabbitMqMessagePublisher(connection, options);
            var message = await new PublishMessage(publisher).ExecuteAsync("Mensaje de integración", "alumno");
            await UntilAsync(() => inbox.ReadSentFor("alumno").Any(item => item.Id == message.Id));
            Assert.Empty(inbox.ReadSentFor("admin"));
            Assert.Empty(inbox.ReadReceivedFor("alumno"));
            Assert.Equal(message.Id, Assert.Single(inbox.ReadReceivedFor("admin")).Id);
            Assert.Equal(message.Id, Assert.Single(inbox.ReadReceivedFor("otro-alumno")).Id);
            await UntilAsync(async () => await inspection.MessageCountAsync(options.QueueName) == 0);
            // Una redelivery no genera dos entradas en la bandeja.
            await publisher.PublishAsync(message);
            await UntilAsync(async () => await inspection.MessageCountAsync(options.QueueName) == 0);
            Assert.Single(inbox.ReadSentFor("alumno"));
            // Un mensaje que no cumple el contrato termina en la cola de fallidos.
            await inspection.BasicPublishAsync("", options.QueueName, Encoding.UTF8.GetBytes("invalid-json"));
            await UntilAsync(async () => await inspection.MessageCountAsync(options.FailedQueueName) == 1);
            var failed = await inspection.BasicGetAsync(options.FailedQueueName, autoAck: true);
            Assert.NotNull(failed);
            Assert.Equal("invalid-json", Encoding.UTF8.GetString(failed.Body.Span));
        }
        finally
        {
            await consumer.StopAsync(CancellationToken.None);
            // Solo se eliminan las dos colas temporales únicas de esta prueba.
            await inspection.QueueDeleteAsync(options.QueueName);
            await inspection.QueueDeleteAsync(options.FailedQueueName);
        }
    }

    private static Task UntilAsync(Func<bool> condition) => UntilAsync(() => Task.FromResult(condition()));
    private static async Task UntilAsync(Func<Task<bool>> condition)
    {
        var until = DateTimeOffset.UtcNow.AddSeconds(15);
        while (DateTimeOffset.UtcNow < until)
        {
            if (await condition()) return;
            await Task.Delay(100);
        }
        Assert.Fail("No se observó el resultado esperado del broker dentro de 15 segundos.");
    }
}
