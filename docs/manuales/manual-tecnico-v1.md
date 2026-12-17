# Manual técnico de instalación y operación

Versión 1.0 · 2026-12-17 · GS-48 / GS-49. El detalle del despliegue está en [VPS_OVH_CICD](../operaciones/VPS_OVH_CICD.md); los scripts revisables están en `deploy/vps/`. No copie valores secretos de un ambiente a otro.

## Instalación local

Requisitos: Git, Python 3, Node 22, el SDK .NET indicado por `global.json`, Docker con contenedores Linux y PostgreSQL 17. Clone backend y frontend como carpetas hermanas y seleccione `developer` mediante actualización fast-forward. En Windows use `npm.cmd` si la política de PowerShell impide ejecutar `npm.ps1`.

En el backend ejecute `dotnet restore AssayLab.sln`, `dotnet build AssayLab.sln -c Release --warnaserror` y `dotnet test AssayLab.sln -c Release`. Las integraciones levantan PostgreSQL desechable mediante Testcontainers: no deben apuntar a una base de operación. Use `python herramientas/validar_aislamiento_http.py` para repetir la batería con perfiles limpio y contaminado sin cambiar los secretos personales.

La API local admite User Secrets vinculados al proyecto API. Defina conexión PostgreSQL, clave JWT de longitud suficiente y directorio privado de documentos mediante el almacén de secretos; no los escriba en `appsettings.json`. Aplique las migraciones con el migrador y la identidad de DDL y cree el administrador mediante el aprovisionador siguiendo su ayuda. La API utiliza la identidad de aplicación sin permisos de migración. Los comandos y alternativas de PostgreSQL están en [POSTGRESQL_PORTABLE](../operaciones/POSTGRESQL_PORTABLE.md).

En el frontend ejecute `npm.cmd ci`, `npm.cmd run check:security`, `npm.cmd run build` y `npm.cmd run test:ci`. Para desarrollo, revise el proxy y los puertos de `package.json` antes de `npm.cmd start`. Compruebe la página de acceso y `/health/ready` a través del mismo proxy. `/health/live` por sí solo no prueba conexión ni migraciones.

## VPS y configuración por ambiente

El servidor Ubuntu ejecuta Docker Compose. Caddy termina TLS; cada Nginx de ambiente publica únicamente loopback; API y PostgreSQL permanecen en redes privadas. Los proyectos son `assaylab-staging` y `assaylab-production`, con volúmenes separados de base y documentos. `/opt/assaylab/bin` y el controlador de despliegue pertenecen a root; los archivos privados de cada ambiente viven en `/opt/assaylab/secrets/<ambiente>`.

| Archivo privado | Propósito |
| --- | --- |
| `compose.env` | Imágenes base, puertos de loopback y claves PostgreSQL del ambiente. |
| `api.env` | Conexión de aplicación, JWT, URLs públicas, correo, documentos y certificado. |
| `admin.env` | Cuenta inicial; solo se usa en el primer aprovisionamiento. |
| `dataprotection.pfx` | Protección del material criptográfico persistido en la base. |
| `<ambiente>/release.env` | Par de imágenes por SHA y contadores de despliegue. |

Las opciones se consultan en los ejemplos versionados de `deploy/vps`. `ASPNETCORE_ENVIRONMENT`, `ConnectionStrings__AssayLab`, `Identidad__Jwt__Clave`, `Documentos__Directorio` y las URLs deben corresponder al ambiente. Las semillas de catálogo y fórmulas de desarrollo permanecen deshabilitadas en la VPS. El arranque inicial puede crear las plantillas institucionales del producto si no existe una activa; no importa expedientes de otra instalación.

Para un servidor nuevo: prepare Ubuntu y Docker, copie los scripts revisados como root, cree directorios y secretos privados, configure los dos proyectos Compose y el proxy, aplique el endurecimiento SSH/firewall sin perder la sesión de recuperación y configure los ambientes GitHub con sus llaves restringidas. Compruebe primero la nueva conexión SSH y el fingerprint. No deshabilite la vía anterior antes de esa prueba. La consola del proveedor es la recuperación administrativa.

## Publicación y verificación

`developer` despliega staging y `main` producción en ambos repositorios. Cada workflow valida su propio SHA antes de construir y enviar las imágenes por SSH. Los pull requests no despliegan. Backend ejecuta auditoría NuGet, formato, compilación, unitarias, integraciones PostgreSQL y aislamiento HTTP. Frontend ejecuta seguridad, auditoría de runtime, build y Karma. La auditoría de runtime no certifica las dependencias de herramientas de desarrollo.

