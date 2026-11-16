# T-050 - Características organolépticas en el formato 4474

Fecha: 2026-11-16.

## Corrección aplicada

- El bloque `INFORME` se presenta centrado y con una jerarquía mayor antes de la tabla organoléptica.
- La tabla `CARACTERÍSTICAS ORGANOLÉPTICAS` conserva dos columnas centradas: `PARÁMETROS` y `RESULTADO`.
- Los siete parámetros admitidos son Color, Olor, Sabor, Textura, Aspecto, Estado y Apariencia. Solo se imprimen los que tienen un resultado registrado; no se inventan valores para campos no reportados.
- Al actualizar un PDF anterior, la operación vuelve a consultar la muestra principal de la solicitud. Si la solicitud tiene características registradas, estas sustituyen el bloque vacío o antiguo del snapshot; si no las tiene, se conservan los complementos ingresados durante la revisión del informe.
- Cada PDF queda marcado con la versión de composición vigente. Abrir nuevamente un documento ya actualizado no crea otra versión ni otro evento de reemisión.

## Flujo de la interfaz

Se retiró el botón `Actualizar formato PDF`. Para Administración o Dirección Técnica, `Abrir PDF final` asegura primero el formato vigente: si el archivo es anterior crea una única versión inmutable nueva, conserva el original anulado para auditoría y abre la nueva; si ya está vigente, descarga el mismo archivo sin modificarlo. Los demás perfiles mantienen la descarga autorizada sin intentar reemitir.

## Comprobaciones locales

- `dotnet format AssayLab.sln --no-restore --verify-no-changes`: correcto.
- `dotnet build AssayLab.sln --no-restore`: correcto, sin errores ni advertencias.
- Pruebas unitarias backend: 96/96 correctas.
- Pruebas de integración PostgreSQL en CI: 133/133 correctas.
- Pruebas del generador PDF: 2/2 correctas.
- Frontend: seguridad y auditoría sin vulnerabilidades, compilación correcta y 225/225 pruebas correctas.
- PDF sintético con siete características renderizado a 144 dpi. Se revisaron sus cuatro páginas; no hay texto cortado ni superpuesto. La primera página muestra `INFORME`, la tabla organoléptica completa y el inicio de resultados; las demás conservan resultados, cierre, anexo, QR, pie y numeración.
- Extracción con `pypdf`: una tabla organoléptica y una aparición de cada etiqueta Color, Olor, Sabor, Textura, Aspecto, Estado y Apariencia.

El archivo revisado está en `tmp/pdfs/informe-4474-organolepticos-v3/informe-final.pdf`; contiene únicamente datos sintéticos. Docker Desktop no está activo en este equipo, por lo que la regresión PostgreSQL se ejecutó en el CI autorizado y quedó aprobada.

## Integración continua

- Backend, calidad completa: [ejecución 43951904178](https://github.com/JOURT1/Assaylab_Back/actions/runs/43951904178), correcta con compilación, formato, 96 pruebas unitarias y 133 de integración.
- Backend, gobierno: [ejecución 43951904216](https://github.com/JOURT1/Assaylab_Back/actions/runs/43951904216), correcta.
- Frontend, calidad completa: [ejecución 43950981807](https://github.com/JOURT1/Assaylab_Front/actions/runs/43950981807), correcta con 225 pruebas.

## Operación

No se sobrescriben binarios finales ya emitidos: eso invalidaría su SHA-256 y su QR. La actualización automática al abrir crea una versión nueva solo cuando el marcador de formato o la plantilla activa cambian. No existe un destino remoto autorizado; el despliegue continúa como `PENDIENTE_DESPLIEGUE`.

## Corrección v4: tabla obligatoria y rótulo alineado

La inspección de solo lectura de la orden de prueba confirmó que los siete campos organolépticos de su muestra y el arreglo del snapshot estaban vacíos; por eso la composición v3 ocultaba la tabla completa. La v4 conserva los valores reales cuando existen y, cuando no fueron registrados, imprime las siete filas estándar con `No consta`. No se deducen ni inventan características.

`CONDICIONES AMBIENTALES DE RECEPCIÓN EN EL LABORATORIO` se imprime como un rótulo de ancho completo alineado a la izquierda, con su valor en la misma línea. El marcador `4474-2026-11-16-organolepticos-v4` fuerza que un PDF v3 se regenere una sola vez al abrirlo.

Comprobaciones locales de la v4:

- Compilación Release correcta, sin errores ni advertencias.
- Formato correcto y 96/96 pruebas unitarias aprobadas.
- 2/2 pruebas del generador PDF aprobadas, incluido el caso sin datos organolépticos.
- Render de cuatro páginas a 144 dpi revisado sin cortes ni superposiciones.
- Extracción de texto: una tabla, una aparición de cada parámetro estándar y siete resultados `No consta` dentro de la tabla vacía.

Los artefactos sintéticos revisados están en `tmp/pdfs/informe-4474-organolepticos-v4/`.

CI de la corrección v4: [calidad backend 43968859177](https://github.com/JOURT1/Assaylab_Back/actions/runs/43968859177) y [gobierno 43968859267](https://github.com/JOURT1/Assaylab_Back/actions/runs/43968859267), ambas correctas. La calidad ejecutó compilación, formato, 96 pruebas unitarias y 133 pruebas de integración PostgreSQL.
