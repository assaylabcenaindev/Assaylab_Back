#!/usr/bin/env bash
set -Eeuo pipefail
source /opt/assaylab/bin/common.sh
backup_one() (
    local environment=$1
    exec 9>"/run/lock/assaylab-${environment}.lock"
    flock -w 600 9
    environment_load "$environment"
    local was_running=false
    local api_id
    api_id=$(compose ps --status running -q api)
    if [[ -n "$api_id" ]]; then was_running=true; fi
    trap 'if $was_running; then compose up -d --wait --wait-timeout 180 api web; fi' EXIT
    if $was_running; then compose stop -t 30 api; fi
    "$ROOT/bin/backup.sh" "$environment" daily
    python3 - "$environment" <<'PY'
import datetime
import pathlib
import re
import shutil
import sys

environment = sys.argv[1]
if environment not in ('staging', 'production'):
    raise ValueError('Entorno no permitido')
root = pathlib.Path('/opt/assaylab/backups') / environment
cutoff = datetime.datetime.now().timestamp() - 14 * 86400
for item in root.iterdir():
    if (not item.is_symlink() and item.is_dir()
            and item.resolve().parent == root.resolve()
            and re.fullmatch(r'\d{8}T\d{6}Z-(daily|predeploy|prerollback|manual)', item.name)
            and item.stat().st_mtime < cutoff):
        shutil.rmtree(item)
PY
)
backup_one staging
backup_one production
