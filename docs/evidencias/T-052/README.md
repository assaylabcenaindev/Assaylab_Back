# Evidencia T-052 — Informes en el portal

Fecha de corte: 2026-10-23.

## Implementado

- Listado exclusivo de informes `Emitido` pertenecientes a clientes asociados a la cuenta autenticada.
- Descarga por identificador con la misma comprobación de propietario y verificación SHA-256.
- Evento de auditoría en cada descarga.
- Ruta QR con token opaco que redirige al proceso; el destino Angular exige autenticación de cliente.
- Pantalla `Mis informes` con número de orden, versión, fecha de emisión y descarga PDF.

## Verificación local

- Build Angular aprobado.
- Pruebas frontend: 129/129 aprobadas.
- Pruebas de servicio y componente para listado/descarga aislada aprobadas.
- Seguridad y rutas declaradas en OpenAPI aprobadas.

## Pendiente operativo

- Aplicar la migración en Supabase y comprobar aislamiento con dos clientes reales de prueba.
- Escanear el QR desde un segundo dispositivo en el entorno desplegado.
