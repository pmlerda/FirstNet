using FirstNet.Domain;
namespace FirstNet.Infrastructure.Repository.Sqlite;

// Modelo de persistencia separado de la entidad del dominio.
public sealed class UserData
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "";

    public User ToDomain() => new(Id, Username, PasswordHash, Role);
    public static UserData FromDomain(User user) => new()
    {
        Id = user.Id, Username = user.Username, PasswordHash = user.PasswordHash, Role = user.Role
    };
}
