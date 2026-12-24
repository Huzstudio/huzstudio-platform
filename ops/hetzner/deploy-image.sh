#!/bin/bash
set -euo pipefail

service=${1:-}
revision=${2:-}
[[ $# -eq 2 ]] || exit 64
[[ "$revision" =~ ^[0-9a-f]{40}$ ]] || exit 64
case "$service" in
  public) key=PUBLIC_IMAGE; port=8441; image="huzstudio/public:$revision" ;;
  admin) key=ADMIN_IMAGE; port=8442; image="huzstudio/admin:$revision" ;;
  platform) key=PLATFORM_IMAGE; port=8440; image="huzstudio/platform:$revision" ;;
  dine) key=DINE_IMAGE; port=8445; image="huzstudio/dine:$revision" ;;
  *) exit 64 ;;
esac

runtime=/etc/huzstudio/runtime
release_file=$runtime/images.env
history=/var/lib/huzstudio/deploy
compose=/opt/huzstudio/backend/compose.yaml
mkdir -p "$history"
chmod 0700 "$history"
exec 9>/run/lock/huzstudio-deploy.lock
flock 9

archive=$(mktemp "$history/image.XXXXXX.tar.gz")
env_tmp=$(mktemp "$runtime/.images.XXXXXX")
backup=$(mktemp "$history/images.previous.XXXXXX")
trap 'rm -f "$archive" "$env_tmp" "$backup"' EXIT
chmod 0600 "$archive" "$env_tmp" "$backup"

python3 -c '
import sys
limit = 500_000_000
total = 0
with open(sys.argv[1], "wb") as archive:
    while True:
        chunk = sys.stdin.buffer.read(1024 * 1024)
        if not chunk:
            break
        total += len(chunk)
        if total > limit:
            raise SystemExit("Compressed image archive exceeds the 500 MB deployment limit.")
        archive.write(chunk)
if total == 0:
    raise SystemExit("Empty image archive.")
' "$archive"

docker load --input "$archive" >/dev/null
docker image inspect "$image" >/dev/null
actual_revision=$(docker image inspect --format '{{ index .Config.Labels "org.opencontainers.image.revision" }}' "$image")
[[ "$actual_revision" == "$revision" ]] || { echo 'Image source revision does not match the deployment request.' >&2; exit 65; }

had_release=false
previous=''
if [[ -e "$release_file" ]]; then
  [[ -f "$release_file" && ! -L "$release_file" && $(stat -c '%u:%a' "$release_file") == '0:600' ]] || { echo 'Release file permissions are invalid.' >&2; exit 65; }
  cp -p "$release_file" "$backup"
  had_release=true
  python3 - "$release_file" "$env_tmp" "$key" "$image" <<'PY'
import sys
from pathlib import Path

source = Path(sys.argv[1])
target = Path(sys.argv[2])
key, image = sys.argv[3], sys.argv[4]
allowed = {"PUBLIC_IMAGE", "ADMIN_IMAGE", "PLATFORM_IMAGE", "DINE_IMAGE"}
values = {}
for line in source.read_text().splitlines():
    if not line:
        continue
    name, separator, value = line.partition("=")
    if not separator or name not in allowed or name in values or not value:
        raise SystemExit("Invalid release file.")
    values[name] = value
values[key] = image
target.write_text("".join(f"{name}={values[name]}\n" for name in sorted(values)))
PY
  previous=$(awk -F= -v name="$key" '$1 == name {print substr($0, index($0, "=")+1)}' "$release_file")
else
  printf '%s=%s\n' "$key" "$image" > "$env_tmp"
fi
chmod 0600 "$env_tmp"
chown root:root "$env_tmp"
if [[ -f "$release_file" ]]; then
  cp -p "$release_file" "$backup"
fi
mv -f "$env_tmp" "$release_file"
chown root:root "$release_file"
chmod 0600 "$release_file"

compose_cmd=(docker compose --project-directory /opt/huzstudio/backend --env-file "$release_file" --profile applications -f "$compose")
rollback() {
  if [[ "$had_release" == true ]]; then
    cp -p "$backup" "$env_tmp"
    mv -f "$env_tmp" "$release_file"
    if [[ -n "$previous" ]] && docker image inspect "$previous" >/dev/null 2>&1; then
      "${compose_cmd[@]}" up -d --no-deps "$service" >/dev/null 2>&1 || true
    else
      "${compose_cmd[@]}" stop "$service" >/dev/null 2>&1 || true
    fi
  else
    : > "$release_file"
    chown root:root "$release_file"
    chmod 0600 "$release_file"
    "${compose_cmd[@]}" stop "$service" >/dev/null 2>&1 || true
  fi
}

if ! "${compose_cmd[@]}" up -d --no-deps "$service" >/dev/null; then
  rollback
  echo 'Compose rollout failed; previous release restored where available.' >&2
  exit 1
fi

healthy=false
for _ in $(seq 1 60); do
  if curl --noproxy '*' --connect-timeout 2 --max-time 4 --silent --show-error --fail \
      --cacert /etc/huzstudio/ca/backend-ca.pem \
      --resolve "api.huzstudio.com:$port:127.0.0.1" \
      "https://api.huzstudio.com:$port/health/ready" >/dev/null 2>&1; then
    healthy=true
    break
  fi
  sleep 2
done
if [[ "$healthy" != true ]]; then
  rollback
  echo 'API readiness failed; previous release restored where available.' >&2
  exit 1
fi

rm -f "$archive"
echo "$service image $revision is running and passed HTTPS readiness."
