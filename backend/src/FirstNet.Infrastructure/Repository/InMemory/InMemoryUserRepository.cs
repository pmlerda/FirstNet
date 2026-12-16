using FirstNet.Application.Ports;
using FirstNet.Domain;
namespace FirstNet.Infrastructure.Repository.InMemory;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly InMemoryUser[] users;

    public InMemoryUserRepository(IPasswordService passwords)
    {
        // Este adaptador prepara sus datos iniciales al construirse, sin configuración externa.
        users =
        [
            CreateInitialUser(passwords, Guid.Parse("9851059f-0ce7-4bed-b2eb-353f3c292567"), "admin", "admin", "Administrador"),
            CreateInitialUser(passwords, Guid.Parse("edb6eec3-fae4-487b-9078-f89331f9202c"), "alumno", "2k6", "Alumno")
        ];
    }

    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var storedUser = users.SingleOrDefault(user => string.Equals(username, user.Username, StringComparison.Ordinal));
        return Task.FromResult(storedUser?.ToDomain());
    }

    private static InMemoryUser CreateInitialUser(IPasswordService passwords, Guid id, string username, string password, string role)
    {
        var user = new User(id, username, "", role);
        return InMemoryUser.FromDomain(user with { PasswordHash = passwords.Hash(user, password) });
    }
}
