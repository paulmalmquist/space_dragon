"""Manual First Contact client. Never write Unity logs or credentials to disk.

API reference: https://docs.unity.com/en-us/oas-build-automation-client/2.0.0
"""
import argparse
import base64
from datetime import datetime, timezone
from email.utils import parsedate_to_datetime
import http.client
import json
import math
import os
from pathlib import Path
import re
import signal
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import zipfile


API = "https://build-automation.services.api.unity.com/v2"
TARGET = "first-contact-webgl"
WINDOWS = "first-contact-windows-x64"
SCENES = ("first-contact", "town-drive", "dogfight")
BRANCH = "build/together"
SHA = re.compile(r"[0-9a-f]{40}")
CONFIG = ("UNITY_KEY_ID", "UNITY_SECRET_KEY", "UNITY_ORG_ID", "UNITY_PROJECT_ID")
DONE = {"success", "failure", "canceled"}
ACTIVE = {"created", "queued", "assignedToBuilder", "sentToBuilder", "started", "restarted", "processing"}
LIMIT = 150
BUDGET = Path(__file__).resolve().parents[3] / "docs/plans/quality-loop.md"
# Recent exports took 10 to 14 billed minutes. A job capped below this is
# cancelled before it finishes, which spends minutes and returns no player.
MIN_JOB = 15


class Stop(Exception):
    """Only fixed, public-safe diagnostics may be printed by the CLI."""


class Busy(Stop):
    """Wait for a build started by someone else. Never cancel it."""


class Retry(Stop):
    """Transient read failure. Never replay a submission."""


class Cancel(Stop):
    """Only our deadline, signal or explicit revision mismatch cancels our build."""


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
        self.select(TARGET)
        self.scene = "first-contact"
        self.http = urllib.request.build_opener(NoRedirect)
        self.redact = (*[env[key] for key in CONFIG], self.auth[6:])

    def select(self, target_id):
        if target_id not in (TARGET, WINDOWS):
            raise Stop("Unknown First Contact target.")
        self.target_id = target_id
        self.label = "WebGL" if target_id == TARGET else "Windows x64"
        self.target = f"{self.project}/buildtargets/{target_id}"
        self.builds = self.target + "/builds"

    def request(self, path, method="GET", data=None):
        body = None if data is None else json.dumps(data).encode()
        req = urllib.request.Request(API + path, data=body, method=method)
        req.add_unredirected_header("Authorization", self.auth)
        if data is not None:
            req.add_header("Content-Type", "application/json")
        # A running build can briefly rate-limit access to logs. Reissue only GETs.
        for attempt in range(3):
            try:
                return self._open(req, method)
            except Retry as error:
                if method != "GET" or attempt == 2:
                    raise
                delay = getattr(error, "retry_after", None)
                if delay is None:
                    delay = 15 * (attempt + 1)
                if delay > 60:
                    raise Stop("Unity requested a longer wait. Retry this read later.") from None
                time.sleep(delay)

    def _open(self, req, method):
        try:
            return self.http.open(req, timeout=30)
        except urllib.error.HTTPError as e:
            # Unity returns signed download links as a JSON string, with no Location.
            if e.code == 303 and method == "GET" and "/download/" in req.full_url:
                return e
            if method == "GET" and e.code in (408, 429, 500, 502, 503, 504):
                error = Retry(f"Temporary Unity API error {e.code}.")
                after = e.headers.get("Retry-After")
                if after:
                    try:
                        error.retry_after = (int(after) if after.isdigit() else
                                             max(1, math.ceil(parsedate_to_datetime(after).timestamp() - time.time())))
                    except (TypeError, ValueError, OverflowError):
                        pass
                raise error from None
            raise Stop(f"Unity API returned HTTP {e.code}.") from None
        except OSError:
            raise Retry("Could not reach Unity API.") from None

    def get(self, path):
        try:
            with self.request(path) as response:
                return json.load(response)
        except (OSError, http.client.IncompleteRead):
            raise Retry("Interrupted Unity API response.") from None


