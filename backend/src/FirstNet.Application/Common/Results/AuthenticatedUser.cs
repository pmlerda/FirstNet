namespace FirstNet.Application.Common.Results;

public sealed record AuthenticatedUser(Guid Id, string Username, string Role);
