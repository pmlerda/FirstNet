namespace FirstNet.Application.Ports;

// Entregas del proveedor con streaming: fragmentos de texto y confirmación de finalización.

public abstract record AssistantStreamEvent;
public sealed record AssistantTextDelta(string Text) : AssistantStreamEvent;
public sealed record AssistantStreamCompleted(string ContinuationId) : AssistantStreamEvent;