# Log lines can contain checkout URLs, service tokens, terminal escapes and Actions
# commands. Emit locations and C# identifiers only, never messages or surrounding text.
ERROR = re.compile(r"\berror (CS\d{4,5})\b", re.I)
LOCATION = re.compile(r"([\w.-]+\.cs)\((\d+),(\d+)\)\s*:\s*$")
SYMBOL = re.compile(r"'([A-Za-z_][\w.]{0,95})'")
FAILURES = {
    "pre-export hook": r"pre.?export|SpaceDragonCloud",
    "Town Drive export": r"TownDriveProject|Town Drive|Source export hash/length mismatch",
    "Dogfight export": r"DogfightProject|Oscar|Dogfight",
    "recorded flight": r"flight recording|recorded flight sound",
    "cloud scenes": r"cloud scene override",
    "render pipeline": r"URP (?:global settings|asset)|renderer in the immutable base pipeline",
    "missing file or directory": r"FileNotFound|DirectoryNotFound|no such file|could not find file",
    "asset import": r"import failed|failed to import|glTFast",
    "scene list": r"scene override|scene .*could not be loaded|no scenes",
    "WebGL linker": r"undefined symbol|wasm-ld|linker command failed",
    "IL2CPP": r"il2cpp",
    "shader": r"shader error|shader compilation",
    "source checkout": r"git lfs|smudge|checkout failed|authentication failed",
    "resource exhaustion": r"out of memory|OutOfMemory|disk full|no space left|timed out",
    "Unity license": r"licens(e|ing)",
    "package resolution": r"resolving packages|package manager",
}


def diagnostics(client, number):
    errors, classes, models = set(), set(), set()
    count = 0
    with client.request(f"{client.builds}/{number}/log?redirect=none&withHtml=false") as response:
        if response.status != 200:
            raise Stop("Unity did not return the requested plain-text log.")
        for raw in response:
            line = raw.decode("utf-8", "replace")
            # Report only fixed importer outcomes, never arbitrary log text.
            marker = re.search(r"Night shift (staged|kept) (home\.(?:sofa|tv|desk|shelves)|traffic\.(?:suv|sedan|van)|dogfight\.fighter)\b", line)
            if marker:
                models.add(marker[2] + " " + marker[1])
            if "No night shift staging." in line or "Night shift kept all originals." in line:
                models.add("No valid staging inventory")
            match = ERROR.search(line)
            if not match:
                if re.search(r"error|exception|fail|abort|fatal", line, re.I):
                    classes.update(label for label, pattern in FAILURES.items()
                                   if re.search(pattern, line, re.I))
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
    if classes:
        print("Other log indicators · " + ", ".join(sorted(classes)))
    if models:
        print("Night shift import · " + ", ".join(sorted(models)))
    if not errors and not classes and not models:
        raise Stop("No recognized error category found in this log.")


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


def minutes(build):
    seconds = build.get("billableTimeInSeconds")
    if seconds is None:
        seconds = build.get("totalTimeInSeconds")
    if type(seconds) not in (int, float) or not math.isfinite(seconds) or seconds < 0:
        raise Stop("Could not account for a previous build's minutes.")
    return math.ceil(seconds / 60)


def remaining(client, *, report=False, submitting=None):
    # The cap is project-wide. Include deleted builds, every platform and every
    # page. Charge a build straddling the UTC month boundary to both months.
    today = datetime.now(timezone.utc).replace(hour=0, minute=0, second=0, microsecond=0)
    month = today.replace(day=1)
    page, total, used, seen, active = 1, None, 0, set(), False
    while True:
        path = f"{client.project}/buildtargets/_all/builds?showDeleted=true&per_page=100&page={page}"
        with client.request(path) as response:
            count = int(response.headers["Content-Range"].rsplit("/", 1)[1])
            rows = json.load(response)
        if (total is not None and total != count) or (not rows and count):
            raise Stop("Could not verify complete build history.")
        total = count
        for item in rows:
            identity = item["buildtargetid"], item["build"]
            status = item["buildStatus"]
            if report and type(item["build"]) is int:
                revision = item.get("lastBuiltRevision") or item.get("requestedRevision") or ""
                short = revision[:12] if SHA.fullmatch(revision) else "unverified revision"
                state = status if status in DONE | ACTIVE else "unknown"
                name = identity[0] if identity[0] in (TARGET, WINDOWS) else "other target"
                print(f"{name} #{item['build']} · {short} · {state}")
            if identity in seen:
                raise Stop("Duplicate build record. Could not verify complete history.")
            seen.add(identity)
            if status in ACTIVE:
                active = True
                continue
            if status not in DONE:
                raise Stop("Unknown previous build state.")
            try:
                finished = datetime.fromisoformat(item["finished"].replace("Z", "+00:00"))
                if finished.tzinfo is None:
                    raise ValueError
            except (AttributeError, KeyError, ValueError):
                raise Stop("Could not verify when a previous build finished.") from None
            # Enforce only on the way to a POST. Inspection, downloads and
            # post-build accounting must still work after the slot is used.
            if submitting and identity[0] == client.target_id:
                if finished >= today:
                    raise Stop("This target already ran this UTC day. Keep batching.")
                if status in ("failure", "canceled") and submitting in (
                        item.get("requestedRevision"), item.get("lastBuiltRevision")):
                    raise Stop("Do not retry this revision. Reproduce and fix it on the Lenovo.")
            if finished >= month:
                used += minutes(item)
                if report:
                    print(f"  {minutes(item)} min")
        if len(seen) == total:
            break
        if len(seen) > total:
            raise Stop("Unexpected build history size.")
        page += 1
    print(f"Project this month · {used}/{LIMIT} minutes used · {max(0, LIMIT-used)} left")
    if active:
        raise Busy("Another build is active.")
    return LIMIT - used


