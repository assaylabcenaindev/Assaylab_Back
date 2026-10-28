# Recorrido de una OT sintética en Supabase — 2026-10-28

Par de código observado: `BE@ead8eab` y `FE@3ce0be6` en `developer`. API local con `/health/ready` HTTP 200; SPA local en `127.0.0.1:4600`. La comprobación se hizo mediante la interfaz autenticada, con persistencia en el PostgreSQL de Supabase. No se usó Docker en este recorrido.

| Paso | Resultado observado |
| --- | --- |
| Proceso | `2026-00001`, cliente sintético `Cliente 2 AssayLab - DEMOSTRACIÓN`, cotización V1 `Aprobada`. |
| Pago | Se registró manualmente como demostración con referencia `DEMO-SIN-TRANSACCION` y observación que niega pago real; el proceso pasó a `Pagada`. |
| Orden | Apareció una sola OT `2026-00001` en `Pendiente`, con HUMEDAD y SODIO. |
| Asignación | ADMIN tomó la OT para esta comprobación. No se suplantó ni probó una cuenta de analista. |
| HUMEDAD | Datos sintéticos: caja `30 g`, muestra `2 g`, caja con residuo `31.6 g`; fórmula V1 produjo `20.00 g/100 g`; se completó. |
| SODIO | Dato sintético: NaCl `0.05 g/100 g`; fórmula V1 produjo `19.67 mg/100 g`; se completó. |
| Cierre técnico | Bandeja 50 % → 100 %; `2 de 2` completos; `Enviar a informe` pasó la OT a `Enviada a informe`. |
| Documento | `Preparar vista previa` generó V1 y estado `En revisión` en el módulo de informes. |

La vista previa PDF ahora se muestra en un diálogo dentro del módulo, sin depender de una ventana emergente. Se comprobó en el navegador autenticado que `Abrir vista previa` muestra el diálogo con un visor PDF y que `Cerrar vista previa` lo retira. El visor nativo del navegador integrado no expuso el contenido de la página PDF a la captura automatizada; por ello esta comprobación valida la apertura del visor, no la fidelidad visual del formato institucional. El frontend compiló, pasó el control preventivo de seguridad y 132 pruebas en Chrome Headless.

**Límites:** Las mediciones son inventadas para una muestra de práctica, no resultados del laboratorio. Los diez PDF históricos son originales externos separados de esta OT. La vista previa no fue aprobada por el laboratorio ni contrastada visualmente con las diez variantes. No se completaron datos de recepción sin fuente, ni se registró firma, autorización, emisión final o entrega de correo. El recorrido con dos o tres cuentas reales de analista sigue pendiente y no debe inferirse de la asignación de ADMIN.
