# Contribuir a AssayLab

Toda contribución integra en `developer`; no usar `main` ni `develop`. La planificación autoritativa está en `docs/planificacion/`. Empieza por su README y PUESTA_EN_MARCHA.

1. Clona ambos repos y verifica versiones, permisos y secretos locales propios.
2. Configura `git config core.hooksPath .githooks`. Confirma tu identidad humana con `git config user.name` y `git config user.email`; nunca suplantes al compañero.
3. Consulta Jira, `TURNOS_Y_COLA.md` y las reservas remotas. No hay preasignación por computadora: el implementador de la semana toma justo a tiempo la primera tarea lista que pueda cerrar o desbloquear.
4. Implementa dentro del alcance reservado, con pruebas y contrato antes del consumidor. No publiques secretos ni documentos reales del laboratorio.
5. Haz commits pequeños y coherentes, con tipo estándar, alcance de tarea, descripción en español y trailer Jira. Ejemplo: `fix(T-005): corregir validación de formularios`, cuerpo con motivo/pruebas y `Jira: GS-56`.
6. Publica la rama y deja que el agente QA automático ejecute los comandos reproducibles desde checkout limpio. Justin y Jhoel no emiten el dictamen QA de su propio trabajo; tampoco se confunden mocks con integración.
7. Coordinación integra únicamente con dictamen suficiente, verifica los SHA, sincroniza documentación y Jira, y completa la reserva. Revisa `QA_AUTOMATIZADA.md` y GUIA_DESARROLLO para Definition of Done y manejo de interrupciones.

Pruebas de herramientas: `python -m unittest discover -s herramientas -p "test_*.py"` y `python -m unittest discover -s docs/planificacion/herramientas -p "test_*.py"`.

Los agentes deben utilizar las skills disponibles cuando la tarea las requiera: documentos/PDF para sus artefactos, navegador para pruebas E2E y documentación oficial para versiones/APIs. Si una herramienta no está disponible, registrar la limitación y no afirmar verificaciones no ejecutadas.
