"""Manual First Contact WebGL client. Never write Unity logs or credentials to disk.

API reference: https://docs.unity.com/en-us/oas-build-automation-client/2.0.0
"""
import argparse
import base64
import json
import os
import re
import sys
import urllib.error
import urllib.request


API = "https://build-automation.services.api.unity.com/v2"
TARGET = "first-contact-webgl"
BRANCH = "build/together"
SHA = re.compile(r"[0-9a-f]{40}")
CONFIG = ("UNITY_KEY_ID", "UNITY_SECRET_KEY", "UNITY_ORG_ID", "UNITY_PROJECT_ID")


class Stop(Exception):
    """Only fixed, public-safe diagnostics may be printed by the CLI."""


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args):
        return None


class Unity:
    def __init__(self, env):
        if not all(env.get(key) for key in CONFIG):
            raise Stop("The four Unity service account bindings are unavailable.")
        key, secret, org, project = (env[key] for key in CONFIG)
        if not all(re.fullmatch(r"[A-Za-z0-9_-]+", value) for value in (org, project)):
            raise Stop("Invalid Unity organization or project ID.")
        self.auth = "Basic " + base64.b64encode(f"{key}:{secret}".encode()).decode()
        self.org = f"/orgs/{org}"
        self.project = f"{self.org}/projects/{project}"
        self.target = f"{self.project}/buildtargets/{TARGET}"
        self.builds = self.target + "/builds"
        self.http = urllib.request.build_opener(NoRedirect)
        self.redact = (*[env[key] for key in CONFIG], self.auth[6:])

    def request(self, path, method="GET", data=None):
        body = None if data is None else json.dumps(data).encode()
        req = urllib.request.Request(API + path, data=body, method=method)
        req.add_unredirected_header("Authorization", self.auth)
        if data is not None:
            req.add_header("Content-Type", "application/json")
        try:
            return self.http.open(req, timeout=30)
        except urllib.error.HTTPError as e:
            raise Stop(f"Unity API returned HTTP {e.code}.") from None
        except OSError:
            raise Stop("Could not reach Unity API.") from None

    def get(self, path):
        with self.request(path) as response:
            return json.load(response)


# Log lines can contain checkout URLs, service tokens, terminal escapes and Actions
# commands. Emit locations and C# identifiers only, never messages or surrounding text.
ERROR = re.compile(r"\berror (CS\d{4,5})\b", re.I)
LOCATION = re.compile(r"([\w.-]+\.cs)\((\d+),(\d+)\)\s*:\s*$")
SYMBOL = re.compile(r"'([A-Za-z_][\w.]{0,95})'")


def diagnostics(client, number):
    errors = set()
    count = 0
    with client.request(f"{client.builds}/{number}/log?redirect=none&withHtml=false") as response:
        if response.status != 200:
            raise Stop("Unity did not return the requested plain-text log.")
        for raw in response:
            line = raw.decode("utf-8", "replace")
            match = ERROR.search(line)
            if not match:
                continue
            count += 1
            loc = LOCATION.search(line[:match.start()].replace("\\", "/"))
            where = ":".join(loc.groups()) if loc else "compiler"
            symbols = SYMBOL.findall(line[match.end():])[:3]
            entry = " ".join([where, match[1], *symbols])
            if not any(value in entry for value in client.redact):
                errors.add(entry)
    print(f"Build {number} · {count} C# error lines · {len(errors)} distinct diagnostics")
    for entry in sorted(errors):
        print("  " + entry)
    if not errors:
        raise Stop("No usable C# diagnostic found in this log.")


def logs(client):
    failed = False
    for number in (1, 2, 3):
        try:
            diagnostics(client, number)
        except Stop as error:
            print(f"Build {number} · {error}")
            failed = True
    if failed:
        raise Stop("Could not verify all three failed builds.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=["logs"])
    parser.parse_args()
    logs(Unity(os.environ))


if __name__ == "__main__":
    try:
        main()
    except Stop as error:
        sys.exit(str(error))
    except Exception:
        # Never surface headers, signed storage URLs, HTTP bodies or environment data.
        sys.exit("Unexpected Unity response or local I/O failure.")
