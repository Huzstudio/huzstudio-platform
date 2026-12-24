#!/usr/bin/env python3
"""Read-only legacy source inventory; writing a reviewed baseline is always explicit."""

import argparse
from collections import Counter, defaultdict
from datetime import date
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys

SOURCE_FOLDERS = ("app", "components", "lib", "styles", "public")
ACCESS = re.compile(r"\.(from|rpc)\(\s*['\"]([^'\"]+)")


def git(root, *arguments):
    return subprocess.check_output(
        ["git", "-C", str(root), *arguments], text=True, stderr=subprocess.PIPE
    ).rstrip("\n")


def capture(root, captured_on):
    if not all((root / folder).is_dir() for folder in SOURCE_FOLDERS):
        raise ValueError("Expected a legacy checkout with all five source folders")
    files = []
    routes = []
    access = defaultdict(set)
    for folder in SOURCE_FOLDERS:
        for path in sorted((root / folder).rglob("*")):
            if path.is_symlink():
                raise ValueError("Source symlinks require separate review")
            if not path.is_file():
                continue
            relative = path.relative_to(root).as_posix()
            files.append({"path": relative, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
            if folder == "app" and path.name in ("page.tsx", "route.ts"):
                segments = path.relative_to(root / "app").parts[:-1]
                route = "/" + "/".join(part for part in segments if not part.startswith("("))
                owner = "dine"
                if "/auth/" in route:
                    owner = "auth"
                if any(part in route for part in ("/settings/account", "/settings/security", "/api/account/")):
                    owner = "account"
                routes.append({"source": relative, "internalPath": route, "owner": owner, "status": "not-ported"})
            if path.suffix in (".ts", ".tsx") and ".test." not in path.name:
                for kind, name in ACCESS.findall(path.read_text()):
                    access[kind + ":" + name].add(relative)
    return {
        "sourceCommit": git(root, "rev-parse", "HEAD"),
        "sourceWorkingTree": git(root, "status", "--short").splitlines(),
        "capturedOn": captured_on,
        "routes": routes,
        "dataAccess": {key: sorted(paths) for key, paths in sorted(access.items())},
        "files": files,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=Path(__file__).resolve().parents[3] / "src/project-dine/huzstudio-dine-legacy")
    parser.add_argument("--date", default=date.today().isoformat())
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--output", type=Path, help="Create a NEW inventory file; never overwrite a baseline")
    mode.add_argument("--check", type=Path, help="Compare against an existing reviewed inventory without writing")
    args = parser.parse_args()
    try:
        baseline = json.loads(args.check.read_text()) if args.check else None
        result = capture(args.source.resolve(), baseline["capturedOn"] if baseline else args.date)
        if args.output:
            with args.output.open("x") as output:
                output.write(json.dumps(result, ensure_ascii=False, indent=2) + "\n")
        if baseline is not None and result != baseline:
            print("Legacy source differs from the reviewed inventory; inspect the source changes. Baseline retained.", file=sys.stderr)
            return 1
        print(json.dumps({"routes": len(result["routes"]), "files": len(result["files"]),
                          "dataAccessTargets": len(result["dataAccess"]),
                          "owners": dict(Counter(row["owner"] for row in result["routes"]))}, ensure_ascii=False))
        return 0
    except (OSError, ValueError, KeyError, subprocess.CalledProcessError):
        print("Inventory failed; verify the checkout, baseline and output path. No baseline was replaced.", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
