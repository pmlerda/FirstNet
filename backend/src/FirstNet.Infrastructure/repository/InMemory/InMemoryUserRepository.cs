using FirstNet.Application.Ports;
using FirstNet.Domain;
namespace FirstNet.Infrastructure.Repository.InMemory;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly User admin;
    public InMemoryUserRepository(IPasswordService passwords) => admin = DemoUser.Create(passwords);

    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<User?>(string.Equals(username, admin.Username, StringComparison.Ordinal) ? admin : null);
    }
}
