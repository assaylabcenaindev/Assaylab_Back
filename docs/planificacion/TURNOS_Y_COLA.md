# Cola continua de trabajo

Vigente desde el 2026-10-10. Sustituye la rotación semanal anterior sin reescribir el historial. No modifica fechas, estimaciones ni sprints de Jira.

## Regla de operación

- El desarrollo no depende de una persona o computadora específica.
- Se toma la primera tarea lista que permita entregar valor o retirar un bloqueo técnico.
- Hay un único escritor activo por repositorio y un único escritor para cada recurso exclusivo.
- Backend y frontend pueden avanzar simultáneamente cuando no comparten contrato o archivo.
- El límite ordinario es una tarea principal por repositorio; QA puede ejecutarse en paralelo sobre un SHA publicado.
- Una dependencia externa se documenta y se avanza con un prototipo claramente marcado cuando sea técnicamente seguro.
- QA y aceptación de negocio son puertas distintas: el agente QA verifica software; el laboratorio acepta reglas y formatos oficiales.

## Cola actual

| Orden | Bloque | Tareas | Resultado esperado |
|---|---|---|---|
| 1 | Estabilización | T-002, T-003, T-006, T-010, T-011, T-012 | Autenticación, permisos, catálogo y solicitudes persistentes con QA y evidencia completa |
| 2 | Primer recorrido | T-013, T-014, T-016 | Login → catálogo → solicitud → cotización persistida y E2E reproducible |
| 3 | Flujo comercial | T-020, T-022, T-023, T-028, T-021, T-024, T-025, T-026, T-027 | Aprobación/recotización, correo local, documentos, portal, pago y regresión |
| 4 | Laboratorio | T-030, T-044, T-031, T-033, T-032, T-034 | OT, bandejas, fórmulas, resultados y trazabilidad técnica |
| 5 | Informes | T-040, T-041, T-042, T-045, T-050, T-051, T-052 | Correcciones, auditoría, informe inmutable, QR y descarga |
| 6 | Despliegue | T-053, T-054, T-055, T-056 | Adaptador externo, regresión final, staging, restauración, reversión y promoción autorizada |

Punto de continuidad al 2026-10-21: T-034 y R3 están completadas; el bloque Laboratorio queda cerrado técnicamente. La siguiente puerta es T-040 (correcciones con motivo y cierre técnico); T-041 puede avanzar en paralelo sobre la auditoría ya capturada.

## Selección y bloqueo

Una tarea está lista cuando sus dependencias técnicas están integradas, tiene criterios verificables y no existe otra reserva activa sobre el repositorio o recurso. Si faltan precios, fórmulas, formatos, acceso DNS, VPS, Zoho Mail, cuenta Brevo definitiva o aprobación humana, se registra la dependencia concreta y se continúa con datos sintéticos/prototipos sin declararlos oficiales.
