namespace FirstNet.Application.Ports;

// Entrada del puerto de IA: instrucciones, material de referencia y pregunta.

public sealed record AssistantPrompt(string Instructions, string ReferenceText, string Question);
