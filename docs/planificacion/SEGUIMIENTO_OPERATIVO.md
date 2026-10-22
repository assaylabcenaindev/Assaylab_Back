# Seguimiento operativo

Actualizado: 2026-10-21 por EQUIPO-01. Este resumen no reemplaza `TASKS.md`, Jira ni `RESERVAS.json`.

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
| 1 | Ejecutar T-041 | Exponer la auditoría capturada con permisos, filtros y evidencia de inmutabilidad. |
| 2 | Preparar T-042 | Construir vista previa de informe sobre el motor documental; conservar X04 como dependencia externa. |
| 3 | Preparar T-045 | Definir la regresión R4 sobre cierre, auditoría y vista previa. |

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
