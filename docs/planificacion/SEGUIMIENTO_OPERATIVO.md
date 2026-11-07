# Seguimiento operativo

Actualizado: 2026-11-06 por EQUIPO-01. Este resumen no reemplaza `TASKS.md`, Jira ni `RESERVAS.json`.

## Estado verificable

| Frente | Estado | Evidencia o siguiente control |
| --- | --- | --- |
| Sprint 1 / R1 | Cerrado técnicamente. | Login, permisos, catálogo, solicitud y cotización comprobados. Los insumos institucionales continúan en T-000. |
| T-007 PostgreSQL portable | Completada y validada en Supabase. | `BE@2179fbc`; Session Pooler TLS, roles, migración, aprovisionamiento, readiness y QA independiente aprobados. Migraciones posteriores se validan localmente y requieren aplicación controlada al compartido. |
| T-008 UX | Completada. | `FE@d8acfac`; Angular 20, 70 pruebas, build, seguridad, recorrido de navegador y QA independiente `38910643835` aprobados. |
| Sprint 2 / R2 | Cerrado técnicamente. | T-020, T-022, T-023, T-028, T-021, T-024, T-025, T-026 y T-027 completas. Par `BE@dacec82 + FE@d9eb8db`, 39/72/99 pruebas, CI y recorrido Docker + Playwright hasta `Pagada`. |
| Sprint 3 / R3 | Cerrado técnicamente. | `BE@9095a46 + FE@5206d7c`; 57/77/115 pruebas, CI, PostgreSQL limpio y Playwright con dos analistas hasta 100 %. |
| T-040 cierre técnico | Completada técnicamente. | `BE@800a152 + FE@c6432d8`; corrección con motivo, historial antes/después y envío a informe; 59/77/119 pruebas y CI aprobados. |
| Jira | Sprint 1 cerrado y Sprint 2 activo. | Sprint 2 contiene nueve elementos y los nueve están en Finalizada. Se cerraron las épicas únicamente después de comprobar todos sus hijos; no se eliminaron ni movieron tareas y se conservaron fechas y estimaciones. |
| Word académico | Sin cambios. | Las evidencias versionadas alimentarán implementación, pruebas, resultados y anexos cuando corresponda. |

## Ejecución local recomendada

La operación vigente ejecuta la API en `http://127.0.0.1:5087` y Angular en `http://127.0.0.1:4600`, conectados a PostgreSQL en Supabase. La cadena de conexión, JWT y SMTP permanecen en `.NET User Secrets` del proyecto `AssayLab.Api.csproj`. Docker es opcional para pruebas aisladas y no se usa como evidencia de despliegue.

Para ejecutar API y Angular por separado, seguir `../GUIA_EJECUCION_Y_ESTADO.md` y `../operaciones/POSTGRESQL_PORTABLE.md`.

## Identidades y auditoría

- `admin@assaylab.com` se aprovisiona una vez con una clave ingresada de forma privada y cambio obligatorio en el primer acceso.
- ADMIN crea cuentas individuales de SECRETARIA, ANALISTA, DIRECCION_TECNICA y AUDITOR desde Usuarios.
- El cliente obtiene un enlace de activación de un solo uso; nunca se le envía una contraseña.
- Dos computadoras comparten las mismas cuentas únicamente cuando se conectan a la misma base PostgreSQL.
- Deshabilitar una cuenta conserva trazabilidad; no reutilizar cuentas compartidas para trabajo real.

## Trabajo inmediato

| Orden | Tarea | Condición de salida |
| --- | --- | --- |
| 1 | Aprovisionar T-055c | VPS/staging con Nginx, servicios, PostgreSQL 17, TLS y secretos protegidos. |
| 2 | Ejecutar T-055d | Migrar Supabase y documentos; probar respaldo/restauración y regresión. |
| 3 | Completar T-056 | Zoho Mail, dominio DNS, cuenta Brevo definitiva y PR-MAIL-03. |
| 4 | Automatizar el cierre D-38 | Desplegar SHA aprobado, smoke test y reversión; sin destino mantener `PENDIENTE_DESPLIEGUE`. |

## Bloqueos externos que no paralizan el desarrollo

| Bloqueo | Avance permitido |
| --- | --- |
| Formatos, catálogo, precios, métodos y fórmulas oficiales | Datos y plantillas sintéticos, deterministas, versionados y claramente no oficiales. |
| Acceso DNS, Zoho Mail y Brevo definitivo | Outbox y SMTP actual siguen operativos; T-051/T-056 cierran el corte corporativo. |
| VPS | Supabase como PostgreSQL temporal, respaldo lógico y checklist de migración. |
| Firma y autorización final | Permisos y flujo técnico sin fabricar firma ni aprobación. |
| Cualquier credencial visible anteriormente | No reutilizarla; rotarla e introducirla únicamente mediante entrada oculta/gestor de secretos. |

## Reglas de avance

- Trabajar y publicar solo en `developer`; no tocar `main` hasta la promoción final.
- Actualizar documentación, commit, push, CI y despliegue verificable según `../operaciones/CICLO_CAMBIO_DESPLIEGUE.md`.
- Conservar Angular 20.
- No cerrar Jira sin criterios, pruebas y evidencia; tampoco inventar revisión independiente.
- No poner secretos, contraseñas ni atribuciones de herramientas en Git, Jira o capturas.
- Registrar el par exacto `BE@sha + FE@sha` en pruebas integradas.
- Preservar fechas, sprints y estimaciones de Jira.
