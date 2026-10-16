# Evidencia T-008 — saneamiento UX

Fecha: 2026-10-16. Frontend: Angular 20. Código publicado: `FE@d8acfac46247ee186e2383e0d9aee857386e78e0`.

## Cambios verificados

- dashboard basado en acciones habilitadas, sin conteos de roles/permisos;
- encabezado sin notificación ficticia;
- menú sin pagos, OT, resultados, informes o auditoría antes de su implementación;
- rutas futuras protegidas muestran una página neutral, no maquetas estáticas;
- solicitud, cotización y catálogo no muestran jerga de API, servidor o permisos;
- correos ficticios `@assaylab.local` retirados como valores de respaldo.

## Pruebas

| Comando o recorrido | Resultado |
| --- | --- |
| `npm ci` | instalación limpia correcta |
| `npm run check:security` | aprobado |
| `npm audit --omit=dev` | 0 vulnerabilidades de producción |
| `npm run build` | aprobado con Angular 20.3.34 |
| `npm run test:ci` | 70/70 aprobadas |
| Playwright: login | 200 y redirección al cambio obligatorio de clave |
| Playwright: dashboard/solicitud/catálogo/cotización | render correcto y 0 errores de consola |
| Playwright: ruta futura | página “Función aún no disponible”; no maqueta engañosa |

Capturas crudas sanitizadas:

- `Assaylab_Front/output/playwright/T-008/dashboard-admin.png`
- `Assaylab_Front/output/playwright/T-008/solicitud.png`
- `Assaylab_Front/output/playwright/T-008/catalogo.png`
- `Assaylab_Front/output/playwright/T-008/cotizacion.png`
- `Assaylab_Front/output/playwright/T-008/modulo-no-disponible.png`

Capturas seleccionadas versionadas con la evidencia:

![Dashboard administrativo saneado](capturas/dashboard-admin.png)

![Formulario de solicitud](capturas/solicitud.png)

![Catálogo y listas versionadas](capturas/catalogo.png)

![Cotización sin jerga técnica](capturas/cotizacion.png)

![Estado neutral para una función futura](capturas/modulo-no-disponible.png)

## Riesgo aceptado de herramientas de desarrollo

El árbol de producción reporta cero vulnerabilidades. `npm audit` completo mantiene ocho avisos altos transitivos en Karma/Chokidar/Braces. Al 2026-10-16 no existe una versión corregida y compatible de `braces`/Karma; la sugerencia automática implica un downgrade mayor incompatible. No llegan a la imagen Nginx de ejecución. Se mantiene seguimiento y no se usa `npm audit fix --force`.

## Estado de revisión

La validación se repitió sobre el SHA exacto en un worktree detached. El agente QA automático independiente de GitHub aprobó instalación, reglas de commits, seguridad, auditoría de producción, build y pruebas en el run `38910643835`. GS-76 cumple sus criterios técnicos y puede cerrarse.
