#!/usr/bin/env bash
set -Eeuo pipefail
source /opt/assaylab/bin/common.sh
environment_load "${1:-}"
backup=${2:-}
[[ -d "$backup" ]] || { echo 'Indique el directorio de respaldo.' >&2; exit 64; }
backup=$(realpath "$backup")
[[ "$backup" == "$ROOT/backups/$ENVIRONMENT/"* ]] || exit 64
(cd "$backup"; sha256sum --check SHA256SUMS >/dev/null)
name="assaylab-restore-check-$ENVIRONMENT-$(date +%s)"
volume="${name}-data"
docker volume create --label assaylab.temporary=true "$volume" >/dev/null
cleanup() {
    docker rm -f "$name" >/dev/null 2>&1 || true
    if [[ $(docker volume inspect --format '{{index .Labels "assaylab.temporary"}}' "$volume") == true ]]; then
        docker volume rm "$volume" >/dev/null
    fi
}
trap cleanup EXIT
docker run -d --name "$name" --network none --memory 768m --pids-limit 128 \
    -e POSTGRES_HOST_AUTH_METHOD=trust -e POSTGRES_DB=assaylab \
    --mount "type=volume,source=$volume,target=/var/lib/postgresql/data" "$POSTGRES_IMAGE" >/dev/null
for attempt in {1..60}; do
    if docker exec "$name" sh -c 'test "$(cat /proc/1/comm)" = postgres && pg_isready -U postgres -d assaylab' >/dev/null 2>&1; then break; fi
    sleep 1
done
docker exec -i "$name" pg_restore -U postgres -d assaylab --no-owner --no-privileges --exit-on-error < "$backup/postgresql.dump"
docker exec "$name" psql -U postgres -d assaylab -v ON_ERROR_STOP=1 -c 'SELECT count(*) AS migraciones_restauradas FROM assaylab."__EFMigrationsHistory";'
if [[ -f "$backup/documentos.tar.gz" ]]; then tar -tzf "$backup/documentos.tar.gz" >/dev/null; fi
echo 'Restauracion aislada y hashes del respaldo comprobados.'
