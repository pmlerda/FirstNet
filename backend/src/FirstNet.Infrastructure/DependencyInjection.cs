using FirstNet.Application.Ports;
using FirstNet.Infrastructure.Repository;
using FirstNet.Infrastructure.Repository.InMemory;
using FirstNet.Infrastructure.Repository.Sqlite;
using FirstNet.Infrastructure.Repository.DocumentDb;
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
        services.AddSingleton<IPasswordService, AspNetPasswordService>();
        var provider = configuration["Persistence:Provider"] ?? "InMemory";
        switch (provider)
        {
            case "InMemory":
                services.AddSingleton<IUserRepository, InMemoryUserRepository>();
                break;
            case "Sqlite":
                var sqliteConnection = configuration.GetConnectionString("FirstNet");
                if (string.IsNullOrWhiteSpace(sqliteConnection))
                    throw new InvalidOperationException("Configurá ConnectionStrings:FirstNet para usar Sqlite.");
                services.AddDbContext<FirstNetDbContext>(options => options.UseSqlite(sqliteConnection));
                services.AddScoped<IUserRepository, SqliteUserRepository>();
                break;
            case "DocumentDb":
                var connection = configuration.GetConnectionString("DocumentDb");
                if (string.IsNullOrWhiteSpace(connection))
                    throw new InvalidOperationException("Configurá ConnectionStrings:DocumentDb para usar DocumentDb.");
                var settings = new DocumentDbOptions();
                configuration.GetSection("Persistence:DocumentDb").Bind(settings);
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
                services.AddScoped<IUserRepository, DocumentDbUserRepository>();
                services.AddScoped<DocumentDbInitializer>();
                break;
            default:
                throw new InvalidOperationException($"Proveedor desconocido: {provider}. Usá InMemory, Sqlite o DocumentDb.");
        }
        return services;
    }

    public static async Task InitializeFirstNetDatabaseAsync(this IServiceProvider services,
        IConfiguration configuration, bool isDevelopment, CancellationToken cancellationToken = default)
    {
        var provider = configuration["Persistence:Provider"] ?? "InMemory";
        if (provider == "InMemory") return;
        var migrate = configuration.GetValue<bool>("Persistence:ApplyMigrations");
        var seedDemo = configuration.GetValue<bool>("Persistence:SeedDemoUser");
        var initialize = provider == "DocumentDb" && configuration.GetValue<bool>("Persistence:DocumentDb:InitializeDatabase");
        if (provider == "DocumentDb" && migrate)
            throw new InvalidOperationException("ApplyMigrations solo corresponde a Sqlite; DocumentDb usa InitializeDatabase.");
        if (!isDevelopment && (migrate || seedDemo || initialize))
            throw new InvalidOperationException("La inicialización automática y el usuario demo solo están habilitados en Development.");
        if (!migrate && !seedDemo && !initialize) return;

        await using var scope = services.CreateAsyncScope();
        if (provider == "DocumentDb")
        {
            await scope.ServiceProvider.GetRequiredService<DocumentDbInitializer>().InitializeAsync(seedDemo, cancellationToken);
            return;
        }
        var db = scope.ServiceProvider.GetRequiredService<FirstNetDbContext>();
        if (migrate) await db.Database.MigrateAsync(cancellationToken);
        if (seedDemo)
        {
            var passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();
            foreach (var demo in DemoUser.CreateAll(passwords))
            {
                if (!await db.Users.AnyAsync(user => user.Username == demo.Username, cancellationToken))
                    db.Users.Add(UserRow.FromDomain(demo));
            }
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
