# T-041 — Consulta de trazabilidad de auditoría

## Ampliación local del 2026-11-30

La creación de roles personalizados y la auditoría granular se documentan en
[esta evidencia](2026-11-30-roles-personalizados-auditoria-granular.md).
Incluye permisos efectivos, 21 módulos, comparación por campo, detalle técnico
protegido y pruebas actuales. Está sin publicar y `PENDIENTE_DESPLIEGUE`.
Las secciones siguientes conservan la evidencia de la entrega publicada
anterior; su matriz de responsabilidades y sus totales de pruebas no describen
la ampliación local.

## Resultado implementado

- Consulta paginada append-only para ADMIN, DIRECCION_TECNICA y AUDITOR.
- Filtros combinables por texto, usuario, acción, entidad/ID, número de orden, fechas, tema, rol, resultado e ID de correlación.
- Resumen de eventos, resultados y actores; detalle completo del estado anterior y posterior.
- Exportación CSV UTF-8 compatible con Excel, limitada a 50.000 eventos para evitar extracciones no acotadas.
- Pantalla Angular con estados de carga, vacío y error diferenciados, 20 filas por página y modal de solo lectura.
- Guía de roles en Usuarios alimentada por la matriz efectiva del backend.

## Decisión de responsabilidades

`DIRECCION_TECNICA` se conserva. Representa la responsabilidad técnica institucional y es el único rol que puede autorizar el informe final y aplicar firma/sello. ADMIN gestiona usuarios, configuración, operación y auditoría, pero no recibe `INFORME_AUTORIZAR` ni `INFORME_FIRMAR`. AUDITOR consulta procesos y evidencia sin capacidad de escritura.

## Contratos y persistencia

- `GET /api/v1/auditoria`
- `GET /api/v1/auditoria/opciones`
- `GET /api/v1/auditoria/exportar`
- `GET /api/v1/usuarios/roles`
- Migración `20261110144216_IndicesConsultaAuditoria`: índices por fecha, actor, acción y resultado; saneamiento de claims obsoletos de ADMIN.

## Verificación local

| Control | Resultado |
|---|---|
| Build backend Release | Aprobado, 0 advertencias y 0 errores |
| Pruebas unitarias backend | 74/74 aprobadas |
| Matriz de permisos | 7/7 aprobadas |
| Integraciones backend | 98/98 aprobadas en CI con PostgreSQL aislado, incluidas consulta, permisos, filtros, detalle y CSV |
| Build frontend | Aprobado |
| Pruebas frontend | 159/159 aprobadas |
| Seguridad preventiva frontend | Aprobada |
| Playwright | No ejecutado por instrucción expresa del usuario |

## Integración continua publicada

- Backend, calidad: [42846665698](https://github.com/JOURT1/Assaylab_Back/actions/runs/42846665698), aprobado sobre `bba6192` con formato, build Release, 74/74 unitarias y 98/98 integraciones.
- Backend, gobierno: [42846665750](https://github.com/JOURT1/Assaylab_Back/actions/runs/42846665750), aprobado sobre `bba6192`.
- Frontend, calidad y seguridad: [42846723084](https://github.com/JOURT1/Assaylab_Front/actions/runs/42846723084), aprobado sobre `b9cba5f` con build y 159/159 pruebas.

Jira GS-33 y GS-34 pasaron de En curso a Finalizada mediante la herramienta segura de conciliación, que agregó la evidencia idempotente sin modificar fechas, estimaciones, sprint, descripción ni asignación.

## Límite operativo

La conexión normal de la API fue usada deliberadamente para comprobar que no puede migrar: Supabase respondió `42501 permission denied`, sin aplicar cambios. Después, el asistente oficial recibió las credenciales administrativa y migradora mediante entrada oculta y aplicó `20261110144216_IndicesConsultaAuditoria`; la comprobación posterior devolvió `Migracion aplicada.`. No se mostró, copió ni almacenó ninguna credencial. La API respondió `200 Healthy` en `/health/live` y `/health/ready`, y el frontend respondió HTTP 200 en `http://127.0.0.1:460/`.

No existe todavía un destino VPS/staging autorizado; por ello el cierre remoto continúa como `PENDIENTE_DESPLIEGUE`, no “desplegado”. El entorno local funcional no sustituye ese despliegue futuro.