def target_ready(client):
    target = client.get(client.target)
    settings = target["settings"]
    if settings.get("autoBuild") is True:
        raise Stop("Automatic builds detected. Log this and tell Paul. Leave the setting unchanged.")
    scm = settings["scm"]
    branch = scm.get("branch")
    if branch in (BRANCH, "build/unity-cloud"):
        print(f"Target branch {branch} · request will pin {BRANCH}")
    platform = "webgl" if client.target_id == TARGET else "standalonewindows64"
    checks = {
        "enabled player target": target.get("enabled") is True and target.get("platform") == platform
                                 and target.get("buildtargetid") == client.target_id,
        "branch": branch in (BRANCH, "build/unity-cloud"),
        "project path": (scm.get("subdirectory") or "").strip("/") == "unity/SpaceDragon",
        "Windows": settings.get("operatingSystemSelected") == "windows",
        "Micro": re.fullmatch(r"win\w*_micro_v\d+", settings.get("machineTypeLabel") or ""),
        "cache": settings.get("remoteCacheStrategy") in ("none", "library", "inherit"),
        "pre-export": settings.get("advanced", {}).get("unity", {}).get("preExportMethod")
                      == "SpaceDragonCloud.PreExport",
        "manual only": settings.get("autoBuild") is False and not settings.get("ccdEnabled")
                       and not (settings.get("buildSchedule") or {}).get("isEnabled"),
    }
    errors = [label for label, valid in checks.items() if not valid]
    if errors:
        raise Stop("Unverified target settings · " + ", ".join(errors))
    print(f"Existing manual First Contact {client.label} Windows Micro target confirmed.")


def project_targets(client):
    # The configured service account has project scope only. The project's
    # documented baseline was 0 of 200 Windows minutes before these targets ran.
    targets = client.get(client.project + "/buildtargets")
    ids = {target["buildtargetid"] for target in targets}
    print(f"{len(targets)} Unity targets · WebGL {TARGET in ids} · Windows x64 {WINDOWS in ids}")
    if TARGET not in ids or ids - {TARGET, WINDOWS}:
        raise Stop("Unexpected project build targets.")
    # Project-scoped service accounts cannot see the organization's billing
    # balance. Count all project history below, including deleted builds.
    print("Applying 150-minute project cap against the recorded 200-minute allowance.")


def free_minutes(client, project_left):
    # Project credentials cannot see other projects' consumption. A fresh
    # budget entry must name this milestone and agree with live project usage.
    try:
        text = BUDGET.read_text(encoding="utf-8")
    except (OSError, UnicodeError):
        raise Stop("Cannot read the cloud build budget. Keep batching.") from None
    start, end = "## Cloud build budget", "### Waiting for next cloud build"
    lines = text.splitlines()
    if lines.count(start) != 1 or lines.count(end) != 1:
        raise Stop("Missing or ambiguous cloud build budget. Keep batching.")
    section = lines[lines.index(start)+1:lines.index(end)]
    rows = [[cell.strip() for cell in line.strip().strip("|").split("|")]
            for line in section if re.match(r"\s*\|\s*Next build\s*\|", line)]
    if len(rows) != 1 or len(rows[0]) != 6:
        raise Stop("Expected one next build entry in the cloud build budget.")
    _, date, target, word, free, project = rows[0]
    if (date != datetime.now(timezone.utc).date().isoformat() or target != client.label
            or not re.fullmatch(r"[A-Z]+", word) or project != str(project_left)
            or not re.fullmatch(r"[0-9]{1,3}", free) or int(free) > 200):
        raise Stop("No current milestone with a verified free balance for this target. Keep batching.")
    print(f"Milestone {word} · {client.label} · {free} verified free Windows minutes")
    return int(free)


