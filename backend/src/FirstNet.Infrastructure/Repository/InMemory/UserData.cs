using FirstNet.Domain;
namespace FirstNet.Infrastructure.Repository.InMemory;

public sealed record UserData(Guid Id, string Username, string PasswordHash, string Role)
{
    public User ToDomain() => new(Id, Username, PasswordHash, Role);

    public static UserData FromDomain(User user) =>
        new(user.Id, user.Username, user.PasswordHash, user.Role);
}
