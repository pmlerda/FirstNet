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

- Domain: User, Message y el modelo de chat Conversation/ChatMessage, sin dependencias de frameworks.
  Ver [responsabilidades del chat](../docs/CHAT_DOMAIN.md).
- Application → Domain: caso de uso AuthenticateUser y puertos IUserRepository, IPasswordService e IAuthenticateUser.
- Infrastructure → Application y Domain: adaptadores de memoria, EF Core/SQLite, MongoDB / Atlas y hash de contraseñas de ASP.NET Identity.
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
con hash y sal al construir InMemoryUserRepository. Los guarda como UserData,
con conversiones ToDomain() y FromDomain(). No se conecta ninguna base en este modo.

## Probar el adaptador real de base de datos (optativo)

SQLite funciona en macOS sin instalar un servidor. Para crear una base local de
demostración, ejecutar desde backend, después de detener la API anterior:

```bash
Persistence__Provider=Sqlite \
ConnectionStrings__FirstNet="Data Source=firstnet.local.db" \
Persistence__ApplyMigrations=true \
dotnet run --project src/FirstNet.Api/FirstNet.Api.csproj
```

El perfil local fija Development. Se aplica la migración InitialUsers para crear el
esquema vacío. No se crean usuarios automáticamente ni se modifican los existentes.
El archivo firstnet.local.db queda en backend/src/FirstNet.Api y está excluido de Git. Para volver
a memoria, detener y ejecutar el comando habitual sin esas variables.

Para usar una base ya provisionada: Provider=Sqlite, cadena de conexión válida,
ApplyMigrations=false. No se crea ni modifica el esquema al
iniciar la API en ese modo. La base debe contener usuarios con PasswordHash compatible
con PasswordHasher<User> de ASP.NET Identity, nunca contraseñas en texto plano.

La aplicación automática de migraciones está bloqueada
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
en memoria (motor relacional real), índice único, configuración e inicialización sin crear ni modificar usuarios.
Cada prueba SQLite tiene su propia conexión; no toca la base local del usuario.

Las pruebas SQLite verifican SQLite; al elegir otro motor hay que ejecutar pruebas
de integración contra ese motor. No se simula DbSet ni se usa el proveedor EF InMemory.

## Repositorios de usuarios

```text
FirstNet.Infrastructure/
├── Repository/
│   ├── InMemory/
│   │   ├── UserData.cs
│   │   ├── InMemoryUserRepository.cs
│   │   └── InMemoryMessageRepository.cs
│   ├── Sqlite/
│   │   ├── SqliteUserRepository.cs
│   │   ├── FirstNetDbContext.cs
│   │   ├── UserData.cs
│   │   └── Migrations/
│   └── MongoDb/
│       ├── MongoDbUserRepository.cs
│       ├── MongoDbOptions.cs
│       ├── UserData.cs
│       └── MongoDbInitializer.cs
└── Security/
```

Los tres implementan Application.Ports.IUserRepository. El caso de uso no conoce
qué almacenamiento se seleccionó. Cada carpeta (InMemory, Sqlite y MongoDb) contiene
su propio UserData, que se convierte al User del dominio mediante ToDomain() y
FromDomain(). Los namespaces distinguen los tres modelos de almacenamiento. Todos comparan username exactamente, con mayúsculas.
Las migraciones SQLite conservan su ID y esquema al reorganizarse las carpetas.

### Selección de proveedor

| Persistence:Provider | Conexión requerida | Implementación |
| --- | --- | --- |
| InMemory (predeterminado) | Ninguna | InMemoryUserRepository |
| Sqlite | ConnectionStrings:FirstNet | SqliteUserRepository |
| MongoDb | ConnectionStrings:MongoDb | MongoDbUserRepository |

### MongoDB y Atlas

Usa MongoDB.Driver con la cadena suministrada por MongoDB Atlas o por un servidor
MongoDB, incluidos sus parámetros TLS y autenticación.
Para desarrollo usamos MongoDB Atlas Free. Mantener la conexión real en variables
de entorno o secretos, nunca en Git. El archivo appsettings.json no contiene credenciales.

Desde backend, después de configurar ConnectionStrings__MongoDb fuera del repo:

```bash
Persistence__Provider=MongoDb \
Persistence__MongoDb__DatabaseName=FirstNet \
Persistence__MongoDb__CollectionName=Users \
dotnet run --project src/FirstNet.Api/FirstNet.Api.csproj
```

MongoDb nunca crea usuarios automáticamente ni modifica cuentas existentes.
Para preparar el índice único por username en DESARROLLO, agregar
Persistence__MongoDb__InitializeDatabase=true. Esa inicialización solo crea el
índice y está bloqueada fuera de Development. ApplyMigrations es solo para SQLite.

Para una base existente, provisionar el índice único username y usuarios con
_id GUID como string, username, passwordHash (ASP.NET Identity) y role; dejar
InitializeDatabase=false. No hay registro ni ABM de usuarios aún.

