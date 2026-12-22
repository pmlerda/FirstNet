namespace FirstNet.Application.Common.Exceptions;

public sealed class AssistantUnavailableException(string message) : Exception(message);