def preflight(client, revision):
    target_ready(client)
    project_targets(client)
    # Allow three minutes for polling, cancellation and service-side cleanup.
    wait_until = time.monotonic() + 15 * 60
    while True:
        try:
            project_left = remaining(client, submitting=revision)
            break
        except Busy:
            if time.monotonic() >= wait_until:
                raise
            print("Waiting for the current Unity build to finish.", flush=True)
            time.sleep(30)
    available = min(project_left, free_minutes(client, project_left)) - 3
    if available <= 0:
        raise Stop("Monthly project stop reached or insufficient cancellation reserve.")
    if available < MIN_JOB:
        raise Stop(f"Only {available} minutes after the reserve, under the {MIN_JOB} a whole build needs. "
                   "Wait for next month's allowance.")
    return min(35, available) * 60


def open_archive(client, href):
    # Unity Version Control uses regional Plastic SCM HTTPS ports. Validate
    # every storage redirect separately, without any Unity API headers.
    for _ in range(4):
        url = urllib.parse.urlsplit(href)
        host = url.hostname or ""
        plastic = host == "plasticscm.com" or host.endswith(".plasticscm.com")
        storage = any(host == domain or host.endswith("." + domain)
                      for domain in ("storage.googleapis.com", "blob.core.windows.net"))
        if (url.scheme != "https" or url.username is not None or
                not (plastic or (storage and url.port in (None, 443)))):
            provider = ".".join(host.split(".")[-2:])
            if not re.fullmatch(r"[a-z]{2,32}\.[a-z]{2,10}", provider):
                provider = "unknown"
            raise Stop(f"Unexpected storage provider ({provider}) for primary build archive.")
        try:
            return client.http.open(href, timeout=90)
        except urllib.error.HTTPError as error:
            with error:
                if error.code not in (301, 302, 303, 307, 308) or not error.headers.get("Location"):
                    raise Stop(f"Unity archive storage returned HTTP {error.code}.") from None
                href = urllib.parse.urljoin(href, error.headers["Location"])
    raise Stop("Too many Unity archive redirects.")


def download(client, item, revision, output):
    if item["buildStatus"] != "success" or item.get("lastBuiltRevision") != revision:
        raise Stop("No verified successful build for this revision.")
    print(f"Downloading First Contact {client.label} #{item['build']} · {revision[:12]}")
    # Some storage providers supply a direct signed URL. Others wrap it in a
    # Unity API download resource. Never forward API credentials to storage.
    link = item["links"]["download_primary"]
    href = link["href"]
    if link.get("redirect") or href.startswith("/"):
        # The last URL component can be a file token. Use the primary artifact's
        # filename from Unity, not the last segment of a signed or tokenized URL.
        base = f"{client.builds}/{item['build']}"
        artifacts = item["links"].get("artifacts") or client.get(base + "/artifacts?internalUrls=false")
        primary = [a for a in artifacts if a.get("primary") or a.get("key") == "primary"]
        if len(primary) != 1:
            raise Stop("Unity did not identify a unique primary archive.")
        files = primary[0].get("files") or []
        if len(files) > 1:
            files = [f for f in files if (f.get("filename") or "").lower().endswith(".zip")]
        if len(files) != 1:
            raise Stop("Expected one player ZIP in the primary artifact.")
        file = files[0]
        href = file.get("href") or ""
        print(f"Verified primary archive metadata · {int(file.get('size') or 0)} bytes")
        if file.get("redirect") or not href.startswith("https://"):
            filename = file["filename"]
            if not filename or "/" in filename or "\\" in filename or filename.startswith("."):
                raise Stop("Unexpected primary archive file name.")
            path = base + "/download/" + urllib.parse.quote(filename, safe="")
            with client.request(path) as response:
                if response.status != 303:
                    raise Stop("Expected Unity to issue a signed download URL.")
                href = json.load(response)
    with open_archive(client, href) as source, output.open("xb") as dest:
        try:
            while chunk := source.read(1024 * 1024):
                if dest.tell() + len(chunk) > 2 * 1024**3:
                    raise Stop("Player archive exceeded 2 GiB.")
                dest.write(chunk)
            dest.close()
            with zipfile.ZipFile(output) as archive:
                if client.target_id == WINDOWS:
                    verify_windows(archive, revision, client.scene)
                elif not any(Path(name).name == "index.html" for name in archive.namelist()):
                    raise Stop("Primary archive lacks a WebGL player.")
        except BaseException:
            dest.close()
            output.unlink(missing_ok=True)
            raise


