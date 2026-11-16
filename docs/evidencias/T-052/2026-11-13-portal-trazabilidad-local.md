# T-052 — Seguimiento del cliente y verificación pública (solo local)

Fecha: 2026-11-13. Jira: GS-44/GS-45. Base publicada: BE@1aad8163b20bc63e3702a841318ee288bdbdccf7 + FE@fa7c2cd1fdf8b958e32dd4330492959264be4e80, ambas ramas developer. Esta entrega y la tabla de cotización previa son cambios locales sin confirmar; no representan esos SHA publicados.

## Comportamiento comprobado

- Tarjetas de procesos por muestra/servicio y orden, filtros y páginas de veinte en la interfaz. Un solo proceso aprovecha todo el ancho. Resumen con acciones pendientes e informes finales listos.
- Pipeline Solicitud → Cotización → Pago → Análisis → Informe. Revisión/correcciones de solicitud, aprobación/recotización/rechazo de cotización, pago pendiente/confirmado y revisión/corrección/emisión del informe. El responsable del siguiente paso se identifica como Cliente o Laboratorio.
- Análisis por empezar si nadie toma la orden; en preparación cuando se toma sin reservar análisis; en ejecución cuando hay reservas/mediciones/completados; porcentaje = completados / total, redondeado. No se exponen fórmulas, mediciones ni valores de resultados parciales en este agregado. 100 % de análisis no marca por sí solo el proceso como finalizado.
- Actualización periódica cada veinte segundos y manual; lecturas cancelables con espera limitada. Se conserva el último contenido ante un fallo de actualización. El detalle evita refrescar automáticamente mientras se escriben comentarios o se realiza una operación.
- La vista previa se puede descargar únicamente por su propietario, en la última versión en revisión y después de que el laboratorio la comparta expresamente. Las observaciones del cliente exigen texto y confirmación; reabren la revisión, notifican a ADMIN/DIRECCION_TECNICA y conservan revisión, motivo, usuario y auditoría. La bandeja interna de informes muestra el texto de la observación para que el laboratorio conozca qué debe corregir. Repetir la misma observación ya registrada no duplica la corrección. Las correcciones posteriores a una emisión final deben gestionarse mediante nueva versión por el laboratorio.
- Consulta pública de autenticidad sin login: número del informe/orden, cliente, versión, emisión y SHA-256; no devuelve correo, dirección, resultados ni PDF. Un token inválido/anulado no devuelve un informe vigente. El propietario conserva la descarga privada existente con hash y auditoría.
- El visitante puede comparar su PDF con la huella registrada. El cálculo se hace en su navegador: no se sube el archivo. Un QR copiado por sí solo no prueba que el archivo sea original; la comparación detecta cualquier cambio de bytes. No se presenta como firma digital PKI.
- Para futuras emisiones, el QR ocupa el pie de todas las páginas, incluidos anexos. Las vistas previas no contienen QR de autenticidad; los PDF emitidos almacenados no se modifican. La ruta QR antigua redirige al nuevo verificador público.

## Validación

1. Backend Release y frontend build aprobados. Formato dotnet aprobado. Control preventivo de seguridad frontend aprobado. `git diff --check` sin errores.
2. 95 pruebas unitarias backend aprobadas. Otras 19 pruebas aprobadas: siete de resolución de seguimiento, diez de contrato OpenAPI y dos de generación PDF. El contrato versionado incorpora las nuevas rutas/DTO y conserva los filtros de cotización del cambio local anterior.
3. 213 pruebas frontend aprobadas, incluidas progreso al 100 % sin emisión, verificación inválida, comparación PDF original/alterado y confirmación de observaciones de vista previa frente a la protección del informe final, más su presentación en la bandeja interna.
4. Lectura real autenticada de la cuenta propietaria, usando credencial efímera interna sin imprimirla ni persistirla: listado y detalle por el puerto 460 devolvieron HTTP 200, cinco etapas, `EnEjecucion`, total 12, completados 11, en curso 1 y porcentaje 92. Consulta de una orden inexistente: HTTP 404. Token público inválido, sin sesión: HTTP 404. No se completan análisis, emiten informes ni envían correos para estas comprobaciones.
5. Frontend `/`, API `/health/ready` y página `/verificar-informe/prueba`: HTTP 200. API local en 5587 y proxy frontend en 460, con la configuración Development del proyecto API.
6. PDF de prueba final y vista previa de tres páginas: texto extraído confirma una etiqueta «Verificar informe» por página final y ninguna en la vista previa, con numeración correcta. Renderizadas y revisadas visualmente la primera página, continuación, anexo y vista previa del anexo: pie, QR, tablas y márgenes sin solapamientos. La fixture usa imágenes sintéticas QR como sustitutos de firma/sello; esas imágenes de prueba adicionales del cuerpo no son QR extra del pie ni documentos reales emitidos.

## Límites y publicación

La regresión PostgreSQL del flujo de portal se amplió y compiló, pero la suite de integración con base aislada queda para el próximo CI autorizado. No se ejecuta Docker local. Las nuevas escrituras de observaciones y la emisión final se verifican estructuralmente y con las pruebas indicadas, sin alterar el proceso real para ensayar esas operaciones. No se afirma una nueva emisión real ni un escaneo físico del QR.

La revisión visual interactiva del portal corresponde al usuario; no se usa Playwright, Computer Use ni automatización de navegador. Los PDF sí se renderizan localmente para revisar el documento. Los artefactos intermedios y logs permanecen ignorados en output/private-portal y output/private-carga-orden.

La URL QR local es http://127.0.0.1:460/verificar-informe; solo es accesible desde esta computadora. En la VPS se debe configurar Informes:QrBaseUrl con la URL pública HTTPS del dominio antes de emitir documentos externos. El QR de documentos ya emitidos no se reemplaza silenciosamente.

Sin migraciones, commit, push ni deploy por instrucción expresa vigente. No se toca main. La reserva es local y la copia generada de planificación frontend permanece en el último commit publicado: se regenerará cuando se autorice publicar, porque la herramienta copia desde commits. El despliegue remoto sigue PENDIENTE_DESPLIEGUE.
