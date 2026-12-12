#!/usr/bin/env bash
set -Eeuo pipefail
source /opt/assaylab/bin/common.sh
environment_load "${1:-}"
destination="$ROOT/backups/$ENVIRONMENT/$(date -u +%Y%m%dT%H%M%SZ)-${2:-manual}"
mkdir -p "$destination"
chmod 700 "$destination"
compose exec -T postgres pg_dump -U postgres -d assaylab --format=custom --no-owner --no-privileges > "$destination/postgresql.dump"
compose exec -T postgres pg_restore --list < "$destination/postgresql.dump" > "$destination/postgresql.list"
if docker volume inspect "assaylab-${ENVIRONMENT}_documentos-data" >/dev/null 2>&1; then
    volume_path=$(docker volume inspect --format '{{.Mountpoint}}' "assaylab-${ENVIRONMENT}_documentos-data")
    tar -C "$volume_path" -czf "$destination/documentos.tar.gz" .
fi
cp -a "$SECRET_DIR" "$destination/secrets"
if [[ -f "$ENV_DIR/release.env" ]]; then cp "$ENV_DIR/release.env" "$destination/release.env"; fi
(cd "$destination"; find . -type f ! -name SHA256SUMS -print0 | sort -z | xargs -0 sha256sum > SHA256SUMS)
printf '%s\n' "$destination"
