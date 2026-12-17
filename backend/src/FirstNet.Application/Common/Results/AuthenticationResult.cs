namespace FirstNet.Application.Common.Results;

public sealed record AuthenticationResult(AuthenticationStatus Status, AuthenticatedUser? User = null);
