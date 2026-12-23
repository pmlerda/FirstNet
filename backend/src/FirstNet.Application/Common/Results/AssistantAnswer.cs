namespace FirstNet.Application.Common.Results;

public sealed record AssistantAnswer(string Answer, string? ConversationToken, bool SupportsHistory,
    string Provider, string? InteractionId);
