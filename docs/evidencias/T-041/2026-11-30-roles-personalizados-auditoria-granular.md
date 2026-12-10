# Roles personalizados y auditoría granular — validación local

## Alcance y versión

- Solicitud: crear roles desde Usuarios mediante nombre y casillas por módulo;
  facilitar al auditor búsquedas combinables y comparaciones comprensibles.
- Base integrada: `BE@b27034f382ad4aa03cfeb3053b20619f6305dfc4` +
  `FE@8df26a2e812575f8c5cd767e0ee2af1941f2cf4c`, **más cambios locales sin
  confirmar**, incluidos trabajos anteriores conservados. No es una validación
  independiente de un SHA publicado.
- Rama `developer` en ambos repositorios. Sin commit, push, migraciones nuevas
  para este alcance ni cambios de Jira. `PENDIENTE_DESPLIEGUE`.
- Fecha local Ecuador: 2026-11-30; parte de las ejecuciones tiene fecha UTC
  2026-12-01. Sin automatización de navegación ni aceptación visual suplida.

## Usuarios y permisos

1. La pestaña **Crear rol** solicita nombre y responsabilidad opcional. El
   catálogo presenta permisos por sección, buscador y selección de sección.
2. Los requisitos se seleccionan automáticamente y permanecen visibles aunque
   no coincidan con la búsqueda. Retirar un requisito retira sus dependientes.
   El servidor valida nuevamente el catálogo y sus requisitos.
3. Se reutiliza `USUARIOS_GESTIONAR`; no basta con mostrar u ocultar controles.
   No se permite crear, asignar ni administrar perfiles con permisos superiores
   a los del actor. La gestión operativa conserva su alcance Analista/Cliente.
4. Identity conserva las tablas existentes: rol y metadatos/permisos en
   `RoleClaims`. La matriz institucional no se sustituye. Los personalizados
   solo reconocen códigos de `Permisos.Todos`.
5. Los códigos personalizados llevan prefijo `ROL_`. Se rechazan nombres
   institucionales, vacíos, duplicados y permisos desconocidos. La creación,
   sus claims y el evento `ROL_CREADO` son transaccionales.
6. Sesión y autorización consultan permisos persistidos; no se confía en los
   permisos o roles obsoletos de un JWT. Se conserva el formulario de usuario
   al crear un rol desde él; asignarlo exige guardar la cuenta.
7. Las correcciones superiores y la elegibilidad para firma/sello reconocen
   permisos efectivos personalizados. El permiso no acredita competencia ni
   sustituye la designación técnica del laboratorio.
8. `PORTAL_PROPIO` sigue complementando el rol `CLIENTE` y una cuenta de portal
   vinculada; no elimina las restricciones estructurales de acceso propio.

## Auditoría

- Tres vistas: **Todo el historial**, **Acciones del proceso** y **Cambios de
  datos**. Una operación puede producir varios eventos; no se deduplican ni
  se borran. La correlación permite reunirlos.
- 21 módulos separados, incluidos Solicitudes, Cotizaciones, Pagos, Roles,
  Resultados, Correcciones, Informes, Históricos, Firma/sello y Documentos.
  `Tema` continúa disponible como filtro legado de API.
- Operaciones excluyentes: creación/registro, modificación/corrección,
  eliminación, decisión, emisión/firma, envío, descarga, consulta, acceso,
  avance del flujo y otras acciones.
- Persona sola devuelve todo su historial coincidente. Los filtros adicionales
  se combinan mediante AND. Hay filtros por módulo, operación, rol registrado,
  fechas, resultado, contenido, orden/informe y criterios técnicos opcionales.
- La búsqueda general incluye nombre/correo del actor y JSONB registrado,
  mediante parámetros SQL. El rol se compara como miembro individual de un
  registro multirrol, no como igualdad con toda la lista.
- Los instantes originales se conservan en UTC. La pantalla y los límites de
  los días usan Ecuador, `desfaseMinutos=-300`; el CSV identifica su fecha UTC.
- Los cambios se muestran por campo, antes/después, motivo registrado y
  advertencias. Un dato ausente no se interpreta como nulo ni se reconstruye
  a partir del estado actual. Se pueden ampliar las comparaciones extensas.
- El detalle técnico permanece **cerrado por defecto** y permite consultar
  identificadores, origen, correlación y JSON protegido. Se omiten credenciales,
  tokens e imágenes también dentro de JSON serializado/anidado y del CSV.
  El JSON anidado malformado se trata de forma restrictiva, sin exponerlo como
  texto sin verificar. El CSV neutraliza prefijos de fórmula.
- El directorio actual aporta nombre/correo visibles; los roles y el ID del
  actor proceden del evento. La interfaz advierte esta diferencia. Los nuevos
  logins exitosos reciben atribución; no se reasignan eventos antiguos.
