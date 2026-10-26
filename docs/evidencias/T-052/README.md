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

## Verificación remota

- Backend final `e3b8115` y frontend final `22ee428`, publicados en `developer`.
- [QA backend 40248451781](https://github.com/JOURT1/Assaylab_Back/actions/runs/40248451781): 62 unitarias y 81 integraciones PostgreSQL aprobadas.
- [QA frontend 40248167567](https://github.com/JOURT1/Assaylab_Front/actions/runs/40248167567): seguridad, auditoría productiva, build y 129 pruebas aprobadas.

## Pendiente operativo

- Aplicar la migración en Supabase y comprobar aislamiento con dos clientes reales de prueba.
- Escanear el QR desde un segundo dispositivo en el entorno desplegado.
