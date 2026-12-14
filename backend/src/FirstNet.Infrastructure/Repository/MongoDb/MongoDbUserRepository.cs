using FirstNet.Application.Ports;
using FirstNet.Domain;
using MongoDB.Driver;
namespace FirstNet.Infrastructure.Repository.MongoDb;

// Adaptador MongoDB con soporte para MongoDB Atlas.
public sealed class MongoDbUserRepository(IMongoCollection<UserDocument> users) : IUserRepository
{
    public async Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var filter = Builders<UserDocument>.Filter.Eq(user => user.Username, username);
        // Comparación exacta y sensible a mayúsculas, igual que memoria y SQLite.
        using var cursor = await users.FindAsync(filter,
            new FindOptions<UserDocument, UserDocument> { Collation = new Collation("simple"), Limit = 2 },
            cancellationToken);
        var document = await cursor.SingleOrDefaultAsync(cancellationToken);
        return document?.ToDomain();
    }
}
