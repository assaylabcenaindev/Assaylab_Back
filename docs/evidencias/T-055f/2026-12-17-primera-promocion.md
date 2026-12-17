# Primera promocion a produccion — 2026-12-17

## Autorizacion y candidata

El usuario autoriza por escrito en esta conversacion promover frontend y backend desde la rama de desarrollo a `main`, incluidas migraciones y plantillas, con su CI/CD y el ambiente de produccion separado en la VPS. La decision esta registrada en `docs/planificacion/DECISIONES_Y_BLOQUEOS.md`. No se solicita importar cuentas ni datos de prueba.

Base funcional exacta previamente desplegada y aprobada en staging:

- BE@807afb09088ac8a86d20cec2d0e1e69ea2354487; [CI/CD](https://github.com/assaylabcenaindev/Assaylab_Back/actions/runs/49978331241).
- FE@4c5c7b3075a1977ff24fac5e1e61e596bcdf6601; [CI/CD](https://github.com/assaylabcenaindev/Assaylab_Front/actions/runs/49978321830).
- Backend: 171 unitarias y 254 integraciones PostgreSQL. Frontend: build y 417 pruebas. Login y salud HTTPS 200; cuatro plantillas activas, una por tipo.

Los commits de autorizacion/coordinacion no cambian el codigo funcional, Dockerfiles, workflows ni dependencias de esa candidata. Antes de adelantar `main` se comprueba la ascendencia y se conserva la historia, sin force push. Las ramas iniciales eran BE@151723ef7dca8c4d397b43a303756580c5b9d785 y FE@0f2e00eb02ec5ad9ff96274869c0e30cac5d34b7.

## Preflight observado

- Staging: esquema de 56 tablas, seis cuentas de prueba y cuatro plantillas V1 sin imagenes institucionales cargadas; sin clientes, solicitudes ni cotizaciones.
- Produccion: PostgreSQL saludable, esquema de aplicacion vacio, sin inicializar; red y volumen propios y sin puertos publicados.
- Credenciales PostgreSQL de administrador, migrador y aplicacion diferentes entre ambientes.
- GitHub Environment `production` de ambos repositorios limitado a `main`, con variables de host/puerto/usuario/URL, host key fijada y secreto SSH propio de cada componente. Usuario de despliegue bloqueado para password y con dos llaves restringidas.
- Respaldo de la base/configuracion de produccion anterior a la promocion creado. No se restaura ni se sobrescribe staging.
- Produccion conserva `ASPNETCORE_ENVIRONMENT=Production`; las semillas de catalogo y formulas de desarrollo estan deshabilitadas. La semilla institucional del producto garantiza las cuatro plantillas sin reemplazar versiones activas configuradas.

## Puerta de despliegue y verificacion

Cada workflow de `main` ejecuta las mismas comprobaciones que desarrollo y solo despues habilita el job con el Environment `production`. Se construyen imagenes etiquetadas por el SHA aprobado, se transfieren por SSH restringido y el receptor verifica su revision. La primera entrega espera ambos componentes, prepara roles, ejecuta migraciones, concede permisos minimos y crea un solo ADMIN inicial desde secretos privados. El usuario cambia esa clave al primer ingreso.

La comprobacion posterior debe registrar el par real de imagenes, salud de API/web/PostgreSQL, HTTPS/login/cookie, migraciones aplicadas, cuatro plantillas equivalentes, una cuenta de produccion, acceso de la API sin DDL, volumenes/redes separados y respaldo inicial restaurado en un PostgreSQL temporal aislado. Los resultados de ejecucion se guardan en el registro local sanitizado de la operacion y en los runs de `main`; este commit no anticipa la conclusion de su propio workflow.

## Limites conservados

No se declara aceptacion visual/de negocio, configuracion de logo/firma/sello que no existe en staging, ni envio SMTP real. El hostname TLS temporal permite operar mientras se prepara el DNS corporativo. Copia externa diaria permanente y SMTP definitivo siguen pendientes en T-055d/T-056. No se cambian estados, fechas, estimaciones ni sprints de Jira.
