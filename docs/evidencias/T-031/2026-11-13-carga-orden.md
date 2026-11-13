# T-031 â€” Apertura recuperable de Ã³rdenes de trabajo

Fecha: 2026-11-13. Incidencia: GS-25. Rama: developer en ambos repositorios.

## Problema y cambio

La ventana quedaba en Â«Abriendo ordenâ€¦Â» sin lÃ­mite de espera ni cierre efectivo. El refresco periÃ³dico podÃ­a reponer un detalle cerrado. La restauraciÃ³n de sesiÃ³n tampoco tenÃ­a lÃ­mite, dejando el contenedor de rutas vacÃ­o si el servidor no respondÃ­a. Los registros locales mostraban ademÃ¡s cortes transitorios Npgsql al leer/escribir la conexiÃ³n.

El detalle cargaba cinco colecciones de cada fÃ³rmula mediante JOIN simultÃ¡neos, multiplicando las filas de variables, constantes, dependencias, cÃ¡lculos y casos de prueba. Ahora proyecta solamente los metadatos y comprobaciones EXISTS necesarios para describir variantes; conserva los tipos fÃ³rmula, resultado directo y constante histÃ³rica. Las colecciones de resultados/asignaciones se leen con consultas separadas.

Las lecturas de bandeja/detalle reintentan hasta tres veces los cortes transitorios con un contexto nuevo y tienen un lÃ­mite de 20 segundos; la cancelaciÃ³n del cliente se respeta. No se reintentan escrituras desde este mecanismo. No se cambian fÃ³rmulas ni resultados ni se aplica una migraciÃ³n.

El frontend cancela solicitudes al cerrar, cambiar de orden o destruir la pantalla. Detalle/bandejas/refresco tienen lÃ­mite de 25 segundos; el refresco no compite con una apertura. Una apertura fallida conserva un diÃ¡logo con Reintentar y Cerrar. La renovaciÃ³n de sesiÃ³n termina a los 20 segundos y permite resolver la navegaciÃ³n hacia el acceso; durante la apertura inicial se muestra Â«Preparando tu sesiÃ³nâ€¦Â».

## VerificaciÃ³n

- Backend Release: compilaciÃ³n sin errores ni advertencias; 95 pruebas unitarias y 14 pruebas locales de contrato, clasificaciÃ³n de errores y lectura resiliente aprobadas. Tres nuevas pruebas comprueban contexto nuevo tras un corte, ausencia de reintento ante error de datos y cancelaciÃ³n del solicitante.
- Frontend: build y seguridad aprobados, auditorÃ­a de dependencias productivas sin vulnerabilidades; 201 pruebas aprobadas. Regresiones de cierre pendiente, respuesta tardÃ­a, cambio de orden, timeout/reintento, refresco cancelado, renovaciÃ³n bloqueada y preparaciÃ³n inicial.
- Lectura autenticada de diagnÃ³stico contra la API real a travÃ©s de http://127.0.0.1:460, sin registrar/cambiar resultados: bandeja general HTTP 200 (1131 ms), personal HTTP 200 (563 ms), detalle HTTP 200 (1383 y 1189 ms), con 12 anÃ¡lisis y 14 variantes. Se usÃ³ una credencial efÃ­mera en memoria con los permisos existentes de un analista asignado; no se persistieron claves, tokens ni datos personales en la evidencia.
- API http://127.0.0.1:5587/health/ready y ruta frontend /ordenes-analista: HTTP 200 despuÃ©s del reinicio. Las duraciones son observaciones puntuales, no una garantÃ­a ante cualquier condiciÃ³n de red.
- La suite PostgreSQL completa se ejecuta en GitHub Actions; no se inicia Docker local. Los workflows conservan SHA y resultados de cada entrega. RevisiÃ³n visual interactiva a cargo del usuario; no se ejecutÃ³ automatizaciÃ³n de navegador.

## PublicaciÃ³n

PublicaciÃ³n en developer y verificaciÃ³n CI de ambos repositorios. main no se modifica. Sin VPS/staging autorizado, despliegue remoto PENDIENTE_DESPLIEGUE; el arranque local y CI no equivalen a un despliegue remoto.
