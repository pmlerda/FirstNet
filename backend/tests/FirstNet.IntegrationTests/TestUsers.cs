using FirstNet.Application.Ports;
using FirstNet.Domain;
namespace FirstNet.IntegrationTests;

// Datos propios de las pruebas: no dependen de la carga del adaptador en memoria.
internal static class TestUsers
{
    public static User CreateAdmin(IPasswordService passwords) => Create(passwords, "admin", "admin", "Administrador");
    public static User CreateStudent(IPasswordService passwords) => Create(passwords, "alumno", "2k6", "Alumno");

    private static User Create(IPasswordService passwords, string username, string password, string role)
    {
        var user = new User(Guid.NewGuid(), username, "", role);
        return user with { PasswordHash = passwords.Hash(user, password) };
    }
}