- La captura de edición/deshabilitación de usuarios incluye nombre, acceso
  y roles anteriores/posteriores.

## Comprobaciones ejecutadas

| Control | Resultado |
|---|---|
| Backend Debug y Release | 0 errores y 0 advertencias |
| `dotnet format --verify-no-changes --no-restore` | Aprobado |
| Unitarias backend | 110 aprobadas |
| Selección de permisos, auditoría, SQL, OpenAPI y documentos | 84 aprobadas |
| Contrato versionado | Regenerado y cotejado sin modo de actualización |
| Frontend | 276 pruebas aprobadas |
| Casillas y detalle técnico en DOM de pruebas | Requisitos, bloqueo de delegación, pestaña protegida y desplegable cerrado comprobados |
| Build frontend y control preventivo | Aprobados |
| `npm audit --omit=dev --audit-level=high` | 0 vulnerabilidades informadas |
| Paquetes NuGet, incluidos transitivos | Sin vulnerabilidades informadas en las fuentes consultadas |
| PostgreSQL real con rollback | Rol, claims, asignación, resolución en sesión, revocación y auditoría comprobados |
| Ausencia de datos de prueba después del rollback | Cuenta, rol, claims, asignaciones y evento ausentes desde otro scope |
| Integridad de negocio y documentos | 859 filas iguales al control anterior y 40 archivos cotejados mediante SHA-256 |
| Servicios locales | API live/ready, frontend 460 y panel 461 con HTTP 200 |
| API real actualizada | 27 permisos, seis roles existentes, 21 módulos; búsqueda por nombre, filtros AND, rol individual, fechas Ecuador, JSONB y número visible de informe aprobados |
| Detalle y exportación reales | Comparaciones y JSON protegido; cantidad de filas CSV igual al resumen filtrado |
| Negativos reales sin perfiles permanentes | 401 anónimo; 400 en módulos/operaciones/tipos/fechas/desfase inválidos y creación con permisos vacíos |
| Diez informes en revisión | Bandeja idéntica al control anterior, sin cambios de versión o estado |

Las regresiones HTTP nuevas de Testcontainers están compiladas, pero
**pendientes de ejecución con Docker**. No se incluyen entre las 84 aprobadas.
Los logs de las fábricas OpenAPI sin conexión contienen errores esperados del
worker y de Data Protection por conexión no configurada; no son envíos ni
errores de la API operativa. No se inyectó la base operativa en esas fábricas.

Los ejecutores privados viven en el directorio temporal aprobado; las
credenciales y los tokens se usan en memoria. La prueba transaccional no inicia
la aplicación, migraciones, semillas ni workers.

## Correspondencia normativa orientativa y límites

Esta implementación aporta controles técnicos relacionados con NTE INEN
ISO/IEC 17025:2018. No certifica acreditación ni cumplimiento integral:

| Referencia | Control aportado | Validación institucional pendiente |
|---|---|---|
| 6.2, personal y autorizaciones | Responsabilidades visibles, permisos sensibles y asignación controlada | Competencia, designación y autorización de personas por el laboratorio |
| 7.5, registros técnicos y cambios | Actor, instante, comparación de los datos registrados y preservación del original | Suficiencia de los registros por método y procedimiento de corrección |
| 7.11, datos e información | Autorización vigente, protección de detalles, filtros validados y regresiones | Validación del sistema en su uso previsto, accesos, continuidad y revisión periódica |
| 8.4, control de registros | Consulta/exportación protegidas y conservación sin reescritura histórica | Retención, respaldo/restauración, confidencialidad y disposición aprobadas |

Fuentes SAE consultadas:

- [Listado de documentos vigentes](https://acreditacion.gob.ec/documentos-vigentes-sae).
- CR GA01 R07, identificado por el índice de búsqueda oficial como criterios
  generales para laboratorios de ensayo/calibración según NTE INEN
  ISO/IEC 17025:2018; [enlace localizado](https://www.acreditacion.gob.ec/wp-content/uploads/downloads/2021/10/CR-GA01-R07-Criterios-Generales-Acreditacion-de-laboratorios-de-ensayo-y-calibracion-segun-NTE-INEN-ISO-IEC-17025-2018.pdf).

Los accesos completos devolvieron HTTP 468. **No se verificó íntegramente la
edición vigente**; debe cotejarse con la copia controlada del laboratorio antes
de aceptar formalmente la correspondencia.

Los registros legados pueden no contener estados anterior/posterior o un
motivo independiente. No se rellenan retrospectivamente. El registro original
puede omitir propiedades sensibles o snapshots excluidos por la captura
histórica; la nueva consulta no inventa esos datos. Quedan pendientes la suite
HTTP aislada, revisión visual/accesibilidad, aceptación institucional y destino
remoto autorizado. La documentación publicada antigua se conserva como
evidencia histórica, no como descripción de esta ampliación local.
