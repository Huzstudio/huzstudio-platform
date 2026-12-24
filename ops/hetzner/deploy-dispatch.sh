#!/bin/bash
set -euo pipefail

read -r operation service revision extra <<< "${SSH_ORIGINAL_COMMAND:-}"
[[ "$operation" == "deploy-image" && -z "${extra:-}" ]] || exit 64
case "$service" in public|admin|platform|dine) ;; *) exit 64 ;; esac
[[ ${#revision} -eq 40 && "$revision" != *[^0-9a-f]* ]] || exit 64
exec /usr/bin/sudo -n /usr/local/sbin/huzstudio-deploy-image "$service" "$revision"
