namespace FirstNet.Application.Common.Exceptions;

public sealed class MessagingUnavailableException() : Exception("El servicio de mensajes no está disponible. Intentá nuevamente.");
