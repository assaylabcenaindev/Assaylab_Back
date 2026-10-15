# ADR-0001 — Motor PDF y plantillas de cotización

- Estado: aceptada para el prototipo técnico
- Fecha: 2026-10-15
- Tarea: T-023 / Jira GS-59
- Decisiones relacionadas: D-13 y D-23

## Contexto

AssayLab debe emitir cotizaciones PDF, conservar exactamente el archivo entregado y permitir cambiar el formato sin alterar documentos históricos. El formato oficial del laboratorio todavía no está disponible, por lo que esta decisión cubre un prototipo explícitamente identificado como no válido para emisión real.

## Decisión

Se adopta QuestPDF `2026.9.1` dentro del monolito .NET. La plantilla no contiene código ni HTML arbitrario: se guarda como una versión inmutable de configuración JSON con campos controlados (`organizacion`, `titulo`, `aviso`, `colorPrimario`, `piePagina`). Solo el indicador `activa` puede cambiar.

Al emitir una cotización:

1. la API toma la plantilla activa y el snapshot comercial ya persistido;
2. genera un PDF A4 con la fuente Lato incluida por la biblioteca, sin depender de fuentes del sistema;
3. guarda el binario en un volumen privado fuera del repositorio y registra metadatos, propietario, plantilla, tamaño y SHA-256 en PostgreSQL;
4. asocia el documento a la cotización dentro de la misma transacción de negocio;
5. verifica tamaño y SHA-256 antes de cada descarga y bloquea con `409` una copia ausente, ilegible o alterada.

Los nombres físicos incluyen un UUID para evitar que una recuperación posterior sobrescriba un archivo creado por otra operación. Una caída abrupta entre la escritura del volumen y el commit puede dejar un archivo no referenciado; la limpieza reconciliada del volumen se incorporará al trabajo operativo de respaldo/despliegue, sin eliminar nunca archivos referenciados.

## Alternativas evaluadas

| Alternativa | Ventajas | Costos o riesgos | Resultado |
|---|---|---|---|
| HTML + navegador headless | Alta fidelidad CSS y diseñadores familiarizados con HTML | Runtime de navegador, imagen mayor, superficie operativa adicional y plantillas arbitrarias difíciles de proteger | Descartada para este incremento |
| PDFsharp | Licencia permisiva y control de bajo nivel | Más trabajo de maquetación, fuentes y paginación | Reserva técnica |
| QuestPDF + configuración estructurada | API .NET directa, paginación determinista, sin proceso externo y validación previa de campos | La administración modifica campos definidos, no un diseñador libre | Elegida |

## Licencia y despliegue

El código declara la licencia Community para este proyecto académico. Antes de cualquier explotación comercial se debe volver a comprobar la elegibilidad y los términos vigentes de QuestPDF. La medición del tamaño de imagen y memoria queda para T-055a, cuando exista el contenedor de despliegue.

## Consecuencias

- Los PDF emitidos son archivos inmutables; cambiar la plantilla solo afecta emisiones nuevas.
- PostgreSQL conserva metadatos y trazabilidad, pero no el binario.
- La ruta de almacenamiento debe ser absoluta, privada, persistente y externa al checkout.
- ADMIN y DIRECCION_TECNICA pueden versionar/activar plantillas mediante `PLANTILLAS_GESTIONAR`; la descarga interna exige `COTIZACION_EMITIR`.
- El acceso de CLIENTE se implementará mediante el portal autorizado en T-021; no se amplía aquí.
- La aprobación visual del formato real sigue pendiente de la empresa y se reemplazará mediante una nueva versión, sin reescribir históricos.
