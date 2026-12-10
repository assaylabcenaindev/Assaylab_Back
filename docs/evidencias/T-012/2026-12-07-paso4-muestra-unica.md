# T-012 (GS-7) — Paso 4 «Muestra» única y simplificada

Fecha: 2026-12-07. Trabajo exclusivamente local, sin commit, push, despliegue,
emisión, correo ni cambios en Jira.

## Alcance aplicado

- El paso 4 se llama **Muestra** (singular) y contiene exactamente una ficha; no
  se puede agregar ni quitar otra. Al cargar una solicitud se conserva la primera
  muestra del histórico para no duplicar fichas en pantalla.
- Se retiró la sección «Así se corresponden tus datos con el informe».
- Se retiraron de la ficha: marca, cantidad prevista para enviar, conservación
  prevista, observaciones, tipo de envase y contenido declarado.
- Se conservaron la identificación (MUESTRA como tipo o matriz, DESCRIPCIÓN
  como nombre, lote, fechas de elaboración y vencimiento), los cuatro datos de
  toma y la fecha de recepción.
- Se retiró «Recepción y ejecución del laboratorio» con todos sus campos.
- Se retiraron «Información sanitaria, estabilidad o nutricional», «Muestreo de
  superficie» y «Validación de desinfectante».
- La ficha se presenta en una sola columna y en este orden: muestra,
  descripción, lote/identificación, fecha de elaboración, fecha de vencimiento,
  fecha/hora de toma de muestra, lugar de toma de muestra, responsable, muestra
  tomada por y fecha de recepción.
- Ningún campo del paso 4 es obligatorio; se retiraron las marcas `*` y los
  mensajes de obligatorio de muestra y descripción. `validarPaso(4)` solo exige
  que exista la muestra y que las fechas sean coherentes.
- Queda una sección **Características organolépticas** que usa el editor
  existente y, en modo muestra, solo permite seleccionar el parámetro; el
  resultado se registra después en Informes.
- `Solicitud.Faltantes()` ya no exige cantidad ni conservación. Los controles
  internos retirados se conservan en el formulario para compatibilidad con
  datos históricos y el payload, pero no se muestran ni se exigen.

## Formato de fechas DD-MM-AAAA

- Toda la aplicación muestra e ingresa fechas como **DD-MM-AAAA** mediante una
  condición global: `LOCALE_ID` `es-EC` y `DATE_PIPE_DEFAULT_OPTIONS` con
  `dd-MM-yyyy`, más un pipe `fechaApp` y el componente `app-fecha-input`.
- Se sustituyeron todos los `input type="date"` y todos los `| date` de la SPA
  (encabezado, solicitud, resultados, informes, auditoría, bandejas, procesos,
  cotización y portal) por las utilidades compartidas.
- El modelo y el contrato siguen en ISO; solo cambia la presentación y la
  captura visible para el usuario.

## Verificación

- Backend unitarias: **130/130** aprobadas (`dotnet test tests/AssayLab.UnitTests`).
- Frontend: **327/327** aprobadas, build de producción sin advertencias, control
  de seguridad, auditoría de dependencias y `git diff --check` aprobados.
- API local reiniciada con la compilación Release nueva; `/health/ready` respondió
  HTTP 200 en `127.0.0.1:5587`. Frontend `127.0.0.1:460` HTTP 200.
- Integración PostgreSQL: no ejecutada en este equipo porque Docker/Testcontainers
  no está disponible (`DockerUnavailableException`); 16 pruebas de contrato
  pasaron y 19 de integración quedaron bloqueadas por el fixture. Queda pendiente
  la suite HTTP completa en un entorno con Docker.
- Sin cambios de esquema, migraciones, datos ni correos. Se conservan los
  históricos y el trabajo previo de cotización, plantillas y fórmulas.

## Pendientes

- Aceptación visual e institucional del paso 4 por el usuario.
- Suite HTTP completa con Docker/Testcontainers.
- Decidir el tratamiento de solicitudes históricas con más de una muestra al
  editarlas; la interfaz conserva solo la primera ficha.
- DetSA de `4722-00-FQ1M1` sin precio vigente («Por confirmar») sigue bloqueando
  la emisión.
