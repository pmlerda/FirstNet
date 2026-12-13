using FirstNet.Application.Ports;
using FirstNet.Domain;
namespace FirstNet.Infrastructure.Persistence;

public static class DemoUser
{
    public static User Create(IPasswordService passwords)
    {
        var user = new User(Guid.Parse("9851059f-0ce7-4bed-b2eb-353f3c292567"), "admin", "", "Administrador");
        return user with { PasswordHash = passwords.Hash(user, "admin") };
    }
}
