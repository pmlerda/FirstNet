namespace FirstNet.Domain;

public abstract record AssistantStreamEvent;
public sealed record AssistantTextDelta(string Text) : AssistantStreamEvent;
public sealed record AssistantStreamCompleted(string ContinuationId) : AssistantStreamEvent;
