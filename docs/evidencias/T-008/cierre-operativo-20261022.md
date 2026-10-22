# Cierre operativo de la corrección UX y carga inicial

Fecha: 2026-10-22  
Jira: GS-76  
Rama: `developer`

## Resultado

Se retiró de la interfaz activa el lenguaje de prototipo y las pantallas estáticas que simulaban operaciones. Las acciones de pago y correcciones técnicas ahora conducen a los módulos persistentes existentes.

El incremento incorpora:

- catálogo inicial de alimentos con 17 análisis tomados como referencia de los formatos entregados, sin copiar datos personales;
- fórmula activa de sodio basada en la hoja de cálculo entregada;
- lista de valores referenciales identificada expresamente para reemplazo antes del uso comercial;
- plantillas institucionales versionadas de cotización y orden de trabajo;
- vista previa PDF real desde la administración de plantillas;
- manual del cliente v1.2 sin rótulos de prototipo;
- limpieza de asuntos y cuerpos de correo antiguos marcados como prototipo;
- migración que elimina la marca `es_prototipo` del contrato y de la base de datos.

## Validaciones ejecutadas

- `dotnet build AssayLab.sln --no-restore -m:1`: correcto, 0 errores y 0 advertencias.
- `dotnet test tests/AssayLab.UnitTests/AssayLab.UnitTests.csproj`: 59/59 correctas.
- contrato OpenAPI regenerado y comparado: correcto.
- `npm run build`: correcto.
- `npm run test:ci`: 120/120 correctas.
- `npm run check:security`: correcto.
- migración aplicada en Supabase y permisos finales reaplicados: correcto.
- `GET /health/live`: `Healthy`.
- `GET /health/ready`: `Healthy`.
- frontend local `http://127.0.0.1:4600/login`: HTTP 200.
- contrato publicado incluye `POST /api/v1/plantillas-documento/vista-previa`.

La prueba integrada con PostgreSQL descartable no se ejecutó porque Docker Desktop estaba apagado. Esta limitación corresponde solamente al entorno temporal de pruebas; la persistencia real fue validada contra Supabase al iniciar la API, ejecutar la semilla idempotente y comprobar los dos endpoints de salud.

## Límites que se mantienen

- Los precios incluidos son valores de ejemplo y no deben utilizarse para emitir una cotización comercial hasta que el laboratorio entregue y apruebe su tarifario.
- Los PDF y hojas recibidos contienen datos personales, por lo que no se copiaron al repositorio ni a la base de datos.
- El sistema llega operativamente hasta el cierre técnico y envío de la orden a informe. La autorización, firma, QR y emisión del informe final pertenecen a los incrementos posteriores y no se presentan como terminados en este cierre.
