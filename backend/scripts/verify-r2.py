"""Explicit real R2 check: upload/read/delete only one owned synthetic WebP object."""
import os
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
configuration = Path.home() / ".config/huzstudio/r2.local.env"
if not configuration.is_file() or configuration.is_symlink() or configuration.stat().st_mode & 0o077:
    raise SystemExit("An explicit private ~/.config/huzstudio/r2.local.env file with permissions 0600 is required.")
with tempfile.TemporaryDirectory(prefix="huzstudio-r2-check-") as directory:
    env = {**os.environ, "DOTNET_ENVIRONMENT": "Development", "PublicAuth__Issuer": "http://127.0.0.1:5097/",
           "Registration__LocalDirectory": directory + "/private", "Delivery__Mode": "Local", "Media__Mode": "R2",
           "Identity__RuntimeConnectionString": "Host=127.0.0.1;Port=59999;Database=verification;Username=verification;Password=unused;SSL Mode=Disable"}
    for line in configuration.read_text().splitlines():
        if not line or line.startswith("#"):
            continue
        key, value = line.split("=", 1)
        if key in {"R2__AccountId", "R2__Bucket", "R2__AccessKeyId", "R2__SecretAccessKey"}:
            env[key] = value
    result = subprocess.run(["dotnet", "run", "--project", "src/Huzstudio.Platform.Identity.PublicApi", "-c", "Release", "--no-build", "--no-restore", "--no-launch-profile", "--", "--verify-media"],
                            cwd=ROOT, env=env, capture_output=True, text=True, timeout=45)
    if result.returncode:
        raise SystemExit("External R2 verification failed; SDK/credential diagnostics suppressed. An owned verification object may need cleanup if deletion also failed.")
    print(result.stdout.strip())
