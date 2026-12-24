"""Opt-in HTTP integration with an explicitly supplied built auth frontend and disposable APIs."""
import argparse
import base64
import hashlib
from http.cookiejar import CookieJar
import json
import os
from pathlib import Path
import secrets
import signal
import socket
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, request, response, code, message, headers, location):
        return None


def opener(cookies=False):
    handlers = [urllib.request.ProxyHandler({}), NoRedirect()]
    if cookies:
        handlers.append(urllib.request.HTTPCookieProcessor(CookieJar()))
    return urllib.request.build_opener(*handlers)


def request(client, origin, path, expected, method="GET", data=None, headers=None, form=False):
    fields = dict(headers or {})
    if data is not None:
        fields["Content-Type"] = "application/x-www-form-urlencoded" if form else "application/json"
        body = urllib.parse.urlencode(data).encode() if form else json.dumps(data).encode()
    else:
        body = None
    call = urllib.request.Request(origin + path, method=method, data=body, headers=fields)
    try:
        response = client.open(call, timeout=10)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        content = response.read(65537)
        if len(content) > 65536:
            raise AssertionError("Integration response exceeded its budget")
        if response.code != expected:
            raise AssertionError("Unexpected status for " + method + " " + path.split("?", 1)[0] + ": " + str(response.code))
        return response.headers, content


