# VPS OVH: staging y produccion con CI/CD

Cambio autorizado por el usuario el 2026-12-11: Docker Compose para los servicios del VPS, `developer` para staging y `main` para produccion. Esta decision sustituye la propuesta anterior de servicios .NET/PostgreSQL nativos en ese servidor. El entorno local y Supabase no se migran ni se borran.

## Separacion de ambientes

| Recurso | Staging | Produccion |
| --- | --- | --- |
| Rama de ambos repositorios | `developer` | `main` |
| Proyecto Compose | `assaylab-staging` | `assaylab-production` |
| PostgreSQL 17 | contenedor y volumen propios | contenedor y volumen propios |
| Aplicacion y documentos | API, SPA y volumen propios | API, SPA y volumen propios |
| Secretos del servidor | directorio privado del ambiente | directorio privado del ambiente |
| Acceso del pipeline | usuario y dos llaves restringidas | usuario y dos llaves restringidas |
| Entrada web | HTTPS del ambiente | HTTPS del ambiente |

Los nombres HTTPS temporales, la direccion del servidor y las credenciales se entregan en el archivo privado del operador, fuera de los repositorios. El dominio definitivo puede sustituirse en Caddy y en las URLs del archivo `api.env` de cada ambiente.

PostgreSQL y la API no publican puertos al exterior. Nginx publica solamente un puerto de loopback por ambiente, y Caddy funciona como unica entrada publica HTTP/HTTPS. Redes, volumenes, JWT, claves PostgreSQL, certificado Data Protection y ADMIN inicial son distintos. La API usa `assaylab_app` sin DDL. Las migraciones usan `assaylab_migrator` y el rol `assaylab_owner` sin login.

## Pipeline

La primera promocion conserva la historia publicada. `.github/historia-previa.txt` fija el SHA existente al recibir el encargo: sus ancestros no se someten retroactivamente a las reglas de metadatos nuevas; todos los commits posteriores, incluidas ramas laterales, se validan. El hito debe ser un SHA completo y antecesor del extremo comprobado. No se reescribe ningun commit historico.

Los workflows de cada repositorio ejecutan calidad en push/PR contra `developer` y `main`, y permiten ejecucion manual sobre esas ramas. Los pull requests no reciben llaves ni despliegan. Cada job de despliegue depende de la aprobacion de todas las comprobaciones del job de calidad del mismo SHA.

- Backend: auditoria NuGet bloqueante desde severidad moderada, formato, compilacion Release, unitarias, integraciones contra PostgreSQL real y validacion de las herramientas de despliegue.
- Frontend: `npm ci`, control preventivo, auditoria de dependencias de runtime, build de produccion y pruebas Karma/ChromeHeadless.
- Actions oficiales fijadas por SHA completo, credenciales del checkout sin persistencia y permisos minimos. Por confirmacion del usuario el 2026-12-17 solo existen developer y main: Dependabot no abre PR/ramas automaticos; la auditoria semanal se ejecuta mediante workflows de lectura y las correcciones se integran directamente en developer.
- Imagenes Docker etiquetadas con el SHA y comprobacion de su revision al recibirlas.
- Transporte por OpenSSH, host key fijada, llaves diferentes por ambiente y repositorio. El servidor acepta exclusivamente la orden `deploy <sha> <numero>` de cada llave; no permite shell, SFTP ni tuneles con esas llaves.
- Los ambientes GitHub restringen staging a `developer` y produccion a `main`. El bloqueo `flock` del servidor serializa ambas aplicaciones y los respaldos del mismo ambiente.
- Antes de una entrega de backend se detiene la API, se respalda PostgreSQL/documentos/secretos, se aplican migraciones y privilegios, y se comprueba disponibilidad. La API nunca aplica DDL al arrancar.
- La primera entrega espera ambos paquetes. Despues conserva la version vigente del otro repositorio y registra el par exacto de imagenes/SHAs.
- Solo se declara entrega correcta despues de comprobar salud de API/PostgreSQL y entrada del frontend. Un fallo intenta reponer las imagenes anteriores y conserva la evidencia y el respaldo. No restaura ni revierte automaticamente datos.

El paquete Docker se envia directamente desde el runner al VPS: no se contrata registro ni almacenamiento de imagenes. Los informes de pruebas tienen retencion corta. GitHub Actions hospedado tiene una cuota gratuita para repositorios privados; no es uso ilimitado. No se autoriza ninguna ampliacion de pago ni se cambian repositorios a publicos. La proteccion nativa de ramas privadas fue rechazada por GitHub con requisito de Pro; se conserva ese limite y la puerta de calidad del pipeline.

