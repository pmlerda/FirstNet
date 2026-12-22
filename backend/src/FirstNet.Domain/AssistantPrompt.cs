namespace FirstNet.Domain;

public sealed record AssistantPrompt(string Instructions, string ReferenceText, string Question);
