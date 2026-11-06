# Cierre integrado local — 2026-11-06

## Alcance confirmado

Par de código preparado sobre `developer`:

- Backend: `066e5b2`.
- Frontend: `34a41ef`.
- `main` no fue modificado.

La entrega reúne:

- fórmulas versionadas con variables, constantes, dependencias, cálculos derivados y casos de prueba;
- campos universales de solicitud y presentación de resultados;
- reconstrucción de procesos históricos sin convertir los PDF originales en emisiones de AssayLab;
- firma y sello independientes para autorización y PDF final;
- correos HTML distintos para recuperación de contraseña y configuración de usuario;
- catálogo comercial protegido para procesos futuros;
- seguimiento comercial consolidado, feedback global e interfaz de informes reorganizada;
- dashboard responsive con logotipo legible, fotografía institucional, iconos y animación reducida accesible.

## Verificaciones ejecutadas

### Frontend

- `npm ci`: correcto.
- `npm run check:security`: correcto.
- `npm audit --omit=dev --audit-level=high`: 0 vulnerabilidades en dependencias de ejecución.
- `npm run build`: correcto.
- `npm run test:ci`: 145/145 aprobadas.
- Revisión visual del dashboard: escritorio 1440×1000 y móvil 390×844; se corrigieron desbordamiento horizontal y saludo largo.

### Backend

- `dotnet restore AssayLab.sln --locked-mode`: correcto.
- `dotnet build AssayLab.sln --no-restore -m:1 -p:UseSharedCompilation=false -nodeReuse:false`: 0 advertencias y 0 errores.
- pruebas unitarias: 68/68 aprobadas.
- revisión de patrones sensibles sobre archivos modificados: sin credenciales, claves privadas, JWT ni contraseñas versionadas.

## Límites y trabajo pendiente

- La suite de integración PostgreSQL no se declara aprobada: el arnés automatizado vigente depende de Testcontainers y no contó con un motor compatible durante este cierre.
- `dotnet format --verify-no-changes` detectó normalización pendiente de espacios y finales de línea en fuentes y migraciones.
- No se aplicaron las migraciones nuevas ni se modificaron datos/configuración en Supabase.
- No se envió correo real ni se modificó la configuración de Brevo.
- Falta recorrido autenticado de los flujos afectados contra la API y Supabase reales.
- Falta aceptación institucional de fórmulas, firma, sello y presentación PDF.
- Jira no fue accesible desde la sesión; no se cambiaron estados, fechas, estimaciones ni sprints.

Las credenciales continúan fuera de Git. Para cualquier migración administrativa de Supabase, el usuario debe introducir la clave de forma oculta en una terminal; nunca debe recuperarse del historial del chat.
