"""Integration tests for the build foundation; no runtime package is shipped."""

import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
ARTIFACTS = ROOT / "artifacts"
VALID_SOURCE = "namespace FoundationProbe;\n\npublic sealed class Probe\n{\n    public int Value => 42;\n}\n"


def dotnet(*args, cwd=ROOT):
    result = subprocess.run(
        ["dotnet", *args], cwd=cwd, text=True, capture_output=True,
        env={**os.environ, "DOTNET_CLI_UI_LANGUAGE": "en", "DOTNET_NOLOGO": "true"},
        timeout=180,
    )
    return result


def require_success(result):
    if result.returncode:
        raise AssertionError(result.stdout + result.stderr)
    return result.stdout


class BuildPolicyTests(unittest.TestCase):
    def setUp(self):
        ARTIFACTS.mkdir(exist_ok=True)
        self.directory = tempfile.TemporaryDirectory(prefix="policy-", dir=ARTIFACTS)
        self.addCleanup(self.directory.cleanup)
        self.work = Path(self.directory.name)
        self.project = self.work / "FoundationProbe.csproj"
        self.project.write_text('<Project Sdk="Microsoft.NET.Sdk" />\n')
        self.source = self.work / "src/Probes/Probe.cs"
        self.source.parent.mkdir(parents=True)
        self.source.write_text(VALID_SOURCE)

    def restore(self):
        # Only ephemeral fixtures bootstrap a lock; real projects must commit theirs.
        require_success(dotnet("restore", str(self.project), "-p:RestoreLockedMode=false"))
        return require_success(dotnet("restore", str(self.project), "--locked-mode"))

    def build(self):
        return dotnet("build", str(self.project), "--no-restore", "-c", "Release")

    def test_evaluated_policy(self):
        names = ["TargetFramework", "Nullable", "TreatWarningsAsErrors", "Deterministic",
                 "ManagePackageVersionsCentrally", "RestorePackagesWithLockFile",
                 "NuGetAudit", "NuGetAuditMode", "NuGetAuditLevel", "WarningsAsErrors"]
        values = json.loads(require_success(dotnet(
            "msbuild", str(self.project), "-getProperty:" + ",".join(names)
        )))["Properties"]
        expected = {"TargetFramework": "net10.0", "Nullable": "enable",
                    "TreatWarningsAsErrors": "true", "Deterministic": "true",
                    "ManagePackageVersionsCentrally": "true", "RestorePackagesWithLockFile": "true",
                    "NuGetAudit": "true", "NuGetAuditMode": "all", "NuGetAuditLevel": "low"}
        for name, value in expected.items():
            with self.subTest(property=name):
                self.assertEqual(value, values[name])
        for code in range(1900, 1906):
            self.assertIn(f"NU{code}", values["WarningsAsErrors"].split(";"))

    def test_valid_build_and_format(self):
        self.restore()
        require_success(self.build())
        require_success(dotnet("format", str(self.project), "--verify-no-changes", "--no-restore"))

    def test_nullable_violation_fails(self):
        self.restore()
        self.source.write_text(VALID_SOURCE.replace("int Value => 42", "string Value => null"))
        result = self.build()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("CS8603", result.stdout + result.stderr)

    def test_compiler_warning_fails(self):
        self.restore()
        self.source.write_text('namespace FoundationProbe;\npublic sealed class Probe { public void Run() { int unused = 1; } }\n')
        result = self.build()
        self.assertNotEqual(0, result.returncode)
        self.assertIn("CS0219", result.stdout + result.stderr)

    def test_locked_restore_rejects_dependency_change(self):
        self.restore()
        # A deliberately missing package: locked restore must fail before resolution.
        self.project.write_text('''<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <PackageReference Include="Huzstudio.Foundation.UnpublishedProbe" />
    <PackageVersion Include="Huzstudio.Foundation.UnpublishedProbe" Version="1.0.0" />
  </ItemGroup>
</Project>
''')
        result = dotnet("restore", str(self.project), "--locked-mode")
        self.assertNotEqual(0, result.returncode)
        self.assertIn("NU1004", result.stdout + result.stderr)

    def test_vulnerable_package_restore_fails(self):
        # Known vulnerable version; only restored into a disposable fixture, never executed.
        self.project.write_text('''<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <PackageReference Include="Newtonsoft.Json" />
    <PackageVersion Include="Newtonsoft.Json" Version="9.0.1" />
  </ItemGroup>
</Project>
''')
        result = dotnet("restore", str(self.project), "-p:RestoreLockedMode=false")
        self.assertNotEqual(0, result.returncode)
        self.assertIn("error NU1903", result.stdout + result.stderr)

    def test_pack_and_independent_consumer(self):
        self.restore()
        output = self.work / "feed"
        require_success(dotnet("pack", str(self.project), "--no-restore", "-c", "Release",
                               "-o", str(output), "-p:PackageVersion=0.0.0-probe"))
        # Outside the repository so consumer cannot inherit the producer's props/targets.
        with tempfile.TemporaryDirectory(prefix="huzstudio-consumer-") as folder:
            consumer = Path(folder)
            (consumer / "global.json").write_text((ROOT / "global.json").read_text())
            project = consumer / "Consumer.csproj"
            project.write_text('''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="FoundationProbe" Version="0.0.0-probe" />
  </ItemGroup>
</Project>
''')
            (consumer / "src/Bootstrap").mkdir(parents=True)
            (consumer / "src/Bootstrap/Program.cs").write_text(
                'return new FoundationProbe.Probe().Value == 42 ? 0 : 1;\n')
            # Isolated NuGet cache prevents a previous fixture from hiding feed failures.
            config = consumer / "NuGet.Config"
            config.write_text(f'''<configuration>
  <packageSources><clear /><add key="probe" value="{output}" /></packageSources>
  <auditSources><clear /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></auditSources>
</configuration>
''')
            require_success(dotnet("restore", str(project), "--configfile", str(config),
                                   "--packages", str(consumer / "packages"), cwd=consumer))
            require_success(dotnet("run", "--project", str(project), "--no-restore",
                                   "-c", "Release", cwd=consumer))


if __name__ == "__main__":
    os.chdir(ROOT)
    unittest.main(verbosity=2)
