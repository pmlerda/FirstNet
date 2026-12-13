namespace FirstNet.Application.Authentication;

// Puerto de entrada: la API depende del caso de uso, no de un repositorio concreto.
public interface IAuthenticateUser
{
    Task<AuthenticationResult> ExecuteAsync(string? username, string? password,
        CancellationToken cancellationToken = default);
}

public enum AuthenticationStatus { Success, InvalidInput, InvalidCredentials }
public sealed record AuthenticatedUser(Guid Id, string Username, string Role);
public sealed record AuthenticationResult(AuthenticationStatus Status, AuthenticatedUser? User = null);
