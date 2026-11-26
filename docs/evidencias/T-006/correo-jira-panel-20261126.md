# Correo permitido y conciliación del panel — 2026-11-26

## Correo local

El usuario autorizó habilitar dos direcciones concretas. Se verificó la allowlist
`Correo:Smtp:DestinatariosPermitidos` en User Secrets: una dirección ya existía,
la otra fue agregada. Se preservaron las tres entradas anteriores y el resto
de la configuración. Las cuatro entradas quedan restringidas a destinatarios
explícitos; no se habilitó envío libre ni se cambiaron credenciales o proveedor.

Las direcciones se conservan solo en el almacén local aprobado, no en Git ni Jira.
La configuración es propia de este equipo; un push no la despliega en otro entorno.
La API fue reiniciada. API y proxy `/health/ready`: `Healthy`.
Dos pruebas `ProveedorCorreoSmtpTests` aprobadas, incluyendo rechazo de terceros
antes de conectar al SMTP y prohibición de lista vacía en desarrollo.
No se enviaron mensajes de prueba ni se afirma recepción en bandeja o spam.

## Jira: solo cambios respaldados

Se consultaron las 76 incidencias y las evidencias publicadas. Par técnico base:
`BE@b045f4202e3706655504c5424a12c8c9c2c43b57` +
`FE@a48de338c76dc89b72420e6a0663dc58652e46f9`.
Calidad independiente backend [45873724626](https://github.com/JOURT1/Assaylab_Back/actions/runs/45873724626)
y frontend [45873803883](https://github.com/JOURT1/Assaylab_Front/actions/runs/45873803883):
aprobadas. Evidencia funcional adicional: T-050 del 23/26 de noviembre y
T-052 del 13 de noviembre, cuyos cambios ya están publicados.

| Clave | Antes | Después | Alcance |
|---|---|---|---|
| GS-41 | En curso | Finalizada | Firma institucional en PDF, permisos e inmutabilidad probados |
| GS-44 | En curso | Finalizada | Listado y descarga del propietario, huella y auditoría |
| GS-45 | Tareas por hacer | Finalizada | Endpoint privado y aislamiento entre clientes |
| GS-32 | Tareas por hacer | En curso | Épica con entregas, pero aceptación final pendiente |
| GS-47 | Tareas por hacer | En curso | Documentación y preparación de despliegue iniciadas |
| GS-48 | Tareas por hacer | En curso | Guías y arquitectura publicadas; falta cierre definitivo |
| GS-49 | Tareas por hacer | En curso | Alcance y manuales existentes; falta revisión final/Capstone |

Cada incidencia se leyó con historial antes de escribir; hubo simulación previa,
comentario con marcador idempotente y verificación posterior. Se compararon los
campos protegidos antes/después: fechas, campos personalizados, sprints,
estimaciones, responsables, descripción, resumen y etiquetas intactos.
No se cerraron sprints ni se promovió `main`.

GS-39/GS-40 permanecen abiertos: no hay nueva evidencia de escaneo físico desde
un móvil ni URL pública desplegada. GS-42/GS-43 y GS-65 mantienen la configuración
y entrega definitiva en staging. GS-46 requiere regresión completa y aceptación
con los diez casos; GS-74 requiere aislamiento de User Secrets del host.
VPS, DNS/TLS, migración, respaldo/restauración, reversión, los nueve informes
restantes y manuales definitivos/Capstone no se consideran terminados.

## Panel

Se volvió a exportar Jira: **76 claves únicas, 58 Finalizada, 8 En curso,
10 Tareas por hacer; 76,3 % por conteo**, sin estados desconocidos.
Consulta: `2026-11-26T18:59:41.8953143Z`.

El cálculo se verificó con las funciones reales `readSnapshot`/`summarize` del
JavaScript del panel en Node, sin automatización visual. HTML y JSON de `461`
respondieron HTTP 200. Se regeneró el HTML offline con datos y código integrados.
Se agregó un resumen operativo fechado para distinguir implementación de entrega.
Las instantáneas con nombres y descripciones internas siguen excluidas de Git.

El porcentaje no mide horas ni certifica aceptación o producción.
Despliegue remoto: **PENDIENTE_DESPLIEGUE**, sin VPS/staging autorizado.
