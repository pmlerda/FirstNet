# Git Flow en FirstNet

## Dónde está configurado

- GitHub: ramas permanentes main y develop. La rama predeterminada es develop.
- .github/workflows/ci.yml: compilación, tests y validación de recorridos de PR.
- .github/scripts/gitflow.mjs: reglas concretas de origen y destino.
- .github/workflows/release.yml: verifica el commit integrado y crea la etiqueta y release.
- .github/PULL_REQUEST_TEMPLATE.md: guía que aparece al abrir una PR.

Las ramas son líneas de desarrollo de Git, no carpetas. Una funcionalidad nueva
se trabaja desde develop; main conserva las versiones estables. El modelo se basa
en [Git Flow de Vincent Driessen](https://nvie.com/posts/a-successful-git-branching-model/), usando main como nombre de la rama estable.

## Ramas y pull requests

| Rama | Crear desde | Pull requests de integración |
| --- | --- | --- |
| feature/nombre | develop | develop |
| release/X.Y.Z | develop | main y después develop |
| hotfix/X.Y.Z | main | main y después develop; si hay release activa, integrarlo en ella |

Los nombres feature/* usan minúsculas, números, guiones, puntos y barras.
Las versiones usan tres números sin ceros iniciales: release/1.0.0, hotfix/1.0.1.
Una PR develop → main o feature/* → main no sigue este flujo y su check falla.
Se admiten features de forks; las releases y hotfixes deben vivir en este repositorio.

## 1. Desarrollar una funcionalidad

Desde la raíz del proyecto, con una copia de trabajo limpia:

```bash
git fetch origin
git switch -c feature/mejorar-login origin/develop
# Editar archivos y verificar el cambio.
git add .
git commit -m "Mejorar login"
git push -u origin feature/mejorar-login
```

Abrir una PR con base develop. Esperar los tres checks de FirstNet CI en verde,
revisar y usar Create a merge commit. Después se puede eliminar la feature.

## 2. Preparar una versión

Elegir una versión nueva (por ejemplo 1.0.0); crear release/1.0.0 desde origin/develop.
En esta rama solo se estabiliza la versión, se corrigen fallos y se preparan sus notas.
Se pueden actualizar los números de versión de los paquetes si corresponde.

```bash
git fetch origin
git switch -c release/1.0.0 origin/develop
# Hacer y guardar los ajustes de la versión.
git push -u origin release/1.0.0
```

Abrir PR release/1.0.0 → main. Después de que la CI pase, integrar con
Create a merge commit. Evitar squash/rebase para conservar la relación entre ramas.

El workflow de publicación vuelve a compilar y ejecutar los tests sobre el commit
integrado. Si todo pasa, crea v1.0.0 sobre ese commit y una GitHub Release con notas.
Si la compilación, tests o reglas fallan, no publica la versión. El despliegue en
Render se ejecuta después de publicar solo si RENDER_SERVICE_URL está configurada;
ver docs/RENDER.md. VERSION debe coincidir con el número de release/hotfix.
Si la etiqueta existe en otro commit, falla y no la mueve. Un reintento de la misma
publicación es idempotente. No hace falta un token personal: usa GITHUB_TOKEN.

Luego abrir otra PR desde la MISMA release/1.0.0 hacia develop y hacer merge para
devolver las correcciones. No eliminar la rama release hasta completar las dos PRs.
main se integró con merge commit, por lo que conserva los commits de la release:
la PR de retorno solo incorpora lo que develop todavía no tiene. Si no hay diferencias,
no hace falta crear una PR vacía.

## 3. Corregir una versión estable

Crear hotfix/1.0.1 desde origin/main; corregir, probar y abrir PR hacia main.
Después del merge, se verifica y publica v1.0.1 con el mismo procedimiento.
Integrar también el MISMO hotfix en develop. Si hay una release activa, se puede
integrar en ella y sus cambios llegarán a develop cuando se cierre esa release.
No eliminar el hotfix antes de terminar las integraciones necesarias.

## Reglas y limitaciones

La CI valida el tipo de rama y el destino de la PR, y ejecuta tests de esas reglas.
No demuestra desde qué commit histórico se creó una rama: eso se sigue con los
procedimientos anteriores y la revisión. No se crean ramas release/hotfix vacías
ni versiones hasta que exista trabajo concreto y se elija su número.

Desde el 17/12/2026 el repositorio es público. El ruleset activo
[Proteccion develop y main](https://github.com/pmlerda/FirstNet/rules/29804029)
protege ambas ramas sin excepciones de bypass, también para el administrador.

Se exige PR y CI verde con estos checks de GitHub Actions:

- Git Flow - recorrido de PR.
- Backend - compilacion y tests.
- Frontend - TypeScript y compilacion.

La rama debe estar actualizada antes de fusionar. Se bloquean push directo,
force push y eliminación. Se requieren cero aprobaciones de revisión por decisión
de Pablo, para permitirle fusionar sus propias PR. Auto-merge está deshabilitado.
Solo se permiten merge commits: este Git Flow no usa historial lineal.

Para cada release/hotfix, actualizar VERSION al número de su rama. La publicación
rechaza discrepancias. El job de Render usa el mismo commit integrado y verifica
la versión publicada, según [docs/RENDER.md](docs/RENDER.md).
