# PDF históricos en la aplicación local

Se verificó la ruta usada por la aplicación en el puerto 460 con la API actualizada en el puerto 5587. La compilación anterior servía una API que carecía del endpoint de generación de históricos y provocaba la respuesta 404.

Se inició la API compilada desde las fuentes actuales y el frontend en el puerto 460 con el proxy configurado en el repositorio. El script de inicio de la API compila al arrancar para incorporar los cambios locales.

Se solicitaron los diez históricos a través del proxy del frontend. Todos los endpoints de PDF final devolvieron HTTP 200 y archivos generados distintos de los documentos de referencia. Se extrajo el texto de los diez PDF y se cotejaron las 89 filas con los parámetros y valores registrados. La etiqueta de archivo histórico se conserva. La bandeja devolvió diez finales y un informe en revisión.

Se comprobó que el histórico cuyo contacto fue corregido usa el correo documental indicado por el responsable. Los datos personales de contacto quedan fuera de esta evidencia.

La validación cubre compilación backend, servicio HTTP, generación documental y cotejo de datos. La revisión visual de la interfaz queda a cargo del usuario. Cambios locales pendientes de publicación y despliegue remoto.

## Firma y sello en el PDF final histórico

Al reconstruir un PDF desde **Todos los informes finales**, la aplicación recupera la firma y el sello registrados en el expediente, verifica la integridad de ambos archivos y los incorpora junto al logo. La firma del `4706-00-FQ1M1` corresponde a Vivien. Los otros nueve expedientes tienen registrada la de Alexandra. El retiro de una imagen de Plantillas institucionales conserva su uso en los expedientes que ya la seleccionaron.

En la API candidata local se verificaron por HTTP los diez PDF y las 89 filas. Las imágenes incrustadas coincidieron con el logo, el sello y la firma esperada en cada expediente. La compilación Release y las 172 pruebas unitarias aprobaron. Frontend de referencia `2f94d34fdd1d21de6ac9cc56077eed8e47b7a931`.
