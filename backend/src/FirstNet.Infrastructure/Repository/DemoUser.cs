using FirstNet.Application.Ports;
using FirstNet.Domain;
namespace FirstNet.Infrastructure.Repository;

public static class DemoUser
{
    public static User[] CreateAll(IPasswordService passwords) => [Create(passwords), CreateStudent(passwords)];

    public static User CreateStudent(IPasswordService passwords)
    {
        var user = new User(Guid.Parse("edb6eec3-fae4-487b-9078-f89331f9202c"), "alumno", "", "Alumno");
        return user with { PasswordHash = passwords.Hash(user, "2k6") };
    }

    public static User Create(IPasswordService passwords)
    {
        var user = new User(Guid.Parse("9851059f-0ce7-4bed-b2eb-353f3c292567"), "admin", "", "Administrador");
        return user with { PasswordHash = passwords.Hash(user, "admin") };
    }
}
