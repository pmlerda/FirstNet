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
- Infrastructure → Application y Domain: adaptadores de memoria, EF Core/SQLite, Azure DocumentDB y hash de contraseñas de ASP.NET Identity.
- API → Application e Infrastructure: adaptador HTTP, cookies, CSRF y composición de dependencias en Program.cs.

La API convierte resultados del caso de uso en códigos HTTP. Application no conoce
HTTP, EF Core, cookies ni configuración. Los repositorios no devuelven IQueryable
ni DbSet: la consulta concreta queda dentro del adaptador.

## Ejecución habitual (sin base de datos)

Desde /Users/pablo/Source/FirstNet/backend:

```bash
dotnet run --project src/FirstNet.Api/FirstNet.Api.csproj
```

Persistence:Provider = InMemory en appsettings.json. El adaptador crea admin/admin y alumno/2k6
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

El perfil local fija Development. Se aplica la migración InitialUsers y se agregan
admin y alumno únicamente si no existen. No se sobrescriben usuarios ni contraseñas existentes.
El archivo firstnet.local.db queda en backend/src/FirstNet.Api y está excluido de Git. Para volver
a memoria, detener y ejecutar el comando habitual sin esas variables.

Para usar una base ya provisionada: Provider=Sqlite, cadena de conexión válida,
ApplyMigrations=false y SeedDemoUser=false. No se crea ni modifica el esquema al
iniciar la API en ese modo. La base debe contener usuarios con PasswordHash compatible
con PasswordHasher<User> de ASP.NET Identity, nunca contraseñas en texto plano.

La aplicación automática de migraciones y la creación de usuarios demo están bloqueadas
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

## Repositorios de usuarios

```text
FirstNet.Infrastructure/
├── repository/
│   ├── DemoUser.cs
│   ├── InMemory/InMemoryUserRepository.cs
│   ├── Sqlite/
│   │   ├── SqliteUserRepository.cs
│   │   ├── FirstNetDbContext.cs
│   │   ├── UserRow.cs
│   │   └── Migrations/
│   └── DocumentDb/
│       ├── DocumentDbUserRepository.cs
│       ├── DocumentDbOptions.cs
│       ├── UserDocument.cs
│       └── DocumentDbInitializer.cs
└── Security/
```

Los tres implementan Application.Ports.IUserRepository. El caso de uso no conoce
qué almacenamiento se seleccionó. Los modelos SQLite/BSON se convierten a User
dentro de cada adaptador. Todos comparan username exactamente, con mayúsculas.
Las migraciones SQLite conservan su ID y esquema al reorganizarse las carpetas.

### Selección de proveedor

| Persistence:Provider | Conexión requerida | Implementación |
| --- | --- | --- |
| InMemory (predeterminado) | Ninguna | InMemoryUserRepository |
| Sqlite | ConnectionStrings:FirstNet | SqliteUserRepository |
| DocumentDb | ConnectionStrings:DocumentDb | DocumentDbUserRepository |

### DocumentDB compatible con MongoDB

Usa MongoDB.Driver con la cadena suministrada por Azure DocumentDB, incluidos sus
parámetros TLS y autenticación. No es el SDK de Cosmos DB for NoSQL ni AWS DocumentDB.
No se creó ningún recurso cloud. Mantener la conexión real en variables de entorno
o secretos, nunca en Git. El archivo appsettings.json no contiene credenciales.

Desde backend, después de configurar ConnectionStrings__DocumentDb fuera del repo:

```bash
Persistence__Provider=DocumentDb \
Persistence__DocumentDb__DatabaseName=FirstNet \
Persistence__DocumentDb__CollectionName=Users \
dotnet run --project src/FirstNet.Api/FirstNet.Api.csproj
```

La selección de DocumentDb no crea ni siembra usuarios por defecto. Para preparar
una base de DESARROLLO, agregar Persistence__DocumentDb__InitializeDatabase=true
para crear el índice único por username. Persistence__SeedDemoUser=true también
prepara el índice y agrega admin/admin y alumno/2k6 con hash únicamente si no existen. No cambia
las contraseñas ni los roles de usuarios existentes. La inicialización automática está bloqueada
fuera de Development. ApplyMigrations es solo para SQLite y se rechaza en DocumentDb.

Para una base existente, provisionar el índice único username y usuarios con
_id GUID como string, username, passwordHash (ASP.NET Identity) y role; dejar ambas
opciones de inicialización/seed en false. No hay registro ni ABM de usuarios aún.

### Pruebas del adaptador DocumentDb

Los tests unitarios usan un doble de IMongoCollection y verifican mapeo BSON,
filtro exacto, cancelación, duplicados, configuración y aislamiento del dominio.
Los tests de integración usan un MongoDB REAL temporal por test. La CI inicia
MongoDB 8.0 y siempre los ejecuta. Localmente, si no hay servidor, se omiten con
un motivo explícito. Con un servidor local disponible, ejecutar desde backend:

```bash
FIRSTNET_TEST_MONGODB='mongodb://localhost:27017/?serverSelectionTimeoutMS=5000' \
dotnet test FirstNet.slnx
```

Solo se crean/eliminan bases con prefijo firstnet_tests_ y GUID aleatorio. No usar
credenciales de producción. MongoDB verifica el protocolo, consultas e índices;
la compatibilidad concreta de Azure DocumentDB deberá verificarse con un cluster
de prueba cuando se autorice disponer de él. No se afirma haber probado Azure.
