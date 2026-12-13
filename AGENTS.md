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

## Prueba local con Atlas

El usuario eligió MongoDB Atlas Free como primer destino, con frontend y API
locales. En feature/atlas-local, appsettings.Development.json selecciona el
adaptador DocumentDb (MongoDB.Driver), inicializa FirstNet/Users y siembra admin
solo en Development. La conexión real se conserva temporalmente en ese archivo local para la demo,
excluido de Git mediante .gitignore. Se versiona solo un ejemplo sin credenciales.
El usuario indicó que cambiará la contraseña posteriormente. Pendiente retirar
la credencial del archivo y pasarla a User Secrets al realizar esa rotación.
Conectividad real con Atlas verificada: el backend arrancó en Development,
la inicialización finalizó y health, login admin/admin y consulta de sesión
respondieron HTTP 200. API local: http://localhost:5080.

## Pantalla autenticada

Después del login se muestra una pantalla principal con menú Link 1, Link 2,
Link 3 y Cerrar sesión. Link 1 invita a colaborar en el GitHub del proyecto;
el repositorio sigue privado, por eso se aclara pedir acceso a la cátedra.
Link 2 y Link 3 son secciones de ejemplo. El login muestra Cátedra Análisis de
Sistemas; se retiraron la marca FirstNet y las credenciales demo visibles.
El usuario autorizó publicar una PR con los cambios y hacer merge a develop
cuando la CI pase. Conservar la configuración real de Atlas solo en local.

## Bitácora de trabajo

Mantener BITACORA.md como registro de avances y pendientes. Al cerrar una jornada
o completar una tarea, actualizar lo hecho, la validación y los pendientes reales.
No marcar tareas terminadas sin verificarlas ni inventar trabajo futuro acordado.
La próxima sesión debe comenzar revisando la bitácora. No registrar secretos.
