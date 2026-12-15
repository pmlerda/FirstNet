namespace FirstNet.Application.Messaging;

public sealed record DemoMessage(Guid Id, string Text, string Sender, DateTimeOffset SentAt);
public sealed record ReceivedMessage(DemoMessage Message, DateTimeOffset ReceivedAt);

public sealed class MessagingUnavailableException() : Exception("El servicio de mensajes no está disponible. Intentá nuevamente.");
