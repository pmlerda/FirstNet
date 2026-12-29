using UserData = FirstNet.Infrastructure.Repository.Sqlite.UserData;
using FirstNet.Application.UseCases.Authentication;
using FirstNet.Application.Common.Results;
using FirstNet.Application.Ports;
using FirstNet.Infrastructure;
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
    [Theory]
    [InlineData("admin", "admin", "Administrador")]
    [InlineData("alumno", "2k6", "Alumno")]
    public async Task In_memory_demo_uses_a_hash_and_exact_username(string username, string password, string role)
    {
        var passwords = new AspNetPasswordService();
        var repo = new InMemoryUserRepository(passwords);
        var user = (await repo.FindByUsernameAsync(username))!;
        Assert.NotEqual(username, user.PasswordHash);
        Assert.Equal(role, user.Role);
        Assert.True(passwords.Verify(user, password));
        Assert.False(passwords.Verify(user, "wrong"));
        Assert.Null(await repo.FindByUsernameAsync(username.ToUpperInvariant()));
        Assert.Null(await repo.FindByUsernameAsync("unknown"));
    }

    [Fact]
    public async Task In_memory_instances_initialize_independently_with_salted_hashes()
    {
        var passwords = new AspNetPasswordService();
        var first = (await new InMemoryUserRepository(passwords).FindByUsernameAsync("admin"))!;
        var second = (await new InMemoryUserRepository(passwords).FindByUsernameAsync("admin"))!;
        Assert.Equal(first.Id, second.Id);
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
            writer.Users.Add(UserData.FromDomain(TestUsers.CreateAdmin(passwords)));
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
        var user = TestUsers.CreateAdmin(new AspNetPasswordService());
        db.Users.Add(UserData.FromDomain(user));
        await db.SaveChangesAsync();
        db.Users.Add(UserData.FromDomain(user with { Id = Guid.NewGuid() }));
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
    public async Task Database_initialization_only_migrates_and_never_creates_or_changes_users()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var configuration = Config(new()
        {
            ["Persistence:Provider"] = "Sqlite",
            ["ConnectionStrings:FirstNet"] = "Data Source=:memory:",
            ["Persistence:ApplyMigrations"] = "true",
            // Una configuración vieja tampoco debe volver a activar la carga de usuarios.
            ["Persistence:SeedDemoUser"] = "true"
        });
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddFirstNetInfrastructure(configuration);
        services.AddDbContext<FirstNetDbContext>(options => options.UseSqlite(connection));
        await using var provider = services.BuildServiceProvider();
        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.InitializeFirstNetDatabaseAsync(configuration, false));
        await provider.InitializeFirstNetDatabaseAsync(configuration, true);
        await provider.InitializeFirstNetDatabaseAsync(configuration, true);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FirstNetDbContext>();
        Assert.Equal(0, await db.Users.CountAsync());
        var original = TestUsers.CreateAdmin(new AspNetPasswordService()) with { Role = "Rol existente" };
        db.Users.Add(UserData.FromDomain(original));
        await db.SaveChangesAsync();
        await provider.InitializeFirstNetDatabaseAsync(configuration, true);
        db.ChangeTracker.Clear();
        Assert.Equal(original, (await db.Users.SingleAsync()).ToDomain());
    }

    private static IConfiguration Config(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
