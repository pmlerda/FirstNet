using FirstNet.Application.Ports;
using FirstNet.Domain;
using Microsoft.EntityFrameworkCore;
namespace FirstNet.Infrastructure.Persistence;

public sealed class EfUserRepository(FirstNetDbContext db) : IUserRepository
{
    public async Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        var row = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Username == username, cancellationToken);
        return row?.ToDomain();
    }
}