def verify_windows(archive, revision, scene="first-contact"):
    # Inspect without executing or extracting anything from the Windows ZIP.
    files = {info.filename: info for info in archive.infolist() if info.file_size}
    stamps = [name for name in files if Path(name).name == "build-code-word.json"]
    if len(stamps) != 1 or files[stamps[0]].file_size > 2048:
        raise Stop("Missing Windows build stamp.")
    stamp = json.loads(archive.read(stamps[0]).decode("utf-8-sig"))
    if stamp.get("commit") != revision or not re.fullmatch("[A-Z]{3,12}", stamp.get("codeWord", "")):
        raise Stop("Windows player revision differs from the requested commit.")
    prefix = stamps[0][:-len("build-code-word.json")]
    players = [name for name in files if name.startswith(prefix) and name.lower().endswith(".exe")
               and "/" not in name[len(prefix):] and name[:-4] + "_Data/globalgamemanagers" in files]
    if len(players) != 1 or prefix + "UnityPlayer.dll" not in files:
        raise Stop("Missing Windows executable, player library or data folder.")
    assets = players[0][:-4] + "_Data/StreamingAssets/"
    if assets + "Story/motion.sda" not in files:
        raise Stop("Missing Windows chapter motion.")
    inventory = assets + "SpaceDragonCloudScenes.txt"
    if inventory in files:
        if (files[inventory].file_size > 256 or
                archive.read(inventory).decode("utf-8-sig").splitlines() !=
                ["FrontDoor", "FirstContact", "TownDrive", "Dogfight"]):
            raise Stop("Unexpected cloud scene inventory.")
        if assets + "Credits/AUDIO_CREDITS.md" not in files:
            raise Stop("Missing recorded flight credits.")
        scope = "title, chapter, Town Drive and Dogfight"
    elif scene != "first-contact":
        raise Stop("This older player only supports First Contact.")
    else:
        scope = "legacy chapter"
    print(f"Verified {stamp['codeWord']} · Unity Windows x64 · {revision[:12]} · {scope}")
    return players[0], stamp


def matching_web_revision(client, number):
    # The native reference must follow an actual successful build on the
    # integration branch. Never accept a free-form commit for a submission.
    if number < 1 or client.target_id != TARGET:
        raise Stop("Expected an existing WebGL build number.")
    web = client.get(f"{client.builds}/{number}")
    revision = web.get("lastBuiltRevision") or ""
    if (web.get("build") != number or web.get("buildtargetid") != TARGET or
            web.get("scmBranch") != BRANCH or web.get("buildStatus") != "success" or
            not SHA.fullmatch(revision) or web.get("requestedRevision") != revision):
        raise Stop("Expected a successful pinned WebGL export on build/together.")
    print(f"Matching WebGL #{number} · {revision[:12]}")
    return revision


def validate(revision, output):
    if not SHA.fullmatch(revision) or output.exists() or not output.parent.is_dir():
        raise Stop("Expected a full Git revision and a fresh archive path in an existing directory.")


def status_for(client, number, revision, *, existing=False):
    item = client.get(f"{client.builds}/{number}")
    if (item["build"] != number or item["buildtargetid"] != client.target_id
            or item["buildStatus"] not in ACTIVE | DONE):
        raise Stop("Unexpected build, branch, revision or status.")
    if existing:
        # Dashboard starts at a branch head can omit requestedRevision.
        # Download still requires an exact lastBuiltRevision match.
        if item["scmBranch"] not in (BRANCH, "build/unity-cloud"):
            raise Stop("Unexpected First Contact source branch.")
    else:
        queued = item["buildStatus"] in ("created", "queued", "assignedToBuilder", "sentToBuilder")
        for key, expected in (("scmBranch", BRANCH), ("requestedRevision", revision)):
            actual = item.get(key)
            if not actual and queued:
                continue
            if not actual:
                raise Stop("Build revision or branch not reported.")
            if actual != expected:
                raise Cancel("Unexpected build branch or requested revision.")
    return item


def fetch(client, revision, output, number):
    validate(revision, output)
    if number < 1:
        raise Stop("Expected a positive build number.")
    download(client, status_for(client, number, revision, existing=True), revision, output)


