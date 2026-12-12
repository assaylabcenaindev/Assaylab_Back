#!/usr/bin/env bash
set -Eeuo pipefail
source /opt/assaylab/bin/common.sh
for environment in staging production; do
    environment_load "$environment"
    compose up -d --wait --wait-timeout 150 postgres
    if [[ -f "$ENV_DIR/initialized" && ! -f "$ENV_DIR/disabled" ]]; then
        compose up -d --wait --wait-timeout 180 api web
    fi
done
docker compose -f /opt/assaylab/edge/compose.yml up -d
