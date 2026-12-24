#!/bin/bash
set -euo pipefail

# Each authorized key is bound to one application by its forced command.
[[ $# -eq 1 ]] || exit 64
allowed_service=$1
read -r operation service revision extra <<< "${SSH_ORIGINAL_COMMAND:-}"
[[ "$operation" == deploy-image && "$service" == "$allowed_service" && -z "${extra:-}" ]] || exit 64
case "$service" in admin|account|auth|dine) ;; *) exit 64 ;; esac
[[ "$revision" =~ ^[0-9a-f]{40}$ ]] || exit 64
exec /usr/bin/sudo -n /usr/local/sbin/huzstudio-frontend-deploy-image "$service" "$revision"
