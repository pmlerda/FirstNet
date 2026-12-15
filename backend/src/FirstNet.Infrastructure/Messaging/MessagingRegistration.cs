using FirstNet.Application.Messaging;
using FirstNet.Application.Ports;
using FirstNet.Infrastructure.Messaging.RabbitMq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace FirstNet.Infrastructure.Messaging;

public static class MessagingRegistration
{
    public static IServiceCollection AddFirstNetMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IMessageInbox, InMemoryMessageInbox>();
        services.AddScoped<PublishDemoMessage>();
        if (!configuration.GetValue<bool>("Messaging:Enabled"))
        {
            services.AddSingleton<IMessagePublisher, DisabledPublisher>();
            return services;
        }
        var connection = configuration.GetConnectionString("RabbitMq");
        if (!Uri.TryCreate(connection, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("amqp" or "amqps") || string.IsNullOrWhiteSpace(uri.Host))
            throw new InvalidOperationException("Configurá ConnectionStrings:RabbitMq con una conexión AMQP válida.");
        if (uri.Scheme != "amqps" && !uri.IsLoopback)
            throw new InvalidOperationException("Para un broker remoto usá amqps con TLS.");
        var options = new RabbitMqOptions();
        configuration.GetSection("Messaging:RabbitMq").Bind(options);
        options.Validate();
        services.AddSingleton(options);
        services.AddSingleton(_ => new RabbitMqConnection(connection!));
        services.AddSingleton<IMessagePublisher, RabbitMqMessagePublisher>();
        services.AddHostedService<RabbitMqConsumer>();
        return services;
    }

    private sealed class DisabledPublisher : IMessagePublisher
    {
        public Task PublishAsync(DemoMessage message, CancellationToken cancellationToken = default) =>
            throw new MessagingUnavailableException();
    }
}
