"""Install a tested static Suna export received from the deployment workflow."""

import hmac
import json
import os
import re
import shutil
import tarfile
import tempfile
from http.server import BaseHTTPRequestHandler, HTTPServer
from pathlib import Path, PurePosixPath

ROOT = Path("/srv/suna-docs")
TOKEN = Path("/var/lib/suna-docs/deploy-token").read_text().strip()
ENDPOINT = "/_deploy/suna"
MAX_UPLOAD = 16 * 1024 * 1024
MAX_EXPANDED = 64 * 1024 * 1024
REVISION = re.compile(r"[0-9a-f]{40}")

if len(TOKEN) < 32:
    raise RuntimeError("The deployment credential is missing or too short.")


def unpack(file, directory):
    total = 0
    with tarfile.open(fileobj=file, mode="r:gz") as archive:
        for count, member in enumerate(archive, start=1):
            name = PurePosixPath(member.name)
            if (
                count > 10_000
                or not name.parts
                or name.is_absolute()
                or ".." in name.parts
                or name.parts[0] not in {"site", "release.json"}
                or ("release.json" in name.parts and name != PurePosixPath("release.json"))
                or not (member.isfile() or member.isdir())
                or member.issparse()
            ):
                raise ValueError("Invalid archive member")
            total += member.size
            if total > MAX_EXPANDED:
                raise ValueError("Expanded release is too large")
            target = directory / name
            if member.isdir():
                target.mkdir(parents=True, exist_ok=True)
            else:
                target.parent.mkdir(parents=True, exist_ok=True)
                with archive.extractfile(member) as source, target.open("xb") as dest:
                    shutil.copyfileobj(source, dest)


def publish(archive):
    releases = ROOT / "releases"
    staging = Path(tempfile.mkdtemp(prefix=".candidate-", dir=releases))
    staged_link = ROOT / ".current-next"
    try:
        unpack(archive, staging)
        info = json.loads((staging / "release.json").read_text())
        source = info.get("sunaRevision", "")
        docs = info.get("docsTree", "")
        if not REVISION.fullmatch(source) or not REVISION.fullmatch(docs):
            raise ValueError("Invalid revision metadata")
        site = staging / "site"
        for required in ("index.html", "components/button/index.html", "404.html"):
            if not (site / required).is_file():
                raise ValueError("Missing required static page")
        # Existing browser tabs can still request assets from a previous export.
        shutil.copytree(site / "_next/static", ROOT / "static", dirs_exist_ok=True)
        release = releases / f"{source}-{docs}"
        if not release.exists():
            staging.chmod(0o755)
            staging.rename(release)
        staged_link.unlink(missing_ok=True)
        staged_link.symlink_to(release, target_is_directory=True)
        os.replace(staged_link, ROOT / "current")
        return info
    finally:
        shutil.rmtree(staging, ignore_errors=True)
        staged_link.unlink(missing_ok=True)


class ReleaseHandler(BaseHTTPRequestHandler):
    def do_POST(self):
        if self.path != ENDPOINT:
            self.send_error(404)
            return
        expected = ("Bearer " + TOKEN).encode()
        presented = self.headers.get("Authorization", "").encode()
        if not hmac.compare_digest(expected, presented):
            self.send_error(403)
            return
        try:
            length = int(self.headers.get("Content-Length", "0"))
            if not 0 < length <= MAX_UPLOAD:
                self.send_error(413)
                return
            self.connection.settimeout(30)
            with tempfile.TemporaryFile() as archive:
                remaining = length
                while remaining:
                    block = self.rfile.read(min(remaining, 64 * 1024))
                    if not block:
                        raise ValueError("Incomplete upload")
                    archive.write(block)
                    remaining -= len(block)
                archive.seek(0)
                result = publish(archive)
        except (OSError, tarfile.TarError, ValueError, TypeError, AttributeError):
            self.send_error(400, "The static export could not be installed")
            return
        body = json.dumps(result).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)


if __name__ == "__main__":
    os.umask(0o022)
    HTTPServer(("127.0.0.1", 13789), ReleaseHandler).serve_forever()
