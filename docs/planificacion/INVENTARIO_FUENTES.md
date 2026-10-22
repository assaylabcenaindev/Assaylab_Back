# Inventario de fuentes

- Versión del esquema de documentación: `1.0.0`
- Fecha del inventario: 2026-09-28 (UTC-5) / 2026-09-29 UTC
- Elaborado por: agente Claude (sesión de planificación inicial, EQUIPO sin identificar — ver D-12)
- Carpeta de documentos revisada: carpeta local del proyecto Capstone de la computadora que ejecutó la planificación. **Los documentos originales no están versionados en ningún repositorio**; solo este inventario y sus hallazgos lo están (ver riesgo RK-01 en `DECISIONES_Y_BLOQUEOS.md`).

## 1. Estados de lectura

| Estado | Significado |
|---|---|
| COMPLETA | Se revisó todo el contenido: texto, tablas, encabezados, pies, comentarios, cambios controlados e imágenes. |
| PARCIAL | Se leyó una parte; se indica qué falta. |
| PENDIENTE | No se leyó. |
| DUPLICADO | Contenido idéntico a otra fuente (hash SHA-256 igual). |
| ILEGIBLE | No se pudo extraer. |
| NO ACCEDIDO | Fuente remota a la que no se tuvo acceso. |

## 2. Documentos de la carpeta del proyecto

