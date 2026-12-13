using FirstNet.Application.Ports;
using FirstNet.Domain;
using Microsoft.AspNetCore.Identity;
namespace FirstNet.Infrastructure.Security;

public sealed class AspNetPasswordService : IPasswordService
{
    private readonly PasswordHasher<User> hasher = new();
    public string Hash(User user, string password) => hasher.HashPassword(user, password);
    public bool Verify(User user, string password) =>
        hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
