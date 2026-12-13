namespace FirstNet.Domain;

// Entidad del dominio: no conoce HTTP, EF Core ni el motor de almacenamiento.
public sealed record User(Guid Id, string Username, string PasswordHash, string Role);
