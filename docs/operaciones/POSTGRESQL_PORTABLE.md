# PostgreSQL portable, identidad persistente y transición a VPS

Guía operativa de T-007. AssayLab usa PostgreSQL 17 como única base de datos. Supabase se admite temporalmente solo como PostgreSQL administrado; no se acopla el producto a Supabase Auth, Storage, Realtime ni a su Data API.

## 1. Modelo de entornos

| Entorno | Uso | Base | Regla |
| --- | --- | --- | --- |
| Supabase compartido | operación local e integración entre computadoras | PostgreSQL 17 administrado | ruta actual; usar únicamente conexión PostgreSQL y secretos externos a Git |
| Docker local opcional | pruebas aisladas reproducibles | `postgres:17.9-alpine` | no es operación ni despliegue; usar solo cuando la suite lo requiera |
| VPS | staging y luego producción | PostgreSQL 17 en volumen persistente | se promueve mediante respaldo/restauración y validación, no copiando carpetas internas del motor |

El esquema funcional y el historial de Entity Framework están en `assaylab`. Las cuentas, hashes de contraseña, roles, tokens de renovación y claves de Data Protection se conservan en PostgreSQL; reiniciar o clonar el código no genera contraseñas nuevas.

## 2. Seguridad y secretos

- No existe una contraseña predeterminada ni se publica un archivo `.env` real.
- `deploy/.env` está ignorado por Git. Cada persona recibe sus secretos por un canal seguro y los guarda en su propio equipo.
- La contraseña de propietario compartida durante el diagnóstico debe rotarse antes de conectar el proyecto a Supabase. No se reutiliza en ningún comando, documento ni commit.
- PostgreSQL separa `assaylab_owner` (sin login), `assaylab_migrator` y `assaylab_app`. La API usa solamente `assaylab_app`.
- El aprovisionador crea una única cuenta `ADMIN`, exige cambio de clave en el primer acceso y se niega a sobrescribir una cuenta existente.
- En VPS, las claves de Data Protection deben protegerse con un certificado PFX montado como secreto mediante `Identidad__ProteccionDatos__CertificadoRuta` y `Identidad__ProteccionDatos__CertificadoClave`.

Una cuenta administrativa puede verse desde dos computadoras porque vive en la misma base; la contraseña no es aleatoria en cada inicio. Para conservar auditoría personal se deben crear cuentas distintas para cada integrante desde el módulo de usuarios después del primer acceso.

## 3. Prueba aislada opcional con Docker

Este procedimiento conserva una base efímera/reproducible para QA. No es la ruta operativa actual y no se presenta como despliegue. Desde `Assaylab_Back`:

```powershell
Copy-Item deploy/.env.example deploy/.env
notepad deploy/.env
docker compose --env-file deploy/.env -f deploy/compose.local.yml up -d --build
docker compose --env-file deploy/.env -f deploy/compose.local.yml ps
```

En `deploy/.env` reemplazar los cuatro marcadores por valores aleatorios diferentes. No reutilizar la contraseña de la base como clave JWT. El conjunto realiza, en orden:

1. PostgreSQL 17 y comprobación de disponibilidad real después de `initdb`.
2. Creación idempotente de roles y privilegios.
3. Normalización del historial y aplicación de migraciones.
4. Revocación de escritura sobre auditoría para la identidad de la API.
5. Arranque saludable de API y SPA Angular 20.

Crear el primer administrador una sola vez:

```powershell
$env:ASSAYLAB_ADMIN_PASSWORD = Read-Host "Clave inicial segura del ADMIN" -MaskInput
docker compose --env-file deploy/.env -f deploy/compose.local.yml run --rm -e ASSAYLAB_ADMIN_PASSWORD provisioning admin-crear --email admin@assaylab.com --nombre "Administrador AssayLab"
Remove-Item Env:ASSAYLAB_ADMIN_PASSWORD
```

Abrir `http://127.0.0.1:8088/login`. La cuenta debe establecer una nueva clave al entrar por primera vez. Verificaciones:

```powershell
Invoke-RestMethod http://127.0.0.1:8088/health/live
Invoke-RestMethod http://127.0.0.1:8088/health/ready
docker compose --env-file deploy/.env -f deploy/compose.local.yml ps
```

Detener sin borrar datos:

```powershell
docker compose --env-file deploy/.env -f deploy/compose.local.yml stop
```

