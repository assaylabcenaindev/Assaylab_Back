# ADR-0002 — Motor seguro de fórmulas versionadas

- Estado: aceptada para el prototipo técnico
- Fecha: 2026-10-20
- Tarea: T-033 / Jira GS-64

## Contexto

Los resultados calculados deben ser deterministas, auditables y reproducibles aunque una regla cambie después. Las fórmulas oficiales del laboratorio aún no han sido entregadas, por lo que este incremento usa exclusivamente ejemplos sintéticos identificados como no válidos para emisión.

## Decisión

Se implementa un intérprete propio de gramática cerrada sobre `decimal` de .NET. Admite constantes, variables declaradas, paréntesis, operadores `+`, `-`, `*`, `/`, `%` y las funciones de lista blanca `ABS`, `MIN`, `MAX` y `ROUND`. No usa `eval`, compilación dinámica, reflexión ni invocación de métodos arbitrarios.

Cada definición crea una versión inmutable con sus variables, unidades, escala y vigencia. Activar una versión retira la anterior dentro de una transacción serializable; los registros históricos conservan su versión. La entrada y salida decimal del contrato HTTP se representa como texto canónico con punto para evitar pérdida de precisión en JavaScript.

El evaluador limita la expresión a 2.000 caracteres, 32 variables, 256 nodos y 32 niveles. Rechaza variables no declaradas, formatos dependientes de cultura, división por cero, desbordamiento y funciones ajenas a la lista blanca con errores estables.

## Alternativas evaluadas

| Alternativa | Resultado |
|---|---|
| JavaScript `eval` o `Function` | Descartada por ejecución arbitraria y precisión numérica binaria. |
| Compilación dinámica de C# | Descartada por superficie de seguridad y complejidad operativa. |
| Biblioteca externa de expresiones | Reserva futura si las fórmulas oficiales requieren funciones que la gramática controlada no cubra. |
| Intérprete decimal de gramática cerrada | Elegida por control, portabilidad PostgreSQL/VPS y comportamiento determinista. |

## Consecuencias

- ADMIN y DIRECCION_TECNICA administran versiones mediante `FORMULAS_GESTIONAR`; ANALISTA no puede hacerlo.
- Ninguna modificación o eliminación reescribe variables o fórmulas existentes.
- La captura de resultados consumirá la versión activa en T-032.
- La aceptación institucional PR-RES-02 se completará con los casos históricos anonimizados cuando lleguen los insumos de T-000.

