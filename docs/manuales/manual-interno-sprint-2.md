# Manual interno de Sprint 2

Documento histórico. Consulte el [manual por rol vigente](manual-roles-v1.md). La OT automática tras el pago ya está implementada; las referencias siguientes a trabajo futuro describen únicamente el Sprint 2.

## Confirmar un pago administrativo

Esta operación registra que la empresa comprobó el pago por un medio externo. No cobra al cliente ni consulta un banco.

1. Inicie sesión con una cuenta autorizada para registrar pagos.
2. Abra **Procesos** desde el menú principal.
3. Busque por cliente, identificación o número de orden.
4. La acción **Confirmar pago** aparece cuando la cotización vigente fue aprobada por el cliente.
5. Seleccione **Pagado** o **Pendiente de pago**, indique la fecha y, si existen, escriba la referencia y una observación.
6. Revise el mensaje de confirmación y compruebe el nuevo estado en la tabla.

Si la cotización no está aprobada, la aplicación rechaza el registro. Si se repite el envío por un problema de red, la clave de idempotencia evita duplicados. Una rectificación posterior conserva la trazabilidad del usuario y del cambio.

La orden de trabajo no se genera en esta pantalla todavía: pertenece a T-030. Cuando esa tarea se integre, confirmar **Pagado** disparará una única OT y ya no será posible volver a **Pendiente de pago** después de crearla.
