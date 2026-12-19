# Bitácora de tareas

## Pendientes

### Repositorio y GitHub

- [ ] Definir los permisos de colaboración de los alumnos.
- [ ] Incorporar otro revisor de confianza con permisos de escritura y evaluar exigir una aprobación en develop y main; mantener cero aprobaciones mientras Pablo sea el único revisor, porque no puede aprobar sus propias PR.

### Funcionalidades de la aplicación

- [ ] Cambiar la contraseña de admin de la aplicación.
- [ ] Definir y aplicar los permisos específicos del rol Alumno en la API.
- [ ] Agregar pruebas automatizadas del frontend.

### Infraestructura y despliegue


### Inteligencia artificial

- [ ] **Objetivo principal:** usar la aplicación como laboratorio de arquitectura de IA: partir de la experiencia de Pablo como ingeniero de software y usuario habitual de IA para diseñar y construir soluciones que otras personas usen. Realizar pruebas de concepto en 2 a 3 semanas y preparar una postulación. Definir el marco conceptual y el plan en la próxima conversación.
- [ ] Preparar y habilitar la Guía para contribuir con IA: propuesta, funcionalidad y pull request en GitHub.
- [ ] Definir el material de la cátedra y cómo cargarlo y actualizarlo para el chat.
- [ ] Investigar un modelo de IA y dónde ejecutarlo, priorizando opciones gratuitas.
- [ ] Implementar el chat sobre el material con búsqueda de fragmentos (RAG), fuentes y aviso cuando falte información.
- [ ] Definir permisos, límites de uso e historial del chat y probar la calidad de sus respuestas.

## Done

- [x] ~~Verificar el flujo completo: PR #15 a develop, release v1.0.1 por PR #16 a main y despliegue automático en Render, con CI verde y ajustes comprobados en la web.~~ — Done · 19/12/2026

- [x] ~~Verificar login y sesión de admin/alumno en Render contra Atlas y configurar las conexiones y el hook de GitHub Actions.~~ — Done · 18/12/2026

- [x] ~~Reemplazar Ver por un ojo accesible y unificar el encabezado de Nuestro propósito dentro del recuadro verde.~~ — Done · 19/12/2026

- [x] ~~Crear firstnet-2k6 en Render Free y verificar React, health y versión 1.0.0 del commit publicado.~~ — Done · 18/12/2026

- [x] ~~Publicar GitHub Release v1.0.0 mediante la PR #13 a main y devolver release/1.0.0 a develop mediante la PR #14, con CI verde.~~ — Done · 18/12/2026

- [x] ~~Verificar la imagen Docker y los cuatro jobs de CI e integrar la preparación de Render a develop mediante la PR #12.~~ — Done · 18/12/2026

- [x] ~~Elegir Render Free y preparar Docker, la configuración del servicio y el pipeline de despliegue del commit de cada release.~~ — Done · 18/12/2026

- [x] ~~Hacer público el repositorio y proteger develop y main: PR y CI verde obligatorias, sin bypass, borrado ni force push; cero aprobaciones requeridas.~~ — Done · 17/12/2026

- [x] ~~Pasar las conexiones de Atlas y CloudAMQP a User Secrets, retirarlas del archivo local y verificar la conexión al reiniciar la API.~~ — Done · 17/12/2026

- [x] ~~Ubicar DisabledMessagePublisher en Messaging/Disabled, junto a RabbitMq y Kafka, y dejar en DependencyInjection solo su registro.~~ — Done · 17/12/2026

- [x] ~~Separar Application en UseCases, Ports y Common; agrupar los resultados de autenticación en Common/Results.~~ — Done · 16/12/2026

- [x] ~~Mover IAuthenticateUser a Ports y separar los modelos de autenticación en archivos propios.~~ — Done · 16/12/2026

- [x] ~~Preparar la carpeta Infrastructure/Messaging/Kafka junto a RabbitMq para una futura implementación.~~ — Done · 16/12/2026

- [x] ~~Simplificar enviados y recibidos usando solo Message; eliminar ReceivedMessage y adaptar API y frontend.~~ — Done · 16/12/2026

- [x] ~~Ubicar ReceivedMessage en Domain junto a Message y actualizar los casos de uso y el repositorio.~~ — Done · 16/12/2026

- [x] ~~Agrupar las excepciones de Application en Common/Exceptions y actualizar las referencias de MessagingUnavailableException.~~ — Done · 16/12/2026

