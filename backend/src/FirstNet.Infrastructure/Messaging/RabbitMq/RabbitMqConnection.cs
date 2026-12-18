using RabbitMQ.Client;
namespace FirstNet.Infrastructure.Messaging.RabbitMq;

public sealed class RabbitMqConnection(string connectionString) : IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private IConnection? connection;

    public async Task<IConnection> GetAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            // Una conexión compartida y duradera. El cliente recupera caídas de red.
            connection ??= await new ConnectionFactory
            {
                Uri = new Uri(connectionString), ClientProvidedName = "FirstNet-demo",
                RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
                AutomaticRecoveryEnabled = true, NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
            }.CreateConnectionAsync(cancellationToken);
            return connection;
        }
        finally { gate.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        if (connection is not null) await connection.DisposeAsync();
        gate.Dispose();
    }

    public static async Task DeclareQueuesAsync(IChannel channel, RabbitMqOptions options, CancellationToken cancellationToken)
    {
        await channel.QueueDeclareAsync(options.FailedQueueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(options.QueueName, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = "", ["x-dead-letter-routing-key"] = options.FailedQueueName
            }, cancellationToken: cancellationToken);
    }
}