def build(client, revision, output):
    validate(revision, output)
    seconds = preflight(client, revision)
    deadline = time.monotonic() + seconds
    # Never retry a POST: a lost response does not prove Unity didn't enqueue it.
    with client.request(client.builds, "POST", {"commit": revision, "branch": BRANCH}) as response:
        if response.status != 202:
            raise Stop("Unexpected build response. Inspect the queue. Do not resubmit.")
        [created] = json.load(response)
    number = created["build"]
    if type(number) is not int or number < 1 or created.get("error"):
        raise Stop("No confirmed build number. Inspect the queue. Do not resubmit.")
    path = f"{client.builds}/{number}"
    previous = None
    try:
        while time.monotonic() < deadline:
            try:
                item = status_for(client, number, revision)
            except Retry as error:
                print(error, "Retrying status read.", flush=True)
                time.sleep(30)
                continue
            status = item["buildStatus"]
            if status != previous:
                print(f"First Contact {client.label} #{number} · {revision[:12]} · {status}", flush=True)
                previous = status
            if status in DONE:
                break
            time.sleep(15)
        else:
            raise Cancel("Wall-time limit reached.")
    except Cancel:
        print(f"Requesting cancellation of {client.label} #{number}.", flush=True)
        with client.request(path, "DELETE") as response:
            if response.status != 204:
                raise Stop("Cancellation not acknowledged.")
        raise
    print(f"Build {number} · {minutes(item)} minutes rounded up")
    remaining(client)
    if status == "failure":
        print("Do not rebuild in the cloud. Reproduce and fix on the Lenovo for the next milestone.")
        diagnostics(client, number)
    download(client, item, revision, output)


def interrupted(*_):
    raise Cancel("Interrupted.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    log = commands.add_parser("logs")
    log.add_argument("--number", type=int)
    log.add_argument("--windows", action="store_true")
    commands.add_parser("inspect")
    native = commands.add_parser("windows")
    native.add_argument("--web-number", type=int, required=True)
    native.add_argument("--output", type=Path, required=True)
    for command in ("build", "fetch", "film", "refilm"):
        run = commands.add_parser(command)
        run.add_argument("--revision", required=True)
        run.add_argument("--output", type=Path, required=True)
        if command in ("film", "refilm"):
            run.add_argument("--scene", choices=SCENES, default="first-contact")
        if command in ("fetch", "refilm"):
            run.add_argument("--number", type=int, required=True)
    args = parser.parse_args()
    client = Unity(os.environ)
    if args.command in ("film", "refilm"):
        client.select(WINDOWS)
        client.scene = args.scene
        print(f"Recording target · {args.scene}")
        if args.command == "film" and (os.environ.get("GITHUB_REF") != "refs/heads/" + BRANCH or
                                      args.revision != os.environ.get("GITHUB_SHA") or
                                      os.environ.get("GITHUB_RUN_ATTEMPT") != "1"):
            raise Stop("Film only submits the integration branch workflow commit once.")
    if args.command == "logs":
        if args.windows:
            if not args.number or args.number < 1:
                raise Stop("Expected a positive Windows build number.")
            client.select(WINDOWS)
        if args.number is None:
            logs(client)
        elif args.number > 0:
            diagnostics(client, args.number)
        else:
            raise Stop("Expected a positive build number.")
    elif args.command in ("fetch", "refilm"):
        fetch(client, args.revision, args.output, args.number)
    elif args.command == "inspect":
        failed = False
        for check in (target_ready, project_targets, remaining):
            try:
                if check is remaining:
                    remaining(client, report=True)
                else:
                    check(client)
            except Busy:
                print("A build is running. The displayed total excludes unfinished builds.")
            except Exception as error:
                failed = True
                print(check.__name__, error if isinstance(error, Stop) else "Unexpected API response.")
        # The native target is optional for WebGL. Check it without changing
        # either saved configuration or submitting a second build.
        try:
            client.select(WINDOWS)
            target_ready(client)
        except (Stop, KeyError, TypeError) as error:
            print("Windows x64 preflight ·", error if isinstance(error, Stop) else "Unexpected API response.")
        if failed:
            raise Stop("Preflight incomplete.")
    else:
        signal.signal(signal.SIGINT, interrupted)
        signal.signal(signal.SIGTERM, interrupted)
        if args.command == "windows":
            revision = matching_web_revision(client, args.web_number)
            client.select(WINDOWS)
        else:
            revision = args.revision
        build(client, revision, args.output)


if __name__ == "__main__":
    try:
        main()
    except Stop as error:
        sys.exit(str(error))
    except Exception:
        # Never surface headers, signed storage URLs, HTTP bodies or environment data.
        sys.exit("Unexpected Unity response or local I/O failure.")
