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
import tempfile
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


def record(executable, folder, scene, width, *, software=True, game_mix=False, comparison=None):
    if width < 640 or width % 32:
        raise ValueError("Expected a 16:9 recording width divisible by 32")
    log = folder / "player.log"
    driver = ["-force-d3d11", "-force-driver-type-warp"] if software else []
    cmd = [str(executable), *driver, "-screen-fullscreen", "0",
           "-screen-width", str(width), "-screen-height", str(width * 9 // 16),
           "-popupwindow", "-logFile", str(log), "-offlineFilm", scene, "-filmOutput", str(folder)]
    if comparison is not None:
        options = {("first-contact", "hands"): ["-storyOldMotion", "hands"],
                   ("first-contact", "contact"): ["-storyOldMotion", "touch,heels", "-storyOldShots", "heads"],
                   ("first-contact", "story-looks"): ["-storyNewLooks", "all"],
                   ("town-drive", "street"): ["-oldStreetProps"],
                   ("town-drive", "houses-cars"): ["-oldHouses", "-oldCars"]}
        if software or (scene, comparison) not in options:
            raise ValueError("Expected the matching local Windows comparison")
        cmd.extend(options[scene, comparison])
    if game_mix:
        if scene not in ("town-drive", "dogfight"):
            raise ValueError("The chapter already renders its own sound")
        cmd.append("-filmGameMix")
    started = last = time.monotonic()
    count = -1
    step = folder / "step.txt"
    last_step = None
    with subprocess.Popen(cmd, cwd=executable.parent) as game:
        try:
            while game.poll() is None:
                time.sleep(15)
                now = time.monotonic()
                if shutil.disk_usage(folder).free < 1024**3:
                    raise OSError("Less than 1 GiB free for recording and encoding")
                # Unity keeps simulating during road cuts and scene loads. On
                # software rendering these can take more than five minutes.
                if step.is_file() and (progress := step.stat().st_mtime_ns) != last_step:
                    last, last_step = now, progress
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
        if game_mix and json.loads((folder / "take.json").read_bytes()).get("source") != "Unity GameVoices":
            raise ValueError("Player did not record its game voices")


# Seconds to keep on either side of actual gameplay events. Preserve the
# uninterrupted scan and take a pass through every ring at original speed.
CHAPTER_WINDOWS = {
    "title": (0, 3), "opening-room": (0, 17), "tower-built": (1, 2), "pod-arrived": (3, 3),
    "yard": (3, 2), "suit-paul": (7, 2), "suit-maria": (5, 3), "suit-luke": (6, 3),
    "suit-luna": (7, 2), "pod-open": (3, 2), "suit-lyla": (5, 3),
    "scan-tail": (3, 2), "scan-wing": (1, 2), "scan-legs": (1, 2),
    "map-revealed": (2, 2), "map-complete": (1, 3), "takeoff": (4, 6),
    **{f"ring-{i}": (2, 2) for i in range(1, 8)},
    "landed": (4, 3), "town-selected": (3, 2), "goodnight": (5, 3),
    "next-chapter": (9, 4), "day-2": (0, 3),
}


def chapter_cut(take):
    """Map every marker to a frame in the final film. Never synthesize or stretch time."""
    total = take["frames"]
    marks = take["markers"]
    if (take["source"] != "Unity StoryVoice" or take["rate"] != 48000 or take["channels"] != 2 or
            [m["name"] for m in marks] != list(CHAPTER_WINDOWS) or marks[0]["frame"] != 0):
        raise ValueError("Expected The Hum from title through Day 2 with the chapter mix")
    spans = []
    previous = 0
    for marker in marks:
        frame = marker["frame"]
        if type(frame) is not int or not previous <= frame < total:
            raise ValueError("Invalid chapter marker frame")
        previous = frame
        before, after = CHAPTER_WINDOWS[marker["name"]]
        start, stop = max(0, frame - 60 * before), min(total, frame + 60 * after)
        # The next window can extend back before the previous one started.
        while spans and start <= spans[-1][1]:
            a, b = spans.pop()
            start, stop = min(start, a), max(stop, b)
        spans.append((start, stop))

    length = 0
    for start, stop in spans:
        for marker in marks:
            if start <= marker["frame"] < stop:
                marker["frame"] += length - start
        length += stop - start
    if not 7200 <= length <= 10800:
        raise ValueError("Chapter cut outside two to three minutes")
    take["frames"] = length
    return spans


def encode(folder, scene, stamp):
    take = json.loads((folder / "take.json").read_text(encoding="utf-8-sig"))
    n, channels, rate = take["frames"], take["channels"], take["rate"]
    chapter = scene == "first-contact" and (take.get("markers") or [{}])[0].get("name") == "title"
    if (take["scene"] != scene or take["platform"] != "WindowsPlayer" or not 7200 <= n <= (25200 if chapter else 10800)
            or channels not in (1, 2) or not 22050 <= rate <= 96000):
        raise ValueError("Wrong scene, platform, duration or audio format")
    # Validate the fixed-step PCM before FFmpeg can resample or upmix it.
    if take.get("source") == "Unity GameVoices" and (
            scene not in ("town-drive", "dogfight") or rate != 48000 or channels != 2):
        raise ValueError("Unity GameVoices requires Town Drive or Dogfight and stereo 48 kHz PCM")
    frames = folder / "frames"
    if sorted(p.name for p in frames.glob("*.jpg")) != [f"{i:06d}.jpg" for i in range(n)]:
        raise ValueError("Missing or extra render")
    audio = folder / "mix.f32le"
    if audio.stat().st_size != n * rate // 60 * channels * 4:
        raise ValueError("Expected exactly one game mix per picture")
    movie = folder / "movie.mp4"
    spans = chapter_cut(take) if chapter else []
    n = take["frames"]
    label = "The Hum to Day 2" if chapter else scene
    title = f"{stamp['codeWord']} · Unity Windows · {stamp['commit']} · {label}"
    mux(frames, audio, rate, channels, movie, title, spans)
    report = {k: take[k] for k in ("unityVersion", "scene", "platform", "width", "height", "frames", "markers")}
    report.update(result="PASS", engine="Unity Windows", fps=60,
                  madeAt=datetime.now(timezone.utc).isoformat(timespec="milliseconds").replace("+00:00", "Z"),
                  build={k: stamp[k] for k in ("commit", "codeWord")},
                  audio=dict(source=take["source"], sampleRate=48000, samples=n * 800, channels=2),
                  sha256={"movie.mp4": hashlib.sha256(movie.read_bytes()).hexdigest()})
    (folder / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(title, n, "frames", movie.stat().st_size, "bytes")


def mux(frames, audio, rate, channels, movie, title, spans=()):
    if spans:
        # Keep the raw sequence untouched. Hard links share its bytes on the
        # same volume. Seek the exact 800 stereo float pairs per retained frame.
        with tempfile.TemporaryDirectory(dir=frames.parent) as temp:
            selected = Path(temp)
            soundtrack = selected / "mix.f32le"
            frame = 0
            with audio.open("rb") as src, soundtrack.open("xb") as dest:
                for a, b in spans:
                    src.seek(a * 800 * 2 * 4)
                    dest.write(src.read((b - a) * 800 * 2 * 4))
                    for index in range(a, b):
                        os.link(frames / f"{index:06d}.jpg", selected / f"{frame:06d}.jpg")
                        frame += 1
            return mux(selected, soundtrack, rate, channels, movie, title)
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
    parser.add_argument("--game-mix", action="store_true",
                        help="Record actual game voices on a Windows runner without an audio device")
    args = parser.parse_args()
    if args.game_mix and args.operation != "record":
        parser.error("Only record accepts --game-mix")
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
        record(exe, folder, scene, args.width, game_mix=args.game_mix)
    elif args.operation == "encode":
        with ZipFile("native.zip") as archive:
            _, stamp = verify_windows(archive, args.revision, scene)
        encode(folder, scene, stamp)
    else:
        package(folder, args.revision, scene)
