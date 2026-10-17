# T-025 - Notificaciones internas

## Estado y trazabilidad

- Jira: GS-62; completa además PR-POR-04 de GS-14.
- Par integrado: `BE@be66cdd7a043d0c5dd33a735ed18d2c26422477b + FE@ebe88a536c8c6eea82c542222886019c4681a1b5`.
- Rama: `developer` en ambos repositorios.
- Estado: **completada técnicamente**.

## Alcance implementado

- Persistencia PostgreSQL de la notificación y sus destinatarios por usuario.
- Publicación dirigida a todos los usuarios de uno o varios roles, sin duplicar destinatarios multirrol.
- Consulta autorizada de las 50 notificaciones más recientes y filtro de no leídas.
- Lectura individual e idempotente; un usuario no modifica el estado de lectura de otro.
- Campana Angular 20 solo para cuentas con `NOTIFICACIONES_VER`, contador, bandeja, estado vacío, carga y error contextual.
- Consulta inicial y periódica cada 30 segundos con exclusión de solicitudes solapadas.
- Eventos actualmente disponibles de D-26: cotización enviada, aprobada, rechazada, recotización solicitada y correo fallido. Los eventos de pago, OT, análisis e informe se publicarán desde sus tareas dueñas cuando existan esos casos de uso.
- OpenAPI versionado para `GET /api/v1/notificaciones` y `POST /api/v1/notificaciones/{id}/leer`.

## Verificaciones

| Control | Resultado |
| --- | --- |
| Formato y compilación backend Release | Aprobados, 0 errores y 0 advertencias |
| Unitarias backend | 37/37 aprobadas |
| Integración PostgreSQL | 70/70 aprobadas en CI; migración desde cero incluida |
| Escenarios correctivos portal/correo | 5/5 aprobados localmente |
| Build Angular 20 | Aprobado |
| Pruebas frontend | 96/96 aprobadas |
| Seguridad frontend | Control preventivo aprobado; 0 vulnerabilidades de producción |
| QA automatizada backend | GitHub Actions `39045154863`, aprobada sobre `BE@be66cdd` |
| QA automatizada frontend | GitHub Actions `39044694435`, aprobada sobre `FE@ebe88a5` |
| Navegador real | Contador 1, apertura, lectura 204, contador 0 y persistencia tras recarga |

## Recorrido visual reproducible

Se construyó desde cero el despliegue Docker con PostgreSQL 17, migrador, API y Angular 20. Se usaron una cuenta y una notificación sintéticas, sin Supabase ni secretos compartidos. Playwright comprobó:

1. inicio de sesión y cambio obligatorio de contraseña;
2. visibilidad de la campana por permiso;
3. contador de una notificación no leída;
4. apertura accesible de la bandeja;
5. marcado como leído mediante la API, contador en cero; y
6. sesión y lectura persistentes después de recargar.

El entorno, sus volúmenes y la credencial QA efímera se eliminaron al finalizar.

### Capturas sanitizadas

- [Notificación no leída](campana-notificacion-no-leida.png)
- [Notificación leída](campana-notificacion-leida.png)

## Límites

- No se usó la contraseña de Supabase expuesta; T-007 conserva la validación de esa base como pendiente hasta su rotación.
- La primera renovación 401 antes de iniciar sesión es el comportamiento esperado de restauración sin cookie. Tras autenticar, la renovación fue 200 y la sesión sobrevivió a la recarga.
- Esta entrega no añade WebSocket: el MVP usa consulta periódica según T-025.
- El contenido visual usa datos sintéticos y no representa precios, resultados ni formatos oficiales.
