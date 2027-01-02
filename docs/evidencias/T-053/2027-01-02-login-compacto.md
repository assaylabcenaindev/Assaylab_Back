# Inicio de sesión compartido y compacto — 2027-01-02

El usuario considera excesivo el párrafo de primera solicitud/cotización porque
el acceso también atiende a administrativos. Se retira ese párrafo y se resume
la indicación general a «Ingresa con tu correo y contraseña». No se modifican
formularios, autenticación, permisos, activación, recuperación ni navegación.

Reserva publicada antes de editar: 3a1be89cb8bb306d4242f57317cea2e57d0b1ec6.
Revisión funcional frontend: 0fa86229a0a80820cb46eda1383a696fe813d108.
Compilación, control de fuente y 427 pruebas existentes aprobados; auditoría npm
de dependencias de producción sin vulnerabilidades. No se agregan pruebas que
solo repitan el texto. CI y despliegue de developer aprobados:

- [Workflow de staging](https://github.com/assaylabcenaindev/Assaylab_Front/actions/runs/53264954504).

Comprobación HTTPS en staging: /login y /health/ready 200. El archivo compilado
de login servido coincide por SHA-256 con el construido localmente; contiene la
indicación breve y no contiene el bloque first-access ni la frase retirada.
Sin validación visual automatizada. No requiere migraciones ni cambios del
backend de aplicación y no modifica datos de negocio.

Después de comprobar staging se promovió a main por fast-forward, por la
autorización vigente del usuario. La ejecución del pipeline de producción se
comprueba separadamente; el registro final de SHA y workflows se adjunta a
GS-46 y al TXT de entrega. Este documento registra controles ya realizados,
sin anticipar un resultado del pipeline todavía en curso al escribirlo.
El cierre posterior es documental y no modifica la aplicación.
