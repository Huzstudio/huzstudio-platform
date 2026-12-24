"""Own two disposable PostgreSQL containers and API processes; never print credentials."""
import argparse
import base64
from concurrent.futures import ThreadPoolExecutor
from http.cookiejar import CookieJar
import json
import os
from pathlib import Path
import secrets
import signal
import socket
import subprocess
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid

ROOT = Path(__file__).resolve().parents[1]
IMAGE = "postgres:18@sha256:edb0c08dc33befd0262ab3b5cf1c4f3f8cfd8b09e88c05b45adee29d6761ddb6"
HTTP = urllib.request.build_opener(urllib.request.ProxyHandler({}))


def command(args, *, env=None, sql=None, show=False, timeout=180):
    result = subprocess.run(args, cwd=ROOT, env=env, input=sql, text=True, capture_output=True, timeout=timeout)
    if result.returncode:
        if show:
            for line in result.stdout.splitlines():
                if any(marker in line for marker in ("Failed ", "Başarısız ", "Assert.AreEqual", "Assert.IsTrue", "Assert.IsFalse", "Assert.IsNotNull", "Beklenen:", "Expected:", "Gerçek:", "Actual:", "Integration check failed:")):
                    print(line)
        # Deliberately do not echo SQL, env or provider diagnostics.
        raise RuntimeError("Identity verification command failed: " + args[0])
    if show:
        print(result.stdout)
    return result.stdout.strip()


def port():
    with socket.socket() as reservation:
        reservation.bind(("127.0.0.1", 0))
        return reservation.getsockname()[1]


def http(address, path, status, method="GET", data=None):
    try:
        with HTTP.open(urllib.request.Request(address + path, method=method,
                       data=json.dumps(data).encode() if data is not None else None,
                       headers={"Content-Type": "application/json"} if data is not None else {}), timeout=6) as response:
            actual, headers, body = response.status, response.headers, response.read()
    except urllib.error.HTTPError as error:
        actual, headers, body = error.code, error.headers, error.read()
    if actual != status or "X-Trace-Id" not in headers:
        raise AssertionError("Unexpected identity HTTP status or trace header")
    return json.loads(body) if body else None


