using FirstNet.Application.Authentication;
using FirstNet.Application.Ports;
using FirstNet.Domain;
using FirstNet.Infrastructure;
using FirstNet.Infrastructure.Repository.MongoDb;
using FirstNet.Infrastructure.Repository.InMemory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Moq;
using Xunit;
namespace FirstNet.UnitTests;

public sealed class MongoDbUserRepositoryTests
{
    [Fact]
    public async Task Maps_document_to_domain_and_binds_username_as_a_literal()
    {
        var user = CreateTestUser();
        var collection = Collection(UserDocument.FromDomain(user));
        using var cts = new CancellationTokenSource();
        FilterDefinition<UserDocument>? filter = null;
        FindOptions<UserDocument, UserDocument>? options = null;
        CancellationToken forwarded = default;
        collection.Setup(c => c.FindAsync(It.IsAny<FilterDefinition<UserDocument>>(),
            It.IsAny<FindOptions<UserDocument, UserDocument>>(), It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<UserDocument>, FindOptions<UserDocument, UserDocument>, CancellationToken>((f,o,t) => { filter=f; options=o; forwarded=t; })
            .ReturnsAsync(Cursor(UserDocument.FromDomain(user)).Object);
        var username = "admin' OR 1=1";
        var result = await new MongoDbUserRepository(collection.Object).FindByUsernameAsync(username, cts.Token);
        Assert.Equal(user, result);
        var rendered = filter!.Render(new RenderArgs<UserDocument>(BsonSerializer.SerializerRegistry.GetSerializer<UserDocument>(), BsonSerializer.SerializerRegistry));
        Assert.Equal(new BsonDocument("username", username), rendered);
        Assert.Equal("simple", options!.Collation.Locale);
        Assert.Equal(2, options.Limit);
        Assert.Equal(cts.Token, forwarded);
    }

    [Fact]
    public async Task Unknown_user_returns_null()
    {
        Assert.Null(await new MongoDbUserRepository(Collection().Object).FindByUsernameAsync("unknown"));
    }

    [Fact]
    public async Task Duplicate_users_are_not_silently_accepted()
    {
        var doc = UserDocument.FromDomain(CreateTestUser());
        await Assert.ThrowsAsync<InvalidOperationException>(() => new MongoDbUserRepository(Collection(doc, doc).Object).FindByUsernameAsync("admin"));
    }

    [Fact]
    public async Task Cancellation_does_not_query_the_collection()
    {
        var collection = Collection();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new MongoDbUserRepository(collection.Object).FindByUsernameAsync("admin", new CancellationToken(true)));
        collection.VerifyNoOtherCalls();
    }

    [Fact]
    public void Bson_schema_roundtrips_guid_and_hash_without_a_plaintext_password()
    {
        var user = CreateTestUser();
        var bson = UserDocument.FromDomain(user).ToBsonDocument();
        Assert.Equal(user.Id.ToString("D"), bson["_id"].AsString);
        Assert.Equal(user.PasswordHash, bson["passwordHash"].AsString);
        Assert.False(bson.Contains("password"));
        Assert.Equal(user, BsonSerializer.Deserialize<UserDocument>(bson).ToDomain());
    }

    [Fact]
    public void Default_provider_resolves_the_in_memory_adapter_without_mongo()
    {
        var services = new ServiceCollection();
        services.AddFirstNetInfrastructure(Config(new()));
        using var provider = services.BuildServiceProvider();
        Assert.IsType<InMemoryUserRepository>(provider.GetRequiredService<IUserRepository>());
        Assert.Null(provider.GetService<IMongoClient>());
    }

    [Fact]
    public void MongoDb_requires_an_explicit_connection_string()
    {
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddFirstNetInfrastructure(Config(new() { ["Persistence:Provider"]="MongoDb" })));
    }

    [Theory]
    [InlineData("DatabaseName", "")]
    [InlineData("DatabaseName", "invalid/name")]
    [InlineData("CollectionName", " ")]
    public void Invalid_names_fail_before_connecting(string key, string value)
    {
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddFirstNetInfrastructure(Config(new()
        {
            ["Persistence:Provider"]="MongoDb", ["ConnectionStrings:MongoDb"]="mongodb://localhost:27017",
            ["Persistence:MongoDb:"+key]=value
        })));
    }

    [Fact]
    public async Task Production_does_not_initialize_mongodb_schema()
    {
        var config=Config(new() { ["Persistence:Provider"]="MongoDb", ["Persistence:MongoDb:InitializeDatabase"]="true" });
        await using var provider=new ServiceCollection().BuildServiceProvider();
        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.InitializeFirstNetDatabaseAsync(config, false));
    }

    [Fact]
    public async Task MongoDb_does_not_use_sqlite_migrations()
    {
        var config=Config(new() { ["Persistence:Provider"]="MongoDb", ["Persistence:ApplyMigrations"]="true" });
        await using var provider=new ServiceCollection().BuildServiceProvider();
        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.InitializeFirstNetDatabaseAsync(config, true));
    }

    [Theory]
    [InlineData("MongoDb")]
    [InlineData("Sqlite")]
    public async Task Legacy_seed_flag_does_not_touch_persistent_storage(string storage)
    {
        var config = Config(new() { ["Persistence:Provider"] = storage, ["Persistence:SeedDemoUser"] = "true" });
        await using var provider = new ServiceCollection().BuildServiceProvider();
        // Si intentara resolver un repositorio o sembrar datos, este contenedor vacío fallaría.
        await provider.InitializeFirstNetDatabaseAsync(config, true);
        await provider.InitializeFirstNetDatabaseAsync(config, false);
    }

    private static User CreateTestUser() => new(Guid.NewGuid(), "admin", "hash-de-prueba", "Administrador");

    private static IConfiguration Config(Dictionary<string,string?> values) => new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    private static Mock<IAsyncCursor<UserDocument>> Cursor(params UserDocument[] documents)
    {
        var cursor = new Mock<IAsyncCursor<UserDocument>>();
        cursor.SetupGet(c => c.Current).Returns(documents);
        cursor.SetupSequence(c => c.MoveNextAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true).ReturnsAsync(false);
        return cursor;
    }
    private static Mock<IMongoCollection<UserDocument>> Collection(params UserDocument[] documents)
    {
        var collection = new Mock<IMongoCollection<UserDocument>>();
        collection.Setup(c => c.FindAsync(It.IsAny<FilterDefinition<UserDocument>>(),
            It.IsAny<FindOptions<UserDocument, UserDocument>>(), It.IsAny<CancellationToken>())).ReturnsAsync(Cursor(documents).Object);
        return collection;
    }
}
