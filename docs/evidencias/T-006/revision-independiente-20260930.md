# Revisión de gobierno y automatización

Fecha 2026-09-30. Rama chore/T-006-gobierno. Implementación principal por coordinación; revisión de ese alcance por agente documental independiente. El sincronizador Jira fue implementado por el agente documental y revisado por coordinación, para evitar autoaprobación.

Dictamen final del alcance de coordinación: APROBADO sin bloqueantes sobre 713590b. Se comprobaron reglas, documentación, workflow, seguridad de mensajes, la versión frontend vigente en ese momento, activación sin contraseñas y coherencia del estado. Correcciones solicitadas y resueltas: validar commits laterales de merges; normalizar Unicode/CRLF; ejecutar al editar PR; ejemplos conformes; recursos CI por repositorio; quitar tokens de logs; reconciliar estado, Node y ayuda CLI. La decisión de mantener Angular 20 quedó actualizada posteriormente por instrucción explícita del usuario y prevalece sobre esta evidencia histórica.

Revisión del sincronizador por coordinación: allowlist estricta de sitio/proyecto/tarea, simulación por defecto, transiciones por nombre, campos protegidos, operaciones parciales sobre etiquetas administradas, comentarios ADF idempotentes, lectura antes/escritura/verificación después, timeout sin reintento ciego, cierre condicionado a evidencia estructurada e independencia declarada. Limitación: valida estructura; coordinación debe verificar commits/reportes/CI antes de aplicar un cierre.

Pruebas en fc62a04 tras incorporar origin/developer: `python -B -m unittest discover -s herramientas -p test_*.py` 8/8; `python -B -m unittest discover -s docs/planificacion/herramientas -p test_*.py` 19/19; árbol limpio y diff-check sin defectos. El workflow remoto y la copia FE se verifican después de integrar; GS-72 no se cierra hasta esos pasos.
