# Seguimiento operativo

Actualizado: 2026-10-17 por EQUIPO-01. Este resumen no reemplaza `TASKS.md`, Jira ni `RESERVAS.json`.

## Estado verificable

| Frente | Estado | Evidencia o siguiente control |
| --- | --- | --- |
| Sprint 1 / R1 | Cerrado técnicamente. | Login, permisos, catálogo, solicitud y cotización comprobados. Los insumos institucionales continúan en T-000. |
| T-007 PostgreSQL portable | Publicada y en QA. | `BE@3e66aed`; 33 unitarias, 65 integraciones, Docker, roles, migración, aprovisionamiento, restauración y QA independiente aprobados. Falta Supabase con clave rotada. |
| T-008 UX | Completada. | `FE@d8acfac`; Angular 20, 70 pruebas, build, seguridad, recorrido de navegador y QA independiente `38910643835` aprobados. |
| Sprint 2 | Parcial. | T-020, T-022, T-023, T-028, T-021 y T-025 completas técnicamente. Par actual `BE@be66cdd + FE@ebe88a5`, con 37/70/96 pruebas y Playwright; T-024, T-026 y T-027 siguen pendientes. |
| Jira | Conciliado el 2026-10-16. | No se eliminaron tareas. GS-14/15/17/18/19/20 volvieron a Tareas por hacer; GS-75/76 siguen En curso. Fechas, sprints y estimaciones intactos. |
| Word académico | Sin cambios. | Las evidencias versionadas alimentarán implementación, pruebas, resultados y anexos cuando corresponda. |

## Ejecución local recomendada

La ruta reproducible es Docker Compose:

```powershell
cd "D:\noveno semestre\Proyecto Capstone\Assaylab_Back"
Copy-Item deploy/.env.example deploy/.env
notepad deploy/.env
docker compose --env-file deploy/.env -f deploy/compose.local.yml up -d --build
docker compose --env-file deploy/.env -f deploy/compose.local.yml ps
```

Crear una sola vez el primer administrador persistente:

```powershell
$env:ASSAYLAB_ADMIN_PASSWORD = Read-Host "Clave inicial segura del ADMIN" -MaskInput
docker compose --env-file deploy/.env -f deploy/compose.local.yml run --rm -e ASSAYLAB_ADMIN_PASSWORD provisioning admin-crear --email admin@assaylab.com --nombre "Administrador AssayLab"
Remove-Item Env:ASSAYLAB_ADMIN_PASSWORD
```

Abrir `http://127.0.0.1:8088/login`. La cuenta y su hash permanecen en PostgreSQL; no cambian al reiniciar. No existen contraseñas predeterminadas ni cuentas sembradas repetitivamente.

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
| 1 | Cerrar T-007 | Rotar clave Supabase y ejecutar roles/migración/aprovisionamiento/salud/restauración. |
| 2 | Implementar T-024 | Búsqueda de procesos, estado comercial, edición versionada y reenvío sin contraseña ni token. |
| 3 | Implementar T-026 | Confirmación administrativa de pago con auditoría, idempotencia y notificación. |
| 4 | Ejecutar T-027 | E2E y regresión del recorrido comercial completo. |

## Bloqueos externos que no paralizan el desarrollo

| Bloqueo | Avance permitido |
| --- | --- |
| Formatos, catálogo, precios, métodos y fórmulas oficiales | Datos y plantillas sintéticos, deterministas, versionados y claramente no oficiales. |
| Dominio y AWS SES | Outbox y proveedor local; adaptador SES queda en T-051/T-056. |
| VPS | PostgreSQL 17 portable, respaldo lógico, Docker local y checklist de migración. |
| Firma y autorización final | Permisos y flujo técnico sin fabricar firma ni aprobación. |
| Contraseña Supabase expuesta | No usarla; rotarla y luego ejecutar la validación compartida de T-007. |

## Reglas de avance

- Trabajar y publicar solo en `developer`; no tocar `main` hasta la promoción final.
- Conservar Angular 20.
- No cerrar Jira sin criterios, pruebas y evidencia; tampoco inventar revisión independiente.
- No poner secretos, contraseñas ni atribuciones de herramientas en Git, Jira o capturas.
- Registrar el par exacto `BE@sha + FE@sha` en pruebas integradas.
- Preservar fechas, sprints y estimaciones de Jira.
