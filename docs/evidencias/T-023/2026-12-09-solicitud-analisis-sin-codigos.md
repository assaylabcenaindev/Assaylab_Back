# Solicitud: análisis solicitados por muestra

Petición: antes de cada tabla de análisis se muestra **Análisis solicitados por muestra**. La tabla contiene únicamente el nombre del análisis solicitado; no imprime el código del catálogo.

El cambio pertenece al generador común de Solicitud, por lo que aplica a todas las muestras y solicitudes. La captura de origen documental de Solicitud pasa a formato 2. El formato 1 se conserva para reproducir y verificar las revisiones históricas sin alterar su hash. Al consultar una solicitud anterior se registra una revisión actual con el formato nuevo; no se almacenan bytes PDF en la base de datos.

## Verificación local

- Dos pruebas del generador: documento determinista con dos muestras, nombres completos y reproducción del formato histórico; rechazo de plantilla incompatible e imágenes inválidas.
- Renderizado e inspección del ejemplo sintético: dos tablas, título visible y una sola columna de nombres.
- Diez solicitudes reales consultadas por HTTP dos veces: diez PDF actuales, 16 páginas y diez tablas por muestra, sin columna Código. Las lecturas repetidas producen los mismos bytes.
- Se conservan diez revisiones R1 y se crean diez R2 actuales. Las 29 cotizaciones, diez órdenes de trabajo y 61 versiones de informe mantienen el número de su solicitud. El expediente corregido usa 4474-00-FQ1; no quedan respuestas de cliente vigentes en las cotizaciones históricas cargadas.
- Compilación Release: cero errores y advertencias. 171 pruebas unitarias backend y 411 pruebas frontend aprobadas; compilación Angular, control preventivo de seguridad y auditoría de producción aprobados.
- Pruebas de gobierno: 28 backend y seis frontend aprobadas.

Se ejecutó la suite PostgreSQL completa como diagnóstico: 229 casos pasaron y 18 detectaron precondiciones de fixtures anteriores al contrato vigente. Se corrigieron método obligatorio, versiones por variante, documentos completos para emitir, serialización de enums, revocación de sesión, numeración compartida y protección de fuentes documentales. Las selecciones de corrección y el recorrido completo del portal/informe pasan. La suite completa del commit publicado se verificará en CI; no se presenta el diagnóstico inicial como una suite aprobada.

Los PDF de expedientes contienen información privada y permanecen fuera de Git. Esta evidencia no incluye contactos, credenciales ni capturas de clientes. La publicación y los resultados de CI del par de commits se registran por separado. **PENDIENTE_DESPLIEGUE**: la operación comprobada es local; no existe destino remoto autorizado en esta entrega.
