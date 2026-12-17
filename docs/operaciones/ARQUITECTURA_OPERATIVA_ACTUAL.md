# Arquitectura operativa actual y transición prevista

Actualización 2026-12-17: staging y producción ya ejecutan Docker Compose con PostgreSQL 17 separado y CI/CD por rama. SMTP real sigue deshabilitado. Consulte la [arquitectura vigente](../manuales/arquitectura-vps-v1.md) y el [manual técnico](../manuales/manual-tecnico-v1.md). Las referencias siguientes a falta de VPS o de promoción son antecedentes históricos.

> Actualizacion autorizada 2026-12-11: el VPS utiliza Docker Compose con PostgreSQL por ambiente, Caddy TLS y Nginx para el SPA. Staging sigue `developer`; produccion se reserva a `main`. La nueva [guia OVH/CI-CD](VPS_OVH_CICD.md) prevalece sobre las propuestas nativas y las menciones historicas de ausencia de VPS de este documento. No se copian datos desde Supabase.


Actualizado: 2026-11-06. Este documento distingue lo que funciona hoy de la infraestructura futura. Los detalles de diseño están en `../planificacion/ARQUITECTURA.md`.

## 1. Tecnologías vigentes

| Capa | Tecnología vigente |
| --- | --- |
| Frontend | Angular 20, TypeScript 5.9, PrimeNG 20; SPA estática sin SSR productivo. |
| Backend | ASP.NET Core sobre .NET 10; monolito modular con Clean Architecture. |
| Persistencia | Entity Framework Core 10 + Npgsql 10 sobre PostgreSQL 17. |
| Identidad | ASP.NET Core Identity, JWT de acceso y refresh protegido; cuentas persistentes en PostgreSQL. |
| Documentos | QuestPDF, QR, archivos privados fuera de Git y metadatos/hash en PostgreSQL. |
| Correo | Bandeja de salida transaccional + adaptador SMTP genérico MailKit; Brevo es el proveedor SMTP actualmente comprobado. |
| Integración continua | GitHub Actions en `developer` para backend y frontend. |
| Secretos locales | `.NET User Secrets` asociados a `src/AssayLab.Api/AssayLab.Api.csproj`. |

## 2. Base de datos actual

Supabase se usa **solo como PostgreSQL administrado temporal**. La aplicación se conecta mediante Npgsql y conserva su propio esquema, migraciones EF, Identity, autorización, archivos y lógica de negocio.

No se utilizan Supabase Auth, Storage, Realtime, Edge Functions, Data API ni otras funciones propietarias. Esta restricción es intencional: permite migrar el sistema con `pg_dump`/`pg_restore` a PostgreSQL 17 nativo en la VPS sin reescribir los módulos de negocio.

La afirmación de portabilidad debe verificarse con respaldo, restauración limpia, permisos, migraciones, hashes del volumen documental y regresión. La guía está en [`POSTGRESQL_PORTABLE.md`](POSTGRESQL_PORTABLE.md).

## 3. Correo actual y objetivo

El código no depende de una API propietaria de Brevo: implementa `IProveedorCorreo` con SMTP configurable. En el entorno actual, Brevo ya fue comprobado por el usuario; sus credenciales permanecen fuera de Git.

El dominio `assaylabcenain.com.ec` ya fue comprado en Dominios del Ecuador, según confirmación del usuario el 2026-11-12. Aún falta verificar titularidad y acceso DNS. El objetivo corporativo es:

1. confirmar control DNS del dominio público `assaylabcenain.com.ec` antes de modificarlo;
2. contratar Zoho Mail Lite para el buzón corporativo requerido y asociar el dominio;
3. configurar MX y los registros que Zoho indique para recepción;
4. crear una cuenta Brevo definitiva separada de la cuenta temporal actual;
5. autenticar en Brevo el dominio/remitente mediante sus registros de verificación, DKIM y DMARC;
6. crear una **clave SMTP** de Brevo, no una API key, y cargarla en el gestor de secretos del entorno;
7. actualizar remitente, host y credenciales sin cambiar los casos de uso;
8. probar primero con lista permitida en staging y comprobar recepción, cabeceras y trazabilidad;
9. retirar la credencial anterior solo después de la prueba y conservar un procedimiento de reversión.

La referencia comercial de Zoho Mail Lite es USD 1 por usuario/mes para 5 GB con facturación anual; precio, impuestos y disponibilidad regional deben reconfirmarse al comprar. La compra no forma parte del código.

Brevo anuncia 300 envíos diarios en el plan gratuito; es una cuota de la cuenta, no una garantía de entrega ni un requisito implementado por la aplicación. El buzón Zoho se usará para recepción y la cuenta Brevo definitiva para envío SMTP. No se empleará Amazon SES.

## 4. Infraestructura futura en VPS

El destino previsto es una VPS Linux contratada y pagada por el laboratorio; el equipo implementará su configuración cuando reciba acceso autorizado. La VPS tendrá:

- Nginx y TLS para servir el SPA y enrutar `/api`;
- API .NET ejecutada con una identidad sin privilegios;
- PostgreSQL 17 nativo con roles separados para propietario, migraciones y aplicación;
- volumen privado y persistente para PDF, firmas, sellos y adjuntos;
- secretos por entorno fuera del repositorio;
- staging y producción aislados;
- respaldo lógico de PostgreSQL, copia del volumen documental, restauración probada y reversión;
- monitoreo de salud, disco, respaldo y correos fallidos.

## 5. Pendientes reales

| Pendiente | Evidencia de cierre |
| --- | --- |
| Aprovisionar VPS y acceso seguro | host, firewall, SSH por llave y responsable registrados sin exponer credenciales. |
| Crear staging aislado | URL, TLS, secretos, salud y smoke test del SHA exacto. |
| Migrar Supabase a PostgreSQL 17 | dump/restauración, roles, migraciones, conteos, hashes y regresión aprobados. |
| Migrar documentos | manifiesto y hashes coincidentes en el volumen destino. |
| Configurar Zoho Mail | dominio verificado, buzón activo y MX comprobados. |
| Crear Brevo definitivo | dominio/remitente autenticados, clave SMTP protegida y prueba de entrega. |
| Publicar DNS de correo | verificación de DKIM/DMARC y registros de Zoho/Brevo sin duplicados incompatibles. |
| Automatizar CD | despliegue del SHA aprobado, migración controlada, smoke test y reversión. |
| Autorizar producción | aprobación humana escrita de la candidata; solo entonces se evalúa la promoción de `developer` a `main`. |

Hasta completar estos controles, CI y ejecución local no se presentan como despliegue remoto.