| ID | Archivo | Formato | Propósito | Versión identificable | SHA-256 (prefijo) | Estado | Detalle de lectura |
|---|---|---|---|---|---|---|---|
| S01 | `Nuevo promt claude jira.txt` | TXT | Instrucciones del usuario para la planificación multiagente | Sin versión; fecha de archivo 2026-09-28 | `ab18e064` | COMPLETA | Leído íntegro. Contiene un token de Atlassian en texto plano: **no se copió a ningún archivo** (ver RK-02). |
| S02 | `flujo inicio a fin.txt` | TXT | Flujo de negocio acordado con la empresa, roles y formatos requeridos | Sin versión; posterior al anteproyecto (declara que "cambian varias cosas") | `e264f1d4` | COMPLETA | 32 líneas leídas. Fuente de mayor detalle funcional. |
| S03 | `Gomezcoello-Suárez.docx` ("documento de Tita", D-11) | DOCX | Anteproyecto/documento Capstone: problema, RF, RNF, alternativas, alcance, backlog, sprints, costos | Fecha de portada 7 de mayo de 2026 | `ee1ed4e1` | COMPLETA | 779 bloques de texto, 32 tablas, 41 imágenes (BPMN, Ishikawa, organigrama, C4 N1, C4 N2 de ambas alternativas, 7 diagramas de casos de uso, 27 prototipos, Gantt, CI/CD, gráfico de esfuerzo). Sin comentarios, sin cambios controlados (ins=0, del=0), sin notas al pie con contenido. Secciones 6.x (diseño, desarrollo, pruebas, resultados, conclusiones) son plantillas vacías. |
| S04 | `Gomezcoello-Suárez.pptx` | PPTX | Presentación académica del anteproyecto | 15 diapositivas | `0e1b726d` | COMPLETA | 15 diapositivas, sin notas del presentador. Imágenes revisadas; las diapositivas 11 (objetivos), 12 (casos de uso), 14 (costos: VPS USD 300/año, Amazon SES 2000 correos = USD 0,20) y 15 (Gantt) solo tienen imagen. Diapositiva 13 enlaza a un prototipo en Canva (no accedido). |
| S05 | `Sistema Integral de Gestión de Laboratorio presntacion a empresa.pdf` | PDF | Propuesta técnica comercial presentada a la empresa | 12 páginas | `30d371c0` | COMPLETA | Texto extraído de las 12 páginas y revisión visual. Propone microservicios, 14 meses, Hostinger, Brevo. |
| S06 | `Laboratory_Digital_Twin_Platform.pdf` | PDF (solo imágenes) | Presentación comercial generada con NotebookLM | 13 páginas | `63b4fd17` | COMPLETA | Sin texto extraíble; las 13 páginas se revisaron visualmente. Menciona "hasta 10 tipos de informes reales", microservicios (YARP, .NET 10, Angular 20), costos Hostinger + Brevo USD 37,99/mes. |
| S07 | `Carta de Auspicio.pdf` | PDF firmado | Auspicio de Assaylab Cía. Ltda. (CENAIN), alcance funcional acordado y compromiso de entregar 10 informes de referencia | 3 de julio de 2026 | `1f69cfee` | COMPLETA | 2 páginas. Firmada electrónicamente (FirmaEC). Contiene datos personales (cédula, correo): **no se reproducen en el repositorio**. |
| S07b | `Formato_carta_de_auspiciosigned1_260703_101242_signed-signed.pdf` | PDF | — | — | `1f69cfee` | DUPLICADO de S07 | Hash idéntico. |
| S08 | `CartaAceptacionGuia.pdf` | PDF | Aceptación del profesor guía | 03/03/2026 | `974581ee` | COMPLETA | 1 página; título del trabajo vacío en el formulario. |
| S09 | `FORMATO DE INGRESO DE MUESTRAS-1.pdf` | PDF (exportado de hoja de cálculo) | Formato real de la empresa: "Requerimiento de servicio – datos del cliente y muestra" | Revisión 01, Fecha Rev. 16/01/2024 | `77375c98` | COMPLETA | 4 páginas (la hoja está partida en 4 páginas A4); texto y revisión visual. Es el **único formato real** de la empresa disponible. |
| S10 | `ANEXOS MC REV.21.doc` | DOC (Word 97) | Anexos del Manual de Calidad rev. 21: organigrama y pirámide documental del SGC | REV. 21 | `d653295e` | COMPLETA | Convertido con LibreOffice a DOCX y PDF; 2 páginas revisadas visualmente (Anexo I organigrama, Anexo II estructura documental: manual, procedimientos, instructivos, formatos, documentos externos). |
| S11 | `Jira capstone fotos JIRA.docx` | DOCX (capturas) | Estado del tablero Jira: sprints 1-5, cronograma, resumen | Capturas tomadas el día de creación del tablero | `71bcea33` | COMPLETA | 7 capturas revisadas: 50 incidencias, todas "Tareas por hacer", ningún sprint iniciado, 0 finalizadas. |
| S12 | `C4 Nivel 1 – Contexto del Sistema Integral de Gestión de Laboratorio (Current).png` | PNG | Diagrama de contexto C4 N1 | "Current" | `34d48733` | COMPLETA | Revisado visualmente; mismo contenido que la Figura 4 de S03. |
| S13 | `ishikawa.jpg.jpeg` | JPEG | Diagrama de Ishikawa | — | `fb134a2d` | COMPLETA | Revisado visualmente; mismo contenido que la Figura 2 de S03. |
| S14 | Archivo privado de formatos recibido el 2026-10-21 | ZIP: 10 PDF, 10 XLS y 1 XLSX | Informes históricos, registros y referencia de cálculo de sodio | Mixto | `a1b07bea` | PARCIAL | Los 10 PDF, los 10 XLS y el XLSX se revisaron en modo lectura. La contraseña protege la escritura de los XLS, no impide su consulta. No se versionaron originales ni datos personales. Evidencia sanitizada: `docs/evidencias/T-000/README.md`. |

### Fuentes mencionadas pero no disponibles

