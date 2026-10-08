# Turnos semanales y cola oportunista

Vigente desde el 2026-10-08. Esta organización no cambia fechas, sprints ni estimaciones de Jira.

## 1. Regla de operación

- Trabaja **una sola persona implementadora por semana**.
- Las tareas permanecen sin preasignación por persona o computadora hasta que se toman para ejecución inmediata.
- El implementador activo toma la tarea lista de mayor valor que pueda terminar o desbloquear con los recursos disponibles.
- Límite de trabajo humano en curso: **una tarea principal**. Puede atender una corrección corta mientras el agente QA ejecuta pruebas.
- El agente QA automático trabaja de forma independiente y no cuenta como segunda persona implementadora.
- Las fechas de Jira se conservan; adelantar trabajo está permitido.

## 2. Rotación aprobada

| Semana | Implementador humano |
|---|---|
| 5–11 octubre 2026 | Justin |
| 12–18 octubre 2026 | Jhoel |
| 19–25 octubre 2026 | Justin |
| 26 octubre–1 noviembre 2026 | Jhoel |

Después se alterna semanalmente con el mismo patrón. Si una persona no está disponible, se deja registro y la otra continúa; no se cambian fechas de Jira por ese motivo.

## 3. Cola actual sin preasignación

| Orden | Tarea | Jira | Acción de mayor avance |
|---|---|---|---|
| 1 | T-006 | GS-72 | Validar los workflows del agente QA, conciliar Jira y cerrar gobierno |
| 2 | T-003 | GS-4 | Completar menú por rol/auditoría y prueba E2E de acceso |
| 3 | T-010 | GS-57 | Ejecutar recorrido de navegador y permiso exclusivo `PRECIOS_GESTIONAR` |
| 4 | T-011 | GS-6 | Completar cobertura HTTP/contrato de solicitudes y dictamen QA |
| 5 | T-012 | GS-7 | Cerrar contrato cliente/tipoServicio y recorrido integrado UI/API |
| 6 | T-002 | GS-2 | Cerrar QA de seguridad, revocación y contrato de identidad |
| 7 | T-028 | GS-60 | Incorporar capturas/URL oficial y generar PDF final cuando estén disponibles |

Si una tarea está bloqueada por insumos externos, se registra el bloqueo y se toma inmediatamente la siguiente compatible. No se mantiene una persona o equipo como responsable permanente del backlog.
