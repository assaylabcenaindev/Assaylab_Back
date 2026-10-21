# Evidencia T-040 — Correcciones y cierre técnico

## Resultado

T-040 queda completada técnicamente sobre el par exacto:

- Backend funcional: `800a1522f56d91b6e697534df4ba32504b96fe47`.
- Frontend final: `c6432d86814bd4d70f14b24df74f1b8878aad560`.
- Rama: `developer` en ambos repositorios.
- Jira: GS-30 y GS-31.

El analista puede corregir un resultado completado con motivo obligatorio. El sistema conserva una instantánea JSON del antes y del después, actor y fecha. Una OT solo puede pasar de `Completada` a `EnviadaAInforme` cuando todos sus análisis están completos; al hacerlo sale de la bandeja general y permanece en `Mis completadas`.

## Implementación

- Nueva entidad inmutable `CorreccionResultado` y migración `20261021194009_CorreccionesCierreTecnicoT040`.
- `POST /api/v1/resultados/{id}/correcciones` con permiso `RESULTADO_CORREGIR`, `If-Match`, motivo, recálculo servidor y respuestas 409/412/422.
- `POST /api/v1/ot/{id}/enviar-a-informe` con permiso `OT_CERRAR`, bloqueo por pendientes, idempotencia y auditoría.
- Historial visible de correcciones en Angular 20.
- Cierre disponible solo para una OT completada y asignada al usuario.
- Contrato `contracts/openapi.v1.json` actualizado.

## Pruebas

| Control | Resultado |
| --- | --- |
| Formato y build .NET 10 Release | Aprobado, sin errores ni advertencias |
| Unitarias backend | 59/59 aprobadas |
| Integración PostgreSQL | 77/77 aprobadas |
| CI backend | `39686310893` aprobado sobre `800a152` |
| Gobierno backend | `39686310876` aprobado |
| Angular 20 | Build y control preventivo aprobados |
| Pruebas frontend | 119/119 aprobadas |
| CI frontend final | `39687611854` aprobado sobre `c6432d8` |

La integración PostgreSQL comprobó: rechazo 422 sin motivo, corrección persistida con antes/después, recálculo, actor, bloqueo 409 con análisis pendientes, cierre idempotente, retiro de la bandeja general y conservación en la personal completada.

## Recorrido de navegador

Playwright comprobó el contrato visual con respuestas deterministas y datos sintéticos; la persistencia y reglas de negocio se validaron separadamente contra PostgreSQL real en la suite de integración. No se presenta el navegador simulado como prueba de persistencia.

- `capturas/01-resultado-completado.png`: resultado completado, no editable, con acción de corrección.
- `capturas/02-motivo-obligatorio.png`: formulario con motivo requerido y acción deshabilitada mientras está vacío.
- `capturas/03-historial-correccion.png`: valor `10.50 → 10.80`, motivo, actor y fecha.
- `capturas/04-enviada-a-informe.png`: General en cero y OT visible en `Mis completadas` como `Enviada a informe`.

Durante el recorrido se detectaron y corrigieron dos defectos frontend:

1. `Completado` de la API se comparaba como `completado`, mostrando acciones incorrectas.
2. `EnviadaAInforme` se mostraba como “Enviada ainforme”.

Ambos cuentan con regresión unitaria y fueron reprobados en navegador.

## Límites

- La vista previa y el PDF del informe pertenecen a T-042.
- El formato oficial X04 continúa en T-000; no se inventó una plantilla institucional.
- Las capturas usan exclusivamente datos sintéticos y no contienen credenciales ni tokens.