| ID | Fuente | Referencia | Impacto |
|---|---|---|---|
| X01 | Diez (10) informes de laboratorio de referencia | S07 p.1-2 | **RECIBIDO PARCIALMENTE en S14**: 10 PDF revisados; permiten modelar la estructura, pero no sustituyen la validación institucional del catálogo. |
| X02 | Formato de cotización y lista de precios de la empresa | S02 l.5, l.28-32 | Bloqueante para plantilla de cotización y precios reales (D-05). |
| X03 | Formato de orden de trabajo | S02 l.28-32 | Bloqueante para la plantilla de OT (D-05). |
| X04 | Formato de informe final con y sin encabezado | S02 l.28-32 | **PARCIAL**: S14 aporta ejemplos finales; falta plantilla editable, variante sin encabezado y reglas vigentes de firma/QR. |
| X05 | "Documento de Tita" | S01 §2, §12 | Resuelto: es S03 (D-11). |
| X06 | Entrevista en video a la Dra. Vivien Hernández (Anexo I de S03) | Enlace SharePoint en S03 | NO ACCEDIDO. El contenido relevante está resumido en S03. |
| X07 | Prototipo en Canva | S04 diapositiva 13 | NO ACCEDIDO. Los prototipos equivalentes están en S03 (figuras 9-36). |
| X08 | Organigrama "Figura 3" de S03 | S03 §1.2 | Está en S03 como imagen (revisado) y en S10. |

## 3. Repositorios

| ID | Repositorio | Remoto | Ramas remotas | Commit inspeccionado | Estado | Hallazgos |
|---|---|---|---|---|---|---|
| R-BE | Backend `Assaylab_Back` | `github.com/JOURT1/Assaylab_Back` (privado) | `main`, `developer` (ambas en el mismo commit) | `151723e` "chore: initialize backend repository" | COMPLETA | **Repositorio vacío**: el commit no contiene archivos. No hay código, pruebas, CI ni documentación. |
| R-FE | Frontend `Assaylab_Front` | `github.com/JOURT1/Assaylab_Front` (privado) | `main`, `develop` (ambas en `0f2e00e`) al inventariar. `developer` se creó el 2026-09-29 desde `develop` por D-01 | `0f2e00e` "chore: initialize AssayLab frontend" | COMPLETA (código propio) | Angular 20.3 + PrimeNG 20 + SSR (Express). Reciclado de un proyecto de restaurantes. Pantallas del flujo del laboratorio son **maquetas con datos fijos**; no consumen API salvo login/registro/parámetros heredados. Ver §3.1. |

### 3.1 Detalle del frontend (código propio revisado)

| Ruta | Estado real |
|---|---|
| `src/app/app.routes.ts` | 17 rutas; 13 pantallas del flujo renderizadas por un único componente de maqueta `flujo-laboratorio`. Guardas solo verifican token; **no hay autorización por rol**. |
| `src/app/core/services/auth.service.ts` | Login contra `POST {api}/auth/login` y `GET {api}/auth/userinfo` (API inexistente). **Credenciales de demostración embebidas `admin`/`admin`** que otorgan sesión de administrador sin backend (defecto de seguridad DEF-01). Tokens en `localStorage`. |
| `src/environments/*.ts` | `apiBaseUrl` `http://localhost:5000` (dev) y `/api` (prod). Configuración OAuth heredada con `clientSecret` embebido en el SPA (DEF-02). |
| `src/app/modules/solicitud` | Formulario de solicitud con estado local; `onSubmit` solo escribe en consola. Campos no coinciden con el formato real S09 (DEF-03). Genera números aleatorios `SOL-` y `ORD-` en el cliente (DEF-04). |
| `src/app/modules/flujo-laboratorio` | 13 pantallas estáticas (cotización, portal, pagos, OT, bandejas, resultados, correcciones, informe, entrega, auditoría) con datos de ejemplo. Útiles como referencia visual; no funcionales. |
| `src/app/modules/register` | Registro público de usuarios. Contradice S02 (las cuentas de cliente las crea el sistema). DEF-05. |
| `src/app/modules/parametros`, `core/services/parametro.service.ts` | Heredado: CRUD contra `/parameters-api`. No está enrutado. |
| `src/app/shared/components/*` | 25 componentes reutilizables de formularios/tablas (PrimeNG). Reutilizables. |
| `src/app/app.spec.ts` | 2 pruebas; 1 falla (espera un `h1` "Hello, AssayLab" que no existe). |
| `README.md` | Declara flujo de ramas `main` (producción) y `develop` (integración/staging). |

