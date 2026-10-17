# T-021 - Portal seguro del cliente

## Estado y trazabilidad

- Jira: GS-14 y GS-15.
- Fecha de validación local: 2026-10-17.
- Backend final validado localmente: `BE@86cc87753046502889433ed07201e2b3687329aa`.
- Frontend validado inicialmente: `FE@fc941ea5d3c5598b9a331ac29d388584ec029063`.
- Frontend final validado: `FE@38f755747eac43342b3640eb8948c10c32bc6249`.
- Estado: **EN QA**. La función principal del portal está implementada; PR-POR-04 no se cierra hasta incorporar la notificación interna de T-025.

No se declara T-021 terminada mientras falten la revisión independiente final del par corregido, la publicación de los commits y PR-POR-04.

## Alcance implementado

- La primera emisión para un cliente nuevo crea una cuenta `CLIENTE` bloqueada y asociada al cliente.
- El enlace de activación vence, se consume una sola vez y se almacena únicamente como hash SHA-256.
- El cliente define su propia clave; el sistema no genera ni envía contraseñas.
- El correo local de activación incluye la cotización y el manual del cliente.
- El portal lista únicamente los procesos de la cuenta autenticada.
- El detalle muestra avance, versiones de cotización y la versión vigente.
- La descarga del PDF verifica propietario e integridad antes de devolver el archivo.
- Aprobar, rechazar y solicitar recotización son operaciones idempotentes y auditadas.
- La recotización exige comentario; una versión reemplazada no admite respuesta.
- Angular mantiene layouts y rutas separados para portal y panel interno.
- Una cuenta multirrol conserva el panel interno como inicio y puede abrir el portal si tiene el permiso correspondiente.
- La activación cierra una sesión previa antes de permitir el acceso con la nueva cuenta.

## Verificaciones automatizadas

| Control | Resultado |
| --- | --- |
| Formato backend | Aprobado |
| Compilación backend Release | 0 errores y 0 advertencias |
| Pruebas unitarias backend | 36/36 aprobadas |
| Pruebas PostgreSQL | 70/70 aprobadas; incluye 4/4 pruebas HTTP específicas del portal |
| Seguridad preventiva frontend | Aprobada |
| Auditoría de dependencias de producción | 0 vulnerabilidades |
| Compilación Angular 20 | Aprobada |
| Pruebas frontend corregido | 94/94 aprobadas |
| QA independiente frontend | Aprobada para `FE@38f7557`; roles, sesión y contraste conformes |
| QA independiente backend | Núcleo aprobado para `BE@86cc877`; 4/4 pruebas HTTP correctivas aprobadas |
| Revisión visual del manual | 6/6 páginas sin recortes ni superposiciones |

## Recorrido integrado comprobado

Se ejecutó un entorno aislado con PostgreSQL 17, migraciones desde cero, API en `127.0.0.1:5087` y Angular 20 en `127.0.0.1:4600`. Los datos fueron sintéticos y el contenedor temporal se retiró al finalizar.

El recorrido comprobó:

1. emisión de una primera cotización y creación de la cuenta cliente;
2. activación de un solo uso y retirada inmediata del token de la URL;
3. acceso al portal con la clave definida por el cliente;
4. listado y detalle del proceso propio `2026-00001`;
5. descarga del PDF y coincidencia de su SHA-256 con el almacenado;
6. solicitud de recotización con comentario;
7. persistencia de la decisión después de recargar; y
8. redirección de un cliente que intenta abrir directamente `/dashboard`.

La regresión automatizada adicional comprobó una sola cuenta para dos procesos con el mismo correo, un solo enlace de activación, rechazo definitivo, recotización válida con comentario, caducidad vía HTTP y descarga positiva con comparación del hash persistido.

SHA-256 del PDF de cotización descargado: `94b8c01007bc9dba436f2dffa50a6d9c93f98a7089f2a9aaa10911deeb378714`.

Los archivos de correo que contenían el enlace ya consumido se eliminaron después de la prueba. No se conservaron tokens, claves, cookies ni datos personales en la evidencia.

## Evidencia visual sanitizada

- [Cuenta activada](capturas/01-activacion-completada.png)
- [Procesos propios](capturas/02-procesos-propios.png)
- [Cotización y decisión](capturas/03-cotizacion-y-decision.png)
- [Recotización persistida](capturas/04-recotizacion-persistida.png)

## Resultado por criterio

| Criterio | Estado | Evidencia |
| --- | --- | --- |
| PR-POR-01, una sola cuenta cliente | Implementado y probado | Migración, pruebas HTTP y recorrido integrado |
| PR-POR-02, activación segura y correo | Implementado y probado localmente | Token con hash, vencimiento, consumo único, correo local y manual |
| PR-POR-03, decisiones | Implementado y probado | Estados, 409, 422, idempotencia y recorrido de recotización |
| PR-POR-04, auditoría y notificación | Parcial | Auditoría implementada; notificación interna pendiente de T-025 |
| PR-POR-05, aislamiento | Implementado y probado | Acceso cruzado devuelve 404 y el documento exige propietario |

## Límites y decisiones pendientes

- T-025 debe crear la notificación interna derivada de la decisión del cliente.
- La definición empresarial del rechazo definitivo D-16 sigue pendiente; no se realiza eliminación física.
- El proveedor local de correo no acredita entrega real; Amazon SES se integra posteriormente con credenciales externas al repositorio.
- El manual continúa identificado como prototipo hasta recibir URL, soporte y validación institucional.
- Los informes finales y QR pertenecen a T-050, T-052 y T-053.
