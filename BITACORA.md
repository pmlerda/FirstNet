# Bitácora del proyecto

Registro de avances y pendientes del trabajo práctico integrador de UTN.
Actualizar este documento al completar tareas y al cerrar cada jornada.

## Estado actual

- Backend .NET 11 con arquitectura hexagonal y API REST.
- Repositorios de usuarios: memoria, SQLite y DocumentDb compatible con MongoDB.
- Frontend React con TypeScript; pantalla de acceso de la Cátedra Análisis de Sistemas.
- Conexión local con MongoDB Atlas Free comprobada.
- Pantalla autenticada con menú Link 1, Link 2, Link 3 y Cerrar sesión.
- Git Flow completo; develop es la rama principal de trabajo y main contiene versiones estables.
- CI de GitHub Actions para backend, frontend y reglas de Git Flow.

## Pendientes acordados

- [ ] Cambiar en Atlas la contraseña compartida durante la demo.
- [ ] Pasar la conexión local de Atlas a .NET User Secrets y retirar la contraseña del archivo de desarrollo.
- [ ] Verificar el login después de cambiar la contraseña.

## Ideas para decidir más adelante

Estas opciones todavía no tienen una implementación acordada.

- Definir el contenido de Link 2 y Link 3 y sus nombres definitivos.
- Revisar el nombre DocumentDb del adaptador ahora que también usamos Atlas.
- Agregar pruebas automatizadas del frontend para navegación y autenticación.
- Elegir hosting gratuito para publicar el sitio; hoy se ejecuta localmente.
- Evaluar un Message Broker para futuras pruebas de concepto.
- Definir cómo dar acceso al repositorio privado a estudiantes que quieran colaborar.

## Registro diario

### 2026-12-13

**Realizado**

- Configuramos Atlas Free y conectamos el backend local al clúster.
- Comprobamos el arranque, la inicialización de FirstNet/Users, el login admin/admin y la sesión autenticada.
- Actualizamos el login: título de la cátedra, trabajo práctico integrador y frase de presentación; quitamos la marca FirstNet, las credenciales visibles y el título «Volvé a conectar».
- Agregamos la pantalla posterior al login con menú, secciones de ejemplo y cierre de sesión.
- Incorporamos una invitación a colaborar en GitHub con enlace al repositorio y aviso para pedir acceso.
- Creamos esta bitácora y registramos las decisiones en AGENTS.md.
- Preparamos la configuración de Atlas para compartir el proyecto: ejemplo sin secretos y archivo real excluido de Git.

**Verificación**

- API: health, login y consulta de sesión respondieron HTTP 200 contra Atlas.
- Frontend: compilación y TypeScript correctos; navegación, ingreso y cierre de sesión comprobados en el navegador.
- La CI ejecuta los tests de backend con MongoDB temporal, el build del frontend y las reglas de Git Flow. El resultado se consulta en la PR de la jornada.

**Entrega de la jornada**

[PR #3: pantalla de la cátedra, Atlas local y bitácora](https://github.com/pmlerda/FirstNet/pull/3), de `feature/atlas-local` a `develop`.
El estado de la CI y la confirmación de merge quedan registrados en esa PR.

**Próxima sesión**

Comenzar por cambiar la contraseña de Atlas y mover la conexión a User Secrets.
Luego elegir juntos la siguiente tarea de la bitácora.

## Cómo registrar una jornada

Agregar una entrada con fecha, cambios realizados, verificación y próximos pasos.
Usar las casillas de pendientes para reflejar su estado real. No guardar claves,
contraseñas ni cadenas de conexión reales en este documento.
