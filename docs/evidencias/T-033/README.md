# Evidencia T-033 — Motor de fórmulas versionadas

## Resultado

Se implementó el motor seguro y la administración Angular 20 de fórmulas versionadas. El incremento es técnicamente utilizable con datos sintéticos, pero se mantiene rotulado como **PROTOTIPO — NO VÁLIDO PARA EMISIÓN** hasta validar las reglas oficiales del laboratorio.

Par publicado: `BE@efa0916 + FE@4d2104c` sobre `developer`.

## Implementación

- Modelo PostgreSQL `formula_version` y `formula_variable`, con versión única por análisis y una sola versión activa.
- Definiciones y variables inmutables; solo estado y vigencia pueden cambiar.
- Activación serializable que retira la versión previa sin alterar históricos.
- Intérprete decimal de gramática cerrada y cultura invariante; sin ejecución de código arbitrario.
- Límites de longitud, variables, nodos y profundidad para reducir agotamiento de recursos.
- API `/api/v1/formulas` para listar, crear, probar y activar; OpenAPI versionado.
- Permiso `FORMULAS_GESTIONAR` para ADMIN y DIRECCION_TECNICA.
- Interfaz Angular 20 para seleccionar análisis, declarar variables, crear versiones, simular y activar.
- Valores y resultados decimales transportados como texto canónico para conservar precisión en el navegador.

## Pruebas ejecutadas

| Control | Resultado |
|---|---|
| `dotnet format ... --verify-no-changes` | Aprobado |
| Build Release .NET 10 | 0 errores, 0 advertencias |
| Unitarias backend | 54/54 aprobadas |
| Integración PostgreSQL completa | 76/76 aprobadas |
| Integración focal T-033 | 2/2 aprobadas |
| OpenAPI focal | 7/7 aprobadas antes del ajuste final; contrato regenerado y prueba contractual aprobada |
| Build Angular 20 | Aprobado |
| Pruebas frontend | 111/111 aprobadas |
| Seguridad frontend y dependencias | Aprobadas; 0 vulnerabilidades de producción altas |

La primera ejecución PostgreSQL detectó una expectativa incorrecta del test para una expresión hostil. La API ya devolvía `422` sin ejecutar código; el parser la rechazaba antes como variable no declarada. Se corrigió la expectativa y la regresión completa quedó verde.

## Casos cubiertos

- Precisión decimal, redondeo determinista y cultura invariante.
- Variable faltante, división por cero, desbordamiento, sintaxis y función no permitida.
- Expresiones hostiles sin compilación, reflexión ni ejecución.
- Acceso denegado a ANALISTA y permitido a roles administradores.
- Creación V1/V2, retiro automático, conservación histórica y una activa por análisis.
- Migración desde cero, auditoría append-only y contrato OpenAPI.

## Limitaciones y trazabilidad

- Las fórmulas y métodos usados son sintéticos; no constituyen reglas oficiales.
- Faltan los diez informes anonimizados solicitados en T-000 para cerrar la aceptación institucional PR-RES-02.
- T-032 implementará la captura dinámica y persistencia de resultados; T-033 no guarda valores de análisis.
- La revisión independiente posterior a los SHA finales no pudo ejecutarse por límite temporal de capacidad de los revisores. No se inventa su aprobación; se mantiene como control pendiente antes del cierre definitivo en Jira.

