using FirstNet.Domain;
namespace FirstNet.Infrastructure.Repository.InMemory;

public sealed record InMemoryUser(Guid Id, string Username, string PasswordHash, string Role)
{
    public User ToDomain() => new(Id, Username, PasswordHash, Role);

    public static InMemoryUser FromDomain(User user) =>
        new(user.Id, user.Username, user.PasswordHash, user.Role);
}