`down -v` borra la base y los documentos del conjunto local y solo se usa sobre un proyecto temporal de QA explícitamente identificado.

## 4. Ejecución actual con .NET, Angular y Supabase PostgreSQL

La ruta actual, con una base ya disponible, es:

```powershell
cd Assaylab_Back
.\scripts\configurar-usuarios-locales.ps1 -AdminEmail admin@assaylab.com -AdminName "Administrador AssayLab"
dotnet run --project src/AssayLab.Api --launch-profile http
```

El nombre histórico del script se conserva para no romper instrucciones existentes, pero ya no crea usuarios locales ni reinicia contraseñas. Solicita conexión, JWT y clave inicial de forma oculta, ejecuta el migrador y el aprovisionador, y guarda únicamente conexión/JWT en `.NET User Secrets` del proyecto `AssayLab.Api.csproj`.

En otra terminal:

```powershell
cd Assaylab_Front
npm ci
npm start
```

Abrir `http://127.0.0.1:460/login`.

La API no modifica automáticamente el catálogo al iniciar en `Development`. La semilla de datos de desarrollo es opcional y está deshabilitada por defecto (`Catalogo:SemillaDesarrollo:Habilitada=false`). Para un entorno desechable de pruebas se puede habilitar explícitamente; no hacerlo contra la base compartida con datos operativos porque esa semilla actualiza análisis y puede activar una lista de precios referencial.

## 5. Preparar Supabase como PostgreSQL compartido

Precondición: rotar la contraseña expuesta en el panel y no enviarla por chat. Después:

1. Conservar el proyecto en PostgreSQL 17 y obtener una conexión directa o el *session pooler*. No usar el *transaction pooler* para migraciones.
2. Exigir TLS en la cadena (`SSL Mode=Require`) y mantener la cadena completa en un gestor de secretos o `user-secrets`.
3. Ejecutar `roles-preparar` con la conexión administrativa y claves nuevas para migrador/aplicación. En el *Session Pooler*, los usuarios de conexión llevan el sufijo `.<project-ref>` aunque los roles PostgreSQL conservan sus nombres `assaylab_migrator` y `assaylab_app`.
4. Normalizar como `assaylab_migrator`, sin `Options=role`, los objetos que una ejecución anterior hubiese creado con ese propietario. El comando `propiedad-normalizar` solo transfiere objetos propios del esquema `assaylab`; no altera esquemas ni objetos administrados por Supabase.
5. Esperar con reintentos limitados a que el *pooler* propague la credencial, ejecutar `AssayLab.DatabaseMigrator migraciones-sin-roles` con `assaylab_migrator` y `Options=-c role=assaylab_owner`, repetir la normalización y ejecutar `permisos-finalizar`. Después, sincronizar los roles de Identity con `roles-sin-migrar` y la conexión de aplicación de los User Secrets de `AssayLab.Api`. El asistente `scripts/aplicar-migraciones-supabase.ps1` sigue este orden porque el rol migrador puede aplicar DDL sin tener aún permisos de escritura sobre las tablas de Identity. Si la migración ya figura aplicada pero se interrumpieron los pasos finales, ejecutar el mismo asistente con `-SoloFinalizar`: solicita únicamente la clave administrativa de forma oculta, actualiza permisos y sincroniza roles sin repetir la migración ni rotar credenciales.
6. Ejecutar `AssayLab.Provisioning` con `assaylab_app` para crear el ADMIN inicial.
7. Configurar en cada computadora la misma conexión de aplicación y la misma clave JWT del entorno. No copiar claves mediante Git.

Comandos, con valores ingresados de forma enmascarada:

```powershell
$env:ConnectionStrings__AssayLab = Read-Host "Conexión administrativa rotada" -MaskInput
$env:ASSAYLAB_MIGRATOR_PASSWORD = Read-Host "Clave nueva del migrador" -MaskInput
$env:ASSAYLAB_APP_PASSWORD = Read-Host "Clave nueva de la aplicación" -MaskInput
dotnet run --project src/AssayLab.DatabaseMigrator -- roles-preparar
Remove-Item Env:ASSAYLAB_MIGRATOR_PASSWORD,Env:ASSAYLAB_APP_PASSWORD
Remove-Item Env:ConnectionStrings__AssayLab
```

