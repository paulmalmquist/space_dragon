"""Smoke-test the real desk benchmark on WARP. Only print fixed aggregate fields."""
import json
import math
from pathlib import Path
import subprocess
import sys
import tempfile
import time

from film import unpack
from uba import SHA, Stop


def measure(data):
    if data.get("result") == "FAIL":
        reason = data.get("failure", "")
        for name, prefix in (("focus or display mode", "Home review needs"),
                             ("desk placement", "The detailed home was missing"),
                             ("camera", "Home camera was not active"),
                             ("scene", "FirstContact "), ("warm-up", "The scene and its single reflection")):
            if reason.startswith(prefix):
                raise Stop(f"Desk benchmark failed the {name} check.")
        raise Stop("Desk benchmark reported a player failure.")
    state = data["snapshot"]
    metrics = state["performance"]
    if (not data["result"].startswith("PASS: home sample") or data["batchMode"] or
            data["targetFrameRate"] != -1 or data["vSyncCount"] != 0 or data["requestedRunSeconds"] != 60 or
            not state["ready"] or state["paused"] or state["podRewardCount"] or state["podOpened"] or
            not state["benchmarkMode"] or state["benchmarkShot"] != "home" or
            metrics["graphicsApi"] != "Direct3D11" or metrics["platform"] != "WindowsPlayer" or
            (metrics["screenWidth"], metrics["screenHeight"]) != (1366, 768)):
        raise Stop("Expected an isolated, uncapped 1366 x 768 Direct3D 11 home run.")
    intervals = data["homeIntervalsMs"]
    if (len(intervals) < 30 or len(intervals) != data["homeFrameCount"] or
            any(not math.isfinite(v) or v <= 0 for v in intervals) or
            not 60 <= data["observedRunSeconds"] or
            not math.isclose(sum(intervals), data["observedRunSeconds"] * 1000, abs_tol=.1)):
        raise Stop("Incomplete home interval series.")
    p95 = sorted(intervals)[math.ceil(len(intervals) * .95) - 1]
    if not math.isclose(p95, data["homeP95Ms"], abs_tol=.0001) or data["homeWithinBudget"] != (p95 < 16.7):
        raise Stop("The player and independent p95 estimates disagree.")
    return len(intervals), p95, sum(v > 33 for v in intervals)


def fit_player(game):
    """Fit just this process's borderless window on the disposable Windows runner.
    Unity can clamp an initial -screen-width to the desktop. Never change the
    desktop mode or relax the player's independent focus and resolution gate.
    """
    import ctypes as c
    from ctypes import wintypes as win

    user = c.windll.user32
    user.GetForegroundWindow.restype = win.HWND
    previous = None

    @c.WINFUNCTYPE(win.BOOL, win.HWND, win.LPARAM)
    def find(handle, _):
        nonlocal previous
        hwnd, pid = win.HWND(handle), win.DWORD()
        user.GetWindowThreadProcessId(hwnd, c.byref(pid))
        if pid.value != game.pid or not user.IsWindowVisible(hwnd):
            return True
        name = c.create_unicode_buffer(100)
        user.GetClassNameW(hwnd, name, len(name))
        rect = win.RECT()
        if name.value != "UnityWndClass" or not user.GetClientRect(hwnd, c.byref(rect)):
            return True
        size = (rect.right, rect.bottom)
        focused = user.GetForegroundWindow() == handle
        if previous != (size, focused):
            previous = (size, focused)
            print("Unity window", *size, "foreground", focused, flush=True)
        if size != (1366, 768):
            user.SetWindowPos(hwnd, None, 0, 0, 1366, 768, 0x4004)  # async, keep Z-order
        if not focused:
            user.SetForegroundWindow(hwnd)
        return False

    deadline = time.monotonic() + 240
    while game.poll() is None:
        if time.monotonic() >= deadline:
            game.kill()
            raise Stop("Desk benchmark timed out.")
        user.EnumWindows(find, 0)
        time.sleep(.25)


def check(revision):
    if not SHA.fullmatch(revision):
        raise Stop("Expected a full player revision.")
    with tempfile.TemporaryDirectory() as scratch:
        root = Path(scratch).resolve()
        player, stamp = unpack(Path("native.zip"), revision, root / "player")
        with subprocess.Popen([str(player), "-force-d3d11", "-force-driver-type-warp",
                                 "-screen-fullscreen", "0", "-screen-width", "1366", "-screen-height", "768",
                                 "-popupwindow", "-logFile", str(root / "player.log"), "-storyOff",
                                 "--space-dragon-benchmark", str(root), "--home-review"],
                                cwd=player.parent, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL) as result:
            fit_player(result)
        path = root / "native-home-measurements.json"
        if not path.is_file() or path.stat().st_size > 8 * 1024**2:
            raise Stop("Missing or oversized home report.")
        n, p95, slow = measure(json.loads(path.read_bytes()))
        if result.returncode:
            raise Stop("Home player exited unsuccessfully.")
        print(f"{stamp['codeWord']} {revision[:12]} · WARP reference only · 1366 x 768 · "
              f"{n} frames · p95 {p95:.2f} ms · {slow} over 33 ms")


if __name__ == "__main__":
    try:
        check(sys.argv[1])
    except Stop as error:
        sys.exit(str(error))
    except Exception:
        sys.exit("Home player did not complete a valid benchmark.")
