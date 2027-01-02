# Marca institucional, primer acceso y regresión de auditoría — 2026-12-31

Estado: **DESPLEGADO_PRODUCCION**, verificado el 2027-01-02. Jira: GS-39 y GS-46.

## Alcance y autorización

El usuario solicita logo CENAIN AssayLab en pestaña y al compartir enlaces,
metadatos del acceso público, primer acceso de clientes sin contraseña enviada
por correo e historial/auditoría de cotizaciones sin errores de carga. Ratifica
developer → CI y staging → main → CI y producción. No se crean otras ramas.
La página institucional y las bases independientes se conservan. Sin migración.

## Bases y trazabilidad

- Backend base: 431c478572e566a2e82a8f4f046729a3b767c353.
- Frontend base: 7a76cb68963ec4c3a4c5a6672680f00f809f2897.
- Reserva: EQUIPO-01-20261231-marca-acceso-auditoria, publicada antes de integrar.
- La reserva anterior de la misma intervención queda TRANSFERIDA, sin eliminarla.
- Los SHA funcionales y workflows comprobados constan en la sección de despliegue al final.

## Implementación

Favicon y tarjeta PNG de marca; metadatos Open Graph/Twitter en el HTML original,
canonical, datos estructurados y sitemap de la entrada pública. Nginx permite
indexar solo / y /login sin parámetros en el host de producción. Staging y las
rutas privadas llevan noindex en HTML y X-Robots-Tag. El enlace compartido muestra
marca genérica, sin datos de cliente ni tokens. Redirecciones de favicon relativas.

Cuenta CLIENTE creada o reutilizada por el servidor; activación de un solo uso
con contraseña elegida por el titular. Se conserva el expediente al pasar por
activación/login, se descartan retornos externos y se renuevan invitaciones
vencidas sin duplicar usuario. Reenviar acceso del cliente usa permiso,
Idempotency-Key, bloqueo de fila y transacción de token, correo y auditoría.
Una cuenta activa recibe indicación de acceso/recuperación sin cambiar su clave.
La cotización y la regla de nueva revisión comercial no se modifican.

Las dos rutas de PDF de vista previa usan MostrarLogo=false; finales e históricos
emitidos se conservan. El contrato OpenAPI incluye el reenvío de acceso.

## Verificación local de la candidata

| Control | Resultado |
|---|---|
| Build backend Release | Aprobado, sin errores ni advertencias |
| Unitarias backend | 172 aprobadas |
| Integraciones con PostgreSQL real | 261 aprobadas |
| Formato de archivos modificados | Aprobado |
| Build frontend Angular 20 | Aprobado |
| Pruebas frontend | 427 aprobadas |
| Control preventivo de secretos | Aprobado |
| npm audit --omit=dev --audit-level=high | Sin vulnerabilidades |
| Metadatos en HTTP con Nginx y recursos PNG | 15 casos aprobados |

parse5 se actualiza de 8.0.0 a 8.1.1 dentro del rango existente. La auditoría
completa aún informa 24 moderadas, 13 altas y dos críticas en herramientas de
desarrollo; no se presenta como limpia. No se cambia la línea mayor de Angular.

La regresión cubre reenvío simultáneo e idempotente, una cuenta y un correo/evento,
invitación vencida, permisos, retorno local y cotización intacta. El caso
FalloAlInsertarAuditoria_RevierteLaTransaccionDeLaEntidadAuditada fuerza un fallo
de inserción y comprueba que el cambio de negocio no persista parcialmente.
El recorrido HTTP comprueba MostrarLogo=false en las dos generaciones reales.

## VPS antes del cambio

55 comprobaciones HTTP aprobadas, sin modificar datos comerciales, sobre el
expediente de demostración ya autorizado: listado, filtros, resumen, detalle,
exportación, cuatro páginas por cursor sin duplicados e historial de cotizaciones.
Staging: ADMIN, AUDITOR, ANALISTA y CLIENTE. Producción: ADMIN, ANALISTA y CLIENTE.
El 403 previsto de roles sin permiso no equivale a un error de carga.

## Límites de aceptación

Los controles locales y la línea base anterior se complementan con el despliegue
y la regresión verificados al final de este documento. No se ejecutó validación
visual automatizada del navegador. No sustituye UAT, aceptación del laboratorio ni QR
físico desde teléfono. Tampoco garantiza posición en Google ni caché de miniaturas
en todas las aplicaciones. Las credenciales no se incorporan a la evidencia.

Operación: [acceso del cliente y marca](../../operaciones/ACCESO_CLIENTE_Y_MARCA.md).

## Despliegue verificado — 2027-01-02

Par funcional BE@db65a4c7250fea97c275417065b20e7bd656b45c + FE@77ae764013cf7c2891a9a3c6dc1ef666f5416085. CI y despliegue de developer/staging aprobados antes de promover main.
La promoción fue fast-forward, sin ramas adicionales. Backend de producción se
desplegó y verificó antes de promover el frontend. Ambos pipelines de producción
aprobaron y los contenedores ejecutan las revisiones comprobadas, saludables.

Staging completó 45 solicitudes HTTP sobre el expediente sintético 2027-00001:
cotización, fórmula 1.08 g/100 g, vista previa con cero imágenes y final con
firma/sello/QR. Cuatro mensajes aceptados por SMTP al primer intento; la cuenta
CLIENTE ya activada se reutilizó. No se presenta como recepción verificada en
bandeja. La prueba de este ciclo solo añadió registros marcados en staging.

HTTPS, favicon, imagen compartida por hash, metadatos originales, canonical,
robots, sitemap y endpoint de acceso de cuenta ya activa comprobados en ambos
ambientes. Las consultas de auditoría e historial de cotizaciones respondieron
correctamente; los roles no autorizados conservan su 403 previsto. Las dos bases
siguen separadas y con 54 migraciones. El despliegue backend conserva respaldo
previo y reversión de aplicación. No se alteran finales históricos ni se restaura
la base. El cierre documental posterior no cambia la aplicación.

Workflows comprobados:

- [52925822387](https://github.com/assaylabcenaindev/Assaylab_Back/actions/runs/52925822387)
- [53261751535](https://github.com/assaylabcenaindev/Assaylab_Front/actions/runs/53261751535)
- [53262392876](https://github.com/assaylabcenaindev/Assaylab_Back/actions/runs/53262392876)
- [53263156044](https://github.com/assaylabcenaindev/Assaylab_Front/actions/runs/53263156044)

La corrección de logos en la vista previa queda resuelta técnicamente. GS-39 y
GS-46 mantienen sus criterios externos de aceptación; no se cierran historias
agrupadas solo por este cambio. Siguen pendientes UAT/compatibilidad, aceptación
institucional y QR físico desde teléfono. No se garantiza posicionamiento en
Google ni caché de miniaturas en cada aplicación. La auditoría npm de producción
está limpia; los avisos documentados de herramientas de desarrollo se conservan.
