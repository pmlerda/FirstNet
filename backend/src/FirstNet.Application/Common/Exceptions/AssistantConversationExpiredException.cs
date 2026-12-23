namespace FirstNet.Application.Common.Exceptions;

public sealed class AssistantConversationExpiredException()
    : Exception("No se pudo continuar esta conversación. Iniciá una nueva conversación.");
