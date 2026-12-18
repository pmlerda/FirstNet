using FirstNet.Application.UseCases.Authentication;
using FirstNet.Application.Common.Results;
using FirstNet.Application.Ports;
using FirstNet.Infrastructure;
using FirstNet.Infrastructure.Repository.MongoDb;
using FirstNet.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using Xunit;
namespace FirstNet.IntegrationTests;

// MongoDB real en CI verifica persistencia e inicialización.
// La conectividad con Atlas se comprueba por separado.
public sealed class MongoFactAttribute : FactAttribute
{
    public MongoFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("FIRSTNET_TEST_MONGODB")))
            Skip="Definí FIRSTNET_TEST_MONGODB para ejecutar las integraciones con MongoDB. La CI lo configura automáticamente.";
    }
}

public sealed class MongoDbIntegrationTests : IAsyncLifetime
{
    private readonly IMongoClient client = new MongoClient(Environment.GetEnvironmentVariable("FIRSTNET_TEST_MONGODB") ?? "mongodb://localhost:27017");
    private readonly string databaseName = "firstnet_tests_"+Guid.NewGuid().ToString("N");
    private readonly AspNetPasswordService passwords = new();
    private IMongoCollection<UserDocument> Users => client.GetDatabase(databaseName).GetCollection<UserDocument>("Users");
    public async Task InitializeAsync() => await new MongoDbInitializer(Users).InitializeAsync();
    public async Task DisposeAsync() { await client.DropDatabaseAsync(databaseName); client.Dispose(); }

    [MongoFact]
    public async Task Stores_and_reads_a_user_from_the_real_database()
    {
        var user=TestUsers.CreateAdmin(passwords);
        await Users.InsertOneAsync(UserDocument.FromDomain(user));
        Assert.Equal(user,await new MongoDbUserRepository(Users).FindByUsernameAsync("admin"));
    }

    [MongoFact]
    public async Task Lookup_is_case_sensitive_and_does_not_interpret_query_text()
    {
        await Users.InsertOneAsync(UserDocument.FromDomain(TestUsers.CreateAdmin(passwords)));
        var repository=new MongoDbUserRepository(Users);
        Assert.Null(await repository.FindByUsernameAsync("Admin"));
        Assert.Null(await repository.FindByUsernameAsync("unknown"));
        Assert.Null(await repository.FindByUsernameAsync("{ '$ne': null }"));
    }

    [MongoFact]
    public async Task Username_index_prevents_duplicates()
    {
        var user=TestUsers.CreateAdmin(passwords);
        await Users.InsertOneAsync(UserDocument.FromDomain(user));
        var error=await Assert.ThrowsAsync<MongoWriteException>(() => Users.InsertOneAsync(UserDocument.FromDomain(user with { Id=Guid.NewGuid() })));
        Assert.Equal(ServerErrorCategory.DuplicateKey,error.WriteError.Category);
    }

    [MongoFact]
    public async Task Initialization_only_ensures_the_index_and_never_creates_or_changes_users()
    {
        var initializer = new MongoDbInitializer(Users);
        await initializer.InitializeAsync();
        await initializer.InitializeAsync();
        Assert.Equal(0, await Users.CountDocumentsAsync(Builders<UserDocument>.Filter.Empty));
        var original = TestUsers.CreateAdmin(passwords) with { Role = "Rol existente" };
        await Users.InsertOneAsync(UserDocument.FromDomain(original));
        await initializer.InitializeAsync();
        Assert.Equal(1, await Users.CountDocumentsAsync(Builders<UserDocument>.Filter.Empty));
        Assert.Equal(original, await new MongoDbUserRepository(Users).FindByUsernameAsync("admin"));
    }

    [MongoFact]
    public async Task Authentication_works_with_mongodb_repository()
    {
        await Users.InsertManyAsync(new[]
        {
            UserDocument.FromDomain(TestUsers.CreateAdmin(passwords)),
            UserDocument.FromDomain(TestUsers.CreateStudent(passwords))
        });
        var authenticate=new AuthenticateUser(new MongoDbUserRepository(Users),passwords);
        Assert.Equal(AuthenticationStatus.Success,(await authenticate.ExecuteAsync("admin","admin")).Status);
        Assert.Equal(AuthenticationStatus.InvalidCredentials,(await authenticate.ExecuteAsync("admin","wrong")).Status);
        var student=await authenticate.ExecuteAsync("alumno","2k6");
        Assert.Equal(AuthenticationStatus.Success,student.Status);
        Assert.Equal("Alumno",student.User!.Role);
        Assert.Equal(AuthenticationStatus.InvalidCredentials,(await authenticate.ExecuteAsync("alumno","wrong")).Status);
    }

    [MongoFact]
    public async Task Configured_provider_initializes_and_resolves_the_mongodb_adapter()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["Persistence:Provider"]="MongoDb", ["ConnectionStrings:MongoDb"]=Environment.GetEnvironmentVariable("FIRSTNET_TEST_MONGODB"),
            ["Persistence:MongoDb:DatabaseName"]=databaseName, ["Persistence:MongoDb:InitializeDatabase"]="true",
            ["Persistence:SeedDemoUser"]="true" // Clave heredada: no debe crear usuarios.
        }).Build();
        var services=new ServiceCollection();
        services.AddFirstNetInfrastructure(config);
        await using var provider=services.BuildServiceProvider();
        await provider.InitializeFirstNetDatabaseAsync(config,true);
        await using var scope=provider.CreateAsyncScope();
        var repository=scope.ServiceProvider.GetRequiredService<IUserRepository>();
        Assert.IsType<MongoDbUserRepository>(repository);
        Assert.Null(await repository.FindByUsernameAsync("admin"));
        Assert.Null(await repository.FindByUsernameAsync("alumno"));
        Assert.Equal(0,await Users.CountDocumentsAsync(Builders<UserDocument>.Filter.Empty));
    }
}
