# Ciclo obligatorio de cambio, publicación y despliegue

Esta política gobierna cualquier cambio de código, configuración, infraestructura o documentación de AssayLab. Complementa `AGENTS.md`, `CONTRIBUTING.md` y el protocolo de planificación; si existe una contradicción, prevalece la regla más segura y la instrucción humana más reciente.

## 1. Ramas y repositorios

- La única rama ordinaria de integración es `developer` tanto en `Assaylab_Back` como en `Assaylab_Front`.
- No se crean ramas de tarea, de documentación, de QA ni una rama `develop` nueva.
- `main` no recibe commits, merges, pushes ni despliegues durante el trabajo ordinario.
- La única excepción es una promoción final a producción autorizada expresamente por una persona, con candidata ya validada, reversión preparada y evidencia de la autorización.
- Un cambio que afecta backend y frontend registra siempre el par exacto `BE@sha + FE@sha`.

## 2. Definition of Done operativa

Un cambio se cierra solamente cuando cumple, en este orden, todos los controles que le corresponden:

1. **Alcance reservado:** existe una reserva activa en `origin/developer:docs/planificacion/RESERVAS.json` y se conocen los archivos, contratos y entornos afectados.
2. **Implementación coherente:** código, configuración, migraciones y contratos se actualizan en el mismo alcance, sin introducir secretos ni datos personales.
3. **Pruebas proporcionales al riesgo:** formato, compilación, unitarias, integraciones, seguridad y E2E aplicables están aprobados; lo no ejecutado queda declarado como limitación.
4. **Documentación en el mismo cambio:** se actualizan el estado actual, la guía operativa, decisiones, tareas, evidencias y manuales afectados. La documentación no puede describir una arquitectura futura como si ya estuviera operativa.
5. **Commit trazable:** Conventional Commits en español, cambios pequeños y trailer `Jira: GS-nn`; no se reescribe historia publicada.
6. **Publicación en `developer`:** se reconcilia el remoto, se hace `push` sin forzar y se comprueba que el SHA remoto sea el esperado.
7. **CI verde:** se espera la finalización de los workflows requeridos para ese SHA. Un CI verde certifica únicamente los controles que ejecutó.
8. **Despliegue autorizado:** el mismo SHA aprobado se despliega al entorno habilitado, aplicando migraciones y secretos por mecanismos protegidos.
9. **Verificación posterior:** se comprueban salud, recorrido mínimo, correo cuando aplique, persistencia y reversión; se registra entorno, fecha, SHA, resultado y responsable.
10. **Cierre:** se actualiza la evidencia final, se sincroniza la copia de planificación al frontend y se libera la reserva.

### Validación visual bajo solicitud

- La aceptación visual e interactiva la realiza el usuario sobre la aplicación local.
- No se ejecutan Playwright, Computer Use ni otras automatizaciones de navegador por defecto. Solo se habilitan cuando el usuario las solicita explícitamente en el turno actual.
- En ausencia de esa autorización, los controles técnicos se limitan a compilación, pruebas automatizadas no visuales, análisis estático y comprobaciones HTTP, dejando la revisión visual como validación humana pendiente.
- Una autorización anterior no se presume para cambios posteriores: cada nuevo recorrido visual automatizado requiere una solicitud explícita.

## 3. Estados permitidos

| Estado | Significado |
| --- | --- |
| `EN_DESARROLLO` | Existe trabajo local o una reserva activa; todavía no está publicado. |
| `INTEGRADO_DEVELOPER` | El SHA está publicado en `developer`, pero falta algún control posterior. |
| `CI_APROBADO` | Los workflows requeridos finalizaron correctamente para el SHA exacto. |
| `PENDIENTE_DESPLIEGUE` | Código, documentación y CI pueden estar completos, pero no existe un destino autorizado o falta una dependencia externa concreta. |
| `DESPLEGADO_STAGING` | El SHA está ejecutándose y fue verificado en staging. |
| `DESPLEGADO_PRODUCCION` | Existe autorización explícita, promoción controlada y verificación posterior en producción. |
| `BLOQUEADO` | Una dependencia externa impide continuar; debe indicarse quién puede resolverla y qué evidencia falta. |

Ejecutar la API o el SPA en `localhost` **no es un despliegue**. Hacer `push` **no es un despliegue**. Tener CI verde **no es un despliegue**. Si no existe VPS o staging configurado y autorizado, el cierre correcto es `PENDIENTE_DESPLIEGUE`, con la causa registrada.

## 4. Evidencia mínima por entrega

Cada entrega debe registrar:

- alcance funcional y componentes que no se tocaron;
- SHA backend y frontend, o `N/A` justificado;
- comandos y resultados de pruebas;
- enlaces o identificadores de CI;
- migraciones aplicadas y base objetivo, sin cadenas de conexión;
- entorno desplegado, URL de salud y smoke test, o motivo de `PENDIENTE_DESPLIEGUE`;
- identificador de versión/reversión;
- cambios de documentación;
- limitaciones, riesgos y próximo paso responsable.

## 5. Secretos y acciones humanas

- Desarrollo local usa `.NET User Secrets` del proyecto `src/AssayLab.Api/AssayLab.Api.csproj`; staging y producción usan el gestor de secretos del entorno.
- Claves de Supabase, SMTP/Brevo, JWT, DNS, VPS y certificados nunca se copian a Git, documentación, tickets, capturas o comandos visibles.
- Cuando una operación requiera una clave administrativa, la persona la introduce mediante un prompt oculto. El proceso no la imprime ni la conserva.
- Acceso DNS, compra de Zoho Mail, creación de la cuenta Brevo definitiva, aprovisionamiento de la VPS y promoción a producción son acciones humanas o explícitamente autorizadas.

## 6. Política de despliegue actual

Actualizacion del 2026-12-11: el usuario autorizo el VPS OVH y el despliegue automatico de `developer` a staging y de `main` a produccion, con pruebas bloqueantes, PostgreSQL aislado y Docker Compose. La infraestructura ya esta preparada; el estado de cada entrega se comprueba por SHA y salud, segun [VPS_OVH_CICD.md](VPS_OVH_CICD.md). No se ha promovido el codigo inicial de `main`. La limitacion historica siguiente se conserva como antecedente: AssayLab no disponia de un destino remoto habilitado. Por ello, los cambios se publican en `developer`, se validan por CI y quedan `PENDIENTE_DESPLIEGUE` hasta completar la VPS, DNS/TLS, PostgreSQL nativo, secretos, respaldo, restauración y reversión. Esta limitación no se oculta ni se sustituye por Docker o `localhost`.
