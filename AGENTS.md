# Memoria e instrucciones del proyecto FirstNet

## Contexto

Trabajo práctico UTN para aprender .NET y desarrollo web. Comunicarse en español
con explicaciones sencillas. Stack actual: ASP.NET Core 11, C#, React 19 con
TypeScript y Vite. Usuario demo admin/admin; credenciales solo de demostración.

## Arquitectura acordada

Backend hexagonal en backend/src: FirstNet.Domain, FirstNet.Application,
FirstNet.Infrastructure y FirstNet.Api. Los puertos, incluido IUserRepository,
pertenecen a Application. Domain y Application no dependen de frameworks de
persistencia ni HTTP. API compone las implementaciones por inyección de dependencias.

Las implementaciones de usuarios van en FirstNet.Infrastructure/repository
(repository en minúscula), cada una en su propia carpeta: InMemory, Sqlite y
DocumentDb. El proveedor predeterminado sigue siendo InMemory. DocumentDb significa
Azure DocumentDB compatible con MongoDB; no Cosmos DB NoSQL ni Amazon DocumentDB.
No guardar cadenas de conexión ni secretos reales en archivos versionados.
Usar hashes con sal para contraseñas y no reemplazar usuarios existentes al sembrar.

## Git y entrega

GitHub: pmlerda/FirstNet. develop es la rama predeterminada; main contiene versiones
estables. Git Flow completo: feature/* desde develop y PR a develop;
release/X.Y.Z desde develop y PRs a main y develop; hotfix/X.Y.Z desde main y PRs
a main y develop, o a una release activa. Conservar merge commits. No hacer pushes
directos a develop/main. Ver CONTRIBUTING.md para el procedimiento de versiones.
El usuario puede autorizar publicar una PR y hacer merge; seguir esa autorización
cuando exista y esperar CI verde antes del merge.

GitHub Free con este repositorio privado no aplica protecciones de ramas; no
cambiar la visibilidad ni contratar un plan sin petición explícita. La CI valida
recorridos, backend, tests y frontend. La publicación de versiones verifica el merge
y etiqueta vX.Y.Z; no despliega la web.

## Verificación

Desde backend: dotnet build FirstNet.slnx --configuration Release y
dotnet test FirstNet.slnx --configuration Release --no-build.
Desde frontend: npm ci y npm run build.
Desde la raíz: node --test .github/scripts/*.test.mjs.
Los tests Mongo usan FIRSTNET_TEST_MONGODB y una base temporal por test.
La CI levanta MongoDB 8.0; esto no sustituye probar un cluster real de Azure
DocumentDB. Sin esa variable se omiten explícitamente esas integraciones locales.

## Decisiones de alcance

Las conversaciones sobre AWS, Azure, hosting y brokers fueron exploratorias.
No se autorizaron cuentas, recursos cloud ni despliegues. No crear recursos cloud
por implementar un adaptador. Service Bus y otros brokers no están implementados.
Mantener actualizada esta memoria y los README cuando cambien estas decisiones.
