"""Explicit operator-owned Resend smoke; sends one message, never prints provider diagnostics."""
import argparse
import json
import os
from pathlib import Path
import uuid
import urllib.error
import urllib.request


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--recipient", required=True, help="An operator-owned test mailbox")
    options = parser.parse_args()
    if options.recipient.count("@") != 1 or any(char.isspace() or ord(char) < 32 for char in options.recipient):
        parser.error("one valid test mailbox is required")
    path = Path.home() / ".config/huzstudio/resend.local.env"
    if path.is_symlink() or not path.is_file() or path.stat().st_mode & 0o077 or path.stat().st_uid != os.getuid():
        raise SystemExit("A private operator-owned Resend environment file is required.")
    values = {}
    for line in path.read_text().splitlines():
        if line and not line.startswith("#"):
            key, _, value = line.partition("=")
            values[key] = value
    def value(*names):
        for name in names:
            if values.get(name):
                return values[name]
        raise SystemExit("Required Resend configuration is missing.")
    key = value("Resend__ApiKey", "RESEND_API_KEY")
    sender = value("Resend__FromEmail", "RESEND_FROM_EMAIL")
    name = value("Resend__FromName", "RESEND_FROM_NAME")
    payload = {"from": name + " <" + sender + ">", "to": [options.recipient],
               "subject": "Huzstudio — e-posta altyapısı test mesajı",
               "text": "Bu mesaj Huzstudio canlıya hazırlık kapsamında sizin onayınızla gönderilen tek seferlik teslim testidir. Herhangi bir işlem yapmanız gerekmiyor. Doğrulama kodu veya hesap bilgisi içermez."}
    class NoRedirect(urllib.request.HTTPRedirectHandler):
        def redirect_request(self, *args, **kwargs):
            return None
    request = urllib.request.Request("https://api.resend.com/emails", json.dumps(payload).encode(),
                                     headers={"Authorization": "Bearer " + key, "Content-Type": "application/json",
                                              "Idempotency-Key": "huzstudio-readiness/" + str(uuid.uuid4()), "User-Agent": "HuzstudioReadiness/1"})
    try:
        with urllib.request.build_opener(NoRedirect()).open(request, timeout=10) as response:
            data = json.loads(response.read(16384))
            if response.status != 200 or not isinstance(data.get("id"), str):
                raise ValueError()
    except (OSError, ValueError, urllib.error.URLError):
        raise SystemExit("Resend verification failed; credentials and provider diagnostics suppressed. Do not retry blindly: submission may have succeeded.") from None
    print("Resend accepted one test message. Inbox arrival/spam placement must be confirmed by the recipient; this is not delivery proof.")


if __name__ == "__main__":
    main()
