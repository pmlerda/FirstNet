using FirstNet.Application.Ports;
using FirstNet.Infrastructure.Persistence;
using FirstNet.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
                var connection = configuration.GetConnectionString("FirstNet");
                if (string.IsNullOrWhiteSpace(connection))
                    throw new InvalidOperationException("Configurá ConnectionStrings:FirstNet para usar Sqlite.");
                services.AddDbContext<FirstNetDbContext>(options => options.UseSqlite(connection));
                services.AddScoped<IUserRepository, EfUserRepository>();
                break;
            default:
                throw new InvalidOperationException($"Proveedor de persistencia desconocido: {provider}. Usá InMemory o Sqlite.");
        }
        return services;
    }

    public static async Task InitializeFirstNetDatabaseAsync(this IServiceProvider services,
        IConfiguration configuration, bool isDevelopment, CancellationToken cancellationToken = default)
    {
        if (configuration["Persistence:Provider"] != "Sqlite") return;
        var migrate = configuration.GetValue<bool>("Persistence:ApplyMigrations");
        var seedDemo = configuration.GetValue<bool>("Persistence:SeedDemoUser");
        if (!isDevelopment && (migrate || seedDemo))
            throw new InvalidOperationException("La creación automática y el usuario demo solo están habilitados en Development.");
        if (!migrate && !seedDemo) return;

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FirstNetDbContext>();
        if (migrate) await db.Database.MigrateAsync(cancellationToken);
        if (seedDemo && !await db.Users.AnyAsync(user => user.Username == "admin", cancellationToken))
        {
            var passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();
            db.Users.Add(UserRow.FromDomain(DemoUser.Create(passwords)));
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
