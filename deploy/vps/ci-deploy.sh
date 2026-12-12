#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
[[ ${GITHUB_REF:-} =~ ^refs/heads/(developer|main)$ ]] || { echo 'Rama no desplegable.' >&2; exit 64; }
[[ ${GITHUB_EVENT_NAME:-} == push || ${GITHUB_EVENT_NAME:-} == workflow_dispatch ]] || exit 64
[[ ${COMPONENT:-} =~ ^(backend|frontend)$ ]] || exit 64
[[ ${GITHUB_SHA:-} =~ ^[a-f0-9]{40}$ ]] || exit 64
: "${DEPLOY_HOST:?}" "${DEPLOY_PORT:?}" "${DEPLOY_USER:?}" "${DEPLOY_SSH_KEY:?}" "${DEPLOY_KNOWN_HOSTS:?}"
mkdir -p "$HOME/.ssh"
printf '%s\n' "$DEPLOY_SSH_KEY" > "$HOME/.ssh/assaylab-deploy"
printf '%s\n' "$DEPLOY_KNOWN_HOSTS" > "$HOME/.ssh/assaylab-known-hosts"
chmod 600 "$HOME/.ssh/assaylab-deploy" "$HOME/.ssh/assaylab-known-hosts"
trap 'rm -f "$HOME/.ssh/assaylab-deploy" "$HOME/.ssh/assaylab-known-hosts" images.tar.gz' EXIT
if [[ "$COMPONENT" == backend ]]; then
    for target in api migrator provisioning; do
        docker build --pull --target "$target" --label "org.opencontainers.image.revision=$GITHUB_SHA" --tag "assaylab-$target:$GITHUB_SHA" .
    done
    docker save "assaylab-api:$GITHUB_SHA" "assaylab-migrator:$GITHUB_SHA" "assaylab-provisioning:$GITHUB_SHA" | gzip -1 > images.tar.gz
else
    docker build --pull --label "org.opencontainers.image.revision=$GITHUB_SHA" --tag "assaylab-web:$GITHUB_SHA" .
    docker save "assaylab-web:$GITHUB_SHA" | gzip -1 > images.tar.gz
fi
# First deployment waits for the approved counterpart; later updates are serialized on the VPS.
for attempt in {1..30}; do
    result=0
    ssh -T -i "$HOME/.ssh/assaylab-deploy" -p "$DEPLOY_PORT" \
        -o BatchMode=yes -o IdentitiesOnly=yes -o StrictHostKeyChecking=yes \
        -o UserKnownHostsFile="$HOME/.ssh/assaylab-known-hosts" -o ConnectTimeout=20 \
        -o ServerAliveInterval=30 -o ServerAliveCountMax=5 \
        "$DEPLOY_USER@$DEPLOY_HOST" "deploy $GITHUB_SHA $GITHUB_RUN_NUMBER" < images.tar.gz || result=$?
    if [[ "$result" == 0 ]]; then exit 0; fi
    if [[ "$result" != 75 ]]; then exit "$result"; fi
    sleep 20
done
echo 'No llego el primer paquete aprobado del otro repositorio.' >&2
exit 75