`main` contenia solamente la inicializacion de los repositorios al recibir este encargo. El 2026-12-17 el usuario autorizo expresamente la primera promocion de frontend y backend. La autorizacion y la candidata funcional figuran en `DECISIONES_Y_BLOQUEOS.md`; la promocion conserva la historia mediante fast-forward e incorpora estos workflows a `main`. Sus cambios se despliegan en `production` solamente despues de aprobar calidad para ese SHA. La base se inicializa mediante migraciones y plantillas del producto; las cuentas de prueba y los datos de staging no se trasladan.

## Operacion en el servidor

Las plantillas revisables del proxy estan en `deploy/vps/edge.compose.yml` y `Caddyfile.example`. Requieren un digest Caddy revisado, correo ACME y nombres DNS; el proxy actual del servidor mantiene sus valores privados configurados por el administrador. API, migrador y aprovisionador reutilizan una publicacion Docker comun para evitar recompilaciones y consumir menos minutos.

Configuracion y scripts viven en `/opt/assaylab`; binarios/controlador de despliegue pertenecen a root. Las configuraciones no se toman del checkout ni se admiten scripts enviados por el pipeline. Los secretos de cada ambiente permanecen en `/opt/assaylab/secrets/<ambiente>` con permisos privados. Los certificados Data Protection estan protegidos por clave y se incluyen en el respaldo.

Para consultar un ambiente, como administrador:

```bash
sudo -i
source /opt/assaylab/bin/common.sh
environment_load staging
compose ps
compose logs --tail 100 api
cat /opt/assaylab/staging/deployments.log
```

Repetir con `production` para produccion. `compose config` sin `--quiet` puede mostrar secretos: no publicarlo ni pegarlo en tickets. Para detener conservando volumenes, `compose stop`; para iniciar, `compose up -d --wait`. Nunca utilizar `down -v` sobre los ambientes persistentes.

Las cuentas ADMIN iniciales deben cambiar la clave al primer acceso; no se recrean ni restablecen durante los despliegues siguientes. Correo real queda deshabilitado hasta proporcionar y validar el SMTP del ambiente. No se copian credenciales de Brevo, datos reales ni documentos desde otras instalaciones.

## SSH y firewall

SSH administrativo requiere llave Ed25519 protegida por frase; autenticacion de password, login de root, X11 y agent forwarding estan deshabilitados. `MaxAuthTries=3`; Fail2ban bloquea tras tres fallos en diez minutos, inicialmente por una hora y con incremento hasta 24 horas. El puerto SSH inicial se retira solo despues de comprobar una conexion nueva por el puerto configurado. UFW permite unicamente SSH, HTTP para ACME/redireccion y HTTPS. PostgreSQL/API permanecen internos; Docker no publica sus puertos.

El archivo privado del operador conserva la llave, su frase, el usuario, puerto y las claves de recuperacion. La consola KVM de OVH sigue disponible como via de recuperacion. El usuario administrativo mantiene `sudo` del proveedor; las cuentas de CI solo pueden llamar al receptor fijo de su ambiente y componente.

## Respaldo, restauracion y limites

`assaylab-backup.timer` ejecuta el respaldo diario a las 03:00 de America/Guayaquil, con hasta cinco minutos de variacion. Detiene brevemente la API de cada ambiente para obtener PostgreSQL y documentos consistentes, y la vuelve a iniciar. Los respaldos tienen hashes y permisos privados; se conservan catorce dias. El mismo bloqueo impide solapar respaldo y migraciones.

```bash
sudo /opt/assaylab/bin/backup.sh staging manual
sudo /opt/assaylab/bin/restore-check.sh staging /opt/assaylab/backups/staging/DIRECTORIO
sudo systemctl list-timers assaylab-backup.timer
```

La restauracion de comprobacion utiliza otro PostgreSQL sin red ni puertos, comprueba hashes y elimina solo su contenedor/volumen temporal identificado. No modifica la base original. Restaurar el ambiente operativo requiere detener escrituras, revisar el respaldo y seguir un procedimiento manual; nunca se ejecuta un restore destructivo automatico.

Los respaldos diarios residen en el mismo VPS. La copia externa permanente y sus credenciales siguen pendientes; una copia local no cubre la perdida completa del servidor. El dominio corporativo definitivo y SMTP real tambien se registran como pendientes hasta su verificacion. La primera produccion autorizada debe comprobar imagenes/SHAs ejecutados, migraciones, cuatro plantillas activas, un administrador inicial, login HTTPS, separacion de bases y respaldo/restauracion; su evidencia esta en `docs/evidencias/T-055f/`.