- [x] ~~Organizar la mensajería en casos de uso PublishMessage, GetSentMessages y GetReceivedMessages; mover Message a Domain y hacer que los endpoints deleguen en Application.~~ — Done · 16/12/2026

- [x] ~~Centralizar los registros de seguridad, repositorios y mensajería en DependencyInjection, separados en submétodos y con una sola llamada desde Program.~~ — Done · 16/12/2026

- [x] ~~Renombrar la bandeja a InMemoryMessageRepository, moverla a Repository/InMemory y actualizar el puerto IMessageRepository.~~ — Done · 16/12/2026

- [x] ~~Preparar las cuentas iniciales solo en InMemoryUserRepository y usar InMemoryUser con conversión al dominio; eliminar la carga automática en MongoDB y SQLite.~~ — Done · 16/12/2026

- [x] ~~Mostrar la guía como enlace con la etiqueta Próximamente al lado, usando el mismo estilo que el asistente.~~ — Done · 16/12/2026
- [x] ~~Armar la página Asistente de la cátedra con formato de chat, campo de consulta y envío deshabilitado; sin funciones de IA.~~ — Done · 16/12/2026
- [x] ~~Enviar mensajes a todos los demás usuarios, excluyendo al remitente, mediante el broker y almacenamiento en memoria.~~ — Done · 16/12/2026
- [x] ~~Mostrar Enviados y Recibidos en dos columnas y un formulario de envío con el estilo del chat y botón compacto de flecha.~~ — Done · 16/12/2026
- [x] ~~Simplificar Mensajes: quitar encabezados de aprendizaje y referencias técnicas; mostrar Publicar mensaje a todos los usuarios.~~ — Done · 16/12/2026
- [x] ~~Nombrar las secciones Nuestro propósito (inicio), Mensajes y Asistente de la cátedra; anunciar el asistente como próximamente.~~ — Done · 16/12/2026
- [x] ~~Quitar el botón Ver el proyecto en GitHub y la nota de acceso de Inicio.~~ — Done · 15/12/2026
- [x] ~~Presentar en Inicio el desafío anual del TPI 2K6 y anunciar la Guía para contribuir con IA.~~ — Done · 15/12/2026
- [x] ~~Agregar 2k6 al nombre visible de la cátedra y al texto Trabajo práctico integrador.~~ — Done · 15/12/2026
- [x] ~~Usar Home con ícono de hamburguesa y fondo claro; incluir Inicio, Link 2, Link 3 y Cerrar sesión y dejar el saludo al extremo derecho.~~ — Done · 15/12/2026
- [x] ~~Elegir CloudAMQP y comprobar la conexión AMQPS con el broker gratuito.~~ — Done · 15/12/2026
- [x] ~~Implementar y probar publicación y consumo con RabbitMQ, arquitectura hexagonal y demo en Link 2.~~ — Done · 15/12/2026
- [x] ~~Renombrar la carpeta a Repository y el adaptador a MongoDb; actualizar configuración, pruebas y documentación y verificar Atlas.~~ — Done · 14/12/2026
- [x] ~~Crear el usuario alumno con rol Alumno en memoria, SQLite y Atlas.~~ — Done · 14/12/2026
- [x] ~~Verificar inicio y cierre de sesión de admin y alumno contra Atlas.~~ — Done · 14/12/2026
- [x] ~~Verificar que el auto-merge del repositorio esté deshabilitado.~~ — Done · 14/12/2026
- [x] ~~Conectar el backend local con MongoDB Atlas Free y verificar el login.~~ — Done · 13/12/2026
- [x] ~~Actualizar el login con los textos de la Cátedra Análisis de Sistemas.~~ — Done · 13/12/2026
- [x] ~~Quitar la marca FirstNet y las credenciales de demostración de la pantalla.~~ — Done · 13/12/2026
- [x] ~~Crear la pantalla autenticada con Link 1, Link 2, Link 3 y Cerrar sesión.~~ — Done · 13/12/2026
- [x] ~~Agregar la invitación a colaborar en GitHub.~~ — Done · 13/12/2026
- [x] ~~Excluir la conexión real de Atlas de Git y agregar un ejemplo sin secretos.~~ — Done · 13/12/2026
- [x] ~~Publicar y fusionar la PR #3 en develop con CI verde.~~ — Done · 13/12/2026
- [x] ~~Crear y simplificar la bitácora de tareas.~~ — Done · 13/12/2026