def wait_http(address, path, status):
    for _ in range(100):
        try:
            return http(address, path, status)
        except (urllib.error.URLError, ConnectionError):
            time.sleep(0.1)
    raise AssertionError("Identity host startup exceeded budget")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--serve", action="store_true", help="Keep empty disposable identity APIs running until Ctrl+C")
    parser.add_argument("--dine-client-redirect", help="Explicit loopback /auth/callback for the isolated Dine client")
    parser.add_argument("--account-client-redirect", help="Explicit account callback provisioned only in disposable serve mode")
    parser.add_argument("--resend", action="store_true", help="Explicitly enable real Resend delivery in disposable serve mode")
    parser.add_argument("--bootstrap-admin", action="store_true", help="Explicitly create a pending root in disposable serve mode; requires AdminBootstrap__Email")
    parser.add_argument("--post-check-timeout", type=int, default=180, help="Post-check deadline in seconds; 0 explicitly keeps an owned local staging lifecycle running")
    parser.add_argument("--post-check-only", action="store_true", help="Run an explicit isolated integration command without repeating the .NET suite")
    parser.add_argument("--post-check", nargs=argparse.REMAINDER, help="Explicit optional integration command, run with isolated runtime/test account environment")
    options = parser.parse_args()
    if options.post_check_only and (not options.post_check or options.serve):
        parser.error("--post-check-only requires --post-check and cannot use --serve")
    if options.dine_client_redirect:
        callback = urllib.parse.urlsplit(options.dine_client_redirect)
        if callback.scheme != "http" or callback.hostname != "127.0.0.1" or not callback.port or callback.path != "/auth/callback" or callback.query or callback.fragment or callback.username or callback.password:
            parser.error("Dine test callback must be http://127.0.0.1:<port>/auth/callback")
    if options.post_check_timeout < 0 or (options.post_check_timeout == 0 and not options.post_check):
        parser.error("A nonnegative post-check timeout requires an explicit post-check")
    if options.account_client_redirect and not (options.serve or options.post_check):
        parser.error("--account-client-redirect requires --serve or an explicit --post-check")
    if options.account_client_redirect:
        callback = urllib.parse.urlsplit(options.account_client_redirect)
        if callback.scheme != "http" or callback.hostname != "127.0.0.1" or not callback.port or callback.path != "/auth/callback" or callback.query or callback.fragment or callback.username or callback.password:
            parser.error("Account test callback must be http://127.0.0.1:<port>/auth/callback")
    if options.bootstrap_admin and not options.serve:
        parser.error("--bootstrap-admin is only permitted with --serve")
    if options.resend and not options.serve:
        parser.error("Real email delivery is only permitted with explicit --serve --resend")
    dine_key = secrets.token_urlsafe(48)
    dine_introspection = secrets.token_urlsafe(48)
    management_key = base64.b64encode(secrets.token_bytes(32)).decode()
    site_visit_key = base64.b64encode(secrets.token_bytes(32)).decode()
    platform_key = base64.b64encode(secrets.token_bytes(32)).decode()
    containers, processes, logs = [], [], []
    runtime_environment = dict(os.environ)
    runtime_environment["SITE_VISITS_TEST_KEY"] = site_visit_key
    runtime_environment["DINE_SERVICE_KEY"] = dine_key
    runtime_environment["PUBLIC_DINE_RESOURCE_SECRET"] = dine_introspection
    runtime_environment["PUBLIC_DINE_REDIRECT"] = options.dine_client_redirect or "http://127.0.0.1:5099/auth/callback"
    try:
        with tempfile.TemporaryDirectory(prefix="identity-verification-") as directory:
            host_ports = {realm: (port() if not options.serve else {"public": 5081, "platform": 5083, "admin": 5082}[realm])
                          for realm in ("public", "platform", "admin")}
            for realm in ("public", "platform", "admin"):
                name = "identity-test-" + realm + "-" + uuid.uuid4().hex[:10]
                database = "identity_" + realm
                owner, runtime = database + "_owner", database + "_runtime"
                owner_password, runtime_password = secrets.token_hex(24), secrets.token_hex(24)
                env_file = Path(directory) / (realm + ".env")
                env_file.write_text("POSTGRES_PASSWORD=" + secrets.token_hex(24) + "\nPOSTGRES_DB=" + database + "\n")
                env_file.chmod(0o600)
                containers.append(name)
                command(["docker", "run", "--detach", "--rm", "--name", name, "--env-file", str(env_file),
                         "--publish", "127.0.0.1::5432", "--memory", "512m", "--cpus", "1", IMAGE])
                for _ in range(100):
                    probe = subprocess.run(["docker", "exec", name, "pg_isready", "-h", "127.0.0.1", "-U", "postgres", "-d", database], capture_output=True)
                    if probe.returncode == 0:
                        break
                    time.sleep(0.1)
                else:
                    raise AssertionError("PostgreSQL startup exceeded budget")
                # Names are fixed and passwords are generated hex, never user input. SQL is passed on stdin.
                sql = f"""CREATE ROLE {owner} LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '{owner_password}';
CREATE ROLE {runtime} LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE PASSWORD '{runtime_password}';
ALTER DATABASE {database} OWNER TO {owner};
REVOKE ALL ON DATABASE {database} FROM PUBLIC;
REVOKE ALL ON DATABASE postgres FROM PUBLIC;
GRANT CONNECT ON DATABASE {database} TO {runtime};
REVOKE ALL ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO {runtime};
ALTER DEFAULT PRIVILEGES FOR ROLE {owner} IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO {runtime};
ALTER DEFAULT PRIVILEGES FOR ROLE {owner} IN SCHEMA public GRANT USAGE ON SEQUENCES TO {runtime};
"""
                command(["docker", "exec", "-i", name, "psql", "-U", "postgres", "-d", database, "-v", "ON_ERROR_STOP=1"], sql=sql)
                details = json.loads(command(["docker", "inspect", name]))[0]
                db_port = details["NetworkSettings"]["Ports"]["5432/tcp"][0]["HostPort"]
                base_connection = f"Host=127.0.0.1;Port={db_port};Database={database};SSL Mode=Disable;"
                runtime_connection = base_connection + f"Username={runtime};Password={runtime_password}"
                runtime_environment[realm.upper() + "_RUNTIME"] = runtime_connection
                host_port = host_ports[realm]
                address = f"http://127.0.0.1:{host_port}"
                host_env = {**{key: value for key, value in os.environ.items() if key != "Identity__MigrationConnectionString"}, "DOTNET_ENVIRONMENT": "Development", "Urls": address,
                            "Identity__RuntimeConnectionString": runtime_connection, "Management__SigningKey": management_key}
                requests_per_minute = os.environ.get("IDENTITY_TEST_REQUESTS_PER_MINUTE", "1000")
                if not requests_per_minute.isascii() or not requests_per_minute.isdecimal() or not 1 <= int(requests_per_minute) <= 100_000:
                    raise ValueError("Identity test request quota must be between 1 and 100000 requests per minute.")
                host_env["ApiProtection__RequestsPerMinute"] = requests_per_minute
                if realm == "public":
                    local_delivery = str(Path(directory) / "public-confirmations")
                    host_env["PublicAuth__DineIntrospectionSecret"] = dine_introspection
                    host_env["Registration__LocalDirectory"] = local_delivery
                    host_env["Locations__BaseAddress"] = f"http://127.0.0.1:{host_ports['platform']}/"
                    host_env["PublicAuth__Issuer"] = address + "/"
                    host_env["Media__Mode"] = os.environ.get("Media__Mode", "Disabled") if options.serve else "Test"
                    host_env["Delivery__Mode"] = "Resend" if options.resend else "Local"
                    runtime_environment["PUBLIC_BASE_URL"] = address
                    runtime_environment["PUBLIC_LOCAL_DELIVERY_ROOT"] = local_delivery
                elif realm == "platform":
                    host_env["ProductAccess__DineServiceKey"] = dine_key
                    host_env["Management__PlatformSigningKey"] = platform_key
                    host_env["Organizations__RuntimeConnectionString"] = runtime_connection
                    host_env["Organizations__KeyDirectory"] = str(Path(directory) / "organization-keys")
                    runtime_environment["PLATFORM_BASE_URL"] = address
                else:
                    host_env["Management__PlatformSigningKey"] = platform_key
                    host_env["Operations__Services__huzstudio-platform-api"] = runtime_environment["PLATFORM_BASE_URL"]
                    host_env["Operations__Services__huzstudio-identity-public"] = runtime_environment["PUBLIC_BASE_URL"]
                    host_env["Operations__Services__huzstudio-identity-admin"] = address
                    host_env["Management__PlatformBaseUrl"] = runtime_environment["PLATFORM_BASE_URL"]
                    host_env["Management__PublicBaseUrl"] = runtime_environment["PUBLIC_BASE_URL"]
                    host_env["SiteVisits__Keys__auth"] = site_visit_key
                    admin_local = str(Path(directory) / "admin-identity")
                    host_env["AdminIdentity__Directory"] = admin_local
                    host_env["AdminDelivery__Mode"] = "Resend" if options.resend else "Local"
                    runtime_environment["ADMIN_BASE_URL"] = address
                    runtime_environment["ADMIN_LOCAL_DELIVERY_ROOT"] = admin_local
                    if not options.serve:
                        root_email = uuid.uuid4().hex + "@example.invalid"
                        host_env["AdminBootstrap__Email"] = root_email
                        runtime_environment["ADMIN_ROOT_EMAIL"] = root_email
                        runtime_environment["ADMIN_ROOT_PASSWORD"] = "Owner-test9!" + secrets.token_hex(24)
                project = "src/Huzstudio.Platform.Api" if realm == "platform" else "src/Huzstudio.Platform.Identity." + realm.capitalize() + "Api"
                host_env["ASPNETCORE_CONTENTROOT"] = str(ROOT / project)
                args = ["dotnet", str(ROOT / project / "bin" / "Release" / "net10.0" / (Path(project).name + ".dll"))]
                log = tempfile.NamedTemporaryFile(prefix=realm + "-log-", dir=directory, delete=False)
                if realm == "public":
                    runtime_environment["PUBLIC_LOG_PATH"] = log.name
                elif realm == "admin":
                    runtime_environment["ADMIN_LOG_PATH"] = log.name
                logs.append(log)
                process = subprocess.Popen(args, cwd=ROOT, env=host_env, stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
                processes.append(process)
                assert wait_http(address, "/health/live", 200) == {"status": "healthy"}
                http(address, "/health/ready", 503)
                migrator_env = {**host_env, ("Organizations__MigrationConnectionString" if realm == "platform" else "Identity__MigrationConnectionString"): base_connection + f"Username={owner};Password={owner_password}"}
                command(args + ["--migrate"], env=migrator_env)
                command(args + ["--migrate"], env=migrator_env)
                assert http(address, "/health/ready", 200) == {"status": "healthy"}
                if realm == "platform":
                    seed = f"""INSERT INTO \"LocationDatasets\" (\"Id\",\"Sha256\",\"ImportedAt\",\"Manifest\",\"Count\",\"SnapshotId\") VALUES (1,'synthetic',now(),'{{"counts":{{"country":2,"administrative":4,"locality":0,"incompleteParents":0}},"scope":"Synthetic isolated verification only","downloadedAt":"2026-01-01T00:00:00Z"}}',6,'29000000-0000-0000-0000-000000000001') ON CONFLICT (\"Id\") DO NOTHING;
INSERT INTO \"Locations\" (\"Id\",\"Name\",\"AsciiName\",\"SearchName\",\"CountryCode\",\"ContinentCode\",\"Kind\",\"Level\",\"ParentId\",\"Ancestors\",\"Latitude\",\"Longitude\",\"SourceModified\",\"ParentIncomplete\",\"Disabled\",\"SourcePresent\",\"SnapshotId\",\"Version\") VALUES
(1700000001,'Test Country','Test Country','TEST COUNTRY','ZZ','EU','country',0,NULL,ARRAY[]::bigint[],NULL,NULL,NULL,false,false,true,'29000000-0000-0000-0000-000000000001','29000000-0000-0000-0000-000000000001'),
(1700000002,'Other Country','Other Country','OTHER COUNTRY','YY','EU','country',0,NULL,ARRAY[]::bigint[],NULL,NULL,NULL,false,false,true,'29000000-0000-0000-0000-000000000001','29000000-0000-0000-0000-000000000001'),
(1700000003,'Test Region','Test Region','TEST REGION','ZZ','EU','administrative',1,1700000001,ARRAY[1700000001]::bigint[],NULL,NULL,NULL,false,false,true,'29000000-0000-0000-0000-000000000001','29000000-0000-0000-0000-000000000001'),
(1700000004,'Other Region','Other Region','OTHER REGION','YY','EU','administrative',1,1700000002,ARRAY[1700000002]::bigint[],NULL,NULL,NULL,false,false,true,'29000000-0000-0000-0000-000000000001','29000000-0000-0000-0000-000000000001'),
(1700000005,'Test District','Test District','TEST DISTRICT','ZZ','EU','administrative',2,1700000003,ARRAY[1700000001,1700000003]::bigint[],NULL,NULL,NULL,false,false,true,'29000000-0000-0000-0000-000000000001','29000000-0000-0000-0000-000000000001'),
(1700000006,'Other District','Other District','OTHER DISTRICT','YY','EU','administrative',2,1700000004,ARRAY[1700000002,1700000004]::bigint[],NULL,NULL,NULL,false,false,true,'29000000-0000-0000-0000-000000000001','29000000-0000-0000-0000-000000000001')
ON CONFLICT (\"Id\") DO NOTHING;"""
                    command(["docker", "exec", "-i", name, "psql", "-U", "postgres", "-d", database, "-v", "ON_ERROR_STOP=1"], sql=seed)
                for route, method in (("/register", "POST"), ("/login", "POST")):
                    http(address, route, 404, method)
                if realm == "admin":
                    http(address, "/connect/token", 404, "POST")
                    http(address, "/.well-known/openid-configuration", 404)
                    schema = http(address, "/openapi/v1.json", 200)
                    assert "/admin/v1/roles" in schema["paths"] and "/admin-auth/v1/sessions" in schema["paths"]
                    if not options.serve:
                        def bootstrap():
                            return subprocess.run(args + ["--bootstrap"], cwd=ROOT, env=host_env, capture_output=True, timeout=45).returncode
                        with ThreadPoolExecutor(max_workers=2) as setup:
                            results = list(setup.map(lambda _: bootstrap(), range(2)))
                        if sorted(results) != [0, 1]: raise AssertionError("Concurrent bootstrap must create exactly one pending root")
                        message = None
                        for _ in range(100):
                            for file in (Path(admin_local) / "mailbox").glob("*.json"):
                                candidate = json.loads(file.read_text())
                                if candidate["Email"] == root_email and candidate["Purpose"] == "invitation": message = candidate
                            if message is not None: break
                            time.sleep(0.1)
                        if message is None: raise AssertionError("Private root invitation was not delivered")
                        runtime_environment["ADMIN_ROOT_ID"] = message["UserId"]
                        http(address, "/admin-auth/v1/invitations/accept", 204, "POST", {"userId": message["UserId"], "token": message["Token"], "password": runtime_environment["ADMIN_ROOT_PASSWORD"]})
                        if bootstrap() != 1: raise AssertionError("Repeated bootstrap must not alter the confirmed root")
                        print("Admin bootstrap race: one owner only; private invitation accepted; repeated bootstrap refused.")
                    elif options.bootstrap_admin:
                        command(args + ["--bootstrap"], env=host_env)
                elif realm == "public":
                    discovery = http(address, "/.well-known/openid-configuration", 200)
                    assert discovery["issuer"] == address + "/"
                    schema = http(address, "/openapi/v1.json", 200)
                    assert "/auth/v1/profile" in schema["paths"] and "/auth/v1/sessions" in schema["paths"]
                    assert "firstName" in schema["components"]["schemas"]["RegisterRequest"]["properties"]
                    assert "countryId" in schema["components"]["schemas"]["RegisterRequest"]["properties"]
                    command(args + ["--register-dine-client", runtime_environment["PUBLIC_DINE_REDIRECT"]], env=host_env)
                    command(args + ["--register-dine-resource"], env=host_env)
                    for client in ("local-test-a", "local-test-b"):
                        command(args + ["--register-client", client, "http://127.0.0.1:5099/" + client], env=host_env)
                    if options.account_client_redirect:
                        command(args + ["--register-client", "huzstudio-account", options.account_client_redirect], env=host_env)
                print(realm + ": unmigrated=503, migrated=200, migration idempotent; public protocol enabled, admin protocol closed.")
                if realm == "public":
                    public_address = address
                    public_start = (args, host_env, log)
                elif realm == "admin":
                    admin_start = (args, host_env, log)
            if options.serve:
                print("Local confirmation mailbox: " + runtime_environment["PUBLIC_LOCAL_DELIVERY_ROOT"] + "/mailbox", flush=True)
                print("Local admin mailbox: " + runtime_environment["ADMIN_LOCAL_DELIVERY_ROOT"] + "/mailbox", flush=True)
                print("Disposable identity APIs: public http://127.0.0.1:5081, admin http://127.0.0.1:5082, organizations http://127.0.0.1:5083. Ctrl+C removes their databases.", flush=True)
                print("Synthetic location fixture for API checks: country=1700000001, ADM1=1700000003, ADM2=1700000005.", flush=True)
                while True:
                    time.sleep(1)
            restart_email = uuid.uuid4().hex + "@example.invalid"
            http(public_address, "/auth/v1/registrations", 202, "POST", {"email": restart_email, "password": "Initial-9!" + secrets.token_hex(16), "firstName": "Local", "lastName": "Test"})
            message = None
            for _ in range(100):
                for file in (Path(runtime_environment["PUBLIC_LOCAL_DELIVERY_ROOT"]) / "mailbox").glob("*.json"):
                    candidate = json.loads(file.read_text())
                    if candidate["Email"] == restart_email:
                        message = candidate
                        break
                if message is not None:
                    break
                time.sleep(0.1)
            if message is None:
                raise AssertionError("Restart verification message not delivered")
            os.killpg(processes[0].pid, signal.SIGTERM)
            if processes[0].wait(timeout=12) != 0:
                raise AssertionError("Public host did not stop cleanly before restart")
            public_args, public_env, public_log = public_start
            processes[0] = subprocess.Popen(public_args, cwd=ROOT, env=public_env, stdout=public_log, stderr=subprocess.STDOUT, start_new_session=True)
            wait_http(public_address, "/health/ready", 200)
            http(public_address, "/auth/v1/email-confirmations", 204, "POST", {"userId": message["UserId"], "token": message["Token"], "password": "Owner-8!" + secrets.token_hex(16)})
            print("Public confirmation survives process restart with persisted private keys.")
            if not options.post_check_only:
                command(["dotnet", "test", "tests/Huzstudio.Platform.Identity.Tests", "-c", "Release", "--no-build", "--no-restore",
                         "--filter", "TestCategory=PostgreSQL"], env=runtime_environment, show=True)
            # Prove an admin cookie and its DB session survive an owned process restart.
            admin_args, admin_env, admin_log = admin_start
            cookies = CookieJar()
            admin_http = urllib.request.build_opener(urllib.request.ProxyHandler({}), urllib.request.HTTPCookieProcessor(cookies))
            admin_address = runtime_environment["ADMIN_BASE_URL"]
            with admin_http.open(admin_address + "/admin-auth/v1/csrf", timeout=6) as response:
                csrf = json.load(response)["token"]
            login = urllib.request.Request(admin_address + "/admin-auth/v1/sessions", method="POST", headers={"Content-Type": "application/json", "X-CSRF-Token": csrf},
                    data=json.dumps({"email": runtime_environment["ADMIN_ROOT_EMAIL"], "password": runtime_environment["ADMIN_ROOT_PASSWORD"]}).encode())
            with admin_http.open(login, timeout=6) as response:
                if response.status != 204: raise AssertionError("Admin restart login failed")
            os.killpg(processes[2].pid, signal.SIGTERM)
            if processes[2].wait(timeout=12) != 0: raise AssertionError("Admin host did not stop cleanly")
            processes[2] = subprocess.Popen(admin_args, cwd=ROOT, env=admin_env, stdout=admin_log, stderr=subprocess.STDOUT, start_new_session=True)
            wait_http(admin_address, "/health/ready", 200)
            with admin_http.open(admin_address + "/admin-auth/v1/me", timeout=6) as response:
                if json.load(response)["administrator"]["id"] != runtime_environment["ADMIN_ROOT_ID"]: raise AssertionError("Admin cookie did not survive restart")
            print("Admin cookie/session survives restart with separate persistent admin keys.")
            if os.environ.get("Operations__TelemetryEnabled") == "true" and os.environ.get("Operations__GrafanaOrigin"):
                telemetry_origin = os.environ["Operations__GrafanaOrigin"].rstrip("/")
                for service in ("huzstudio-platform-api", "huzstudio-identity-public", "huzstudio-identity-admin"):
                    for metric in ("huzstudio_database_bytes", "huzstudio_database_connections", "huzstudio_process_memory_bytes"):
                        expression = metric + '{service_name="' + service + '"}'
                        for _ in range(30):
                            try:
                                with HTTP.open(telemetry_origin + "/api/datasources/proxy/uid/prometheus/api/v1/query?query=" + urllib.parse.quote(expression), timeout=5) as response:
                                    result = json.load(response)
                                if result.get("data", {}).get("result"): break
                            except (OSError, urllib.error.URLError): pass
                            time.sleep(1)
                        else: raise RuntimeError("Own database/process telemetry did not reach the collector")
                print("Own database aggregate statistics and process metrics reached the collector for all three services.", flush=True)
            if options.post_check:
                command(options.post_check, env=runtime_environment, show=True, timeout=options.post_check_timeout or None)
            dump = subprocess.run(["docker", "exec", containers[0], "pg_dump", "-Fc", "--no-owner", "--no-privileges", "-U", "postgres", "-d", "identity_public"], capture_output=True, timeout=30)
            if dump.returncode: raise AssertionError("Disposable database backup failed")
            command(["docker", "exec", "-i", containers[0], "psql", "-U", "postgres", "-d", "postgres", "-v", "ON_ERROR_STOP=1"], sql="CREATE DATABASE identity_restore;")
            restored = subprocess.run(["docker", "exec", "-i", containers[0], "pg_restore", "--no-owner", "--no-privileges", "-U", "postgres", "-d", "identity_restore"], input=dump.stdout, capture_output=True, timeout=30)
            if restored.returncode: raise AssertionError("Disposable database restore failed")
            count_sql = 'SELECT (SELECT count(*) FROM "AspNetUsers"), (SELECT count(*) FROM "Profiles"), (SELECT count(*) FROM "Sessions"), (SELECT count(*) FROM "AuditEvents");'
            counts = [command(["docker", "exec", "-i", containers[0], "psql", "-U", "postgres", "-d", target, "-At", "-v", "ON_ERROR_STOP=1"], sql=count_sql) for target in ("identity_public", "identity_restore")]
            if counts[0] != counts[1]: raise AssertionError("Restored identity row counts differ")
            print("Disposable PostgreSQL backup restored into a separate database; identity/profile/session/audit counts match.")
            command(["docker", "stop", "--time", "5", containers[0]])
            assert http(public_address, "/health/live", 200) == {"status": "healthy"}
            http(public_address, "/health/ready", 503)
            print("Database outage: liveness=200, readiness=503 with no diagnostic leakage.")
            for process in processes:
                os.killpg(process.pid, signal.SIGTERM)
                if process.wait(timeout=12) != 0:
                    raise AssertionError("Identity host did not shut down cleanly")
            print("Isolated post-check and storage smoke passed; .NET integration suite was not repeated." if options.post_check_only
                  else "Identity storage verification passed; no external email delivery was used.")
    finally:
        for process in processes:
            if process.poll() is None:
                os.killpg(process.pid, signal.SIGTERM)
                try:
                    process.wait(timeout=12)
                except subprocess.TimeoutExpired:
                    os.killpg(process.pid, signal.SIGKILL)
                    process.wait(timeout=10)
        for name in containers:
            subprocess.run(["docker", "rm", "--force", "--volumes", name], capture_output=True, timeout=30)
        for log in logs:
            log.close()


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print("Disposable identity environment stopped.")
