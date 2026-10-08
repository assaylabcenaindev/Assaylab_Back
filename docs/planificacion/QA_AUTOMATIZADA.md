# Agente QA automático

Vigente desde el 2026-10-08 por instrucción expresa del usuario.

## 1. Separación de responsabilidades

Justin y Jhoel son implementadores por rotación semanal. Ninguno emite el dictamen QA de su propio cambio. El rol `AGENTE_QA_AUTOMATICO` lo ejecutan los workflows de GitHub Actions desde un checkout limpio y reproducible.

El agente QA automático:

1. prueba el SHA exacto publicado;
2. ejecuta formato, build, pruebas unitarias e integraciones disponibles;
3. publica un dictamen Markdown y artefactos;
4. compara el resultado con los criterios específicos de `TASKS.md` y `PLAN_PRUEBAS.md`;
5. aprueba, falla o bloquea; nunca corrige el código que valida;
6. no declara aceptación del laboratorio ni inventa una prueba manual.

## 2. Ejecución automática

| Repositorio | Workflow | Disparadores | Evidencia |
|---|---|---|---|
| Backend | `Agente QA automático - backend` | push/PR a `developer` y ejecución manual por tarea | TRX + `dictamen-qa-backend.md` |
| Frontend | `Agente QA automático - frontend` | push/PR a `developer`, ramas de tarea y ejecución manual por tarea | build + pruebas + `dictamen-qa-frontend.md` |

La ejecución manual recibe una clave `T-xxx`, pero una etiqueta no amplía la cobertura: el dictamen debe indicar qué niveles U/I/A/UF/E/M/O se ejecutaron realmente.

## 3. Puerta de cierre

Una tarea solo puede pasar a `COMPLETADA` cuando:

- los workflows requeridos están verdes en los SHA integrados exactos;
- existen pruebas específicas para sus criterios, no solo una regresión general;
- el dictamen independiente no contiene bloqueos;
- los requisitos E2E, seguridad, datos o manuales exigidos también tienen evidencia;
- Jira, `ESTADO_PROYECTO.md`, `ENTREGAS.md` y la reserva se concilian.

Un workflow verde prueba únicamente lo que ejecutó. Si falta una prueba, el resultado es `BLOQUEADA` o `EN_QA`, nunca aprobación implícita.

## 4. Flujo rápido ante fallos

1. El agente QA publica el fallo con comando, SHA y artefacto.
2. El implementador semanal corrige el defecto en una rama corta.
3. El push vuelve a ejecutar automáticamente QA.
4. Cuando el dictamen cubre todos los criterios, coordinación cierra documentación y Jira sin modificar fechas ni estimaciones.

Las aprobaciones de negocio, firmas, UAT, documentos oficiales, correo real y producción continúan requiriendo a la persona autorizada correspondiente.
