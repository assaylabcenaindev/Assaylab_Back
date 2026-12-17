#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
environment=${1:-}
component=${2:-}
request=${3:-}
[[ "$environment" =~ ^(staging|production)$ ]] || exit 64
[[ "$component" =~ ^(backend|frontend)$ ]] || exit 64
[[ "$request" =~ ^deploy\ ([a-f0-9]{40})\ ([1-9][0-9]{0,14})$ ]] || { echo 'Orden de despliegue no permitida.' >&2; exit 64; }
sha=${BASH_REMATCH[1]}
run=${BASH_REMATCH[2]}
if [[ ${4:-} == --validate-only ]]; then printf '%s %s %s %s\n' "$environment" "$component" "$sha" "$run"; exit 0; fi
[[ $(id -u) == 0 ]] || exit 77
source /opt/assaylab/bin/common.sh
environment_load "$environment"
mkdir -p "$ROOT/incoming"
archive=$(mktemp "$ROOT/incoming/${environment}-${component}-${sha}.XXXXXX.gz")
trap 'rm -f -- "$archive"' EXIT
# The deployment transport accepts a bounded Docker image archive, never a shell or a path.
head -c 1800000000 > "$archive"
gzip -t "$archive"
gzip -dc "$archive" | docker load
if [[ "$component" == backend ]]; then
    images=(assaylab-api assaylab-migrator assaylab-provisioning)
else
    images=(assaylab-web)
fi
for image in "${images[@]}"; do
    revision=$(docker image inspect --format '{{index .Config.Labels "org.opencontainers.image.revision"}}' "$image:$sha")
    [[ "$revision" == "$sha" ]] || { echo 'La imagen no corresponde al commit probado.' >&2; exit 65; }
done
exec 9>"/run/lock/assaylab-${environment}.lock"
flock -w 600 9
environment_load "$environment"
previous=$(mktemp "$ENV_DIR/previous.XXXXXX")
trap 'rm -f -- "$archive" "$previous"' EXIT
had_previous=false
if [[ -f "$ENV_DIR/release.env" ]]; then cp "$ENV_DIR/release.env" "$previous"; had_previous=true; fi
if [[ "$component" == backend ]]; then
    if (( run < ${BACKEND_RUN:-0} )); then echo 'Entrega anterior a la version vigente; omitida.'; exit 0; fi
    export API_IMAGE="assaylab-api:$sha" MIGRATOR_IMAGE="assaylab-migrator:$sha" PROVISIONING_IMAGE="assaylab-provisioning:$sha"
    BACKEND_RUN=$run
else
    if (( run < ${FRONTEND_RUN:-0} )); then echo 'Entrega anterior a la version vigente; omitida.'; exit 0; fi
    export WEB_IMAGE="assaylab-web:$sha"
    FRONTEND_RUN=$run
fi
release_write
if [[ "$API_IMAGE" == *:uninitialized || "$WEB_IMAGE" == *:uninitialized ]]; then
    echo 'Esperando el primer paquete aprobado del otro repositorio.'
    exit 75
fi

rollback() {
    local failure=$?
    trap - ERR
    echo 'El despliegue fallo. Se intenta recuperar la version anterior de las aplicaciones.' >&2
    if $had_previous && ! grep -q ':uninitialized' "$previous"; then
        cp "$previous" "$ENV_DIR/release.env"
        environment_load "$environment"
        compose up -d --wait --wait-timeout 150 api web || true
    fi
    echo 'La base no se restaura automaticamente. El respaldo previo queda disponible para revision.' >&2
    exit "$failure"
}
trap rollback ERR
compose up -d --wait --wait-timeout 150 postgres
previous_migrations=''
if [[ -f "$ENV_DIR/initialized" ]]; then previous_migrations=$(migrations_sha256); fi
if [[ "$component" == backend || ! -f "$ENV_DIR/initialized" ]]; then
    compose stop api || true
    "$ROOT/bin/backup.sh" "$environment" predeploy
    export ConnectionStrings__AssayLab="Host=postgres;Port=5432;Database=assaylab;Username=postgres;Password=$POSTGRES_ADMIN_PASSWORD;Include Error Detail=false"
    export ASSAYLAB_MIGRATOR_PASSWORD=$POSTGRES_MIGRATOR_PASSWORD ASSAYLAB_APP_PASSWORD=$POSTGRES_APP_PASSWORD
    compose run --rm --no-deps -e ConnectionStrings__AssayLab -e ASSAYLAB_MIGRATOR_PASSWORD -e ASSAYLAB_APP_PASSWORD migrator roles-preparar
    export ConnectionStrings__AssayLab="Host=postgres;Port=5432;Database=assaylab;Username=assaylab_migrator;Password=$POSTGRES_MIGRATOR_PASSWORD;Options=-c role=assaylab_owner;Include Error Detail=false"
    compose run --rm --no-deps -e ConnectionStrings__AssayLab migrator migraciones-sin-roles
    export ConnectionStrings__AssayLab="Host=postgres;Port=5432;Database=assaylab;Username=postgres;Password=$POSTGRES_ADMIN_PASSWORD;Include Error Detail=false"
    compose run --rm --no-deps -e ConnectionStrings__AssayLab migrator permisos-finalizar
    unset ConnectionStrings__AssayLab ASSAYLAB_MIGRATOR_PASSWORD ASSAYLAB_APP_PASSWORD
    compose run --rm --no-deps migrator roles-sin-migrar
    if [[ ! -f "$ENV_DIR/initialized" ]]; then
        set -a
        source "$SECRET_DIR/admin.env"
        set +a
        compose run --rm --no-deps -e ASSAYLAB_ADMIN_PASSWORD provisioning admin-crear --email "$ADMIN_EMAIL" --nombre "Administrador $ENVIRONMENT"
        unset ASSAYLAB_ADMIN_PASSWORD
        touch "$ENV_DIR/initialized"
    fi
fi
compose up -d --wait --wait-timeout 180 api web
curl --fail --silent --show-error "http://127.0.0.1:$WEB_PORT/health/ready"
curl --fail --silent --show-error "http://127.0.0.1:$WEB_PORT/login" -o /dev/null
printf '%s\n' "$(date -u +%FT%TZ) BE=$API_IMAGE FE=$WEB_IMAGE componente=$component run=$run" >> "$ENV_DIR/deployments.log"
cp "$previous" "$ENV_DIR/previous-release.env"
if [[ -n "$previous_migrations" ]]; then
    printf '%s\n' "$previous_migrations" > "$ENV_DIR/previous-release.migrations.sha256"
else
    rm -f -- "$ENV_DIR/previous-release.migrations.sha256"
fi
echo "Entrega saludable: $environment $component $sha"
