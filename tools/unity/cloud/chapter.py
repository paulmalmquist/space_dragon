"""Check The Hum and two cold restarts of the stamped Windows player."""
import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import re
import subprocess
from tempfile import TemporaryDirectory
from uuid import UUID

from film import unpack
from uba import SHA, Stop


PASSES = ["PASS 1", "PASS 2", "PASS 3"]
PREFIX = "[FrontDoor] "
ERROR = re.compile(r"\bFAIL\b|Exception\b|Shader error in|No Render Pipeline Asset|Fatal error", re.I)


# Only fixed messages originating in FrontDoorHost. A crash, an
# unexpected message or a path must never echo the contents of a log.
FAILURES = ("timeout", "storage", "chapter timing output", "unexpected cold start",
            "first return", "incorrect reward", "missing sunrise", "wrong scene checkpoint",
            "pause", "manual return", "title, pictures or save",
            "expected a disposable Windows run directory")


def failure_reason(log):
    if log.is_file() and log.stat().st_size <= 32 * 1024**2:
        lines = set(log.read_text(encoding="utf-8-sig", errors="replace").splitlines())
        for reason in FAILURES:
            if PREFIX + "FAIL " + reason in lines:
                return reason
    return "unknown player error"


def proof(log, step):
    """Only evidence from the built-in rehearsal may pass. Never print player log lines."""
    if not log.is_file() or log.stat().st_size > 32 * 1024**2:
        raise Stop(f"Launch {step} has no usable player log.")
    text = log.read_text(encoding="utf-8-sig", errors="replace")
    if ERROR.search(text):
        raise Stop(f"Launch {step} reported a player error.")
    markers = [line[len(PREFIX):] for line in text.splitlines()
               if line.startswith(PREFIX) and re.match(r"(BUILD|HUM|GOODNIGHT|PASS)\b", line[len(PREFIX):])]
    expected = [PASSES[step - 1]]
    if not markers or not markers[0].startswith("BUILD ") or markers[1:] != expected:
        raise Stop(f"Launch {step} is missing its ordered chapter or restart proof.")
    try:
        guid = UUID(markers[0][6:])
    except ValueError:
        raise Stop(f"Launch {step} has an invalid build ID.") from None
    if not guid.int:
        raise Stop(f"Launch {step} has no build ID.")
    return guid


def rehearse(player, root):
    # Keep the same isolated campaign between processes. The player refuses to
    # start pass 1 with an existing slot or passes 2 and 3 without that slot.
    saves = root / "saves"
    saves.mkdir()
    env = {key: value for key, value in os.environ.items() if key.upper() in {
        "SYSTEMROOT", "WINDIR", "PATH", "LOCALAPPDATA", "APPDATA", "USERPROFILE",
        "PROGRAMDATA", "PROGRAMFILES", "PROGRAMFILES(X86)", "TEMP", "TMP", "COMSPEC",
        "NUMBER_OF_PROCESSORS", "PROCESSOR_ARCHITECTURE"}}
    env["SD_FRONT_DOOR_OUTPUT"] = str(saves)
    build = None
    for step in (1, 2, 3):
        log = root / f"launch-{step}.log"
        cmd = [str(player), "-force-d3d11", "-force-driver-type-warp",
               "-screen-fullscreen", "0", "-screen-width", "512", "-screen-height", "288",
               "-popupwindow", "-humTiming", "-logFile", str(log), "-frontDoorRehearsal", str(step)]
        print(f"Starting Windows rehearsal {step} of 3", flush=True)
        try:
            result = subprocess.run(cmd, cwd=player.parent, env=env, timeout=1320 if step == 1 else 240,
                                    stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        except subprocess.TimeoutExpired:
            raise Stop(f"Launch {step} timed out.") from None
        if result.returncode:
            raise Stop(f"Launch {step} exited unsuccessfully ({failure_reason(log)}).")
        current = proof(log, step)
        if build is not None and current != build:
            raise Stop("The player build changed between launches.")
        build = current
        if not (saves / "disposable-rehearsal").is_dir():
            raise Stop(f"Launch {step} did not preserve the disposable campaign.")
        print(f"PASS {step}", flush=True)
    return build.hex


def check(archive, revision, output):
    if not SHA.fullmatch(revision) or output.exists():
        raise Stop("Expected a full revision and a fresh chapter report directory.")
    with TemporaryDirectory(prefix="sd-chapter-") as temporary:
        root = Path(temporary).resolve()
        player, stamp = unpack(archive, revision, root / "player")
        if not (player.parent / (player.stem + "_Data") / "StreamingAssets/SpaceDragonCloudScenes.txt").is_file():
            raise Stop("This player predates the shared title.")
        guid = rehearse(player, root)
        timing = None
        if (root / "saves/hum-frames.json").exists():
            # The first shared exports predate the meter. The same live run
            # checks all three launches regardless of meter availability.
            subprocess.run(["node", "tools/phase0/hum-timing.mjs", str(root), guid], check=True,
                           stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=60)
            timing = json.loads((root / "hum-timing.json").read_bytes())
            timing.pop("renderer", None)
            timing.pop("graphics", None)
            timing["result"] = "REFERENCE ONLY"
            timing["comparable"] = False
    # Explicitly select the only public fields. No logs, saves, paths or player binaries.
    report = dict(result="PASS", engine="Unity Windows", platform="WindowsPlayer",
                  build={key: stamp[key] for key in ("codeWord", "commit")},
                  madeAt=datetime.now(timezone.utc).isoformat(timespec="seconds").replace("+00:00", "Z"),
                  rendererRequested="Direct3D 11 WARP",
                  guid=guid, markers=PASSES, timing=timing)
    output.mkdir(parents=True, exist_ok=False)
    (output / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(f"{stamp['codeWord']} · Unity Windows · The Hum and both Day 2 restarts passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("revision")
    args = parser.parse_args()
    if os.name != "nt":
        parser.error("Run this rehearsal on Windows.")
    try:
        check(Path("native.zip"), args.revision, Path("artifacts/chapter"))
    except Stop as error:
        raise SystemExit(str(error)) from None
    except Exception:
        raise SystemExit("Unable to unpack, run or verify the Windows chapter.") from None
