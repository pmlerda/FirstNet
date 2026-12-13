using FirstNet.Application.Authentication;
using FirstNet.Application.Ports;
using FirstNet.Infrastructure;
using FirstNet.Infrastructure.Repository;
using FirstNet.Infrastructure.Repository.InMemory;
using FirstNet.Infrastructure.Repository.Sqlite;
using FirstNet.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
namespace FirstNet.IntegrationTests;

public sealed class PersistenceTests
{
    [Fact]
    public async Task In_memory_demo_uses_a_hash_and_exact_username()
    {
        var passwords = new AspNetPasswordService();
        var repo = new InMemoryUserRepository(passwords);
        var user = (await repo.FindByUsernameAsync("admin"))!;
        Assert.NotEqual("admin", user.PasswordHash);
        Assert.True(passwords.Verify(user, "admin"));
        Assert.False(passwords.Verify(user, "wrong"));
        Assert.Null(await repo.FindByUsernameAsync("Admin"));
        Assert.Null(await repo.FindByUsernameAsync("unknown"));
    }

    [Fact]
    public void Same_password_gets_different_salted_hashes()
    {
        var passwords = new AspNetPasswordService();
        var first = DemoUser.Create(passwords);
        var second = DemoUser.Create(passwords);
        Assert.NotEqual(first.PasswordHash, second.PasswordHash);
        Assert.True(passwords.Verify(first, "admin"));
        Assert.True(passwords.Verify(second, "admin"));
    }

    [Fact]
    public async Task Migration_and_repository_persist_and_authenticate_across_contexts()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<FirstNetDbContext>().UseSqlite(connection).Options;
        var passwords = new AspNetPasswordService();
        await using (var writer = new FirstNetDbContext(options))
        {
            await writer.Database.MigrateAsync();
            Assert.False(writer.Database.HasPendingModelChanges());
            writer.Users.Add(UserRow.FromDomain(DemoUser.Create(passwords)));
            await writer.SaveChangesAsync();
        }
        await using var reader = new FirstNetDbContext(options);
        var repo = new SqliteUserRepository(reader);
        var result = await new AuthenticateUser(repo, passwords).ExecuteAsync("admin", "admin");
        Assert.Equal(AuthenticationStatus.Success, result.Status);
        Assert.Equal("admin", result.User!.Username);
        Assert.Empty(reader.ChangeTracker.Entries());
        Assert.Null(await repo.FindByUsernameAsync("Admin"));
        Assert.Null(await repo.FindByUsernameAsync("' OR 1=1 --"));
        Assert.Null(await repo.FindByUsernameAsync("unknown"));
    }

    [Fact]
    public async Task Database_rejects_duplicate_usernames()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new FirstNetDbContext(new DbContextOptionsBuilder<FirstNetDbContext>().UseSqlite(connection).Options);
        await db.Database.MigrateAsync();
        var user = DemoUser.Create(new AspNetPasswordService());
        db.Users.Add(UserRow.FromDomain(user));
        await db.SaveChangesAsync();
        db.Users.Add(UserRow.FromDomain(user with { Id = Guid.NewGuid() }));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void Unknown_provider_fails_instead_of_silently_using_demo_data()
    {
        var configuration = Config(new() { ["Persistence:Provider"] = "Invalid" });
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddFirstNetInfrastructure(configuration));
    }

    [Fact]
    public void Sqlite_requires_an_explicit_connection_string()
    {
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddFirstNetInfrastructure(
            Config(new() { ["Persistence:Provider"] = "Sqlite" })));
    }

    [Fact]
    public async Task Database_initialization_is_opt_in_and_demo_seed_is_idempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var configuration = Config(new()
        {
            ["Persistence:Provider"] = "Sqlite",
            ["ConnectionStrings:FirstNet"] = "Data Source=:memory:",
            ["Persistence:ApplyMigrations"] = "true",
            ["Persistence:SeedDemoUser"] = "true"
        });
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFirstNetInfrastructure(configuration);
        // Mantener una conexión SQLite abierta conserva la base aislada del test.
        services.AddDbContext<FirstNetDbContext>(options => options.UseSqlite(connection));
        await using var provider = services.BuildServiceProvider();
        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.InitializeFirstNetDatabaseAsync(configuration, false));
        await provider.InitializeFirstNetDatabaseAsync(configuration, true);
        await provider.InitializeFirstNetDatabaseAsync(configuration, true);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FirstNetDbContext>();
        Assert.Equal(1, await db.Users.CountAsync());
        Assert.True(new AspNetPasswordService().Verify((await db.Users.SingleAsync()).ToDomain(), "admin"));
    }

    private static IConfiguration Config(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
