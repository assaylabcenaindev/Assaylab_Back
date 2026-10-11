# QA automatizada e independiente

Vigente desde el 2026-10-10.

## Separación de responsabilidades

Quien implementa un cambio no emite su dictamen independiente. QA recibe un SHA exacto ya publicado en `developer`, lo comprueba desde un clon temporal o checkout detached y no crea ramas ni corrige esa entrega.

QA debe:

1. verificar repositorio, rama y SHA;
2. restaurar dependencias de forma reproducible;
3. ejecutar formato, build, pruebas unitarias e integración aplicables;
4. comparar resultados con `TASKS.md` y `PLAN_PRUEBAS.md`;
5. publicar dictamen, comandos, resultados, defectos y limitaciones;
6. registrar `BE@sha + FE@sha` para validaciones integradas;
7. diferenciar claramente pruebas automáticas, revisión manual y aceptación de negocio.

## Workflows

| Repositorio | Disparadores | Evidencia mínima |
|---|---|---|
| Backend | push a `developer` y ejecución manual | formato, build, TRX de unitarias/integración y dictamen con SHA |
| Frontend | push a `developer` y ejecución manual | seguridad preventiva, build, pruebas y dictamen con SHA |

El CI ocurre después del push directo. Antes del push, el escritor ejecuta la misma puerta local. Un fallo remoto se corrige con otro commit; nunca se reescribe historia.

## Puerta de cierre

Una tarea solo pasa a completada cuando:

- sus criterios específicos están cubiertos y trazados;
- las suites requeridas están verdes en los SHA exactos;
- no hay defectos bloqueantes;
- E2E, seguridad, datos o pruebas manuales exigidas tienen evidencia;
- documentación, reserva y Jira están conciliados;
- las limitaciones externas permanecen visibles.

Un verde general no prueba criterios que la suite no ejecutó. Las firmas, UAT, formatos oficiales, correo real y producción requieren autorización humana cuando corresponda.
