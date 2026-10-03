# Herramientas de coordinación

`sincronizar_copia.py` mantiene la copia de lectura del plan en frontend; su procedimiento está en el protocolo multiagente. `sincronizar_jira.py` reconcilia una entrega con una incidencia existente del proyecto GS. Requiere Python 3.9 o posterior y solo biblioteca estándar.

## Sincronizar una entrega con Jira

Desde la raíz del backend:

```powershell
python docs/planificacion/herramientas/sincronizar_jira.py entrega.json
python docs/planificacion/herramientas/sincronizar_jira.py entrega.json --apply
```

La primera orden es la opción predeterminada: consulta Jira y devuelve las operaciones propuestas, **sin escribir**. La segunda habilita escrituras. Código de salida `0`: simulación o conciliación verificada; `2`: entrada, autorización, evidencia o comunicación no válida. Una salida fallida después de una escritura puede representar un avance parcial, nunca un rollback automático.

El proceso debe recibir `JIRA_BASE_URL`, `JIRA_EMAIL`, `JIRA_API_TOKEN` y opcionalmente `JIRA_PROJECT_KEY=GS` desde su entorno. La URL permitida es únicamente `https://udla-team-q2p0la5a.atlassian.net`. Si las variables están en el almacén de usuario de Windows, el lanzador debe heredarlas al proceso sin imprimirlas. No poner valores secretos en argumentos, JSON, archivos versionados ni transcripciones. El cliente rechaza redirecciones y no imprime cabeceras, cuerpos HTTP, URLs de error ni credenciales.

Ejemplo de entrada parcial (reemplazar el SHA ilustrativo por el commit realmente publicado):

```json
{
  "version": 1,
  "tarea": "T-006",
  "jira": "GS-72",
  "estado": "EN_QA",
  "sha": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "resumen": "Herramienta implementada; revisión independiente pendiente.",
  "evidencia": {}
}
```

Se admiten exactamente esos siete campos superiores. No se admite un objeto `fields` ni edición arbitraria de Jira. La clave debe pertenecer a GS; la respuesta remota debe confirmar proyecto, clave y etiqueta exacta `plan-T-006` para el ejemplo. La herramienta no crea incidencias ni vínculos de tarea. El resumen y las referencias son contenido destinado a Jira: deben carecer de datos personales, credenciales y resultados inventados.

## Evidencia de cierre

Para `COMPLETADA`, `evidencia` debe tener exactamente:

```json
{
  "implementador": "sesion-implementacion-real",
  "revisor": "sesion-revision-independiente-real",
  "revision_aprobada": true,
  "revision_referencia": "docs/evidencias/T-006/revision.md",
  "pruebas_aprobadas": true,
  "pruebas": [
    {
      "comando": "python -m unittest discover -s docs/planificacion/herramientas -p test_sincronizar_jira.py -v",
      "reporte": "docs/evidencias/T-006/pruebas.md",
      "repo": "BE",
      "sha": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
      "resultado": "APROBADA"
    }
  ],
  "integracion": {"BE": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"},
  "repos_afectados": ["BE"],
  "rama_integracion": "developer",
  "criterios_cumplidos": true,
  "bloqueos_externos": []
}
```

Los responsables y referencias deben ser reales; los ejemplos no acreditan trabajo. Se exige revisor distinto, aprobación explícita, cero bloqueos, SHA Git completo de 40 caracteres en minúsculas, un SHA por cada repositorio afectado y pruebas aprobadas sobre esos SHA. El SHA superior debe ser uno de los integrados. Si cambia BE y FE, declarar ambos y sus pruebas. La integración solo puede ser `developer`.

La herramienta valida la estructura y coherencia de la declaración, **no comprueba por sí sola la existencia de commits remotos, los reportes, la independencia humana ni resultados de CI**. Coordinación debe verificarlos antes de `--apply`, conservar la evidencia y cumplir la definición de terminado del protocolo. No sustituye QA ni aceptación del laboratorio.

## Estados, seguridad e idempotencia

| Estado del plan | Destino Jira | Etiqueta gestionada |
|---|---|---|
| PENDIENTE | Tareas por hacer | ninguna |
| LISTA | Tareas por hacer | lista |
| EN_PROGRESO | En curso | ninguna |
| EN_REVISION | En curso | en-revision |
| EN_QA | En curso | en-qa |
| BLOQUEADA | conserva actual | bloqueada |
| PENDIENTE_DE_VERIFICACION | conserva actual | verificar |
| COMPLETADA | Finalizada | ninguna |

El identificador de transición no se fija en código: se consulta y se selecciona por la categoría estable de Jira (`new`, `indeterminate`, `done`), no por el nombre traducible del estado. Esto admite tanto `To Do`/`In Progress`/`Done` como sus nombres localizados. Si falta la categoría o hay más de una transición candidata, la herramienta se detiene. Una tarea finalizada no se reabre automáticamente. No cambia workflow, descripción, fechas, sprints, estimaciones, asignación ni etiquetas ajenas. Únicamente añade o retira las cinco etiquetas gestionadas de la tabla, usando operaciones parciales.

Cada comentario de entrega en español utiliza ADF y marcador determinista `[assaylab-entrega:T-006:<sha>:<estado>]`. El estado permite registrar avances distintos sobre el mismo commit. Se recorren todas las páginas de comentarios; si el marcador existe con idéntico contenido, no se duplica. Si existe con otra evidencia, se detiene para conciliación manual. No edita ni borra comentarios previos.

Se lee antes de cada escritura y se comprueba después. Un timeout o respuesta HTTP incierta provoca consulta de confirmación: si el efecto ya existe, se continúa; si no, **no se reintenta la escritura automáticamente**. Conciliar el estado remoto antes de volver a ejecutar. No hay reintentos ciegos, rollback ni transacción entre estado, etiquetas y comentario.

Debe existir un único coordinador escritor bajo reserva publicada. Las comprobaciones reducen carreras, pero Jira no proporciona aquí una transacción atómica para deduplicar comentarios; no ejecutar dos sincronizaciones concurrentes sobre la misma entrega. La cuenta usada debe poder consultar todos los comentarios de coordinación. La salida JSON solo contiene modo, tarea, Jira, estado y nombres de operaciones.

Referencia de formato y paginación: [API oficial de comentarios Jira Cloud v3](https://developer.atlassian.com/cloud/jira/platform/rest/v3/api-group-issue-comments/).

## Pruebas sin red

```powershell
python -m unittest discover -s docs/planificacion/herramientas -p test_sincronizar_jira.py -v
```

Las pruebas usan un transporte simulado; nunca requieren credenciales ni escriben en Jira. Cubren simulación, proyecto/tarea, campos protegidos, paginación, marcadores repetidos o contradictorios, categorías de estado independientes del idioma, transiciones, cierres inválidos, fallos HTTP, timeout confirmado/no confirmado y protección de secretos. El paso por estas pruebas no equivale a una ejecución real contra Jira.
