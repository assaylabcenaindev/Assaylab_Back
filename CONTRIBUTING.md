# Contribuir a AssayLab

Toda contribución se realiza directamente en `developer`. No usar `main`, `develop` ni ramas de tarea. La planificación autoritativa está en `docs/planificacion/`.

## Preparación

1. Clonar ambos repositorios, seleccionar `developer` y configurar una identidad Git humana.
2. Activar los controles locales con `git config core.hooksPath .githooks`.
3. Mantener secretos fuera de Git mediante variables de entorno o `dotnet user-secrets`.
4. Ejecutar `git fetch origin` y `git pull --ff-only origin developer` antes de reservar o editar.

## Ciclo de una tarea

1. Leer Jira, dependencias, criterios de `TASKS.md` y la cola continua de `TURNOS_Y_COLA.md`.
2. Publicar en el backend una reserva con `rama: developer`. La reserva define el único escritor activo y los recursos exclusivos.
3. Implementar el cambio mínimo coherente, su contrato, pruebas y evidencia. Backend y frontend se coordinan con el contrato publicado.
4. Ejecutar los controles locales del repositorio. Para E2E usar el par exacto de SHA y PostgreSQL real.
5. Crear commits pequeños con Conventional Commits en español y trailer `Jira: GS-nn`.
6. Antes del push, hacer `git fetch origin`, comprobar que `git rev-parse origin/developer` siga siendo la base esperada y validar que el árbol esté limpio.
7. Publicar con `git push origin developer`. Nunca forzar ni reescribir commits publicados.
8. QA revisa ese SHA desde un checkout limpio/detached. Los defectos se corrigen con commits posteriores en `developer`.
9. Esperar y comprobar los workflows requeridos para el SHA publicado. Un workflow verde cubre únicamente los controles que ejecutó.
10. Desplegar ese SHA al entorno autorizado y ejecutar la verificación posterior. Si no existe VPS/staging autorizado o falta una dependencia externa, registrar `PENDIENTE_DESPLIEGUE` con causa, responsable y evidencia faltante; no sustituirlo con `localhost`.
11. Actualizar evidencia, estado, reserva, documentación y Jira con el resultado real. No cerrar por maquetas, mocks, CI parcial o regresiones que no cubran los criterios.

La Definition of Done, estados y evidencia mínima obligatoria están en [`docs/operaciones/CICLO_CAMBIO_DESPLIEGUE.md`](docs/operaciones/CICLO_CAMBIO_DESPLIEGUE.md).

Ejemplo:

```text
feat(T-011): registrar solicitudes con múltiples muestras

Implementa persistencia transaccional y numeración por servidor.
Incluye pruebas de concurrencia y permisos.

Jira: GS-6
```

Pruebas de herramientas:

```powershell
python -m unittest discover -s herramientas -p "test_*.py"
python -m unittest discover -s docs/planificacion/herramientas -p "test_*.py"
```

Usar las herramientas especializadas pertinentes: navegador para E2E, documentación/PDF para artefactos y fuentes oficiales para decisiones tecnológicas. Si una verificación no se ejecutó, registrarla como limitación.