### Pruebas del adaptador MongoDb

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
la conexión con Atlas se comprueba por separado mediante el arranque y el login
de la aplicación local. No ejecutar estas pruebas sobre la base de la demo.

## Mensajería hexagonal

`Application/UseCases/Messaging/PublishMessage` valida texto de 1 a 1000 caracteres y
publica a través de `Application/Ports/IMessagePublisher`. `IMessageRepository` permite
guardar y consultar mensajes sin depender de RabbitMQ. Su implementación es
`Infrastructure/Repository/InMemory/InMemoryMessageRepository`. El transporte y
el consumidor BackgroundService están en `Infrastructure/Messaging/RabbitMq`.
`MessageEndpoints` en API compone las operaciones HTTP con autenticación y CSRF.

La conexión compartida usa AMQPS para brokers remotos y recuperación automática;
cada publicación abre un canal propio con confirmaciones. El consumidor utiliza
prefetch 10 y ack manual después de registrar el mensaje. La cola principal y su
cola `.failed` son durables. Una falla de procesamiento permite una redelivery;
si vuelve a fallar, el mensaje pasa a `.failed`. El contenido inválido va directo
a esa cola. Un corte entre procesamiento y ack puede causar redelivery: la bandeja
suprime duplicados por ID mientras estén entre sus últimas 100 entradas, pero no
es una solución de idempotencia persistente para producción.

Prueba real opcional: configurar `FIRSTNET_TEST_RABBITMQ` fuera del repositorio y
ejecutar `dotnet test FirstNet.slnx`. La prueba crea dos colas con nombre único
`firstnet_tests_GUID` y elimina solamente esas dos al finalizar. Comprueba
confirmaciones, consumo, difusión a los demás usuarios y exclusión del remitente, redelivery e invalidación JSON.
La CI inicia su propio RabbitMQ: no necesita credenciales de CloudAMQP.

En la versión simple de mensajes para todos, `IMessageRepository.ReadSentFor` filtra
por el remitente autenticado y `ReadReceivedFor` excluye al remitente actual. El
consumidor registra una copia global en memoria para la instancia; no se usan
MongoDB ni SQLite para los mensajes, ni se crean colas por usuario. La lista está
acotada a 100 mensajes y no mantiene un historial persistente de destinatarios.

## Registro y arranque de infraestructura

`DependencyInjection.cs` centraliza los registros en `AddFirstNetInfrastructure`.
Sus submétodos separan seguridad (`AddSecurity`), repositorios (`AddRepositories`,
`AddInMemoryRepositories`, `AddSqliteRepositories`, `AddMongoDbRepositories`) y
mensajería (`AddMessaging`). No hay una clase separada MessagingRegistration.

`Program.cs` llama a ese único registro. Después de construir la aplicación llama
a `InitializeFirstNetDatabaseAsync` para preparar el esquema solo si está habilitado.
El consumidor de RabbitMQ se registra como servicio en segundo plano y arranca
con la aplicación cuando la mensajería está habilitada.

## Casos de uso de Application

Application organiza sus casos de uso por funcionalidad en
`UseCases/Authentication/AuthenticateUser` y `UseCases/Messaging/PublishMessage`,
`GetSentMessages`, `GetReceivedMessages`. Cada clase
representa una acción. Los endpoints delegan en ellas; las consultas de mensajes
usan `Execute` y la publicación `ExecuteAsync`. Los casos de uso dependen de puertos
y no conocen HTTP, RabbitMQ ni los motores de almacenamiento.

`Domain/Message` es el único modelo para publicar y consultar mensajes.
Las consultas devuelven listas planas con id, text, sender y sentAt; se eliminó
el envoltorio ReceivedMessage y su fecha ReceivedAt. Las rutas de la API se conservan. Las implementaciones se registran en `DependencyInjection`.

Las excepciones propias de Application se ubican en `Common/Exceptions`.
`MessagingUnavailableException` representa la indisponibilidad de la mensajería
y es compartida por los casos de uso y adaptadores que la necesitan.

El puerto de entrada `IAuthenticateUser` se ubica en `Application/Ports`.
`UseCases/Authentication` contiene `AuthenticateUser`. Los resultados
`AuthenticationStatus`, `AuthenticationResult` y `AuthenticatedUser` están en
`Common/Results`, en archivos separados. Son modelos de respuesta de Application,
no entidades de dominio.

```text
Application/
├── UseCases/
│   ├── Authentication/AuthenticateUser.cs
│   └── Messaging/
│       ├── PublishMessage.cs
│       ├── GetSentMessages.cs
│       └── GetReceivedMessages.cs
├── Ports/
└── Common/
    ├── Results/
    │   ├── AuthenticationResult.cs
    │   ├── AuthenticationStatus.cs
    │   └── AuthenticatedUser.cs
    └── Exceptions/MessagingUnavailableException.cs
```

`Messaging/Disabled/DisabledMessagePublisher.cs` implementa `IMessagePublisher` cuando la mensajería
está deshabilitada. Rechaza el envío con `MessagingUnavailableException`;
`DependencyInjection` conserva únicamente su registro.
