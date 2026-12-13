using FirstNet.Domain;
namespace FirstNet.Application.Ports;

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}
