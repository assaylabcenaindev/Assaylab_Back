# Guía para presentar el cierre técnico del Sprint 2

## Mensaje principal

“El Sprint 2 completó el recorrido comercial-administrativo desde la recotización hasta la aprobación del cliente y la confirmación administrativa del pago. La entrega fue validada sobre `BE@dacec8265d3d3a9e7a849ca95713d68be203b942 + FE@d9eb8db744a8d3b34823a7ff9f51c4cee3023f5b`, con 39 pruebas unitarias, 72 integraciones PostgreSQL, 99 pruebas Angular 20, CI y recorrido Docker + Playwright.”

## Qué se implementó

1. **T-020 — Versionamiento y recotización:** cada nueva versión conserva inmutable la anterior y exige motivo.
2. **T-022 — Correo de desarrollo:** outbox PostgreSQL, plantillas, reintentos y archivos `.eml`; SES real queda para T-051/T-056.
3. **T-023 — Documentos:** PDF de cotización versionado, hash SHA-256, descarga autorizada e inmutabilidad. El diseño oficial sigue pendiente.
4. **T-028 — Manual del cliente:** versión 1.1 de prototipo, seis páginas y capturas sanitizadas.
5. **T-021 — Portal del cliente:** activación de un solo uso, aislamiento por cliente, descarga y decisión aprobar/rechazar/solicitar recotización.
6. **T-024 — Procesos:** búsqueda por cliente, identificación o número de orden; nueva versión y reenvío seguro.
7. **T-025 — Notificaciones:** campana persistente, contador, lectura individual y eventos por decisión.
8. **T-026 — Pago:** confirmación administrativa idempotente con fecha, usuario, referencia y observación opcionales.
9. **T-027 — Calidad MVP 2:** regresión completa hasta estado `Pagada`.

## Demostración sugerida

1. Iniciar sesión con una cuenta interna autorizada; no mostrar ni leer la contraseña en público.
2. Abrir **Procesos** y buscar una solicitud por número de orden.
3. Mostrar el historial V1/V2 de cotización y explicar que V1 no cambia.
4. Mostrar el PDF prototipo y aclarar que conserva versión y hash, pero no es formato oficial.
5. Ingresar al portal con una cuenta cliente de demostración ya activada.
6. Revisar la cotización y mostrar una decisión registrada.
7. Volver al perfil interno, abrir la campana y mostrar la notificación.
8. Confirmar el pago con datos sintéticos y mostrar el estado `Pagada`.

## Cómo ejecutar para la demostración

La ruta reproducible recomendada usa Docker Compose y PostgreSQL 17:

```powershell
cd "D:\noveno semestre\Proyecto Capstone\Assaylab_Back"
docker compose --env-file deploy/.env -f deploy/compose.local.yml up -d --build
docker compose --env-file deploy/.env -f deploy/compose.local.yml ps
```

Abrir `http://127.0.0.1:8088/login`.

Si el administrador aún no existe en esa base, crearlo una sola vez sin escribir la clave en el comando:

```powershell
$env:ASSAYLAB_ADMIN_PASSWORD = Read-Host "Clave inicial segura del ADMIN" -MaskInput
docker compose --env-file deploy/.env -f deploy/compose.local.yml run --rm -e ASSAYLAB_ADMIN_PASSWORD provisioning admin-crear --email admin@assaylab.com --nombre "Administrador AssayLab"
Remove-Item Env:ASSAYLAB_ADMIN_PASSWORD
```

Las claves no son aleatorias al reiniciar. Las cuentas y hashes permanecen en PostgreSQL. En otra computadora se usan las mismas cuentas solo si apunta a la misma base compartida. El administrador crea y deshabilita usuarios desde **Usuarios**; no se versionan contraseñas.

## Evidencia que puedes mencionar

- Cierre R2: `docs/evidencias/T-027/README.md`.
- Manual interno: `docs/manuales/manual-interno-sprint-2.md`.
- Evidencias por tarea: `docs/evidencias/T-020`, `T-021`, `T-022`, `T-023`, `T-024`, `T-025`, `T-026` y `T-028`.
- Auditoría Jira: `docs/evidencias/Sprint-2/AUDITORIA_JIRA_2026-10-21.md`.

## Qué no debes afirmar

- No afirmar que AWS SES está activo: el Sprint 2 usa outbox y proveedor local; SES sigue pendiente.
- No afirmar que el PDF tiene formato oficial: X02 sigue pendiente de aceptación del laboratorio.
- No mostrar contraseñas, tokens, enlaces de activación ni datos personales reales.
- No decir que el contenedor visual de Jira está vacío: la API confirma ocho elementos funcionales finalizados y una épica ajena pendiente.

## Estado exacto de Jira para mañana

Los ocho elementos funcionales GS-12/13/14/15/17/18/19/20 están en `Finalizada`. Jira conserva GS-23 pendiente dentro de Sprint 2, aunque su alcance corresponde a trabajo técnico posterior. Por la regla de no modificar sprints, esa inconsistencia quedó documentada y no se maquilló.

