# Bandejas de órdenes con filtros y alcance por rol

- **Disponibles para tomar** lista las órdenes pendientes o en proceso. Una orden activa puede asignarse a varios analistas.
- **Mis análisis** lista las órdenes activas asignadas al usuario.
- **Finalizadas** lista las órdenes con los ensayos completados, incluidas las enviadas a Informes de resultados. Administración ve todas. Las cuentas técnicas ven las órdenes en las que completaron un análisis o que enviaron a informe.
- **Todas las órdenes**, para Secretaría, permite consultar el avance del laboratorio.

Los filtros se guardan por pestaña mientras el módulo permanece abierto. PostgreSQL filtra por código o muestra, analista asignado por nombre o correo, estado, prioridad y rango de fecha de creación en hora de Ecuador continental. La consulta ordena y devuelve 20 filas como máximo antes de obtener los datos complementarios de cada fila.

## Verificación local

- La lectura autenticada de Administración antes del cambio devolvió cero filas en Finalizadas. Después devuelve la orden 2026-00001 como Enviada a informe. La misma orden aparece para el analista participante y queda fuera para la cuenta técnica ajena. La vista global de consulta rechaza al analista con HTTP 403.
- En Supabase, las búsquedas por muestra, estado, analista, prioridad y fecha incluyeron o excluyeron la orden según el filtro. Un rango invertido devolvió HTTP 400. La consulta global de Finalizadas registró un p95 de 594 ms en cinco lecturas consecutivas con la API iniciada.
- Compilaciones de frontend y backend, 221 pruebas frontend, 96 pruebas unitarias backend y 11 pruebas de contrato aprobadas. La regresión PostgreSQL de alcance se compiló y queda para un entorno con Testcontainers.
- Frontend y API disponibles en los puertos 460 y 5587. Revisión visual manual. Cambios locales sin migración, commit, push ni despliegue.
