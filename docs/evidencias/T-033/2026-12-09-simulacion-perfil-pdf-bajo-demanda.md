# Simulación comparada, perfil de cliente y PDF desde datos — 2026-12-09

Trabajo local solicitado expresamente sin commit ni push. Bases BE `b27034f` + FE `8df26a2`, ambos con cambios locales. No hay despliegue remoto: **PENDIENTE_DESPLIEGUE**.

## Prueba final de fórmulas

El paso 5 solicita únicamente el resultado esperado y los datos de entrada de cada prueba. Nombre del caso y tolerancia desaparecen de la interfaz. Todos los casos se simulan por API; se muestran resultado calculado, esperado y diferencia absoluta, calculada con decimal en backend. Un cambio mientras responde la simulación invalida su resultado y obliga a repetirla.

La confirmación enumera las diferencias antes de crear fórmula o versión. El servidor vuelve a calcular los casos: conserva esperado, calculado y aceptación expresa. Una discrepancia no aceptada se rechaza. La aceptación no amplía una tolerancia: la verificación posterior debe reproducir exactamente el calculado guardado. Se preserva compatibilidad de los casos antiguos con su definición histórica.

En lectura, los cinco pasos y los valores de prueba continúan deshabilitados. El botón Iniciar simulación está fuera del fieldset deshabilitado y permite reproducir todas las pruebas sin guardar cambios. El resultado esperado original permanece visible; los casos nuevos también muestran su resultado calculado guardado y aceptación.

## Perfil del portal

Se comprobó la ruta existente `/portal/perfil` y el endpoint compartido `/api/v1/auth/perfil`: nombre, correo y contraseña actualizan el mismo usuario que administra Usuarios, sin crear otra identidad ni reasignar el portal. Contraseña actual obligatoria; correo único; cambio de correo/contraseña revoca sesiones anteriores y exige reingreso. Históricos conservan sus datos originales.

Prueba sobre PostgreSQL configurado con un cliente sintético dentro de una transacción: cambio de los tres datos, mismo Id y portal, correo antiguo sin acceso, contraseña anterior rechazada, SecurityStamp cambiado. Se revirtió la transacción y se verificó que no quedó ese usuario.

## PDF generados bajo demanda

Los PDF generados ya no se escriben en almacenamiento. `ArchivoDocumento` registra datos documentales inmutables, versión de origen y referencia/huella de la plantilla histórica. Los logos de la plantilla no se duplican en cada origen. Cotizaciones y OT capturan valores sin navegaciones EF; informes capturan snapshot y opciones de presentación, incluidas imágenes cuando corresponde. Logos, fotos, firmas y sellos siguen permitidos como imágenes.

El mismo lector reconstruye descargas internas, portal y adjuntos del correo. Antes de devolverlos comprueba huellas del origen y plantilla, tamaño y SHA256 de los bytes reconstruidos. Las fechas técnicas del PDF proceden del documento y permiten reconstrucción determinista; la versión 1 del renderizado debe mantenerse compatible cuando se cambie el generador. Las nuevas plantillas se versionan, no se reescriben.

Los documentos de referencia subidos por el usuario tienen una vía de lectura compatible: no se reinterpretan como PDF generados. No había documentos de esa categoría en el inventario migrado. El proveedor local de correo puede producir archivos EML como simulación de entrega; no se confunden con almacenamiento de documentos PDF.

Migración aplicada a 80 registros: 10 cotizaciones, 10 OT, 60 vistas previas, ningún informe final emitido. Se prepararon copias temporales de originales y metadatos en `tmp/pdf-demanda/respaldo`, fuera del seguimiento Git. Para conservar los datos anteriores se recuperó la terminología impresa y estado inicial de las OT y de una cotización cuyo registro operativo había sido corregido después. La reconstrucción usa el formato disponible de su plantilla; hay diferencias de presentación respecto de algunos documentos antiguos, sin reescribir los snapshots. Se corrigió el formateo que convertía años y lotes en números con separadores de miles.

Se comprobaron 2.215 campos de los 80 documentos preparados sin diferencias con sus datos de origen. Tras registrar los orígenes y las nuevas huellas de renderizado se retiraron 80 PDF del almacenamiento activo: 6.772.408 bytes físicos originales frente a 587.371 bytes JSON de origen. Quedan 80/80 documentos con origen y 0 PDF físicos activos de esos registros. El respaldo temporal se conserva para reversión; no forma parte del almacenamiento operativo. No había correos pendientes/reintento que exigieran actualizar referencias de adjuntos.

## Verificación

- Backend Release: compilación correcta, 0 avisos/errores.
- 169 pruebas unitarias del backend aprobadas.
- 40 pruebas seleccionadas de contratos OpenAPI, documentos y perfil aprobadas; contrato actualizado.
- 29 pruebas frontend de Fórmulas y Mi perfil aprobadas.
- Frontend producción: compilación correcta. Se retiraron estilos de componentes ya eliminados; sin aviso de presupuesto CSS.
- Control preventivo de seguridad frontend y `git diff --check` correctos.
- Descargas HTTP de los 80 documentos a través de puerto 460 hacia API: 80 PDF válidos, todos con SHA256 coincidente, sin PDF en almacenamiento activo.
- Simulación HTTP: coincidencia exacta y diferencia correctas, sin persistir pruebas.
- API local en `http://127.0.0.1:5587`, frontend en `http://127.0.0.1:460`, ambos HTTP 200.

No se ejecutó revisión visual de navegador. Docker no estaba activo, por lo que no se ejecutó la batería completa basada en Testcontainers; las verificaciones PostgreSQL indicadas se hicieron con la conexión configurada y reversión del usuario sintético. No se enviaron correos, no se emitieron informes ni se hicieron commit/push.
