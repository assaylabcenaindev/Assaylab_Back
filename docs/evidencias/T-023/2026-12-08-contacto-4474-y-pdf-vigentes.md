# Contacto del 4474 y PDF vigentes con la plantilla actual

## Petición

Actualizar el PDF de la cotización **4474-00-FQ1** para que muestre el correo y
el teléfono indicados por el usuario, igual que la oferta de referencia, y
extender la actualización a los expedientes preparados con la plantilla vigente.
Sin emisión ni envío reales de correo, sin commit/push y conservando los
archivos históricos.

## Qué se actualizó

- **Datos del documento 4474:** el borrador V2 ya tenía el título, destinatario,
  trece líneas y los importes de la referencia (subtotal 186,00; IVA 15 %
  27,90; total 213,90). Se corrigieron únicamente correo y teléfono de contacto
  del documento con los valores indicados por el usuario; no se tocaron
  facturación, cliente, cuenta del portal ni el informe emitido.
- **Nueve PDF vigentes:** 4463-02-FQ2M2, 4471-00-FQ1, 4474-00-FQ1,
  4476-00-FQ2, 4479-00-FQ1M1, 4485-00-FQ1, 4486-00-FQ1M1,
  4491-00-FQ1M1-S01 y 4706-00-FQ1M1 se emitieron como versión 2 con la
  plantilla activa V5. Cada versión anterior conserva su PDF y queda como
  reemplazada; no se borró ni reescribió ningún archivo.
- **4722-00-FQ1M1 no se emitió:** su borrador mantiene el precio DetSA
  «por confirmar». Solo se generó una vista previa privada marcada como
  interna. No se inventó el importe ni se presentó como cotización final.
- **Ajuste de plantilla:** la columna «Método» de la tabla comercial gana
  ancho para que «Límite cuantificación» no se comprima, conservando
  numeración, composición, firma y sello. Afecta solo a documentos generados
  desde ahora; los PDF ya conservados no se regeneran.

Los documentos nuevos se generaron con la clave de idempotencia
`actualizacion-documental-sin-envio-20261208:<expediente>` y eventos de
auditoría `COTIZACION_DOCUMENTAL_ACTUALIZADA_SIN_ENVIO` y
`COTIZACION_REEMPLAZADA`. Ninguno se envió por correo; la bandeja de salida no
cambió.

## Verificación

- Los diez expedientes se inspeccionaron en solo lectura antes y después:
  nueve quedan con versión 2 emitida y PDF asociado; 4474 conserva V1
  reemplazada (262,20) y V2 emitida (213,90); 4722 sigue en borrador.
- Los 40 archivos originales se leyeron y verificaron por SHA-256 antes y
  después del cambio; los PDF de versiones 1 permanecen intactos.
- Los nueve PDF nuevos se cotejaron por texto y geometría: dos o tres páginas,
  sin marca de vista previa, con los importes y el contacto esperados en 4474.
  La página 1 del 4474 se rasterizó para revisión privada.
- Consultas protegidas (clientes, muestras, solicitudes, OT, resultados,
  informes, pagos, correo, portal, fórmulas, catálogo, líneas de cotización,
  plantillas y usuarios) conservaron su huella; la Solicitud 4474 no cambió
  porque está finalizada y su cierre no admite sincronización.
- 164 pruebas unitarias BE y 61 seleccionadas BE aprobadas (contrato OpenAPI,
  bandeja comercial y documentos/plantillas). El contrato OpenAPI
  versionado se regeneró y ahora coincide con el documento publicado;
  incluye `preciosPendientes` y las rutas de muestra de OT.
- Frontend: 370 pruebas aprobadas y build correcto. Backend: solución Debug y
  Release compiladas sin advertencias.
- API local reiniciada en Release con worker de correo y semillas apagados;
  `/health/ready` responde 200 y el OpenAPI publicado expone `bandeja`,
  `documentoId`, `preciosPendientes` y las rutas de muestra de OT.

## Límites y pendientes

- No se enviaron correos, no se ejecutó navegador automatizado y no se hizo
  commit ni push. El cambio de datos es local; **PENDIENTE_DESPLIEGUE**.
- La aceptación visual e institucional del 4474 y de los demás PDF corresponde
  al usuario.
- La suite HTTP PostgreSQL completa sigue bloqueada por la ausencia de
  Docker/Testcontainers.
- La copia de planificación del frontend no se modifica manualmente; se
  sincroniza al publicar.
