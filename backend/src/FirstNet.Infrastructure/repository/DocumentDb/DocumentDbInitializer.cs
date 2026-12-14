using FirstNet.Application.Ports;
using MongoDB.Driver;
namespace FirstNet.Infrastructure.Repository.DocumentDb;

public sealed class DocumentDbInitializer(IMongoCollection<UserDocument> users, IPasswordService passwords)
{
    public async Task InitializeAsync(bool seedDemoUser, CancellationToken cancellationToken = default)
    {
        var index = new CreateIndexModel<UserDocument>(
            Builders<UserDocument>.IndexKeys.Ascending(user => user.Username),
            new CreateIndexOptions { Name = "UX_Users_Username", Unique = true, Collation = new Collation("simple") });
        await users.Indexes.CreateOneAsync(index, cancellationToken: cancellationToken);
        if (!seedDemoUser) return;

        foreach (var user in DemoUser.CreateAll(passwords))
        {
            var demo = UserDocument.FromDomain(user);
            var update = Builders<UserDocument>.Update
                .SetOnInsert(user => user.Id, demo.Id)
                .SetOnInsert(user => user.Username, demo.Username)
                .SetOnInsert(user => user.PasswordHash, demo.PasswordHash)
                .SetOnInsert(user => user.Role, demo.Role);
            // No modifica la contraseña ni el rol de usuarios existentes.
            await users.UpdateOneAsync(Builders<UserDocument>.Filter.Eq(user => user.Username, demo.Username), update,
                new UpdateOptions { IsUpsert = true, Collation = new Collation("simple") }, cancellationToken);
        }
    }
}
