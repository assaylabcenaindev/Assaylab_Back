# Evidencia T-032 — Registro dinámico de resultados

## Ampliación y cierre del 2026-11-13

En Fibra Cruda, cuando las dos pesadas del residuo son iguales, el cálculo da `0,00 %` y la API permite completar ese análisis sin inventar valores de Humedad o Grasa que todavía no estén terminados. La condición solo aplica a ese cero comprobable; el resto de cálculos mantiene sus dependencias obligatorias. La interfaz aclara el caso y presenta un solo error si la operación falla.

Código en `developer`: backend `c46b9e6`, contrato y pruebas `389e2d8`, frontend `d340e34`. [Calidad backend 43437192537](https://github.com/JOURT1/Assaylab_Back/actions/runs/43437192537): 94 unitarias y 103 integraciones aprobadas, formato, Release y artefacto de API. [Calidad frontend 43374917656](https://github.com/JOURT1/Assaylab_Front/actions/runs/43374917656): build, seguridad y 194 pruebas aprobadas. La API y la interfaz locales respondieron HTTP 200. No se ejecutó revisión visual automatizada. Despliegue remoto `PENDIENTE_DESPLIEGUE` hasta disponer de VPS/staging configurado.

## Resultado

Se completó la captura persistente de resultados por análisis de una orden de trabajo, con formulario dinámico, cálculo exclusivo en servidor, control de concurrencia, auditoría por campo y actualización del avance de la orden.

Par funcional final publicado en `developer`: `BE@fb29e6a1e032a8cd2ff4bdb2644f19d38d82fd34 + FE@88cae30e0e48381a2fbd18001964c9b750ba043a`.

## Implementación

- `GET /api/v1/ot/{ordenId}/analisis/{otAnalisisId}/formulario` reconstruye el formulario desde la definición persistida del análisis.
- `PUT /api/v1/resultados/{id}` guarda borradores y exige `If-Match`; un conflicto devuelve `412` sin sobrescribir cambios ajenos.
- `POST /api/v1/ot/{ordenId}/analisis/{otAnalisisId}/completar` valida campos obligatorios, calcula en servidor y completa el análisis.
- Los resultados conservan la versión de fórmula aplicada; los cambios posteriores de catálogo no reescriben históricos.
- Solo analistas asignados y cuentas con `RESULTADO_REGISTRAR` pueden editar.
- Cada cambio de resultado y campo queda en auditoría con usuario, valor anterior y valor nuevo.
- Angular 20 presenta carga, edición, cálculo, conflictos, campos requeridos y estado final con etiquetas legibles.

## Pruebas y revisión independiente

| Control | Resultado |
|---|---|
| Formato y build .NET 10 Release | Aprobado, 0 errores y 0 advertencias |
| Unitarias backend | 57/57 aprobadas |
| Integración PostgreSQL | 77/77 aprobadas, incluida migración desde cero |
| QA automática backend | GitHub Actions `39558651114`, aprobada sobre `fb29e6a` |
| Gobierno backend | GitHub Actions `39558651104`, aprobado sobre `fb29e6a` |
| Build y seguridad Angular 20 | Aprobados; auditoría de producción sin vulnerabilidades |
| Pruebas frontend | 114/114 aprobadas |
| QA automática frontend | GitHub Actions `39599217552`, aprobada sobre `88cae30` |

La revisión automática se ejecutó sobre los SHAs publicados y no modificó la entrega. El dictamen técnico es **APROBADO**.

## Recorrido real en Docker y navegador

Se levantó una pila descartable desde una base PostgreSQL vacía. La migración T-032 se aplicó desde cero y se usaron exclusivamente datos ficticios de QA. El analista asignado abrió una OT, guardó `7.15` como borrador, completó el análisis y comprobó el avance de la orden en 100 %.

Llamadas observadas: formulario `200`, dos guardados `PUT 200`, completar `POST 200` y recarga de bandejas `200`. PostgreSQL conservó el valor, el editor, el estado final y seis eventos de auditoría relacionados.

- `01-orden-asignada.png`: orden ficticia asignada al analista.
- `02-avance-guardado.png`: borrador persistido; esta captura conserva el defecto visual `enProceso` detectado durante QA.
- `03-analisis-completado.png`: resultado final con la corrección visual `Completado` publicada en `88cae30`.
- `04-bandeja-completada.png`: orden al 100 % en la bandeja personal.

El navegador, los contenedores, la red y los volúmenes de QA fueron eliminados al terminar.

## Límites y continuidad

- El recorrido de T-032 parte de una OT sintética preparada en la base descartable. El flujo comercial completo hasta pago ya fue probado en T-027; T-034 ejecutará la regresión integrada R3 con dos analistas y resultados con y sin fórmula.
- Las correcciones con motivo y el cierre técnico pertenecen a T-040.
- Los informes recibidos aportan estructura de salida y una referencia de cálculo de sodio, pero las reglas oficiales siguen pendientes de aceptación del laboratorio; ver `docs/evidencias/T-000/README.md`.
- La migración está probada en PostgreSQL 17 local desde cero. Aplicarla al proyecto Supabase compartido requiere que un operador introduzca de nuevo, de forma segura, la credencial administrativa o del migrador; no se reutilizó ninguna clave del chat.
