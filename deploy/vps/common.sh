#!/usr/bin/env bash
# This file is installed root-owned; it never reads configuration from a checkout.
set -Eeuo pipefail
umask 077
ROOT=${ASSAYLAB_ROOT:-/opt/assaylab}

environment_load() {
    local environment=${1:-}
    [[ "$environment" =~ ^(staging|production)$ ]] || { echo 'Entorno no permitido.' >&2; return 64; }
    ENVIRONMENT=$environment
    ENV_DIR="$ROOT/$environment"
    SECRET_DIR="$ROOT/secrets/$environment"
    unset API_IMAGE MIGRATOR_IMAGE PROVISIONING_IMAGE WEB_IMAGE BACKEND_RUN FRONTEND_RUN
    set -a
    # These files are created by the administrator, never by a deployment key.
    source "$SECRET_DIR/compose.env"
    if [[ -f "$ENV_DIR/release.env" ]]; then source "$ENV_DIR/release.env"; fi
    set +a
    export API_IMAGE=${API_IMAGE:-assaylab-api:uninitialized}
    export MIGRATOR_IMAGE=${MIGRATOR_IMAGE:-assaylab-migrator:uninitialized}
    export PROVISIONING_IMAGE=${PROVISIONING_IMAGE:-assaylab-provisioning:uninitialized}
    export WEB_IMAGE=${WEB_IMAGE:-assaylab-web:uninitialized}
}

compose() {
    docker compose --project-name "assaylab-$ENVIRONMENT" \
        --env-file "$SECRET_DIR/compose.env" -f "$ROOT/compose.yml" "$@"
}

migrations_sha256() {
    compose exec -T postgres psql -U postgres -d assaylab -At -v ON_ERROR_STOP=1 \
        -c 'SELECT "MigrationId" FROM assaylab."__EFMigrationsHistory" ORDER BY "MigrationId";' | sha256sum | cut -d ' ' -f 1
}

release_write() {
    local temporary
    temporary=$(mktemp "$ENV_DIR/release.env.XXXXXX")
    printf '%s\n' "API_IMAGE=$API_IMAGE" "MIGRATOR_IMAGE=$MIGRATOR_IMAGE" \
        "PROVISIONING_IMAGE=$PROVISIONING_IMAGE" "WEB_IMAGE=$WEB_IMAGE" \
        "BACKEND_RUN=${BACKEND_RUN:-0}" "FRONTEND_RUN=${FRONTEND_RUN:-0}" > "$temporary"
    chmod 600 "$temporary"
    mv -f -- "$temporary" "$ENV_DIR/release.env"
}
