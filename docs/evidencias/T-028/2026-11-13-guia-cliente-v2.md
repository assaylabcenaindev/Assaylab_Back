# T-028 — Guía ilustrada del cliente 2.0

Fecha: 2026-11-13. GS-60 consultada en Jira: Finalizada; sin cambios de estado, fechas o sprint. Base publicada BE@1aad8163b20bc63e3702a841318ee288bdbdccf7 + FE@fa7c2cd1fdf8b958e32dd4330492959264be4e80. Esta ampliación y los cambios de cotización/portal anteriores siguen locales y sin confirmar.

## Contenido y presentación

La guía 2.0 tiene nueve páginas: introducción y correos iniciales; activación/acceso/recuperación; Mis procesos y múltiples órdenes; solicitud y ciclo de correcciones; cotización y confirmación administrativa del pago; ejecución y porcentaje real; vista previa/observaciones/final; autenticidad QR y comparación del PDF; avisos y problemas frecuentes.

Incluye ocho esquemas vectoriales, con datos ficticios e identificación explícita de que no son capturas. Usa el verde institucional #44AD33, texto oscuro, tablas con encabezados repetibles y numeración/índice de páginas. No contiene correos, clientes, precios, tokens o enlaces personales reales. Se retiran del manual vigente las capturas antiguas y las instrucciones de menús que no corresponden al portal actual.

Se aclara que aprobar una solicitud habilita cotizar; aprobar una cotización no confirma el pago; 100 % de análisis no equivale a informe final; el cliente no escoge variantes ni registra mediciones. Las observaciones se envían desde el portal cuando hay una vista previa compartida. El informe final conserva sus datos y las correcciones posteriores requieren gestión por el laboratorio.

Los avisos se describen a partir de los disparadores existentes: activación/verificación, revisión de solicitud, cotización/recotización, vista previa compartida, final y recuperación. No se promete correo por cada porcentaje ni por cada análisis iniciado. El cliente puede leer la guía sin conexión; las operaciones del portal requieren conexión al servicio.

## Distribución y correos

- Fuente vigente: docs/manuales/manual-cliente-v2.md. Generador: docs/manuales/generar_manual_cliente.py. PDF: docs/manuales/manual-cliente-v2.pdf. V1 permanece como historial, sin ser empaquetada como guía vigente.
- La ruta pública estable GET /api/v1/public/manual-cliente devuelve ahora guia-cliente-assaylab-v2.pdf. No exige sesión y responde Cache-Control: no-cache para evitar una copia antigua persistente.
- Activación, solicitud, cotización/recotización e informes usan el mismo origen público del portal para el enlace de la guía. Se evita depender del puerto interno/fallback de Api:UrlBase. La ruta existente se conserva; un correo antiguo con dominio/puerto obsoleto no se reescribe retroactivamente.
- Plantillas HTML y texto: activación explica las cinco etapas y el avance; revisión enlaza la guía ilustrada; vista previa indica cómo enviar observaciones; final explica QR y comparación del PDF. Se conservan enlace personal, saludo, versión, destinatario y controles de seguridad.

## Validación

1. Dos generaciones del PDF produjeron el mismo SHA-256: a8910993bef15bbe8a47d64261959de3f1e47ab530e1f4221d9d8bb51d668985.
2. Nueve páginas renderizadas. Revisadas las nueve en conjunto y a tamaño legible las de portada, panel, informe, autenticidad y ayuda; sin recortes, superposiciones ni texto fuera de márgenes. Numeración e índice coinciden. Se comprobaron por extracción textos clave de cada etapa y ausencia de datos sensibles.
3. El generador comprueba que el contenido no desborde las páginas previstas y conserva metadatos deterministas del equipo. El texto del PDF es seleccionable; las ilustraciones vectoriales mantienen nitidez.
4. dotnet format aprobado. Backend Release con cero errores/advertencias. Diecisiete pruebas aprobadas: once del contrato/rutas públicas y seis de plantillas de correo. Incluyen PDF anónimo empaquetado, tipo, nombre, caché, firma PDF y hash; guía en HTML/texto y acciones de revisión/QR.
5. Descarga por http://127.0.0.1:460/api/v1/public/manual-cliente: HTTP 200, application/pdf, no-cache y SHA-256 idéntico al PDF fuente. Frontend y API /health/ready: HTTP 200. La API se recompiló y reinició en 5587; el proxy del frontend continúa en 460.

## Reproducir

Instala las dependencias de docs/manuales/requirements.txt y ejecuta desde el backend:

```powershell
python docs/manuales/generar_manual_cliente.py
```

No se envían correos de prueba ni se crean cuentas/solicitudes para estas comprobaciones. Las plantillas y los enlaces se prueban localmente sin destinatarios reales. No se automatiza navegador ni se usa Playwright o Computer Use. La revisión del PDF usa renderizado local.

Sin migraciones, commit, push ni deploy. Reserva solo local por instrucción del usuario. La copia de planificación frontend se regenerará cuando se autorice publicar. La aceptación editorial del laboratorio y la verificación de enlaces públicos desde la VPS corresponden a su puesta en producción; no se presentan como realizadas aquí.
