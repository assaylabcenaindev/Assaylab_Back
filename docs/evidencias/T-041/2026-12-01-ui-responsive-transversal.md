# UI/UX responsive y detalle de auditoría — 2026-12-01

## Alcance y trazabilidad

Ampliación local de T-003 (GS-4) y T-041 (GS-33), con ajustes de presentación
transversales. Base `BE@b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
`FE@8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, más cambios locales anteriores
conservados. Sin commit/push, cambios de Jira ni despliegue remoto.
No es QA independiente de un SHA publicado.

## Problema y solución

- El fondo del detalle de Auditoría usaba una capa 1000 frente a la cabecera
  1100. Se reemplazó por `dialog.showModal()`: la capa superior nativa evita
  también recortes de ancestros transformados. Cabecera/cierre y pie permanecen
  visibles; solo el cuerpo se desplaza. Metadatos, textos largos y comparaciones
  se distribuyen sin columnas truncadas; eventos y cambios usan tarjetas móviles.
- El acceso «Mi perfil» ya no ocupa un botón de icono limitado a 44 px.
  Hay un único enlace con avatar, nombre y etiqueta, adaptado al espacio.
- El menú móvil empieza cerrado, usa diálogo nativo y se cierra al navegar.
  Se conservan enlaces con modificadores, Escape, cierre por fondo, foco inicial,
  restauración del foco y bloqueo de desplazamiento con contador.
- El layout elimina el scroll anidado y la doble separación superior.
  Incluye enlace para saltar al contenido y ajustes al cambiar de breakpoint.
- Estilos compartidos de box sizing, foco, controles táctiles, avisos y tablas
  desplazables con acceso por teclado. Ajustes de portal, perfil, solicitudes,
  usuarios, informes, resultados, cotizaciones, bandejas, catálogo y fórmulas.
  No se modifican reglas, contratos ni datos de negocio en este alcance UI.

Archivos principales: `Assaylab_Front/src/app/modules/auditoria/`,
`src/app/layout/`, `src/app/shared/directives/dialogo-accesible.directive.ts`,
`src/app/shared/responsive-layout.spec.ts`, `src/styles.css`,
`src/styles/responsive.css` y registro de estilos en `angular.json`.

## Resultados comprobados

- `npm run test:ci -- --progress=false`: **299 pruebas aprobadas**.
  Incluye regresiones de diálogo, bloqueo, foco, menú y distribución responsive.
- Shell/Auditoría: **320, 375, 768, 1024 y 1440 px**, con datos sintéticos largos.
  Se comprueban ancho de página, cabecera/perfil, filtros y presentación móvil.
- Detalle con 50 cambios sintéticos: **320×640, 812×375 y 1440×900**,
  cierre/pie dentro del viewport y cuerpo con desplazamiento propio.
- `npm run build`, `npm run check:security` y `git diff --check` frontend
  aprobados. `npm audit --omit=dev --audit-level=high`: **0 vulnerabilidades**.
- La primera ejecución ampliada detectó cuatro fallos de tests por cambios
  directos de estado sin marcar vistas zoneless; corregidos con eventos y
  `markForCheck`, antes de la ejecución final de 299 aprobadas.
- Integridad posterior, repetida tras restaurar la API: **859 filas de negocio
  sin cambios**, **40 archivos SHA-256 correctos**, versiones intactas y ningún
  correo nuevo. Los diez informes se conservan en revisión, sin autorización
  ni emisión. No se aplicaron migraciones ni guardados de prueba.

Logs locales de pruebas y build, no incorporados por contener rutas del equipo:
`ui-responsive-regresiones2-20261201.log` y `ui-responsive-build-20261201.log`
en el directorio temporal aprobado de la sesión.

## Disponibilidad local

Se restauraron frontend 460 y API Release existente 5800. API en Development
con proveedor `ArchivoLocal`, worker de correo deshabilitado y ambas semillas
deshabilitadas. Sin migraciones. Conexión ordinaria desde User Secrets, sin
copiar secretos a archivos ni documentación.

El frontend usa un proxy temporal hacia `127.0.0.1:5800`; no se modifica
`proxy.conf.json`, que conserva su destino compartido 5587.

| Comprobación HTTP sin autenticación | Resultado |
|---|---|
| API 5800 `/health/ready` | 200 JSON |
| Frontend 460 `/auditoria` y `/mi-perfil` | 200 HTML |
| Frontend 460 `/health/ready`, a través del proxy | 200 JSON |
| API 5800 y proxy 460 `/api/v1/auth/me` | 401 |
| Proxy 460 `/api/v1/auditoria/eventos` | 401 |

El HTML 200 confirma disponibilidad del shell SPA, no el renderizado ni un
recorrido autenticado. Las respuestas 401 comprueban la protección anónima,
no una regresión completa por roles. Los procesos locales son temporales.

## Límites y pendientes

No hubo navegación automatizada, capturas ni revisión visual interactiva.
Las pruebas DOM/CSS con iframes y datos sintéticos **no equivalen a revisar toda
la aplicación visualmente** ni certifican accesibilidad integral.
La aceptación visual en móvil, tablet y escritorio corresponde al usuario.

Las regresiones HTTP aisladas de roles/perfil continúan pendientes de Docker;
no se presentan como aprobadas. Se conservan las evidencias anteriores sin
sustituir sus resultados. No se afirma acreditación ni cumplimiento integral
SAE. La copia frontend de planificación fue verificada contra el último commit
publicado; no incluye estas ampliaciones locales porque su sincronizador exige
publicación. Tesis sin modificar. **PENDIENTE_DESPLIEGUE**.
