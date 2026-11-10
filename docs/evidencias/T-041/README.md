# T-041 — Consulta de trazabilidad de auditoría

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

- Backend, calidad: [42842431514](https://github.com/JOURT1/Assaylab_Back/actions/runs/42842431514), aprobado sobre `bb84b28` con formato, build Release, 74/74 unitarias y 98/98 integraciones.
- Backend, gobierno: [42842431444](https://github.com/JOURT1/Assaylab_Back/actions/runs/42842431444), aprobado sobre `bb84b28`.
- Frontend, calidad y seguridad: [42839960002](https://github.com/JOURT1/Assaylab_Front/actions/runs/42839960002), aprobado sobre `067615c` con build y 159/159 pruebas.

## Límite operativo

La conexión normal de la API fue usada deliberadamente para comprobar que no puede migrar: Supabase respondió `42501 permission denied`, sin aplicar cambios. No se mostró ni almacenó ninguna credencial. La migración debe ejecutarse con la identidad migradora/administrativa introducida de forma oculta. Tampoco existe un destino VPS/staging autorizado; por ello el cierre remoto es `PENDIENTE_DESPLIEGUE`, no “desplegado”.
