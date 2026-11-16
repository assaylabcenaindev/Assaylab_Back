# Carga rápida y paginación de AssayLab

## Cambios

- Auditoría devuelve 20 eventos ligeros, con orden descendente por fecha e ID y navegación por cursor. El resumen se solicita después de recibir las filas. Las opciones avanzadas y los cambios antes/después se consultan al abrir sus controles. Los filtros y la exportación comparten la consulta en PostgreSQL. El límite vigente del CSV es de 50.000 eventos.
- Órdenes consulta la bandeja visible y muestra la cabecera del resumen mientras llegan hasta 20 análisis. El refresco conserva la página y la variante elegida y actualiza responsables. El detalle agrupa las consultas de identidad y versiones. La validación de acceso consulta usuario y roles vigentes en una sola lectura.
- Fórmulas busca en el servidor y devuelve 20 análisis con resumen. La selección carga variantes, historial paginado y la definición elegida. El selector de dependencias busca en todo el catálogo.
- Catálogo, usuarios, informes internos y portal usan lecturas paginadas. Los roles de usuarios se consultan en lote. Solicitudes y cotizaciones conservan sus rutas paginadas y cancelan lecturas reemplazadas. Se mantienen los contratos anteriores.

## Auditoría

El interceptor cubre solicitudes, muestras, pagos, cotizaciones, órdenes, resultados, revisiones e informes. Se amplió la captura a catálogo, precios, configuración de fórmulas y lectura de notificaciones. El SQL directo de numeración registra el cambio en la misma transacción. Las demás sentencias directas identificadas en la API son lecturas con bloqueo o adquisición de bloqueos de concurrencia. Identidad y correo usan registro explícito, incluido envío, reintento y fallo definitivo. Se excluyen credenciales y contenido protegido. Los campos históricos ausentes se muestran como «Sin información registrada».

## Mediciones

HTTP autenticado mediante el proxy local con Supabase. El p95 corresponde a 20 peticiones por ruta, en tandas de cuatro, después de la primera respuesta.

| Lectura | p95 | Primera respuesta observada | Filas |
| --- | ---: | ---: | ---: |
| Auditoría | 2.061 ms | 237 ms | 20 |
| Fórmulas configuradas | 388 ms | 217 ms | 20 |
| Bandeja Mis análisis | 1.123 ms | 3.302 ms en frío | 1 |
| Detalle de orden 2026-00001 | 1.659 ms | 1.385 ms | 12 |
| Informes finales internos | 702 ms | 436 ms | 0 |

- En frío, Auditoría llegó a 2.673 ms, con 1.980 ms de apertura de conexión. En caliente, una respuesta de 237 ms midió 91 ms de autorización, 0,01 ms de apertura y 180 ms de comandos SQL. El SQL incluye la consulta de autorización. El encabezado Server-Timing, disponible en desarrollo, informa estos tiempos y el tiempo de API antes de enviar cabeceras. La apertura reúne adquisición y establecimiento de conexión según Npgsql.
- Fórmulas pasó de 126.427 bytes para el listado anterior a 4.818 bytes en la primera página. La segunda devolvió los otros 16 análisis configurados. Se verificaron la búsqueda de sodio, sus variantes, historial y definición.
- Auditoría devolvió 20 eventos distintos en la página siguiente. Se verificaron los filtros por usuario y orden, el detalle y la denegación HTTP 403 desde una cuenta cliente.
- Se revisaron los índices existentes en Auditoría y Fórmulas. En tablas temporales de Supabase, con transacción revertida, se midió SQL equivalente sobre 100.000 eventos y 2.000 análisis. La primera página tardó 0,096 ms, el cursor 0,094 ms, el resumen 59,635 ms y la búsqueda de fórmulas 4,204 ms. La concurrencia HTTP se midió con los datos reales existentes. Se conserva la configuración del pool y no se requirieron migraciones.
- Compilaciones de frontend y backend, 217 pruebas frontend, 95 unitarias backend y 21 comprobaciones de contrato, cancelación y seguimiento. Las pruebas que dependen de Testcontainers quedan pendientes en un entorno de integración. La verificación visual y la medición hasta pintar la primera fila quedan manuales.

## Prueba manual

1. En Auditoría, abrir la lista, avanzar y volver, filtrar por número de orden y abrir **Ver cambios**.
2. Con la cuenta analista, abrir **Mis análisis → Ver orden** en la orden 2026-00001. Se esperan 12 análisis.
3. En Fórmulas, abrir **Editar fórmulas**, avanzar a la segunda página, buscar SODIO y revisar una variante y su historial. En el asistente de creación, buscar una dependencia por nombre o código.

Entrega local con Supabase y servicios en los puertos 460 y 5587.