def json_call(client, origin, path, expected=200, **options):
    headers, body = request(client, origin, path, expected, **options)
    return headers, json.loads(body) if body else None


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--auth-source", required=True, type=Path)
    options = parser.parse_args()
    source = options.auth_source.resolve()
    if json.loads((source / "package.json").read_text())["name"] != "huzstudio-auth" or not (source / ".next/BUILD_ID").is_file():
        raise ValueError("An explicitly supplied production-built auth checkout is required")
    public = os.environ["PUBLIC_BASE_URL"].rstrip("/")
    callback = os.environ["PUBLIC_DINE_REDIRECT"]
    mailbox = Path(os.environ["PUBLIC_LOCAL_DELIVERY_ROOT"]) / "mailbox"
    for address in (public, callback):
        value = urllib.parse.urlsplit(address)
        if value.scheme != "http" or value.hostname != "127.0.0.1":
            raise ValueError("Only isolated loopback integration is permitted")
    with socket.socket() as reservation:
        reservation.bind(("127.0.0.1", 0))
        port = reservation.getsockname()[1]
    auth = "http://127.0.0.1:" + str(port)
    _, schema = json_call(opener(), os.environ["PLATFORM_BASE_URL"].rstrip("/"), "/openapi/products.json")
    if "/internal/products/v1/dine/access" not in schema.get("paths", {}) or "/internal/products/v1/dine/organizations" not in schema.get("paths", {}):
        raise AssertionError("Development product OpenAPI contract is missing")
    target = urllib.parse.urlsplit(callback)
    dine = target.scheme + "://" + target.netloc
    # Do not pass DB credentials, platform keys or test administrator secrets into the frontend.
    environment = {key: os.environ[key] for key in ("PATH", "HOME", "TMPDIR", "LANG") if key in os.environ}
    environment.update({"NODE_ENV": "production", "AUTH_APP_ORIGIN": auth, "AUTH_BACKEND_ORIGIN": public,
                        "AUTH_LOCAL_BACKEND": "true", "AUTH_ACCOUNT_ORIGIN": "http://127.0.0.1:3002",
                        "AUTH_ACCOUNT_CLIENT_ID": "huzstudio-account", "AUTH_DINE_ORIGIN": dine,
                        "AUTH_DINE_CLIENT_ID": "huzstudio-dine", "AUTH_SSO_COOKIE_PASSWORD": secrets.token_urlsafe(48)})
    with tempfile.TemporaryDirectory(prefix="dine-auth-bridge-") as directory:
        with (Path(directory) / "frontend.log").open("wb") as log:
            process = subprocess.Popen(["node", str(source / "node_modules/next/dist/bin/next"), "start", "--hostname", "127.0.0.1", "--port", str(port)],
                                       cwd=source, env=environment, stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
            try:
                browser = opener(True)
                for attempt in range(150):
                    if process.poll() is not None:
                        raise AssertionError("Owned auth frontend exited during startup")
                    try:
                        request(browser, auth, "/signin", 200)
                        break
                    except (urllib.error.URLError, ConnectionError):
                        time.sleep(0.2)
                else:
                    raise AssertionError("Owned auth frontend startup exceeded its budget")
                verifier = secrets.token_urlsafe(32)
                state = secrets.token_urlsafe(32)
                parameters = {"client_id": "huzstudio-dine", "redirect_uri": callback, "response_type": "code",
                              "scope": "openid huzstudio.dine", "state": state, "nonce": secrets.token_urlsafe(32),
                              "code_challenge": base64.urlsafe_b64encode(hashlib.sha256(verifier.encode()).digest()).decode().rstrip("="),
                              "code_challenge_method": "S256"}
                pending, _ = request(browser, auth, "/authorize?" + urllib.parse.urlencode(parameters), 307)
                if pending.get("Location") != auth + "/signin":
                    raise AssertionError("Anonymous Dine authorization did not enter central sign-in")
                direct = opener()
                email = "dine-bridge-" + secrets.token_hex(12) + "@example.invalid"
                password = "Synthetic-owned-login9!" + secrets.token_hex(16)
                json_call(direct, public, "/auth/v1/registrations", 202, method="POST",
                          data={"email": email, "password": password, "firstName": "Synthetic", "lastName": "Dine"})
                confirmation = None
                for attempt in range(100):
                    for path in mailbox.glob("*.json"):
                        candidate = json.loads(path.read_text())
                        if candidate.get("Email") == email and candidate.get("Purpose") == "confirmation":
                            confirmation = candidate
                            break
                    if confirmation is not None:
                        break
                    time.sleep(0.1)
                if confirmation is None:
                    raise AssertionError("Owned Local confirmation was not delivered")
                json_call(direct, public, "/auth/v1/email-confirmations", 204, method="POST",
                          data={"userId": confirmation["UserId"], "token": confirmation["Token"], "password": password})
                _, csrf = json_call(browser, auth, "/api/auth/v1/csrf")
                json_call(browser, auth, "/api/auth/v1/sessions", 204, method="POST",
                          data={"email": email, "password": password}, headers={"Origin": auth, "X-CSRF-Token": csrf["token"]})
                continued, _ = request(browser, auth, "/authorize", 307)
                location = urllib.parse.urlsplit(continued.get("Location", ""))
                query = urllib.parse.parse_qs(location.query)
                if location.scheme + "://" + location.netloc + location.path != callback or query.get("state") != [state] or len(query.get("code", [])) != 1:
                    raise AssertionError("Pending Dine authorization did not return the exact callback and state")
                _, tokens = json_call(direct, public, "/connect/token", method="POST", form=True,
                                      data={"client_id": "huzstudio-dine", "grant_type": "authorization_code", "code": query["code"][0],
                                            "redirect_uri": callback, "code_verifier": verifier})
                introspection = {"client_id": "huzstudio.dine.api", "client_secret": os.environ["PUBLIC_DINE_RESOURCE_SECRET"], "token": tokens["access_token"]}
                _, active = json_call(direct, public, "/connect/introspect", method="POST", data=introspection, form=True)
                if active.get("active") is not True or active.get("sub") != confirmation["UserId"]:
                    raise AssertionError("Dine code did not produce a current valid resource token")
                for override in ({"redirect_uri": "https://untrusted.example/auth/callback"},
                                 {"scope": "openid huzstudio.profile huzstudio.account"}, {"client_id": "huzstudio-account"}):
                    invalid = {**parameters, **override}
                    request(browser, auth, "/authorize?" + urllib.parse.urlencode(invalid), 400)
                _, csrf = json_call(browser, auth, "/api/auth/v1/csrf")
                json_call(browser, auth, "/api/auth/v1/sessions/current", 204, method="DELETE", data={}, headers={"Origin": auth, "X-CSRF-Token": csrf["token"]})
                _, revoked = json_call(direct, public, "/connect/introspect", method="POST", data=introspection, form=True)
                if revoked.get("active") is not False:
                    raise AssertionError("Central logout did not revoke current Dine resource access")
                print("Dine auth bridge passed: pending login, exact callback/state/PKCE, scope/client isolation and current-session revocation; no credentials printed.")
            finally:
                if process.poll() is None:
                    os.killpg(process.pid, signal.SIGTERM)
                    try:
                        process.wait(timeout=15)
                    except subprocess.TimeoutExpired:
                        os.killpg(process.pid, signal.SIGKILL)
                        process.wait(timeout=10)


if __name__ == "__main__":
    try:
        main()
    except AssertionError as error:
        print("Integration check failed: " + str(error))
        sys.exit(1)
    except Exception:
        print("Integration check failed: owned fixture or frontend configuration unavailable")
        sys.exit(1)
