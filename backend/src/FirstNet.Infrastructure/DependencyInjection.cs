using FirstNet.Application.Messaging;
using FirstNet.Application.Ports;
using FirstNet.Infrastructure.Messaging.RabbitMq;
using FirstNet.Infrastructure.Repository.InMemory;
using FirstNet.Infrastructure.Repository.MongoDb;
using FirstNet.Infrastructure.Repository.Sqlite;
using FirstNet.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
namespace FirstNet.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFirstNetInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        AddSecurity(services);
        AddRepositories(services, configuration);
        AddMessaging(services, configuration);
        return services;
    }

    private static void AddSecurity(IServiceCollection services)
    {
        services.AddSingleton<IPasswordService, AspNetPasswordService>();
    }

    private static void AddRepositories(IServiceCollection services, IConfiguration configuration)
    {
        // Los mensajes siempre se conservan en memoria, independientemente del proveedor de usuarios.
        services.AddSingleton<IMessageRepository, InMemoryMessageRepository>();
        var provider = configuration["Persistence:Provider"] ?? "InMemory";
        switch (provider)
        {
            case "InMemory":
                AddInMemoryRepositories(services);
                break;
            case "Sqlite":
                AddSqliteRepositories(services, configuration);
                break;
            case "MongoDb":
                AddMongoDbRepositories(services, configuration);
                break;
            default:
                throw new InvalidOperationException($"Proveedor desconocido: {provider}. Usá InMemory, Sqlite o MongoDb.");
        }
    }

    private static void AddInMemoryRepositories(IServiceCollection services)
    {
        services.AddSingleton<IUserRepository, InMemoryUserRepository>();
    }

    private static void AddSqliteRepositories(IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("FirstNet");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Configurá ConnectionStrings:FirstNet para usar Sqlite.");
        services.AddDbContext<FirstNetDbContext>(options => options.UseSqlite(connection));
        services.AddScoped<IUserRepository, SqliteUserRepository>();
    }

    private static void AddMongoDbRepositories(IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("MongoDb");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Configurá ConnectionStrings:MongoDb para usar MongoDb.");
        var settings = new MongoDbOptions();
        configuration.GetSection("Persistence:MongoDb").Bind(settings);
        settings.Validate();
        // Una instancia del cliente administra el pool de conexiones de la aplicación.
        services.AddSingleton(settings);
        services.AddSingleton<IMongoClient>(_ =>
        {
            var clientSettings = MongoClientSettings.FromConnectionString(connection);
            clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            clientSettings.ConnectTimeout = TimeSpan.FromSeconds(5);
            return new MongoClient(clientSettings);
        });
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>()
            .GetDatabase(settings.DatabaseName).GetCollection<UserDocument>(settings.CollectionName));
        services.AddScoped<IUserRepository, MongoDbUserRepository>();
        services.AddScoped<MongoDbInitializer>();
    }

    private static void AddMessaging(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<PublishDemoMessage>();
        if (!configuration.GetValue<bool>("Messaging:Enabled"))
        {
            services.AddSingleton<IMessagePublisher, DisabledPublisher>();
            return;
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
        return;
    }

    private sealed class DisabledPublisher : IMessagePublisher
    {
        public Task PublishAsync(DemoMessage message, CancellationToken cancellationToken = default) =>
            throw new MessagingUnavailableException();
    }

    public static async Task InitializeFirstNetDatabaseAsync(this IServiceProvider services,
        IConfiguration configuration, bool isDevelopment, CancellationToken cancellationToken = default)
    {
        var provider = configuration["Persistence:Provider"] ?? "InMemory";
        if (provider == "InMemory") return;
        var migrate = configuration.GetValue<bool>("Persistence:ApplyMigrations");
        var initialize = provider == "MongoDb" && configuration.GetValue<bool>("Persistence:MongoDb:InitializeDatabase");
        if (provider == "MongoDb" && migrate)
            throw new InvalidOperationException("ApplyMigrations solo corresponde a Sqlite; MongoDb usa InitializeDatabase.");
        if (!isDevelopment && (migrate || initialize))
            throw new InvalidOperationException("La inicialización automática del esquema solo está habilitada en Development.");
        if (!migrate && !initialize) return;

        await using var scope = services.CreateAsyncScope();
        if (provider == "MongoDb")
        {
            await scope.ServiceProvider.GetRequiredService<MongoDbInitializer>().InitializeAsync(cancellationToken);
            return;
        }
        var db = scope.ServiceProvider.GetRequiredService<FirstNetDbContext>();
        if (migrate) await db.Database.MigrateAsync(cancellationToken);
    }
}
