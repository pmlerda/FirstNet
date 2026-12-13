# Backend hexagonal

## Estructura

```text
backend/
├── FirstNet.slnx
├── src/
│   ├── FirstNet.Api/
│   │   ├── Endpoints/
│   │   ├── Properties/
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   └── FirstNet.Api.csproj
│   ├── FirstNet.Domain/
│   ├── FirstNet.Application/
│   └── FirstNet.Infrastructure/
└── tests/
    ├── FirstNet.UnitTests/
    └── FirstNet.IntegrationTests/
```

## Dependencias

- Domain: entidad User, sin dependencias de frameworks.
- Application → Domain: caso de uso AuthenticateUser y puertos IUserRepository, IPasswordService e IAuthenticateUser.
- Infrastructure → Application y Domain: adaptadores de memoria, EF Core/SQLite y hash de contraseñas de ASP.NET Identity.
- API → Application e Infrastructure: adaptador HTTP, cookies, CSRF y composición de dependencias en Program.cs.

La API convierte resultados del caso de uso en códigos HTTP. Application no conoce
HTTP, EF Core, cookies ni configuración. Los repositorios no devuelven IQueryable
ni DbSet: la consulta concreta queda dentro del adaptador.

## Ejecución habitual (sin base de datos)

Desde /Users/pablo/Source/FirstNet/backend:

```bash
dotnet run --project src/FirstNet.Api/FirstNet.Api.csproj
```

Persistence:Provider = InMemory en appsettings.json. El adaptador crea admin/admin
con hash y sal. No se crea ni se conecta ninguna base en este modo.

## Probar el adaptador real de base de datos (optativo)

SQLite funciona en macOS sin instalar un servidor. Para crear una base local de
demostración, ejecutar desde backend, después de detener la API anterior:

```bash
Persistence__Provider=Sqlite \
ConnectionStrings__FirstNet="Data Source=firstnet.local.db" \
Persistence__ApplyMigrations=true \
Persistence__SeedDemoUser=true \
dotnet run --project src/FirstNet.Api/FirstNet.Api.csproj
```

El perfil local fija Development. Se aplica la migración InitialUsers y se agrega
admin únicamente si no existe. No se sobrescriben usuarios ni contraseñas existentes.
El archivo firstnet.local.db queda en backend/src/FirstNet.Api y está excluido de Git. Para volver
a memoria, detener y ejecutar el comando habitual sin esas variables.

Para usar una base ya provisionada: Provider=Sqlite, cadena de conexión válida,
ApplyMigrations=false y SeedDemoUser=false. No se crea ni modifica el esquema al
iniciar la API en ese modo. La base debe contener usuarios con PasswordHash compatible
con PasswordHasher<User> de ASP.NET Identity, nunca contraseñas en texto plano.

La aplicación automática de migraciones y la creación de admin/admin están bloqueadas
fuera de Development. El modo InMemory es exclusivamente para el práctico.

## Cambiar a otro storage

1. Agregar el proveedor EF Core compatible con la versión 11 (SQL Server, PostgreSQL, etc.) en Infrastructure.
2. Agregar la configuración del proveedor en DependencyInjection y su cadena de conexión mediante secretos o variables.
3. Generar migraciones propias para ese motor; las actuales son para SQLite.
4. Probar el adaptador contra ese motor, incluyendo índices, tipos y sensibilidad a mayúsculas.

El puerto IUserRepository, el caso de uso, los endpoints y React no necesitan
cambios por el reemplazo del proveedor. Otro storage que no use EF puede implementar
IUserRepository como un adaptador nuevo. Todavía no hay registro ni ABM de usuarios:
el contrato implementa la consulta requerida por el login.

## Pruebas

```bash
dotnet build FirstNet.slnx
dotnet test FirstNet.slnx
```

UnitTests: casos de uso aislados mediante dobles de los puertos, sin HTTP ni base.
IntegrationTests: hash real, adaptador en memoria, migración y consultas sobre SQLite
en memoria (motor relacional real), índice único, configuración y seed idempotente.
Cada prueba SQLite tiene su propia conexión; no toca la base local del usuario.

Las pruebas SQLite verifican SQLite; al elegir otro motor hay que ejecutar pruebas
de integración contra ese motor. No se simula DbSet ni se usa el proveedor EF InMemory.
