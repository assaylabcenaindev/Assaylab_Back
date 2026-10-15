# Auditoría de cierre del Sprint 1

**Fecha:** 2026-10-15  
**Par regresionado:** `BE@78eef26db31cbbeea7d2d877e32b7a81d289892f + FE@fbaa720251079114687b3378e2dd1fd1d2bbe3e5`  
**Angular:** línea 20  
**Entorno:** API local, PostgreSQL 17 en Docker y SPA Angular 20.

## Conclusión ejecutiva

El incremento R1 `login → solicitud → cotización` está implementado, persistido, probado y documentado. La evidencia adicional por rol cierra las brechas técnicas de T-002, T-003 y T-010. No obstante, **Sprint 1 no debe presentarse como cerrado institucionalmente** mientras falten los insumos oficiales T-000 y la comprobación de privilegios de base de datos de T-004. Los formatos, precios y reglas usados continúan identificados como prototipos sintéticos.

## Matriz de roles comprobada

| Rol | Menú visible | Rutas permitidas comprobadas | Rutas denegadas comprobadas | Catálogo HTTP |
| --- | --- | --- | --- | --- |
| ADMIN | Menú completo | Usuarios, catálogo y auditoría | — | Lectura y administración `200`; posee `PRECIOS_GESTIONAR` |
| SECRETARIA | Dashboard, Solicitud, Cotización, Pago | `/solicitud`, `/cotizacion` | Usuarios, catálogo administrativo y auditoría redirigen a dashboard | Lectura `200`; administración y precios `403` |
| ANALISTA | Dashboard, Órdenes, Resultados | `/ordenes-analista`, `/registro-resultados` | Solicitud, catálogo administrativo y auditoría redirigen | Lectura `200`; administración y precios `403` |
| DIRECCION_TECNICA | Menú completo | Catálogo, usuarios, auditoría y autorización | — | Administración `200`; POST vacío llegó a validación `400`, confirmando autorización; posee `PRECIOS_GESTIONAR` |
| AUDITOR | Dashboard, Auditoría | `/auditoria` | Solicitud, usuarios, catálogo y órdenes redirigen | Lectura `200`; administración y precios `403` |

En todos los roles, `login` y `me` respondieron correctamente. Las claves fueron leídas de `user-secrets` y no se almacenaron en capturas ni documentación.

## Evidencia visual

- `capturas/admin-dashboard.png`
- `capturas/admin-catalogo.png`
- `capturas/secretaria-dashboard.png`
- `capturas/analista-dashboard.png`
- `capturas/direccion-tecnica-dashboard.png`
- `capturas/direccion-tecnica-catalogo.png`
- `capturas/auditor-dashboard.png`
- `capturas/auditor-auditoria.png`

## Estado verificable por tarea

| Tarea | Dictamen |
| --- | --- |
| T-001a, T-001b, T-001c, T-005 y T-015 | Completadas y con pruebas publicadas |
| T-002 y T-003 | Alcance técnico completado: API, recuperación, revocación, guardas, menús y recorrido por cinco roles |
| T-006 | Gobierno implementado; requiere sincronizar copias documentales y conciliación final de estados |
| T-010 | Alcance técnico completado con datos sintéticos; permisos positivos y negativos comprobados |
| T-011 y T-012 | Alcance técnico completado y recorrido S09 persistente; aceptación del laboratorio y datos oficiales permanecen externos |
| T-013, T-014 y T-016 | R1 cerrado técnicamente con QA independiente y navegador |
| T-004 | Captura de auditoría implementada; falta ejecutar con un usuario operativo restringido y demostrar que `UPDATE/DELETE` son rechazados |
| T-000 | Insumos oficiales no recibidos; no puede declararse completada por el equipo técnico |

## Qué se puede demostrar

1. Iniciar sesión con cada rol local y explicar por qué cambia el menú.
2. Intentar una ruta administrativa con Secretaría, Analista o Auditor y observar la redirección segura.
3. Administrar catálogo con ADMIN o Dirección Técnica y mostrar que un rol sin permiso recibe `403`.
4. Registrar y recargar una solicitud S09 con muestras y análisis.
5. Crear, recalcular, emitir y volver a cargar una cotización persistida.

Esta auditoría separa deliberadamente el cierre técnico del cierre institucional: no atribuye aprobación del laboratorio a pruebas automatizadas.
