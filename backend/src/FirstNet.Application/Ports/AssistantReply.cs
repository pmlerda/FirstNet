namespace FirstNet.Application.Ports;

// Respuesta completa del proveedor sin streaming.

public sealed record AssistantReply(string Answer, string? ContinuationId = null);
