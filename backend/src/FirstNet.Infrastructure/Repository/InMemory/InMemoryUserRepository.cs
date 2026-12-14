using FirstNet.Application.Ports;
using FirstNet.Domain;
namespace FirstNet.Infrastructure.Repository.InMemory;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly User[] users;
    public InMemoryUserRepository(IPasswordService passwords) => users = DemoUser.CreateAll(passwords);

    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<User?>(users.SingleOrDefault(user => string.Equals(username, user.Username, StringComparison.Ordinal)));
    }
}
