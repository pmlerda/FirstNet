namespace FirstNet.Application.Ports;

// Referencias opacas: no almacena preguntas ni respuestas.
public interface IAssistantConversationTokens
{
    string Protect(Guid userId, string continuationId);
    string Unprotect(Guid userId, string token);
}
