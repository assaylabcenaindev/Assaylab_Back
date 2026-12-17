# Arquitectura y relaciones de datos

Versión 1.0 · 2026-12-17 · GS-48 / GS-49. Diagramas de implementación; no representan aceptación manual del laboratorio.

## C4 nivel 2: contenedores por ambiente

```mermaid
flowchart LR
  U[Usuarios internos y clientes] -->|HTTPS| C[Caddy / TLS]
  G[GitHub Actions] -->|SSH restringido / imágenes por SHA| R[Receptor root / bloqueo]
  subgraph E[Un ambiente: staging o production]
    N[Nginx / Angular 20] -->|/api y /health| A[API .NET 10]
    A -->|Npgsql / rol sin DDL| P[(PostgreSQL 17)]
    A --> D[(Documentos privados)]
    M[Migrador / identidad DDL] --> P
    W[Worker de correo] --> P
    W -. SMTP al habilitarlo .-> S[Proveedor externo]
  end
  C -->|loopback| N
  R --> M
  R --> A
  R --> N
  B[Respaldo diario coordinado] --> P
  B --> D
  B --> L[(Respaldo privado local)]
```

El diagrama se instancia dos veces con proyectos, redes, volúmenes y secretos diferentes. Caddy y Docker son servicios compartidos del host; eso no fusiona las bases. SMTP permanece deshabilitado en la VPS. La copia externa recurrente no se representa como implementada.

## C4 nivel 3: componentes de la API

```mermaid
flowchart TB
  H[Endpoints HTTP / contratos] --> I[Autenticación y autorización vigente]
  H --> X[Casos de uso Application]
  I --> X
  X --> C[Catálogo / solicitudes / cotizaciones / pagos]
  X --> T[OT / resultados / correcciones]
  X --> F[Informes / portal / documentos]
  C --> O[Entidades y reglas Domain]
  T --> O
  F --> O
  X --> P[AssayLabDbContext / EF Core]
  P --> A[Auditoría / UTC / inmutabilidad]
  F --> Q[Generadores PDF / origen y hash]
  Q --> D[Almacenamiento privado]
  X --> B[Outbox transaccional]
  B --> W[ProcesadorCorreo / IProveedorCorreo]
```

Las capas están en `src/AssayLab.Api`, `Application`, `Domain` e `Infrastructure`. Migrador y aprovisionador son ejecutables separados. La definición persistente está en `AssayLabDbContext` y las migraciones; los permisos base en `Permisos.cs`.

## Nivel 4: colaboración de código durante la emisión

```mermaid
sequenceDiagram
  participant U as Usuario autorizado
  participant E as Endpoints de informes
  participant D as InformeResultados
  participant G as GeneradorPdfInformeResultadosQuest
  participant A as IAlmacenamientoArchivos
  participant P as AssayLabDbContext
  U->>E: Autorizar / emitir (versión e idempotencia)
  E->>P: Leer informe, plantilla e imágenes autorizadas
  E->>D: Validar estado y transición
  E->>G: Generar documento con origen, firma y QR
  G-->>E: Contenido PDF
  E->>A: Conservar referencia privada cuando corresponda
  E->>P: Persistir emisión, referencia/hash y correo de salida
  P-->>E: Confirmar transacción y trazabilidad
  E-->>U: Informe emitido
```

Este diagrama de colaboración no afirma atomicidad entre disco y base. El almacenamiento y la reconstrucción se verifican con integraciones de documentos. `AssayLabDbContext.ProtegerDocumentosInmutables` y las transiciones de `InformeResultados` conservan versión, autor y motivo. El token público no equivale a una sesión del cliente.

## ER del expediente y seguridad

```mermaid
erDiagram
  CLIENTE ||--o{ SOLICITUD : presenta
  SOLICITUD ||--o{ MUESTRA : contiene
  SOLICITUD ||--o{ SOLICITUD_ANALISIS : solicita
  ANALISIS ||--o{ SOLICITUD_ANALISIS : referencia
  ANALISIS ||--o{ FORMULA_VERSION : versiona
  FORMULA_VERSION ||--o{ FORMULA_VARIABLE : define
  FORMULA_VERSION ||--o{ FORMULA_CONSTANTE : define
  SOLICITUD ||--o{ COTIZACION : versiona
  COTIZACION ||--o{ COTIZACION_LINEA : contiene
  SOLICITUD ||--o| REGISTRO_PAGO : registra
  SOLICITUD ||--o| ORDEN_TRABAJO : origina
  ORDEN_TRABAJO ||--o{ ORDEN_TRABAJO_ANALISIS : desglosa
  MUESTRA ||--o{ ORDEN_TRABAJO_ANALISIS : identifica
  ORDEN_TRABAJO_ANALISIS ||--o| RESULTADO_ANALISIS : registra
  RESULTADO_ANALISIS ||--o{ RESULTADO_CAMPO : detalla
  RESULTADO_ANALISIS ||--o{ CORRECCION_RESULTADO : conserva
  ORDEN_TRABAJO ||--o{ INFORME_RESULTADOS : versiona
  PLANTILLA_DOCUMENTO ||--o{ INFORME_RESULTADOS : presenta
  INFORME_RESULTADOS ||--o{ REVISION_INFORME : recibe
  USUARIO ||--o{ USUARIO_ROL : pertenece
  ROL ||--o{ USUARIO_ROL : asigna
  ROL ||--o{ ROL_CLAIM : autoriza
  USUARIO ||--o{ TOKEN_ACTUALIZACION : renueva
  USUARIO ||--o{ FIRMA_USUARIO : titular
  USUARIO ||--o{ SELLO_USUARIO : titular
  USUARIO ||--o| CUENTA_PORTAL : accede
  CUENTA_PORTAL ||--o{ CUENTA_PORTAL_CLIENTE : vincula
  CLIENTE ||--o{ CUENTA_PORTAL_CLIENTE : vincula
```

Es una vista funcional, no un inventario exhaustivo de columnas e índices. El modelo físico completo, incluyendo correo, notificaciones, archivos, históricos, tokens y Data Protection, es `src/AssayLab.Infrastructure/Persistence/Migrations/AssayLabDbContextModelSnapshot.cs`. Ese snapshot y las migraciones se versionan con cada entrega. Ante una diferencia, prevalece la definición EF del SHA probado.
