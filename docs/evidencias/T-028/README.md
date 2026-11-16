# T-028 — Manual guía del cliente v1

## Versión vigente del contenido: guía 2.0 (cambio local)

Actualización 2026-11-13: [fuente v2](../../manuales/manual-cliente-v2.md), [PDF v2](../../manuales/manual-cliente-v2.pdf) y [evidencia vigente](2026-11-13-guia-cliente-v2.md). El comando de generación que aparece abajo produce ahora v2 por defecto. El contenido v1 y su evidencia se conservan como historial; no describen la interfaz actual. V2 permanece sin commit, push ni deploy por instrucción del usuario.

## Evidencia histórica de la versión 1

## Identificación

- Jira: GS-60
- Fecha de revisión: 2026-10-17
- Estado: **COMPLETADA COMO PROTOTIPO**
- Fuente: [`docs/manuales/manual-cliente-v1.md`](../../manuales/manual-cliente-v1.md)
- Entregable: [`docs/manuales/manual-cliente-v1-prototipo.pdf`](../../manuales/manual-cliente-v1-prototipo.pdf)
- SHA-256: `f9d65fb8c00d20ea69f95370c64c280ae8a462fa44b65b2a68a1ff1d9fdf558e`
- Código verificado: `BE@fd6442822c9088ce8df6a83ac02b9c7b0e861d84`
- CI: [QA backend 38778726690](https://github.com/JOURT1/Assaylab_Back/actions/runs/38778726690) y [gobierno 38778726642](https://github.com/JOURT1/Assaylab_Back/actions/runs/38778726642), aprobadas.
- Jira: GS-60 quedó `Finalizada`; la verificación posterior devolvió cero operaciones.

## Alcance entregado

El manual v1 documenta activación mediante enlace temporal de un solo uso, ingreso y cierre de sesión, cambio de clave, recuperación de acceso, revisión de procesos y cotizaciones, descarga, aprobación, rechazo, recotización y seguridad.

El PDF identifica en portada y pie de cada página que es un prototipo no válido para entrega final. La versión 1.1 incorpora capturas sanitizadas del recorrido real de T-021 y separa expresamente las funciones ya probadas de las notificaciones, informes, QR y canales institucionales todavía pendientes.

## Revisión independiente

La revisión documental independiente encontró cuatro brechas en el borrador integrado:

1. faltaba el PDF exigido por T-028;
2. la versión figuraba como `0.1 provisional` en lugar de v1 de prototipo;
3. faltaba el cambio de clave con sesión iniciada; y
4. la evidencia indicaba pendientes ya superados y redactaba funciones futuras como operativas.

Las cuatro observaciones fueron corregidas en la fuente y el PDF. El dictamen permite cerrar T-028 como **versión 1 de prototipo**, no como manual institucional final ni como prueba de T-021.

## Verificaciones

| Control | Resultado |
| --- | --- |
| Generación reproducible | Dos ejecuciones consecutivas produjeron el mismo SHA-256 |
| Render visual | 6/6 páginas inspeccionadas, sin recortes ni superposiciones |
| Texto extraíble | 8 117 caracteres; incluye advertencia, cambio de clave y recorrido del portal |
| Cifrado | No; el texto es seleccionable para accesibilidad y archivo académico |
| Datos sensibles | Sin URL, IP, correo, teléfono, credenciales, token, precios ni datos personales reales |
| Metadatos | Título, versión y autor del equipo; sin identidad personal ni herramientas de asistencia |
| Marcado de prototipo | Portada y pie visible en las seis páginas |

Comando reproducible:

```powershell
python -m pip install -r docs\manuales\requirements.txt
python docs\manuales\generar_manual_cliente.py
```

El generador detiene la creación si la fuente contiene URL local, dirección IP, correo, enlace o patrones comunes de token. Usa ReportLab 4.3.1 y conserva metadatos deterministas.

## Evidencia visual

- [Portada, alcance y matriz de disponibilidad](capturas/01-portada-y-alcance.png)
- [Decisión de cotización, seguridad y problemas frecuentes](capturas/02-decision-y-seguridad.png)

## Pendientes que no invalidan T-028

- URL y canales oficiales de soporte.
- Validación de redacción por el laboratorio.
- Verificación final del adjunto cuando se incorpore el proveedor de correo de producción.
- Actualización de informes y QR al cerrar T-050/T-052/T-053.

Estos puntos permanecen visibles porque dependen de integraciones o decisiones externas; no se inventaron datos para aparentar su cierre.
