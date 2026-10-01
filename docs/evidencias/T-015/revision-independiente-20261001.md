# Revisión independiente de T-015

**Fecha:** 2026-10-01 · **Alcance revisado:** `feat/T-015-calculo-cotizacion@7ba3224` en checkout limpio · **Dictamen:** APROBADO.

## Verificaciones

| Control | Resultado |
|---|---|
| Aislamiento | Solo 4 archivos de dominio de cotizaciones y 1 de pruebas; sin persistencia, EF, HTTP ni migraciones. |
| Precisión | Solo `decimal`; redondeo explícito a dos decimales con `MidpointRounding.AwayFromZero`. |
| Reglas | Líneas, descuento, impuesto porcentual sobre base descontada y total inmutable. |
| Validaciones | Rechaza lista nula/vacía, cantidad no positiva, precio negativo, descuento inválido e impuesto fuera de 0 a 100. |
| Pruebas | Propiedad `total = subtotal - descuento + impuesto`, redondeo y errores cubiertos. |
| Calidad | Formato correcto, compilación Release sin advertencias/errores y 26/26 pruebas: 17 unitarias y 9 PostgreSQL. |

La integración `developer@e606c4b` fue verificada posteriormente. No se adoptan importes tributarios reales: impuesto por defecto cero hasta la decisión D-06.
