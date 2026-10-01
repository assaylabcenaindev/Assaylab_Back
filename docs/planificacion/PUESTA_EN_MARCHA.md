# Puesta en marcha de una computadora (EQUIPO-01 / EQUIPO-02)

Se hace una sola vez por computadora. Después, cada sesión sigue `PROTOCOLO_MULTIAGENTE.md` §3.

Actualización 2026-09-30: EQUIPO-01 puede ejecutar backend/frontend sin esperar a EQUIPO-02. T-001a ya integrada; no repetir el esqueleto. Empieza con CONTRIBUTING y GUIA_DESARROLLO. Node debe satisfacer engines y .nvmrc vigentes (no cualquier Node >=20); SDK según global.json. PostgreSQL de pruebas requiere motor Docker Linux operativo: comprobar cliente **y servidor** con docker version; Docker instalado sin daemon no basta. Nunca sustituir integración real por InMemory para declarar aprobada.

`git clone` no activa hooks: ejecutar core.hooksPath según el ejemplo. El hook actualizado valida y rechaza, no elimina atribuciones. Usar credenciales propias y un almacén seguro; no introducir tokens literales en comandos que queden en historial. La lectura de variables para herramientas no debe imprimirlas. CI y cada guía de servicio indican comandos de arranque/parada y puertos.

## 1. Herramientas

| Herramienta | Versión | Para qué | Comprobar |
|---|---|---|---|
| Git | reciente | Repos, worktrees, reservas | `git --version` |
| Node.js + npm | Rango exacto de `package.json` y versión sugerida en `.nvmrc` | Frontend Angular 20 | `node -v`; `npm -v` |
| SDK .NET | 10 | Backend | `dotnet --list-sdks` debe listar 10.x |
| Python | 3.9 o superior | `herramientas/sincronizar_copia.py` | `python --version` |
| Google Chrome | reciente | Pruebas del frontend (`ChromeHeadless`) | — |
| Docker Desktop | opcional hasta la fase final; útil para PostgreSQL de desarrollo y Testcontainers | Pruebas de integración | `docker version` |
| Claude Code y/o Codex | — | Agentes | — |

## 2. Repositorios

```bash
cd "<carpeta del proyecto>"
git clone https://github.com/JOURT1/Assaylab_Back.git
git clone https://github.com/JOURT1/Assaylab_Front.git
git -C Assaylab_Back switch developer
git -C Assaylab_Front switch developer
git -C Assaylab_Back config core.hooksPath .githooks   # quita atribuciones de IA en los commits (D-31)
git -C Assaylab_Front config core.hooksPath .githooks
git -C Assaylab_Back worktree add ../wt-coord-back --detach origin/developer   # reservas y documentación
```

Los dos repos son privados. Acceso verificado el 2026-09-29: `JOURT1` (Jhoel Suárez, EQUIPO-02) es el dueño; la cuenta de EQUIPO-01 ya tiene escritura (publicó en `developer` de ambos repos). No se requiere invitación adicional.

No se trabaja en `main`. En el frontend, `develop` está en desuso (D-01).

## 3. Credenciales de Jira (cada persona las suyas)

1. Crear un token propio en <https://id.atlassian.com/manage-profile/security/api-tokens>, con la cuenta que tiene acceso al proyecto `GS`.
2. Guardar como variables de entorno de usuario, **nunca** en archivos del repo:

PowerShell (persistente):
```powershell
[Environment]::SetEnvironmentVariable("JIRA_BASE_URL","https://udla-team-q2p0la5a.atlassian.net","User")
[Environment]::SetEnvironmentVariable("JIRA_EMAIL","<correo de tu cuenta Atlassian>","User")
[Environment]::SetEnvironmentVariable("JIRA_API_TOKEN","<tu token>","User")
[Environment]::SetEnvironmentVariable("JIRA_PROJECT_KEY","GS","User")
```

3. Comprobar sin mostrar el token: `curl -s -u "$JIRA_EMAIL:$JIRA_API_TOKEN" "$JIRA_BASE_URL/rest/api/3/myself" -o /dev/null -w "%{http_code}\n"` debe responder `200`.

## 4. Documentos fuente

Los documentos originales (anteproyecto, formato de ingreso de muestras, cartas, presentaciones) **no están en los repos**. Se comparten por un canal privado entre los integrantes; no se suben a GitHub. Lo necesario para trabajar ya está resumido y trazado en `docs/planificacion/`.

## 5. Identidad

| Computadora | Persona |
|---|---|
| EQUIPO-01 | Cristian Gomezcoello |
| EQUIPO-02 | Jhoel Suárez (GitHub `JOURT1`) |

Sesión: `<EQUIPO>-<AAAAMMDDTHHMMZ>-<claude|codex>`.

## 6. Primera sesión

1. Abrir el agente en la carpeta del repo que corresponde a la tarea; el agente lee `AGENTS.md`/`CLAUDE.md`.
2. Arranque del protocolo (§3), elegir tarea `LISTA` en `ESTADO_PROYECTO.md`, reservar (§5) y verificar en el remoto.
3. Sugerencia inicial: EQUIPO-01 → T-001a (GS-52); EQUIPO-02 → T-005 (GS-56).
