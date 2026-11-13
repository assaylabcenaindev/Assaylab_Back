# Flujo operativo: solicitud, cotización, orden e informe

Estado: decisión provisional de implementación mientras el laboratorio completa `Validacion Flujo Assaylab.docx`.

## Regla principal

La solicitud no se reemplaza por documentos aislados. Es el registro trazable del proceso y se completa por etapas. La cotización, la orden de trabajo y el informe son documentos versionados vinculados a esa solicitud.

## Etapas y responsables

| Etapa | Responsable | Datos que registra | Datos automáticos |
|---|---|---|---|
| Solicitud inicial | Secretaría | Cliente/facturación, destinatario del informe, datos declarados de cada muestra y análisis solicitados por muestra | Número único y fecha de creación |
| Revisión de alcance | Cliente | Aprobación, corrección o rechazo y comentario | Número de revisión, fecha y trazabilidad |
| Cotización | Secretaría | Descuento, impuesto, vigencia y observaciones comerciales | Líneas desde los análisis aprobados, cantidad según muestras, precios vigentes y totales |
| Pago y recepción | Secretaría | Pago, fecha/condición/temperatura de recepción, contenido encontrado y envase real | Creación de la orden; la fecha de recepción puede tomar el día actual al confirmarla |
| Ejecución | Analista | Variante de fórmula cuando existen varias, datos de ensayo, método/referencia si corresponde y organolépticos | Inicio del período en el primer registro; fin cuando se completa toda la orden |
| Revisión y emisión | Dirección Técnica | Notas, comentarios, referencias, equivalencias corregibles, anexos, firma y sello | Número del informe, fecha de emisión, resultados, datos de muestra, QR y estado final |

## Análisis por muestra

- Cada muestra conserva su propia lista de análisis.
- La solicitud solo ofrece análisis activos con una configuración de resultado utilizable.
- La cotización agrupa el mismo análisis y usa como cantidad el número de muestras que lo requieren.
- La orden crea únicamente los pares `muestra + análisis` aprobados.
- En la orden, una sola variante activa se asigna directamente; si existen varias, el analista debe escoger antes de registrar el resultado.
- Una variante de resultado directo define solo la unidad; el valor lo introduce el analista en cada orden y queda congelado junto con la versión, usuario y fecha. No reutiliza el valor de otra muestra ni de otro informe.

## Caso de referencia 4474-00-FQ1

Datos iniciales que sí puede registrar Secretaría:

- Cliente: `Stephany Aguirre Freire`.
- Dirección: `Conocoto-Quito`.
- Correo solicitado para esta nueva ejecución: `justingomezcoello@gmail.com`.
- Muestra/matriz: `Azúcar y derivados`.
- Descripción: `Panela molida CANAPÉ`.
- Lote: `020612`.
- Elaboración: `06-02-2026`.
- Vencimiento: `06-02-2027`.
- Toma: fecha y lugar no constan; muestra tomada por el cliente.
- Contenido declarado: `4 unidades de 100 g c/u`.
- Envase: `Funda plástica`.
- Análisis: Humedad, Grasa total, Cenizas, Proteína, Fibra, Carbohidratos totales, Sodio, Azúcares totales, Colesterol, Ácidos grasos saturados, Arsénico y Plomo.

Datos que no deben inventarse al crear el borrador:

- Cédula/RUC del cliente.
- Teléfono y celular si no fueron entregados.
- Fecha real de recepción, contenido encontrado y condiciones observadas.
- Resultados, método aplicado, período real de ensayo, comentarios técnicos y anexos.

El PDF de referencia no contiene una identificación de 10 a 13 dígitos. Por esa razón, el borrador real solo debe persistirse cuando Secretaría confirme la cédula/RUC o seleccione un cliente ya registrado. No se debe generar una identificación ficticia.

## Correspondencia con el informe final

El generador toma automáticamente cliente, dirección, matriz/muestra, descripción, lote, elaboración, vencimiento, toma, recepción, período, temperatura, contenido declarado/encontrado, envase, organolépticos y resultados. Los campos sin dato de toma se presentan como `No consta`; el responsable de toma se presenta como `N/A` cuando la muestra fue tomada por el cliente. Dirección Técnica conserva la edición final de notas, comentarios, equivalencias y anexos antes de autorizar.

El anexo nutricional del informe 4474 puede registrarse con los anexos estructurados del informe. No se calcula automáticamente hasta que el laboratorio confirme por escrito la regla de porción, redondeo y valores diarios.

## Pendiente de confirmación del laboratorio

- Campos obligatorios por tipo de muestra.
- Actor exacto que confirma cada dato de recepción.
- Normas, métodos y referencias oficiales por análisis.
- Regla institucional para equivalencias y tabla nutricional.
- Formato definitivo de numeración del informe frente al número de solicitud/orden.
