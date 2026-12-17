# T-055e / GS-70 — Regresión, reversión y candidata

## Pareja funcional comprobada

`BE@c07aed3af931d9e9bc07fdd55e301814719115e1 + FE@888e9a1092d231237305b88807694d54cbd1dacc` desplegada en staging mediante sus workflows aprobados:

- [Backend, calidad y despliegue](https://github.com/assaylabcenaindev/Assaylab_Back/actions/runs/49989738545).
- [Frontend, calidad y despliegue](https://github.com/assaylabcenaindev/Assaylab_Front/actions/runs/49989811283).

Backend: 171 unitarias y 256 integraciones PostgreSQL; repetición HTTP adversa aprobada. Frontend: 417 pruebas y build/seguridad aprobados. Los perfiles locales limpio, contaminado y normal también aprobaron 171 + 256 sin omitidas.

## Recorrido real por HTTPS de staging

Ejecutado 2026-12-17, 06:20:52–06:21:09 UTC. Sesenta y dos peticiones comprobadas; todas con el estado esperado. Sin navegador ni aceptación visual. Cuentas de prueba existentes, sin crear usuarios ni cambiar claves.

| Área | Comprobación |
| --- | --- |
| Acceso y permisos | Los seis roles, /me, rechazo anónimo, Cliente sin administración, Analista sin precios y Auditor sin escritura. |
| Catálogo y configuración | Análisis y precio sintéticos, variante de captura directa publicada. |
| Comercial | Solicitud, validación y revisión; aprobación del cliente; cotización documentada y PDF; aprobación y pago administrativo sintético. |
| Técnico | OT automática, toma de trabajo, recepción de muestra, formulario, resultado guardado, versión obsoleta rechazada con 412, análisis completado y cierre a informe. |
| Documental y portal | Revisión del origen, vista previa compartida, emisión sin firma oficial y descarga por el cliente con hash coincidente. |
| QR | Decodificado del PDF; apunta al host de staging; verificador público 200, mismo hash y sin resultados privados. No se afirma escaneo desde un teléfono. |

El expediente y los textos de prueba indican PROTOTIPO — NO VÁLIDO PARA EMISIÓN. El PDF sintético tiene 42.533 bytes y SHA-256 `3934b5c677ba36c083fb116f6bb05740b7fe00974c93e11721d486ae913c1686`. Los artefactos crudos se conservan fuera de Git; no se publica el token del QR. No se envió correo externo. No se copiaron registros a producción.

El guion reutilizable está en `deploy/vps/regression-staging.mjs`. Recibe por stdin un objeto con URL HTTPS de staging y cuentas por código de rol; nunca imprime credenciales. Necesita un ambiente de pruebas con worker SMTP deshabilitado y cuentas autorizadas. Crea un expediente y catálogo sintéticos persistentes para auditoría, por lo que no se ejecuta sobre producción. Su reporte contiene rutas/estados y hashes, sin sesiones. Use Accept-Encoding identity para conservar ETag fuerte durante las comprobaciones de concurrencia.

## PR-OPS-04: reversión real

El control administrativo se instaló desde el commit publicado, como root y sin acceso de escritura de CI. `rollback.sh` fue probado en staging:

1. Huella de migraciones incorrecta: rechazó la operación con código 65, sin cambiar release.env.
2. Volvió a `BE@8b7bb8b73c8768e13614ffe2d54a03b8d15a69d8 + FE@64a8d981b5be300a4a83574b590da2b75e34e45f`, con respaldo previo y salud correcta.
3. Regresó a `BE@c07aed3af931d9e9bc07fdd55e301814719115e1 + FE@888e9a1092d231237305b88807694d54cbd1dacc`, saludable.
4. Conservó la huella de las 54 migraciones y los hashes completos de nueve tablas de negocio, antes/después de ambas operaciones. No restauró ni degradó datos.
5. Los identificadores e imágenes de los contenedores de producción permanecieron iguales.

Huella del historial usada por el guion: `db7cf327d1699f0ed06a44d7ec3ef8df3f56ffc402a99ccc3512678252ae78b6`. La comparación usa la lista de identificadores ordenados y terminados en salto de línea, no el JSON usado por otros informes; ambas representaciones cubren las mismas 54 migraciones.

## Registro de candidata

La etiqueta anotada `v1.0.0-rc.1` se publica en ambos repositorios sobre los extremos finales de esta entrega después de su CI/CD y comprobación de staging. El mensaje de ambas etiquetas debe identificar el mismo par BE+FE y esta evidencia. El cierre requiere verificar esas referencias remotas; la mera presencia de este documento no constituye una etiqueta ni una entrega aprobada. La promoción autorizada lleva esos extremos a main y ejecuta nuevamente calidad antes de producción.

La revisión del equipo, el escaneo físico del QR, SMTP real y la copia externa/snapshot permanecen en sus incidencias respectivas. El recorrido automatizado y la reversión no sustituyen esas aceptaciones.