Si el proveedor impide crear roles o conceder privilegios de base, registrar el error exacto y mantener T-007 en QA; no ampliar privilegios ni usar la identidad propietaria en la API como atajo.

Para configurar una computadora contra Supabase se usa el asistente con el identificador del proyecto. El asistente solicita únicamente la contraseña rotada mediante un prompt enmascarado y construye la conexión Npgsql sin exponerla; esto evita errores de escape cuando la clave contiene caracteres especiales. El host debe copiarse de **Connect → Session pooler** y puede pasarse con `-SupabasePoolerHost` si difiere del valor documentado:

```powershell
.\scripts\configurar-usuarios-locales.ps1 `
  -SupabaseProjectRef "<project-ref>" `
  -SupabasePoolerHost "<host-exacto-del-session-pooler>" `
  -AdminEmail "admin@assaylab.com" `
  -AdminName "Administrador AssayLab"
```

Las claves JWT, de migrador, de aplicación y del administrador deben ser diferentes y compartirse con el otro integrante mediante un gestor de contraseñas. El asistente es reejecutable: repara propiedad y permisos sin borrar datos, pero cambia las claves de los roles PostgreSQL por las que se introduzcan. Tras el primer aprovisionamiento, una segunda computadora solo configura `ConnectionStrings:AssayLab` e `Identidad:Jwt:Clave` con los mismos valores, sin rotar roles ni volver a crear usuarios.

La clave inicial del administrador debe contener al menos 12 caracteres, minúscula, mayúscula, número y símbolo. Si la preparación de PostgreSQL terminó pero únicamente falló esta validación, no se repite el asistente completo. La conexión de aplicación ya quedó en `user-secrets`; se ejecuta solo:

```powershell
.\scripts\aprovisionar-administrador.ps1 `
  -AdminEmail "admin@assaylab.com" `
  -AdminName "Administrador AssayLab"
```

El aprovisionador comparte el mismo `UserSecretsId` que la API y no modifica roles, migraciones ni claves PostgreSQL.

## 6. Respaldo, restauración y migración a VPS

Crear un respaldo lógico portable:

```powershell
$env:ASSAYLAB_PG_URL = Read-Host "URL PostgreSQL de origen" -MaskInput
.\scripts\respaldar-postgresql.ps1
Remove-Item Env:ASSAYLAB_PG_URL
```

Verificarlo en una instancia PostgreSQL 17 efímera:

```powershell
.\scripts\verificar-restauracion-postgresql.ps1 -DumpPath .\output\backups\assaylab-AAAAMMDD-HHMMSS.dump
```

La transición Supabase → VPS será:

1. crear PostgreSQL 17 y volúmenes persistentes en staging;
2. preparar roles con claves nuevas;
3. pausar escrituras en el origen y generar `pg_dump --format=custom --no-owner --no-privileges`;
4. restaurar como propietario lógico, aplicar migraciones pendientes y repetir privilegios finales;
5. copiar por separado el volumen de documentos y verificar su manifiesto/hash;
6. ejecutar salud, regresión backend/frontend y recorrido por rol;
7. cambiar la cadena de conexión del servicio, manteniendo el respaldo y la conexión anterior para reversión;
8. autorizar producción de forma humana solo después de staging y restauración comprobada.

`scripts/probar-backup-local.ps1` ya comprueba el ciclo migrar → respaldar → restaurar contra PostgreSQL 17 limpio.

## 7. Estado actual y pendientes de infraestructura

- Supabase ya está operativo como PostgreSQL administrado temporal y las migraciones vigentes fueron confirmadas por el usuario; no se utilizan servicios propietarios de Supabase;
- proveedor de VPS, IP, acceso por llave, DNS, TLS y política de respaldo;
- PostgreSQL 17 nativo en staging, restauración del dump, permisos finales y regresión;
- Zoho Mail para el buzón corporativo sobre `assaylabcenain.com.ec`, sujeto a confirmar control DNS;
- cuenta Brevo definitiva, dominio/remitente autenticados y credenciales SMTP rotadas mediante secretos;
- formatos oficiales, precios, fórmulas, firma y aceptación del laboratorio;
- certificado PFX y gestor de secretos para staging/producción.

Hasta completar la VPS, el sistema puede continuar localmente contra Supabase, pero permanece `PENDIENTE_DESPLIEGUE`. La base compartida, CI o `localhost` no se presentan como despliegue remoto.
