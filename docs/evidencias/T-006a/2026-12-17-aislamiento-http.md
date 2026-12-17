# T-006a / GS-74 — Aislamiento de pruebas HTTP

## Problema reproducido

La fábrica superponía claves concretas, pero permitía que opciones adicionales del perfil llegaran a la API. Un perfil sintético con PFX inexistente reprodujo el fallo al registrar Data Protection. Retirar proveedores solo en ConfigureAppConfiguration tampoco bastó: el programa minimal ya había leído configuración para registrar servicios.

## Corrección

La fábrica inicia la fase predeterminada del host con Testing, sin cargar User Secrets. Pasa sus valores controlados como configuración inicial para las lecturas tempranas y reconstruye después la configuración con archivos versionados y valores de prueba. Restituye el entorno solicitado y los observadores de Development: OpenAPI, seeding explícito y Server-Timing siguen cubiertos. No modifica variables globales ni el perfil real y no agrega una excepción de seguridad al producto.

Dos casos de regresión comprueban Development y Testing, la ausencia de secretos/proveedores de secrets.json, CORS exacto, salud, autorización y disponibilidad de OpenAPI únicamente donde corresponde. En el perfil contaminado, una lectura independiente de User Secrets confirma que el archivo adverso existe y sería accesible antes de comprobar que la fábrica lo excluye.

`herramientas/validar_aislamiento_http.py` crea un APPDATA desechable únicamente para cada proceso hijo. El perfil adverso contiene claves sintéticas de certificado, CORS, proveedor SMTP y semillas. Nunca lee ni cambia los secretos personales. CI repite las pruebas HTTP con ese perfil además de la batería habitual.

## Validación local comprobada

SDK 10.0.401, Release, compilación sin advertencias:

| Perfil desechable | Unitarias | Integraciones PostgreSQL |
| --- | --- | --- |
| Limpio | 171/171 | 256/256 |
| Contaminado | 171/171 | 256/256 |

Sin omitidas ni fallos. Los números 24/33 de la incidencia original son históricos; la batería actual es mayor. Evidencia TRX generada en TestResults/aislamiento y repetible con:

```text
dotnet build AssayLab.sln -c Release --warnaserror
python herramientas/validar_aislamiento_http.py
```

La validación exacta del commit publicado y el despliegue se registran mediante sus workflows y la comprobación de imágenes. Esta evidencia local no anticipa sus resultados ni afirma aceptación visual o revisión humana independiente.
