namespace FirstNet.Domain;

public sealed record Message(Guid Id, string Text, string Sender, DateTimeOffset SentAt);
