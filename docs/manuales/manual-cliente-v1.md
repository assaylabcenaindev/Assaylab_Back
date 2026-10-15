# Manual guía del cliente

Sistema AssayLab · Versión: 1.0-prototipo · Fecha: 2026-10-15

> **PROTOTIPO — NO VÁLIDO PARA ENTREGA FINAL.** Este documento usa únicamente instrucciones generales y no contiene URL, datos personales, precios, resultados, credenciales ni canales de soporte reales. Se actualizará con capturas sanitizadas cuando el portal del cliente esté integrado y probado.

## 1. Propósito y alcance

Esta guía explica el recorrido previsto para que un cliente externo active su cuenta, ingrese al portal, proteja su clave, revise una cotización y registre su decisión.

La versión 1.0-prototipo permite validar el contenido y la estructura del manual antes de incorporar las pantallas definitivas. No acredita que el portal, los informes o el código QR estén disponibles en producción.

## 2. Disponibilidad de funciones

| Función | Estado al emitir este prototipo |
| --- | --- |
| Contenido de activación, acceso y seguridad | Documentado en T-028 |
| Activación y portal del cliente | Previsto para T-021 |
| Descarga del PDF de cotización desde el portal | Prevista para T-021 |
| Informes finales en el portal | Previstos para T-052 |
| Código QR del informe | Previsto para T-050/T-053 |
| URL, soporte y capturas definitivas | Pendientes de confirmación |

## 3. Antes de empezar

Cuando el portal esté habilitado, el cliente necesitará:

- correo electrónico registrado por el laboratorio;
- enlace de activación vigente recibido por correo;
- navegador actualizado; y
- conexión segura a Internet.

Antes de escribir una clave, compruebe que la dirección use HTTPS y corresponda al dominio oficial comunicado por el laboratorio. El sistema no enviará contraseñas por correo: cada cliente definirá la suya mediante un enlace temporal y de un solo uso.

## 4. Activar la cuenta

1. Abra el mensaje de activación enviado por AssayLab.
2. Seleccione el enlace de activación sin copiarlo ni reenviarlo.
3. Escriba una clave nueva que cumpla las reglas mostradas en pantalla.
4. Repita la clave para confirmarla.
5. Seleccione **Activar cuenta**.

El enlace tendrá vencimiento y solo podrá consumirse una vez. Si está vencido o ya fue utilizado, el portal mostrará un mensaje general y deberá solicitarse un nuevo enlace al laboratorio. El enlace y su token nunca deben incluirse en una captura o solicitud de soporte.

## 5. Ingresar y cerrar sesión

1. Abra la dirección oficial comunicada por el laboratorio.
2. Compruebe el dominio y la conexión HTTPS.
3. Escriba su correo electrónico y su clave.
4. Seleccione **Ingresar**.
5. Al terminar, abra el menú de usuario y seleccione **Cerrar sesión**.

En un equipo compartido, no permita que el navegador guarde la clave y cierre también la ventana al finalizar.

## 6. Cambiar la clave y recuperar el acceso

Para cambiar la clave con una sesión iniciada:

1. Abra el menú de usuario.
2. Seleccione **Seguridad** y luego **Cambiar clave**.
3. Escriba la clave actual.
4. Ingrese y confirme la nueva clave.
5. Guarde el cambio y vuelva a iniciar sesión si el portal lo solicita.

Si olvidó la clave, utilice **Recuperar acceso** cuando esta opción esté habilitada. El mensaje de recuperación no revelará si una dirección pertenece a una cuenta. Su enlace también vencerá y será de un solo uso. Si la opción aún no está disponible, deberá usarse el canal de soporte que el laboratorio confirme.

## 7. Revisar procesos

Al integrar T-021, la página principal mostrará únicamente los procesos asociados a la cuenta autenticada. Un proceso podrá incluir:

- número de orden;
- estado actual;
- cotización vigente e historial de versiones; y
- línea de tiempo de decisiones.

Un cliente no deberá ver procesos ni documentos de otra cuenta. Si observa información que no reconoce, cierre sesión y notifíquelo por el canal oficial sin compartir capturas con datos sensibles.

## 8. Revisar una cotización

Cuando el portal esté integrado:

1. Abra el proceso correspondiente.
2. Seleccione la cotización vigente.
3. Revise análisis, cantidades, valores, observaciones y versión.
4. Descargue el PDF si necesita conservar una copia.
5. Verifique que el PDF descargado corresponda a la misma versión mostrada.

Una versión reemplazada se conservará para consulta histórica, pero no admitirá una nueva decisión.

## 9. Responder una cotización

| Acción | Cuándo usarla | Resultado previsto |
| --- | --- | --- |
| Aprobar | Está de acuerdo con la versión vigente. | Registra la aprobación y permite continuar el flujo administrativo. |
| Rechazar | No desea continuar con el proceso. | Registra el rechazo definitivo según las reglas aprobadas. |
| Solicitar recotización | Necesita cambios o aclaraciones. | Exige un comentario y envía la solicitud de revisión al laboratorio. |

Antes de confirmar, compruebe la versión y lea el resumen de la acción. La solicitud de recotización deberá explicar el cambio requerido, por ejemplo: ajustar el alcance, agregar una muestra, retirar un análisis o corregir un dato. No escriba contraseñas, tokens ni información sensible en el comentario.

## 10. Informes y código QR

La consulta de informes finales pertenece a T-052 y el código QR a T-050/T-053. Cuando estén implementados y probados, esta sección se actualizará con el recorrido real.

Como regla de seguridad, un QR no sustituirá la autorización: el portal deberá exigir sesión y comprobar que el documento pertenece a la cuenta. No comparta informes ni códigos QR con personas no autorizadas.

## 11. Buenas prácticas de seguridad

- No comparta su clave ni la reutilice en otros servicios.
- No reenvíe enlaces de activación o recuperación.
- Compruebe dominio y HTTPS antes de iniciar sesión.
- Cierre sesión en equipos compartidos.
- No publique cotizaciones, informes ni códigos QR.
- Reporte mensajes sospechosos mediante el canal oficial confirmado por el laboratorio.

## 12. Problemas frecuentes

| Situación | Acción recomendada |
| --- | --- |
| El enlace venció o ya fue usado. | Solicite un nuevo enlace al laboratorio. |
| No puede ingresar. | Revise correo y clave; use recuperación cuando esté disponible. |
| No aparece un proceso esperado. | Compruebe la cuenta utilizada y contacte al laboratorio. |
| La cotización requiere cambios. | Use **Solicitar recotización** y explique el cambio sin incluir datos sensibles. |
| La descarga no inicia o indica integridad inválida. | No use el archivo; vuelva a intentar y reporte el incidente. |
| Aparece información que no reconoce. | Cierre sesión y comuníquelo inmediatamente por el canal oficial. |

## 13. Soporte pendiente de confirmación

La URL del portal, el correo, el teléfono y el horario de atención serán incorporados únicamente cuando el laboratorio los confirme. Este prototipo no publica direcciones ni contactos ficticios.

## 14. Control de versión

| Versión | Fecha | Estado | Cambios |
| --- | --- | --- | --- |
| 1.0-prototipo | 2026-10-15 | Revisión técnica | Estructura v1, activación, acceso, cambio de clave, cotización, decisión y seguridad. |

Pendientes para la edición final: capturas sanitizadas del portal, URL y soporte oficiales, validación del laboratorio, y comprobación de los recorridos T-021/T-052/T-053. Las capturas futuras usarán datos sintéticos y excluirán barra de dirección, parámetros, tokens y datos personales.
