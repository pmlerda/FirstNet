using FirstNet.Application.Common.Results;
namespace FirstNet.Application.Ports;

// Puerto de entrada: la API depende del caso de uso, no de un repositorio concreto.
public interface IAuthenticateUser
{
    Task<AuthenticationResult> ExecuteAsync(string? username, string? password,
        CancellationToken cancellationToken = default);
}
