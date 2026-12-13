using FirstNet.Domain;
namespace FirstNet.Application.Ports;

public interface IUserRepository
{
    Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default);
}
