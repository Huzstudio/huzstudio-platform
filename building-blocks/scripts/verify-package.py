"""Pack real libraries and run isolated consumers without repository props."""

from pathlib import Path
import tempfile
import xml.etree.ElementTree as ET
from verify import ROOT, dotnet, require_success

HTTP_PROGRAM = '''using Huzstudio.AspNetCore;
using Microsoft.AspNetCore.TestHost;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
builder.WebHost.UseTestServer();
builder.Services.AddHuzstudioApi();
builder.AddHuzstudioApiProtection(new ApiProtectionOptions { AllowedHosts = ["localhost"], RequireHttps = false });
await using var app = builder.Build();
app.UseHuzstudioApi();
app.UseHuzstudioApiProtection();
app.UseRouting();
app.UseHuzstudioApiLimits();
app.MapGet("/sample/v1/failure", () => HuzstudioApiResults.Problem(409));
await app.StartAsync();
using var client = app.GetTestClient();
using var response = await client.GetAsync("/sample/v1/failure");
using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
if ((int)response.StatusCode != 409 || body.RootElement.GetProperty("code").GetString() != "conflict" ||
    body.RootElement.GetProperty("traceId").GetString() != response.Headers.GetValues("X-Trace-Id").Single())
{
    return 1;
}
await app.StopAsync();
return 0;
'''


def verify_package(name, sdk, dependency, program):
    with tempfile.TemporaryDirectory(prefix="huzstudio-package-") as folder:
        work = Path(folder)
        feed = work / "feed"
        require_success(dotnet("pack", str(ROOT / f"src/{name}/{name}.csproj"),
                               "-c", "Release", "--no-build", "--no-restore", "-o", str(feed)))
        (work / "global.json").write_text((ROOT / "global.json").read_text())
        (work / "NuGet.Config").write_text(f'''<configuration>
  <packageSources>
    <clear />
    <add key="probe" value="{feed}" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="probe"><package pattern="Huzstudio.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
  <auditSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </auditSources>
</configuration>
''')
        version = ET.parse(ROOT / f"src/{name}/{name}.csproj").findtext("./PropertyGroup/Version")
        project = work / "Consumer.csproj"
        project.write_text(f'''<Project Sdk="{sdk}">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <NuGetAuditMode>all</NuGetAuditMode>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="{name}" Version="{version}" />
    <PackageReference Include="{dependency}" Version="10.0.16" />
  </ItemGroup>
</Project>
''')
        (work / "src/Bootstrap").mkdir(parents=True)
        (work / "src/Bootstrap/Program.cs").write_text(program)
        require_success(dotnet("restore", str(project), "--packages", str(work / "cache"), cwd=work))
        require_success(dotnet("run", "--project", str(project), "-c", "Release", "--no-restore", cwd=work))
        print(f"Real {name} package consumed successfully.")


def main():
    verify_package("Huzstudio.Observability", "Microsoft.NET.Sdk", "Microsoft.Extensions.Hosting",
                   (ROOT / "samples/Observability.Sample/src/Bootstrap/Program.cs").read_text())
    verify_package("Huzstudio.AspNetCore", "Microsoft.NET.Sdk.Web", "Microsoft.AspNetCore.TestHost", HTTP_PROGRAM)


if __name__ == "__main__":
    main()
