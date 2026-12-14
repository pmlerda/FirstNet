using FirstNet.Application.Authentication;
using FirstNet.Application.Ports;
using FirstNet.Infrastructure;
using FirstNet.Infrastructure.Repository;
using FirstNet.Infrastructure.Repository.DocumentDb;
using FirstNet.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Xunit;
namespace FirstNet.IntegrationTests;

// MongoDB real en CI verifica el protocolo usado por Azure DocumentDB.
// No equivale a una prueba contra un cluster real de Azure.
public sealed class MongoFactAttribute : FactAttribute
{
    public MongoFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("FIRSTNET_TEST_MONGODB")))
            Skip="Definí FIRSTNET_TEST_MONGODB para ejecutar las integraciones con MongoDB. La CI lo configura automáticamente.";
    }
}

public sealed class DocumentDbIntegrationTests : IAsyncLifetime
{
    private readonly IMongoClient client = new MongoClient(Environment.GetEnvironmentVariable("FIRSTNET_TEST_MONGODB") ?? "mongodb://localhost:27017");
    private readonly string databaseName = "firstnet_tests_"+Guid.NewGuid().ToString("N");
    private readonly AspNetPasswordService passwords = new();
    private IMongoCollection<UserDocument> Users => client.GetDatabase(databaseName).GetCollection<UserDocument>("Users");
    public async Task InitializeAsync() => await new DocumentDbInitializer(Users,passwords).InitializeAsync(false);
    public async Task DisposeAsync() { await client.DropDatabaseAsync(databaseName); client.Dispose(); }

    [MongoFact]
    public async Task Stores_and_reads_a_user_from_the_real_database()
    {
        var user=DemoUser.Create(passwords);
        await Users.InsertOneAsync(UserDocument.FromDomain(user));
        Assert.Equal(user,await new DocumentDbUserRepository(Users).FindByUsernameAsync("admin"));
    }

    [MongoFact]
    public async Task Lookup_is_case_sensitive_and_does_not_interpret_query_text()
    {
        await Users.InsertOneAsync(UserDocument.FromDomain(DemoUser.Create(passwords)));
        var repository=new DocumentDbUserRepository(Users);
        Assert.Null(await repository.FindByUsernameAsync("Admin"));
        Assert.Null(await repository.FindByUsernameAsync("unknown"));
        Assert.Null(await repository.FindByUsernameAsync("{ '$ne': null }"));
    }

    [MongoFact]
    public async Task Username_index_prevents_duplicates()
    {
        var user=DemoUser.Create(passwords);
        await Users.InsertOneAsync(UserDocument.FromDomain(user));
        var error=await Assert.ThrowsAsync<MongoWriteException>(() => Users.InsertOneAsync(UserDocument.FromDomain(user with { Id=Guid.NewGuid() })));
        Assert.Equal(ServerErrorCategory.DuplicateKey,error.WriteError.Category);
    }

    [MongoFact]
    public async Task Demo_seed_is_idempotent_and_does_not_change_an_existing_password()
    {
        var initializer=new DocumentDbInitializer(Users,passwords);
        await initializer.InitializeAsync(true);
        var admin=(await new DocumentDbUserRepository(Users).FindByUsernameAsync("admin"))!;
        var student=(await new DocumentDbUserRepository(Users).FindByUsernameAsync("alumno"))!;
        var studentHash=passwords.Hash(student,"student-changed");
        await Users.UpdateOneAsync(u => u.Username=="alumno",Builders<UserDocument>.Update.Set(u=>u.PasswordHash,studentHash));
        var changedHash=passwords.Hash(admin,"changed");
        await Users.UpdateOneAsync(u => u.Username=="admin",Builders<UserDocument>.Update.Set(u=>u.PasswordHash,changedHash));
        await initializer.InitializeAsync(true);
        Assert.Equal(2,await Users.CountDocumentsAsync(Builders<UserDocument>.Filter.Empty));
        Assert.Equal(changedHash,(await new DocumentDbUserRepository(Users).FindByUsernameAsync("admin"))!.PasswordHash);
        Assert.Equal(studentHash,(await new DocumentDbUserRepository(Users).FindByUsernameAsync("alumno"))!.PasswordHash);
    }

    [MongoFact]
    public async Task Authentication_works_with_documentdb_repository()
    {
        await new DocumentDbInitializer(Users,passwords).InitializeAsync(true);
        var authenticate=new AuthenticateUser(new DocumentDbUserRepository(Users),passwords);
        Assert.Equal(AuthenticationStatus.Success,(await authenticate.ExecuteAsync("admin","admin")).Status);
        Assert.Equal(AuthenticationStatus.InvalidCredentials,(await authenticate.ExecuteAsync("admin","wrong")).Status);
        var student=await authenticate.ExecuteAsync("alumno","2k6");
        Assert.Equal(AuthenticationStatus.Success,student.Status);
        Assert.Equal("Alumno",student.User!.Role);
        Assert.Equal(AuthenticationStatus.InvalidCredentials,(await authenticate.ExecuteAsync("alumno","wrong")).Status);
    }

    [MongoFact]
    public async Task Configured_provider_initializes_and_resolves_the_documentdb_adapter()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["Persistence:Provider"]="DocumentDb", ["ConnectionStrings:DocumentDb"]=Environment.GetEnvironmentVariable("FIRSTNET_TEST_MONGODB"),
            ["Persistence:DocumentDb:DatabaseName"]=databaseName, ["Persistence:SeedDemoUser"]="true"
        }).Build();
        var services=new ServiceCollection();
        services.AddFirstNetInfrastructure(config);
        await using var provider=services.BuildServiceProvider();
        await provider.InitializeFirstNetDatabaseAsync(config,true);
        await using var scope=provider.CreateAsyncScope();
        var repository=scope.ServiceProvider.GetRequiredService<IUserRepository>();
        Assert.IsType<DocumentDbUserRepository>(repository);
        Assert.NotNull(await repository.FindByUsernameAsync("admin"));
    }
}
