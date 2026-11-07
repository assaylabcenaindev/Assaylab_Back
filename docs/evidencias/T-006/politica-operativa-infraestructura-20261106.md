# Evidencia de política operativa e infraestructura

Fecha: 2026-11-06  
Sesión: `EQUIPO-01-20261107T0240Z-politica-operativa-infraestructura`  
Tareas: T-006, T-007, T-051, T-055 y T-056  
Rama: `developer` en backend y frontend; `main` no interviene.

## Alcance solicitado

- Convertir en regla permanente la actualización documental, commit, push, CI y despliegue/verificación de cada cambio.
- Mantener `developer` como única rama ordinaria en ambos repositorios.
- Reflejar que Supabase se usa únicamente como PostgreSQL administrado temporal.
- Documentar la migración futura a PostgreSQL 17 nativo en VPS.
- Sustituir la alternativa histórica Amazon SES por el flujo decidido: Zoho Mail para buzón corporativo y Brevo para correo transaccional.
- Distinguir ejecución local, CI y despliegue remoto.

## Resultado documental

- Política canónica: `docs/operaciones/CICLO_CAMBIO_DESPLIEGUE.md`.
- Arquitectura actual/futura: `docs/operaciones/ARQUITECTURA_OPERATIVA_ACTUAL.md`.
- Reglas replicadas en `AGENTS.md`, `CONTRIBUTING.md`, protocolo, guías, decisiones, tareas, pruebas y READMEs.
- Los documentos vigentes ya no presentan Docker ni Amazon SES como requisitos operativos.
- La historia de entregas, fuentes y Jira no se reescribió; las menciones antiguas permanecen identificables como evidencia histórica.

## Hechos externos verificados

- El sitio público vigente del laboratorio usa `https://assaylabcenain.com.ec/`. El acceso/titularidad DNS debe comprobarse antes de cambiar registros.
- Zoho publica Mail Lite de 5 GB desde USD 1 por usuario/mes con facturación anual; impuestos, región y precio se vuelven a confirmar al comprar: <https://www.zoho.com/es-xl/mail/zohomail-pricing.html>.
- Brevo documenta SMTP mediante clave SMTP y no API key: <https://developers.brevo.com/docs/smtp-integration>.
- Brevo documenta la autenticación de dominio con su código, DKIM y DMARC: <https://help.brevo.com/hc/en-us/articles/12163873383186-Authenticate-your-domain-with-Brevo-Brevo-code-DKIM-DMARC>.

## Límites y pendientes reales

- No se modificaron Supabase, DNS, Zoho, Brevo, Jira, VPS, datos ni secretos.
- No existe todavía un destino remoto de staging/producción aprovisionado y autorizado en estos repositorios.
- Por ello, esta entrega puede quedar publicada y con CI aprobado, pero su estado de infraestructura es `PENDIENTE_DESPLIEGUE` hasta disponer de VPS/staging.
- La promoción a `main` y producción requiere autorización humana explícita.

## Verificación

- Publicación: `BE@4ecac52 + FE@5270db4`, ambos en `developer`; `main` no cambió.
- Validación local: `RESERVAS.json` válido, `git diff --check`, 8/8 pruebas de gobierno, 20/20 pruebas de planificación, enlaces Markdown internos y control preventivo frontend aprobados.
- Gobierno backend: [42331422844](https://github.com/JOURT1/Assaylab_Back/actions/runs/42331422844), aprobado.
- Calidad backend: [42331422756](https://github.com/JOURT1/Assaylab_Back/actions/runs/42331422756), formato y build aprobados, 71/71 unitarias y 91/91 integraciones PostgreSQL.
- Calidad frontend: [42331462883](https://github.com/JOURT1/Assaylab_Front/actions/runs/42331462883), reglas de commits, seguridad, auditoría de producción con 0 vulnerabilidades, build y 150/150 pruebas aprobados.
- La copia de planificación del frontend se sincronizó desde `BE@4ecac52` y pasó la verificación del manifiesto.
- No hubo despliegue remoto: el cierre permanece `PENDIENTE_DESPLIEGUE` hasta aprovisionar un destino autorizado.
