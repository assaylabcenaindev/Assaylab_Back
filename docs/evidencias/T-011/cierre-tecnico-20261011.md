# T-011 — Evidencia técnica final de la API de solicitudes S09

Fecha de actualización: 2026-10-14

Jira: GS-6

Código verificado: backend `efdaa165a9f5c7b02092c1f8a6cdbd47ae7fda05`

Par integrado recorrido: `BE@efdaa165a9f5c7b02092c1f8a6cdbd47ae7fda05 + FE@f7225121404e13d7ff8815aa3c770867109ecfca`

## Alcance implementado

- Alta, edición con `If-Match`, consulta individual y listado paginado/filtrable.
- Número de orden generado por el servidor mediante operación atómica de PostgreSQL.
- Instantánea de datos de facturación separada de los datos destinados al informe.
- Tipo de servicio, oferta, muestras ampliadas, caso de estudio y análisis persistidos.
- Bloques condicionales S09 para información sanitaria/nutricional, muestreo de superficie y validación de desinfectante.
- Forma de entrega, responsables y fechas de envío/recepción.
- UUID estable por muestra y respuesta completa para reconstrucción sin depender de la sesión del navegador.
- Enums JSON como cadenas `camelCase`; se rechazan ordinales numéricos.
- Entradas JSON inválidas devuelven `application/problem+json`, HTTP 400 y `correlationId`.
- Validación de fechas, pertenencia de análisis al caso, permisos, auditoría, concurrencia e idempotencia de numeración.
- `validar` devuelve versión y `ETag` vigentes para evitar conflictos 412 falsos en el guardado posterior.

## Persistencia y migración

La migración `20261014163047_SolicitudFormatoS09T012` es aditiva. Crea las columnas del formato S09 y rellena las instantáneas de facturación existentes desde el cliente, sin reescribir migraciones anteriores. Se aplicó en la base local de desarrollo y la API respondió `Healthy` en `/health/ready`.

## Verificación

- `dotnet format AssayLab.sln --verify-no-changes --no-restore`: aprobado, 0 archivos modificados.
- `dotnet build AssayLab.sln --no-restore -c Release`: aprobado, 0 advertencias y 0 errores.
- `dotnet test tests/AssayLab.UnitTests/AssayLab.UnitTests.csproj --no-build -c Release`: 27/27 aprobadas.
- Prueba de integración específica de enum ordinal, ProblemDetails y fechas: 1/1 aprobada contra PostgreSQL real.
- CI de gobierno para el SHA exacto: [ejecución 38642100454](https://github.com/JOURT1/Assaylab_Back/actions/runs/38642100454), aprobada.
- CI de calidad para el SHA exacto: [ejecución 38642100461](https://github.com/JOURT1/Assaylab_Back/actions/runs/38642100461), aprobada. Incluye formato, build, 27/27 unitarias y 52/52 integraciones PostgreSQL.
- Recorrido real Angular/API/PostgreSQL: alta, validación, actualización, recarga, búsqueda y reapertura aprobadas; detalle en `../T-012/cierre-tecnico-20261011.md`.

## Límites que no deben ocultarse

- Los valores del caso, métodos y datos usados son sintéticos y no constituyen catálogo oficial.
- Los mínimos técnicos actuales requieren cliente, muestra, análisis y los campos de cada bloque condicional activado; la aprobación de mínimos de negocio por el laboratorio sigue pendiente.
- El contrato actual asocia los análisis a la solicitud. Confirmar con el laboratorio si el formato definitivo requiere asignarlos por muestra.
- La evidencia acredita el incremento técnico; la aceptación de negocio y la conciliación final de Jira se registran por separado.
