using MongoDB.Driver;
namespace FirstNet.Infrastructure.Repository.MongoDb;

// Inicialización opcional del índice. Los usuarios se provisionan fuera del arranque.
public sealed class MongoDbInitializer(IMongoCollection<UserDocument> users)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var index = new CreateIndexModel<UserDocument>(
            Builders<UserDocument>.IndexKeys.Ascending(user => user.Username),
            new CreateIndexOptions { Name = "UX_Users_Username", Unique = true, Collation = new Collation("simple") });
        await users.Indexes.CreateOneAsync(index, cancellationToken: cancellationToken);
    }
}
