using FirstNet.Application.Common.Results;
using FirstNet.Application.Ports;
namespace FirstNet.Application.UseCases.Authentication;

public sealed class AuthenticateUser(IUserRepository users, IPasswordService passwords) : IAuthenticateUser
{
    public async Task<AuthenticationResult> ExecuteAsync(string? username, string? password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)
            || username.Length > 100 || password.Length > 200)
            return new(AuthenticationStatus.InvalidInput);

        var user = await users.FindByUsernameAsync(username, cancellationToken);
        if (user is null || !passwords.Verify(user, password))
            return new(AuthenticationStatus.InvalidCredentials);

        // Nunca se devuelve el hash al adaptador HTTP.
        return new(AuthenticationStatus.Success, new(user.Id, user.Username, user.Role));
    }
}