La promoción autorizada conserva historia mediante fast-forward de `main`; nunca use `push --force`. Verifique que ambos `developer` no hayan avanzado, registre el par probado y espere los dos workflows. El receptor serializa por ambiente, realiza respaldo previo al backend, prepara roles, aplica migraciones con la identidad DDL, termina privilegios y arranca servicios. Solo usa las cuentas iniciales si no existe el marcador `initialized`.

Como administrador:

```bash
sudo -i
source /opt/assaylab/bin/common.sh
environment_load staging
compose ps
compose logs --tail 100 api
cat /opt/assaylab/staging/deployments.log
```

Cambie a `production` para el otro ambiente. Verifique imagen y etiqueta `org.opencontainers.image.revision`, `/health/ready`, `/login`, autenticación y permisos. Registre ambos SHA, hora, resultados y enlace de workflow. No publique `compose config` ni variables de proceso: pueden contener claves.

## Respaldo y restauración

El timer diario respalda base, documentos, secretos y referencia de entrega; detiene brevemente la API para consistencia y conserva catorce días. El respaldo y los despliegues comparten bloqueo por ambiente. Cada respaldo incluye `SHA256SUMS`. Los secretos del respaldo requieren la misma protección que los del servidor.

```bash
sudo /opt/assaylab/bin/backup.sh staging manual
sudo /opt/assaylab/bin/restore-check.sh staging /opt/assaylab/backups/staging/DIRECTORIO
sudo systemctl list-timers assaylab-backup.timer
```

Para un respaldo manual consistente, el operador debe adquirir `/run/lock/assaylab-staging.lock`, detener la API, ejecutar el respaldo y reanudarla incluso si falla el proceso. `backup.sh` no adquiere por sí mismo el bloqueo ni detiene la API; el temporizador y el receptor realizan esa coordinación. No ejecute simultáneamente otro respaldo o migración por fuera del coordinador.

`restore-check.sh` valida hashes y restaura en un PostgreSQL temporal sin red ni puertos. Comprueba el historial y elimina únicamente recursos temporales etiquetados. No sustituye la base operativa. Una recuperación real exige: identificar ambiente y punto de restauración; detener escrituras y adquirir su bloqueo; conservar un respaldo del estado actual; verificar todos los hashes; restaurar en un destino aislado; validar esquema, cuentas, documentos y certificado; seleccionar imágenes compatibles; cambiar de destino durante mantenimiento; comprobar disponibilidad/login/permisos/documentos; conservar la base anterior hasta aceptación. No restaure solo el dump omitiendo documentos y Data Protection.

La restauración de producción requiere una decisión explícita sobre el punto de recuperación y la pérdida de cambios posteriores. No use `down -v`, limpieza global de volúmenes ni un downgrade de migraciones como recuperación genérica. Un respaldo en el mismo disco no cubre la pérdida de la VPS: programe copia cifrada fuera del servidor y verifique su restauración. El snapshot semanal del proveedor es un control adicional pendiente.

## Reversión de aplicaciones

El guion `rollback.sh` necesita ambiente, SHA completo del backend, SHA completo del frontend y huella SHA-256 del historial de migraciones compatible. Las imágenes deben existir con etiquetas de revisión coincidentes. La huella anterior queda en `previous-release.migrations.sha256` después de una entrega con este receptor. Verifique la pareja con el registro de entregas antes de usarla.

La reversión toma bloqueo, rechaza un esquema distinto, comprueba imágenes, detiene la API, respalda y repone solo aplicaciones. Conserva los contadores de CI para impedir que un job antiguo sobrescriba la recuperación. No ejecuta migraciones ni restaura datos. Si no supera salud, intenta recuperar las imágenes iniciales. Cuando el esquema cambió, diseñe una recuperación específica con el respaldo y la compatibilidad de código; no suministre una huella inventada.

## Seguridad e incidencias

SSH administrativo usa llave cifrada; root y autenticación por contraseña están deshabilitados. El usuario administrativo accede a root mediante sudo. Las cuentas de CI solo pueden ejecutar la orden de despliegue fijada, sin shell, SFTP ni túneles. Firewall y Fail2ban limitan exposición e intentos. No copie las llaves administrativas al pipeline.

Ante indisponibilidad, compruebe proxy, salud de contenedores, disco, conexión y migraciones en ese orden. Conserve correlationId y hora, sin volcar tokens o documentos. Ante error de despliegue revise el job y la última pareja en `deployments.log` antes de repetir. Mantenga separados el incidente de aplicación, una migración fallida y una pérdida de datos: sus recuperaciones son distintas.

No cambie claves para resolver un problema sin identificar su causa. Si se rota una credencial, actualice su consumidor, compruebe el servicio y sincronice la entrega privada de accesos del operador. Los manuales y Jira solo registran referencias sin valores secretos.
