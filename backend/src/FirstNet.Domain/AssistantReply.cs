namespace FirstNet.Domain;

public sealed record AssistantReply(string Answer, string? ContinuationId = null);
