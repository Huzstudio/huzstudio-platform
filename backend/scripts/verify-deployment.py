"""Read-only production preflight. Never prints settings, secrets or resolved Compose config."""
import argparse
import base64
import binascii
import os
import stat
from pathlib import Path
from urllib.parse import urlsplit

REALMS = ("public", "admin", "platform")


def read_private(path):
    if not path.is_absolute() or path.is_symlink() or not path.is_file():
        raise ValueError("env file must be an absolute regular non-symlink file")
    info = path.stat()
    if stat.S_IMODE(info.st_mode) & 0o077 or info.st_uid != os.getuid():
        raise ValueError("env file must be private and owned by the operator")
    values = {}
    for line in path.read_text().splitlines():
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        key, separator, value = line.partition("=")
        if not separator or not key.replace("_", "").isalnum() or key in values:
            raise ValueError("env contains an invalid or duplicate setting")
        if not value or value[0] in "\"'" or "$" in value or "`" in value:
            raise ValueError("env requires literal unquoted values without interpolation")
        values[key] = value
    return values


def https_origin(value):
    url = urlsplit(value)
    return (url.scheme == "https" and bool(url.hostname) and not url.username and not url.password
            and url.path in ("", "/") and not url.query and not url.fragment)


def validate(realm, values):
    errors = []
    required = ["ApiProtection__AllowedHosts__0", "ASPNETCORE_Kestrel__Certificates__Default__Path",
                "ASPNETCORE_Kestrel__Certificates__Default__Password"]
    if values.get("ApiProtection__RequireHttps", "true").lower() != "true":
        errors.append("HTTPS must remain required")
    if values.get("DOTNET_ENVIRONMENT", "Production") != "Production":
        errors.append("environment must be Production")
    if any(key.startswith("ApiProtection__TrustedProxies") for key in values):
        errors.append("direct HTTPS template does not accept forwarded proxy trust")
    if realm == "platform":
        required += ["Organizations__RuntimeConnectionString", "Organizations__KeyDirectory",
                     "Organizations__ProtectionCertificatePath", "Organizations__ProtectionCertificatePassword",
                     "Management__PlatformSigningKey"]
    else:
        required += ["Identity__RuntimeConnectionString", "Turnstile__SiteKey", "Turnstile__SecretKey",
                     "Turnstile__AllowedHostnames__0", "Management__SigningKey", "Resend__ApiKey",
                     "Resend__FromEmail", "Resend__FromName"]
        if values.get("Turnstile__Enabled", "true").lower() != "true":
            errors.append("Turnstile must be enabled")
        delivery = "Delivery__Mode" if realm == "public" else "AdminDelivery__Mode"
        if values.get(delivery) != "Resend":
            errors.append("production delivery must use Resend")
        prefix = "IdentityKeys" if realm == "public" else "AdminIdentity"
        required += [prefix + "__Directory", prefix + "__ProtectionCertificatePath", prefix + "__ProtectionCertificatePassword"]
        if realm == "public":
            required += ["PublicAuth__Issuer", "PublicAuth__SigningCertificatePath", "PublicAuth__SigningCertificatePassword",
                         "PublicAuth__EncryptionCertificatePath", "PublicAuth__EncryptionCertificatePassword",
                         "Locations__BaseAddress", "R2__AccountId", "R2__Bucket", "R2__AccessKeyId", "R2__SecretAccessKey"]
            if values.get("Media__Mode") != "R2":
                errors.append("production media must use R2")
            if not https_origin(values.get("Locations__BaseAddress", "")):
                errors.append("location catalog endpoint must be an HTTPS origin")
        else:
            required += ["Management__PublicBaseUrl", "Management__PlatformBaseUrl", "Management__PlatformSigningKey"]
    for key in required:
        if not values.get(key) or values[key].startswith("<"):
            errors.append("missing " + key)
    for key, value in values.items():
        if "MigrationConnectionString" in key or key.startswith("AdminBootstrap__"):
            errors.append("runtime must not contain migration/bootstrap credentials")
        if key in ("Management__SigningKey", "Management__PlatformSigningKey"):
            try:
                if len(base64.b64decode(value, validate=True)) < 32:
                    errors.append("management signing key must contain at least 32 random bytes")
            except (ValueError, binascii.Error):
                errors.append("management signing key must be valid base64")
        if key.endswith("RuntimeConnectionString"):
            parts = dict(part.strip().partition("=")[::2] for part in value.split(";") if part.strip())
            normalized = {name.replace(" ", "").lower(): val.lower() for name, val in parts.items()}
            if normalized.get("sslmode") != "verifyfull":
                errors.append("database TLS must use VerifyFull")
            if normalized.get("username") in ("postgres", "root") or normalized.get("username", "").endswith("_owner"):
                errors.append("runtime requires a restricted database role")
        if key.endswith(("BaseUrl", "BaseAddress", "Issuer", "OtlpEndpoint", "GrafanaOrigin")) and not https_origin(value):
            errors.append("invalid HTTPS origin for " + key)
        if key.endswith(("Directory", "CertificatePath")) or key.endswith("Certificates__Default__Path"):
            if not value.startswith("/private/") or ".." in Path(value).parts:
                errors.append("private path required for " + key)
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for realm in REALMS:
        parser.add_argument("--" + realm, type=Path, required=True)
    options = parser.parse_args()
    settings = {}
    failed = False
    for realm in REALMS:
        try:
            settings[realm] = read_private(getattr(options, realm))
            errors = validate(realm, settings[realm])
        except (OSError, ValueError):
            errors = ["private env file could not be safely read"]
        for error in errors:
            print(realm + ": " + error)
        failed |= bool(errors)
    if len(settings) == 3:
        for left, right, key in [("public", "admin", "Management__SigningKey"), ("admin", "platform", "Management__PlatformSigningKey")]:
            if settings[left].get(key) != settings[right].get(key):
                print("management key pair mismatch: " + left + "/" + right)
                failed = True
        if settings["public"].get("Management__SigningKey") == settings["admin"].get("Management__PlatformSigningKey"):
            print("public and platform management keys must differ")
            failed = True
    if failed:
        raise SystemExit(1)
    print("Static production preflight passed. TLS reachability, credentials, permissions, backups and delivery still require live checks.")


if __name__ == "__main__":
    main()