Línea base ejecutada el 2026-09-29 UTC en EQUIPO no identificado (Node 22.14.0, npm 10.9.2):
- `npm ci`: OK.
- `npx ng build`: OK (bundle servidor + navegador, 9 rutas prerenderizadas).
- `npx ng test --watch=false --browsers=ChromeHeadless`: **2 ejecutadas, 1 aprobada, 1 fallida** (`App should render title`). Fallo preexistente registrado como DEF-06.

### 3.2 Exclusiones de lectura documentadas

| Elemento | Motivo |
|---|---|
| `Assaylab_Front/node_modules/`, `dist/`, `.angular/` | Dependencias y artefactos generados (ignorados por `.gitignore`). |
| `Assaylab_Front/package-lock.json` | Revisado solo para confirmar versiones resueltas; no contiene lógica. |
| `Assaylab_Front/public/img/*` | Imágenes de marca (logo Assaylab, imagen de login). |
| Historial previo del frontend (`4a8c40e` y anteriores) | Pertenece al proyecto de restaurantes; el commit `0f2e00e` eliminó ~10 300 líneas de ese dominio. |

## 4. Jira

| ID | Fuente | Estado | Detalle |
|---|---|---|---|
| J | Proyecto Jira "Gomezcoello-Suarez", clave `GS`, sitio `udla-team-q2p0la5a.atlassian.net`, tablero 306 | **COMPLETA por API (2026-09-29)**: 50 incidencias leídas con paginación (descripciones, etiquetas, enlaces, tipos, estados, transiciones, campo Sprint). Situación inicial antes del acceso: | No se dispone de la URL del sitio Atlassian ni del correo de la cuenta dueña del token. Un token de API de Atlassian Cloud requiere autenticación Basic `correo:token` contra `https://<sitio>.atlassian.net`. No se configuraron variables `JIRA_*` en esta computadora. El estado de Jira se tomó de las capturas S11 y de la tabla 23 de S03 (instantánea de la fecha de creación del tablero). Ver D-10. |

Contenido verificado en capturas (S11) y en S03 tabla 23:
- 50 incidencias: 6 épicas (GS-1, GS-5, GS-16, GS-23, GS-32, GS-47), 20 historias, 24 tareas, 0 subtareas, 0 errores.
- Todas en estado "Tareas por hacer"/"To Do". Ningún sprint iniciado. Sin responsables asignados.
- Sprints: S1 21 sep–9 oct, S2 12–30 oct, S3 2–20 nov, S4 23 nov–11 dic, S5 14 dic 2026–8 ene 2027.
- Estimaciones originales: historias 1d; tareas 2d/3d/4d (1d = 8 h). Total 616 h.
- Prioridades: 21 Highest, 25 High, 4 Medium.
- No se pudieron leer: descripciones, criterios de aceptación, comentarios, adjuntos, enlaces entre incidencias, campos personalizados, workflow y transiciones disponibles.

## 5. Punto de continuidad de lectura

Lectura de fuentes locales: **terminada**. Pendientes de lectura, por falta de acceso o de material:
1. Jira por API (requiere D-10).
2. X01–X05 (requieren entrega de la empresa o identificación por el usuario).
3. X06–X07 (opcionales; su contenido está cubierto por S03).

Siguiente punto de lectura al obtener acceso: `GET /rest/api/3/project/GS`, luego `POST /rest/api/3/search/jql` con `project = GS ORDER BY key` paginando con `nextPageToken` hasta agotar resultados; después, por incidencia: descripción, criterios, comentarios, enlaces y transiciones.
