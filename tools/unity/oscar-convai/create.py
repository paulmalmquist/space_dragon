"""Dry-run by default. Only the reviewed fictional profile can be provisioned."""

import argparse
import hashlib
import json
import os
import re
from pathlib import Path

from convai_http import ProviderError, post


PROFILE = Path(__file__).resolve().with_name("character.json")
if not PROFILE.is_file():
    PROFILE = Path(__file__).resolve().parents[3] / "docs/story/oscar/character.json"


def payload():
    profile = json.loads(PROFILE.read_text(encoding="utf-8"))
    # Convai's optional 'description' overrides 'backstory'. Compose a single backstory.
    result = {
        "charName": profile["name"],
        "listing": "private",
        "languageCode": "en-US",
        "backstory": "\n\n".join(profile[k] for k in
                                 ("description", "personality", "backstory", "core_knowledge", "safety")),
        "speaking_style_description": profile["speaking_style"] + " " + profile["voice_brief"]
    }
    # Optional pre-cleared stock catalog voice. Never supply an upload or an audio path.
    voice = os.environ.get("CONVAI_VOICE_TYPE")
    if voice:
        if not re.fullmatch(r"[\w. :()-]{1,120}", voice, flags=re.ASCII):
            raise ValueError("Invalid catalog voice")
        result["voiceType"] = voice
    return result


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    mode = ap.add_mutually_exclusive_group()
    mode.add_argument("--dry-run", action="store_true")
    mode.add_argument("--create", action="store_true", help="create one private Oscar in your existing account")
    ap.add_argument("--id-file", type=Path, help="new private file outside source control")
    args = ap.parse_args()
    data = payload()
    if not args.create:
        digest = hashlib.sha256(json.dumps(data, sort_keys=True).encode()).hexdigest()
        print("Dry run. One private Oscar, en-US. No network access. Payload SHA256", digest)
        return
    key = os.environ.get("CONVAI_API_KEY")
    if not key or os.environ.get("CONVAI_CHARACTER_ID"):
        ap.error("Set CONVAI_API_KEY only. Reuse an existing character ID if available.")
    if not args.id_file or not args.id_file.is_absolute():
        ap.error("--create requires --id-file with an absolute path")
    path = args.id_file.resolve()
    if any((p / ".git").exists() for p in path.parents):
        ap.error("Use an ID file outside source control.")
    # Reserve the destination before the billable operation. An empty file on failure
    # prevents accidentally creating a duplicate if a response was lost.
    with os.fdopen(os.open(path, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600), "w") as dst:
        cid = post(data, key, provisioning=True, timeout=20).get("charID")
        if not isinstance(cid, str) or not re.fullmatch(r"[A-Za-z0-9_-]{6,128}", cid):
            raise ProviderError("missing character ID")
        dst.write(cid)
    print("Created one private character. ID saved locally.")


if __name__ == "__main__":
    try:
        main()
    except ProviderError as e:
        raise SystemExit(f"Provisioning failed ({e}). Check the account before retrying.") from None
    except Exception:
        raise SystemExit("Provisioning could not finish. Check the configuration and account before retrying.") from None
