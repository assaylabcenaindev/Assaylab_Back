# Insumos para las secciones 6.x del documento Capstone

Edición 2026-12-17 · GS-48 / GS-49. Material para revisión del equipo. No se ha modificado `Gomezcoello-Suárez.docx`; la numeración definitiva y su incorporación requieren esa revisión.

## 6.x Diseño

AssayLab organiza el expediente del laboratorio en una SPA Angular 20 y una API .NET 10 con EF Core/PostgreSQL 17. Los módulos cubren atención comercial, trabajo técnico, informes y portal del cliente. La autorización verifica permisos vigentes en el servidor; los guardas del frontend adaptan la navegación. El diseño y sus relaciones se desarrollan en [arquitectura-vps-v1](arquitectura-vps-v1.md).

La instalación final utiliza dos proyectos Docker Compose en una VPS Ubuntu. Staging y producción mantienen redes, bases, volúmenes y secretos separados. El ingreso usa TLS y CI accede mediante un receptor restringido por ambiente y componente. Docker sustituye la propuesta histórica de servicios nativos en la VPS; no supone importar datos de otra instalación.

## 6.x Desarrollo

Las entidades expresan las transiciones de solicitudes, cotizaciones, órdenes, resultados e informes. La emisión conserva versión, origen y comprobación de integridad. El correo utiliza una bandeja transaccional con proveedor configurable. Las migraciones se separan de la identidad de aplicación: la API operativa no dispone de DDL.

Cada repositorio tiene `developer` para staging y `main` para producción. Los workflows fijan acciones por SHA, ejecutan controles bloqueantes y construyen imágenes del commit probado. El receptor comprueba sus etiquetas, serializa operaciones y verifica disponibilidad. La promoción a producción fue autorizada expresamente por el usuario.

## 6.x Pruebas

La estrategia distingue unitarias, integraciones PostgreSQL, contratos HTTP, frontend, operación de la VPS y aceptación manual. CI verde no demuestra una acción manual no realizada. El aislamiento HTTP se comprueba con perfiles desechables limpio y adverso, sin cambiar los secretos personales. Véase [evidencia T-006a](../evidencias/T-006a/2026-12-17-aislamiento-http.md).

Las evidencias anteriores están en [T-055f](../evidencias/T-055f/2026-12-17-primera-promocion.md) y [T-023](../evidencias/T-023/2026-12-16-plantillas-base-entornos.md). Los resultados finales deben tomarse del workflow y de las imágenes en ejecución, con el par exacto backend/frontend; los estados históricos PENDIENTE_DESPLIEGUE no describen por sí solos el estado actual.

## 6.x Resultados y límites

Existen dos ambientes con bases y documentos separados, CI/CD, migraciones, plantillas del producto, acceso HTTPS, cuentas/permisos, respaldo diario local y restauración aislada comprobable. Los manuales distinguen esos respaldos de la copia externa recurrente y del snapshot de la VPS.

SMTP real, configuración corporativa definitiva de correo/DNS, copia externa recurrente, snapshots, imágenes oficiales y escaneo manual del QR requieren evidencia específica. No se presentan como completos por existir código o instrucciones. La revisión del equipo y la incorporación final de este material al documento académico permanecen como aceptación editorial.
