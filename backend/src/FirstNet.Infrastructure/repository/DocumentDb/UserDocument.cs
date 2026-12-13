using FirstNet.Domain;
using MongoDB.Bson.Serialization.Attributes;
namespace FirstNet.Infrastructure.Repository.DocumentDb;

[BsonIgnoreExtraElements]
public sealed class UserDocument
{
    [BsonId]
    public string Id { get; set; } = "";
    [BsonElement("username")]
    public string Username { get; set; } = "";
    [BsonElement("passwordHash")]
    public string PasswordHash { get; set; } = "";
    [BsonElement("role")]
    public string Role { get; set; } = "";

    public User ToDomain() => new(Guid.Parse(Id), Username, PasswordHash, Role);
    public static UserDocument FromDomain(User user) => new()
    {
        Id = user.Id.ToString("D"), Username = user.Username,
        PasswordHash = user.PasswordHash, Role = user.Role
    };
}
