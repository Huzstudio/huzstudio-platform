"""Download a pinned scanner, validate redaction, scan history and working tree."""

import hashlib
import io
from pathlib import Path
import platform
import subprocess
import tarfile
import tempfile
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
VERSION = "8.30.1"
CHECKSUMS = {
    ("Darwin", "arm64"): ("darwin_arm64", "b40ab0ae55c505963e365f271a8d3846efbc170aa17f2607f13df610a9aeb6a5"),
    ("Darwin", "x86_64"): ("darwin_x64", "dfe101a4db2255fc85120ac7f3d25e4342c3c20cf749f2c20a18081af1952709"),
    ("Linux", "aarch64"): ("linux_arm64", "e4a487ee7ccd7d3a7f7ec08657610aa3606637dab924210b3aee62570fb4b080"),
    ("Linux", "x86_64"): ("linux_x64", "551f6fc83ea457d62a0d98237cbad105af8d557003051f41f3e7ca7b3f2470eb"),
}


def main():
    target, checksum = CHECKSUMS[(platform.system(), platform.machine())]
    artifacts = ROOT / "artifacts"
    artifacts.mkdir(exist_ok=True)
    binary = artifacts / f"gitleaks-{VERSION}-{target}"
    # Revalidate even a cached executable to avoid trusting a stale/replaced tool.
    url = f"https://github.com/gitleaks/gitleaks/releases/download/v{VERSION}/gitleaks_{VERSION}_{target}.tar.gz"
    with urllib.request.urlopen(url, timeout=60) as response:
        archive = response.read()
    if hashlib.sha256(archive).hexdigest() != checksum:
        raise RuntimeError("Gitleaks archive checksum mismatch")
    with tarfile.open(fileobj=io.BytesIO(archive), mode="r:gz") as tar:
        with tar.extractfile("gitleaks") as executable:
            binary.write_bytes(executable.read())
    binary.chmod(0o755)

    with tempfile.TemporaryDirectory(prefix="secret-probe-") as folder:
        # Entirely synthetic: no real credential is created or printed.
        sentinel = "ghp_" + "AbCdEf0123456789" * 2 + "AbCd"
        Path(folder, "probe.txt").write_text('token = "' + sentinel + '"\n')
        probe = subprocess.run([str(binary), "dir", folder, "--redact=100", "--no-banner"],
                               text=True, capture_output=True, timeout=60)
        if probe.returncode != 1 or sentinel in probe.stdout + probe.stderr:
            raise RuntimeError("Scanner detection/redaction self-check failed")
    for arguments in (
        ["git", str(ROOT), "--log-opts=--all"],
        ["dir", str(ROOT)],
    ):
        subprocess.run([str(binary), *arguments, "--redact=100", "--no-banner"],
                       cwd=ROOT, check=True, timeout=180)


if __name__ == "__main__":
    main()
