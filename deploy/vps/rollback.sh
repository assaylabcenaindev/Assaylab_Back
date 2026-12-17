#!/usr/bin/env bash
# Reversion de aplicaciones a imagenes aprobadas; nunca modifica el esquema ni restaura datos.
set -Eeuo pipefail
umask 077
environment=${1:-}
backend_sha=${2:-}
frontend_sha=${3:-}
schema_sha=${4:-}
[[ "$environment" =~ ^(staging|production)$ ]] || exit 64
[[ "$backend_sha" =~ ^[a-f0-9]{40}$ && "$frontend_sha" =~ ^[a-f0-9]{40}$ && "$schema_sha" =~ ^[a-f0-9]{64}$ ]] || exit 64
[[ $# == 4 || ( $# == 5 && "$5" == --validate-only ) ]] || exit 64
if [[ ${5:-} == --validate-only ]]; then echo 'Solicitud de reversion valida.'; exit 0; fi
[[ $(id -u) == 0 ]] || exit 77
source /opt/assaylab/bin/common.sh
environment_load "$environment"
exec 9>"/run/lock/assaylab-${environment}.lock"
flock -w 600 9
environment_load "$environment"
[[ -f "$ENV_DIR/initialized" && -f "$ENV_DIR/release.env" ]] || exit 65
# El operador obtiene esta huella del registro del despliegue anterior. Si hubo
# migraciones distintas se exige un procedimiento especifico, no un downgrade.
[[ $(migrations_sha256) == "$schema_sha" ]] || { echo 'Esquema incompatible; reversion rechazada.' >&2; exit 65; }
for image in assaylab-api assaylab-migrator assaylab-provisioning; do
    [[ $(docker image inspect --format '{{index .Config.Labels "org.opencontainers.image.revision"}}' "$image:$backend_sha") == "$backend_sha" ]] || exit 65
done
[[ $(docker image inspect --format '{{index .Config.Labels "org.opencontainers.image.revision"}}' "assaylab-web:$frontend_sha") == "$frontend_sha" ]] || exit 65
current=$(mktemp "$ENV_DIR/rollback-current.XXXXXX")
cp "$ENV_DIR/release.env" "$current"
trap 'rm -f -- "$current"' EXIT
recover() {
    local failure=$?
    trap - ERR
    cp "$current" "$ENV_DIR/release.env"
    environment_load "$environment"
    compose up -d --wait --wait-timeout 180 api web || true
    echo 'Reversion fallida; se intento recuperar la entrega inicial.' >&2
    exit "$failure"
}
trap recover ERR
compose stop api
"$ROOT/bin/backup.sh" "$environment" prerollback
export API_IMAGE="assaylab-api:$backend_sha" MIGRATOR_IMAGE="assaylab-migrator:$backend_sha"
export PROVISIONING_IMAGE="assaylab-provisioning:$backend_sha" WEB_IMAGE="assaylab-web:$frontend_sha"
# Conserva los contadores actuales: un job antiguo no puede sobrescribir la reversion.
release_write
compose up -d --wait --wait-timeout 180 api web
curl --fail --silent --show-error "http://127.0.0.1:$WEB_PORT/health/ready"
curl --fail --silent --show-error "http://127.0.0.1:$WEB_PORT/login" -o /dev/null
printf '%s\n' "$(date -u +%FT%TZ) BE=$API_IMAGE FE=$WEB_IMAGE operacion=rollback esquema=$schema_sha" >> "$ENV_DIR/deployments.log"
echo "Reversion saludable: $environment BE=$backend_sha FE=$frontend_sha"
