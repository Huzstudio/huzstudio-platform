#!/bin/bash
set -euo pipefail
umask 077

[[ $# -eq 2 ]] || exit 64
service=$1
revision=$2
case "$service" in
  admin) key=ADMIN_IMAGE ;;
  account) key=ACCOUNT_IMAGE ;;
  auth) key=AUTH_IMAGE ;;
  dine) key=DINE_IMAGE ;;
  *) exit 64 ;;
esac
[[ "$revision" =~ ^[0-9a-f]{40}$ ]] || exit 64
image="huzstudio/$service:$revision"
release_file=/opt/huzstudio-frontends/images.env
history=/var/lib/huzstudio/frontend-deploy
compose=/opt/huzstudio-frontends/compose.yaml
mkdir -p "$history"
exec 9>/run/lock/huzstudio-frontend-deploy.lock
flock 9
[[ -f "$release_file" && ! -L "$release_file" && $(stat -c '%u:%a' "$release_file") == '0:600' ]] || exit 65
archive=$(mktemp "$history/image.XXXXXX.tar.gz")
env_tmp=$(mktemp /opt/huzstudio-frontends/.images.XXXXXX)
backup=$(mktemp "$history/images.previous.XXXXXX")
cp -p "$release_file" "$backup"
compose_cmd=(docker compose -p huzstudio-frontends --project-directory /opt/huzstudio-frontends --env-file "$release_file" -f "$compose")
rollback_needed=false
cleanup() {
  result=$?
  trap - EXIT
  if [[ "$rollback_needed" == true ]]; then
    cp -p "$backup" "$env_tmp"
    mv -f "$env_tmp" "$release_file"
    if "${compose_cmd[@]}" up -d --no-deps --wait --wait-timeout 120 "$service"; then
      echo 'Rollout failed; previous release restored and healthy.' >&2
    else
      echo 'Rollout and rollback failed; operator intervention required.' >&2
    fi
  fi
  rm -f "$archive" "$env_tmp" "$backup"
  exit "$result"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

python3 -c '
import sys
limit = 500_000_000
total = 0
with open(sys.argv[1], "wb") as archive:
    while chunk := sys.stdin.buffer.read(1024 * 1024):
        total += len(chunk)
        if total > limit:
            raise SystemExit("Compressed image exceeds the 500 MB limit.")
        archive.write(chunk)
if not total:
    raise SystemExit("Empty image archive.")
' "$archive"
docker load --input "$archive" >/dev/null
actual_revision=$(docker image inspect --format '{{ index .Config.Labels "org.opencontainers.image.revision" }}' "$image")
actual_source=$(docker image inspect --format '{{ index .Config.Labels "org.opencontainers.image.source" }}' "$image")
source_repo="huzstudio-$service"
[[ "$service" != dine ]] || source_repo=huzstudio-dine-web
[[ "$actual_revision" == "$revision" && "$actual_source" == "https://github.com/berkayhuz/$source_repo" ]] || exit 65

python3 - "$release_file" "$env_tmp" "$key" "$image" <<'PY'
import re
import sys
from pathlib import Path

source, target, key, image = sys.argv[1:]
values = {}
for line in Path(source).read_text().splitlines():
    name, separator, value = line.partition("=")
    if not separator or name in values:
        raise SystemExit("Invalid release file.")
    values[name] = value
for service in ("admin", "account", "auth", "dine"):
    name = service.upper() + "_IMAGE"
    if service == "dine" and name not in values:
        values[name] = "huzstudio/dine:" + "0" * 40
    if not re.fullmatch(r"huzstudio/" + service + r":[0-9a-f]{40}", values.get(name, "")):
        raise SystemExit("Invalid release image.")
if set(values) != {"ADMIN_IMAGE", "ACCOUNT_IMAGE", "AUTH_IMAGE", "DINE_IMAGE"}:
    raise SystemExit("Invalid release keys.")
values[key] = image
Path(target).write_text("".join(f"{name}={values[name]}\n" for name in sorted(values)))
PY
rollback_needed=true
mv -f "$env_tmp" "$release_file"
"${compose_cmd[@]}" config -q
"${compose_cmd[@]}" up -d --no-deps --wait --wait-timeout 120 "$service"
rollback_needed=false
echo "$service image $revision is running and healthy."
