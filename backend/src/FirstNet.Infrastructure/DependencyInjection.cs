using UserData = FirstNet.Infrastructure.Repository.MongoDb.UserData;
using FirstNet.Infrastructure.AI.Groq;
using FirstNet.Infrastructure.AI.Gemini;
using Microsoft.AspNetCore.DataProtection;
using FirstNet.Infrastructure.Tpi.Statement;
using FirstNet.Application.UseCases.Assistant;
using FirstNet.Infrastructure.Messaging.Disabled;
using FirstNet.Application.UseCases.Messaging;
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
        AddAssistant(services, configuration);
        return services;
    }

    private static void AddAssistant(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<AskTpiAssistant>();
        services.AddSingleton<ITpiStatementSource, EmbeddedTpiStatementSource>();
        var gemini = new GeminiOptions();
        configuration.GetSection("AI:Gemini").Bind(gemini);
        services.AddSingleton(gemini);
        var provider = configuration["AI:Provider"] ?? "Groq";
        var scope = provider.ToLowerInvariant() switch
        {
            "groq" => AddGroqAssistant(services, configuration),
            "gemini" => AddGeminiAssistant(services, gemini),
            _ => throw new InvalidOperationException("Proveedor de IA desconocido. Usá Groq o Gemini.")
        };
        services.AddSingleton<IAssistantConversationTokens>(sp => new DataProtectedAssistantConversationTokens(
            sp.GetRequiredService<IDataProtectionProvider>(), scope));
        AddCourseChat(services, gemini);
    }

    private static string AddGroqAssistant(IServiceCollection services, IConfiguration configuration)
    {
        var options = new GroqOptions();
        configuration.GetSection("AI:Groq").Bind(options);
        services.AddSingleton(options);
        services.AddHttpClient<IAssistantProvider, GroqNonStreamingAssistantProvider>(client => client.Timeout = TimeSpan.FromSeconds(45));
        return "Groq/" + options.Model;
    }

    private static string AddGeminiAssistant(IServiceCollection services, GeminiOptions options)
    {
        services.AddHttpClient<IAssistantProvider, GeminiNonStreamingAssistantProvider>(client => client.Timeout = TimeSpan.FromSeconds(45))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        return "Gemini/" + options.Model;
    }

    private static void AddCourseChat(IServiceCollection services, GeminiOptions options)
    {
        services.AddHttpClient<IStreamingAssistantProvider, GeminiStreamingAssistantProvider>(client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<AskCourseAssistant>(sp => new AskCourseAssistant(
            sp.GetRequiredService<IStreamingAssistantProvider>(), sp.GetRequiredService<ITpiStatementSource>(),
            new DataProtectedAssistantConversationTokens(sp.GetRequiredService<IDataProtectionProvider>(),
                "Gemini/" + options.Model, assistant: "course-chat")));
    }

    private static void AddSecurity(IServiceCollection services)
    {
        services.AddDataProtection();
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
            .GetDatabase(settings.DatabaseName).GetCollection<UserData>(settings.CollectionName));
        services.AddScoped<IUserRepository, MongoDbUserRepository>();
        services.AddScoped<MongoDbInitializer>();
    }

    private static void AddMessaging(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<PublishMessage>();
        services.AddScoped<GetSentMessages>();
        services.AddScoped<GetReceivedMessages>();
        if (!configuration.GetValue<bool>("Messaging:Enabled"))
        {
            services.AddSingleton<IMessagePublisher, DisabledMessagePublisher>();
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
