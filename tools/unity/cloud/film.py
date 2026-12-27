"""Run a stamped player on Windows. Only the movie and a small receipt may leave the job."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import subprocess
import time
from zipfile import ZipFile

from uba import SCENES, verify_windows


def unpack(source, revision, output, scene="first-contact"):
    with ZipFile(source) as archive:
        executable, stamp = verify_windows(archive, revision, scene)
        if sum(i.file_size for i in archive.infolist()) > 6 * 1024**3:
            raise ValueError("Windows export too large")
        output.mkdir(parents=True, exist_ok=False)
        root = PurePosixPath(executable).parent
        for name in archive.namelist():
            path = PurePosixPath(name)
            if path.is_absolute() or ".." in path.parts or "\\" in name or ":" in name:
                raise ValueError("Unsafe player path")
            if name.endswith("/") or root not in path.parents:
                continue
            dest = output / path.relative_to(root)
            dest.parent.mkdir(parents=True, exist_ok=True)
            with archive.open(name) as src, dest.open("xb") as file:
                shutil.copyfileobj(src, file)
        return output / PurePosixPath(executable).name, stamp


def diagnostics(log):
    if not log.exists():
        print("Player did not create a log.")
        return
    # Never copy player logs or paths to the public job.
    for line in log.read_text(encoding="utf-8", errors="replace").splitlines():
        if re.fullmatch(r"Film (?:stopped at )?\d+ [A-Za-z0-9. -]{1,100}", line):
            print(line)
        elif found := re.match(r"^(\w{1,60}Exception):", line):
            print(found[1])
        elif found := re.search(r"\b(SpaceDragon\.[A-Za-z0-9_.<>+]{1,120}) \(", line):
            print(found[1])
        elif found := re.search(r"(Microsoft Basic Render Driver|Failed to initialize graphics|"
                                r"Failed to create D3D|Initialize engine version|Shader error|"
                                r"Could not load|Fatal error|Direct3D 11|out of memory)", line, re.I):
            print(found[1])


def record(executable, folder, scene, width, *, software=True):
    if width < 640 or width % 32:
        raise ValueError("Expected a 16:9 recording width divisible by 32")
    log = folder / "player.log"
    driver = ["-force-d3d11", "-force-driver-type-warp"] if software else []
    cmd = [str(executable), *driver, "-screen-fullscreen", "0",
           "-screen-width", str(width), "-screen-height", str(width * 9 // 16),
           "-popupwindow", "-logFile", str(log), "-offlineFilm", scene, "-filmOutput", str(folder)]
    started = last = time.monotonic()
    count = -1
    with subprocess.Popen(cmd, cwd=executable.parent) as game:
        try:
            while game.poll() is None:
                time.sleep(15)
                now = time.monotonic()
                captured = sum(1 for _ in (folder / "frames").glob("*.jpg"))
                if captured != count:
                    if count // 1200 != captured // 1200 and os.environ.get("GITHUB_ACTIONS"):
                        print(f"::notice title=Offline capture::{captured} frames after {int(now-started)} seconds")
                    count, last = captured, now
                    print(f"{count} frames in {int(now-started)} s", flush=True)
                if now - last > 300 or now - started > 265 * 60:
                    raise TimeoutError("Player stopped advancing or exceeded the capture limit")
        finally:
            if game.poll() is None:
                game.kill()
                game.wait()
            diagnostics(log)
        if game.returncode or not (folder / "take.json").is_file():
            raise ValueError(f"Incomplete player capture, exit {game.returncode}")


def encode(folder, scene, stamp):
    take = json.loads((folder / "take.json").read_text(encoding="utf-8-sig"))
    n, channels, rate = take["frames"], take["channels"], take["rate"]
    if (take["scene"] != scene or take["platform"] != "WindowsPlayer" or not 7200 <= n <= 10800
            or channels not in (1, 2) or not 22050 <= rate <= 96000):
        raise ValueError("Wrong scene, platform, duration or audio format")
    frames = folder / "frames"
    if sorted(p.name for p in frames.glob("*.jpg")) != [f"{i:06d}.jpg" for i in range(n)]:
        raise ValueError("Missing or extra render")
    audio = folder / "mix.f32le"
    if audio.stat().st_size != n * rate // 60 * channels * 4:
        raise ValueError("Expected exactly one game mix per picture")
    movie = folder / "movie.mp4"
    title = f"{stamp['codeWord']} · Unity Windows · {stamp['commit']} · {scene}"
    mux(frames, audio, rate, channels, movie, title)
    report = {k: take[k] for k in ("unityVersion", "scene", "platform", "width", "height", "frames", "markers")}
    report.update(result="PASS", engine="Unity Windows", fps=60,
                  madeAt=datetime.now(timezone.utc).isoformat(timespec="milliseconds").replace("+00:00", "Z"),
                  build={k: stamp[k] for k in ("commit", "codeWord")},
                  audio=dict(source=take["source"], sampleRate=48000, samples=n * 800, channels=2),
                  sha256={"movie.mp4": hashlib.sha256(movie.read_bytes()).hexdigest()})
    (folder / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(title, n, "frames", movie.stat().st_size, "bytes")


def mux(frames, audio, rate, channels, movie, title):
    # A frame sequence is the input clock. No wall-clock sampling, duplicated
    # pictures, interpolation, synthetic filler, time stretching or audio padding.
    subprocess.run([os.getenv("FFMPEG_PATH", "ffmpeg"), "-nostdin", "-v", "error", "-xerror", "-n",
                    "-framerate", "60", "-start_number", "0", "-i", str(frames / "%06d.jpg"),
                    "-f", "f32le", "-ar", str(rate), "-ac", str(channels), "-i", str(audio),
                    "-map", "0:v:0", "-map", "1:a:0", "-fps_mode", "passthrough",
                    # ReadPixels JPEG is full range. Convert the pixels as well
                    # as the flag, or the encoded stream can remain yuvj420p.
                    "-vf", "scale=in_range=full:out_range=tv,format=yuv420p", "-color_range", "tv",
                    "-c:v", "libx264", "-pix_fmt", "yuv420p", "-preset", "medium", "-crf", "17",
                    "-maxrate", "3700k", "-bufsize", "7400k", "-c:a", "aac", "-b:a", "160k",
                    "-af", "aresample=48000,alimiter=limit=0.95:level=false:latency=true",
                    "-ac", "2", "-movie_timescale", "48000", "-metadata", "title=" + title,
                    "-movflags", "+faststart", str(movie)], check=True)


def package(folder, revision, scene):
    if json.loads((folder / "report.json").read_bytes())["scene"] != scene:
        raise ValueError("Unexpected recording target")
    subprocess.run(["node", "tools/clip/clip.mjs", "verify-offline", str(folder), revision], check=True)
    # Small transfers work with the GitHub connector. Each part is an exact
    # byte range of the same verified MP4, reassembled before publishing.
    with (folder / "movie.mp4").open("rb") as source:
        for i in range(4):
            part = source.read(23 * 1024**2)
            if not part:
                break
            (folder / f"movie.part{i}").write_bytes(part)
        if source.read(1):
            raise ValueError("Movie exceeds transfer budget")


def film_player(executable, folder, revision, scene, width):
    """Use the same capture with an extracted player, including future scene targets."""
    stamp = json.loads((executable.parent / "build-code-word.json").read_text(encoding="utf-8-sig"))
    if (not re.fullmatch("[a-f0-9]{40}", revision) or stamp.get("commit") != revision or
            not re.fullmatch("[A-Z]{3,12}", stamp.get("codeWord", "")) or
            executable.suffix.lower() != ".exe" or not executable.is_file()):
        raise ValueError("Expected the stamped Windows player for the requested build")
    folder.mkdir(parents=True, exist_ok=False)
    record(executable, folder, scene, width, software=False)
    encode(folder, scene, stamp)
    subprocess.run(["node", "tools/clip/clip.mjs", "verify-offline", str(folder), revision], check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("operation", choices=["record", "encode", "package", "player"])
    parser.add_argument("revision")
    parser.add_argument("--width", type=int, default=960)
    parser.add_argument("--scene", choices=SCENES, default="first-contact")
    parser.add_argument("--player", type=Path)
    args = parser.parse_args()
    scene = args.scene
    folder = Path("artifacts/film").resolve()
    if args.operation == "player":
        if not args.player:
            parser.error("Specify the path to the extracted player using --player")
        film_player(args.player.resolve(), folder / (scene + "-" + args.revision[:12]), args.revision, scene, args.width)
    elif args.player:
        parser.error("Only player mode accepts --player")
    elif args.operation == "record":
        exe, stamp = unpack(Path("native.zip"), args.revision, folder / "player", scene)
        record(exe, folder, scene, args.width)
    elif args.operation == "encode":
        with ZipFile("native.zip") as archive:
            _, stamp = verify_windows(archive, args.revision, scene)
        encode(folder, scene, stamp)
    else:
        package(folder, args.revision, scene)
