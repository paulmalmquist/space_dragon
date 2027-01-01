"""Reproduce the four frozen, local Town Drive comparison crops.

Never changes the reviewed camera registration or silently replaces reference
pixels. SHA-matching existing crops are copied first. Reconstruction keeps full
frames only in memory; an encoder/version mismatch is
saved as a candidate and reported with a nonzero exit status.
"""
from __future__ import annotations

import argparse
import copy
from datetime import datetime, timezone
import hashlib
from io import BytesIO
import json
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

from PIL import Image, __version__ as pillow_version


REPO = Path(__file__).resolve().parents[2]
DEFAULT_CONFIG = REPO / "unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Art/v005/review-targets.json"
DEFAULT_OUTPUT = REPO / "artifacts/unity-town-drive-slice-v005/reference"
SOURCE_SHA256 = "e71ecd70c1c6591a607d1c99960a2e0a4aa3e3d79174fa16e6e69b1222e064b0"
# Independently recovered and byte-verified recipe: FFmpeg9.0.1 essentials
# (libavcodec63.1.101) and Pillow12.2.0. Other versions must pass the same hashes.


def sha(path: Path) -> str:
    value = hashlib.sha256()
    with path.open("rb") as handle:
        for block in iter(lambda: handle.read(1024 * 1024), b""):
            value.update(block)
    return value.hexdigest()


def write_json(path: Path, value: dict) -> None:
    path.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")


def path_for_manifest(path: Path) -> str:
    try:
        return path.relative_to(REPO).as_posix()
    except ValueError:
        return str(path)


def ignored_output(path: Path) -> None:
    """Within the repo, refuse a destination that could track reference media."""
    try:
        relative = (path / "reference-output-probe.jpg").relative_to(REPO)
    except ValueError:
        return
    check = subprocess.run(
        ["git", "check-ignore", "--quiet", "--no-index", relative.as_posix()],
        cwd=REPO, check=False,
    )
    if check.returncode != 0:
        raise ValueError("Reference output inside the repository must be Git-ignored: " + str(path))


def validate(config: dict) -> None:
    if config.get("registrationStatus") != "FROZEN" or len(config.get("targets", [])) != 4:
        raise ValueError("Expected exactly four independently frozen targets.")
    if config.get("source") != "IMG_5754.MOV" or config.get("sourcePixelSize") != [1080, 1920]:
        raise ValueError("The frozen recipe requires the original auto-rotated IMG_5754.MOV.")
    seen = set()
    for target in config["targets"]:
        identity = target["id"]
        if not re.fullmatch(r"[a-z0-9-]+", identity) or identity in seen:
            raise ValueError("Invalid or repeated target identity: " + identity)
        seen.add(identity)
        for field in ("cropSha256", "sourceFrameSha256"):
            if not re.fullmatch(r"[0-9a-f]{64}", target[field]):
                raise ValueError("Missing frozen SHA256 for " + identity + ":" + field)
        x, y, width, height = target["sourceCrop"]
        if not all(type(v) is int for v in (x, y, width, height)) or min(x, y) < 0 or min(width, height) <= 0:
            raise ValueError("Invalid crop rectangle for " + identity)
        if x + width > 1080 or y + height > 1920:
            raise ValueError("Crop exceeds auto-rotated source for " + identity)


def reusable_crop(target: dict, output: Path, reuse_roots: list[Path]) -> Path | None:
    original = Path(target["cropPath"])
    if not original.is_absolute():
        original = REPO / original
    candidates = [output / "targets" / (target["id"] + ".jpg"), original]
    for root in reuse_roots:
        candidates.extend((root / "targets" / (target["id"] + ".jpg"), root / (target["id"] + ".jpg")))
    for candidate in candidates:
        if candidate.is_file() and sha(candidate) == target["cropSha256"]:
            return candidate.resolve()
    return None


def reconstruct(target: dict, video: Path, crop: Path, ffmpeg: str) -> dict:
    # Recipe is pinned to the independent reviewer's original extraction. The
    # hash check, rather than assumed codec reproducibility, decides success.
    command = [ffmpeg, "-hide_banner", "-loglevel", "error", "-nostdin",
               "-ss", str(target["videoSeconds"]), "-i", str(video),
               "-frames:v", "1", "-q:v", "2", "-f", "image2pipe", "-vcodec", "mjpeg", "-"]
    frame_bytes = subprocess.run(command, stdout=subprocess.PIPE, check=True).stdout
    source_hash = hashlib.sha256(frame_bytes).hexdigest()
    with Image.open(BytesIO(frame_bytes)) as image:
        if image.size != (1080, 1920):
            raise ValueError("Decoded source rotation/dimensions differ: " + str(image.size))
        x, y, width, height = target["sourceCrop"]
        image.crop((x, y, x + width, y + height)).save(
            crop, format="JPEG", quality=95, optimize=False, subsampling=2, progressive=False)
    return {"sourceFrameSha256": source_hash,
            "sourceFrameMatchesFrozen": source_hash == target["sourceFrameSha256"],
            "command": command,
            "cropRecipe": "Pillow direct pixel crop; JPEG quality=95, optimize=False, subsampling=2, progressive=False; image.info preserved. No resize, grade, sharpening or generation."}


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--video", type=Path, required=True, help="Explicit local original IMG_5754.MOV; never uploaded.")
    parser.add_argument("--config", type=Path, default=DEFAULT_CONFIG)
    parser.add_argument("--output", type=Path, default=DEFAULT_OUTPUT)
    parser.add_argument("--reuse-reference", type=Path, action="append", default=[],
                        help="Copy exact frozen crops from this local reference directory before extracting; repeatable.")
    parser.add_argument("--ffmpeg", default="ffmpeg")
    args = parser.parse_args()
    video, config_path, output = args.video.resolve(), args.config.resolve(), args.output.resolve()
    config = json.loads(config_path.read_text(encoding="utf-8-sig"))
    validate(config)
    if not video.is_file():
        raise ValueError("Missing local source video: " + str(video))
    video_hash = sha(video)
    if video_hash != SOURCE_SHA256:
        raise ValueError("Source video SHA256 differs from the independently reviewed original: " + video_hash)
    ignored_output(output)
    (output / "targets").mkdir(parents=True, exist_ok=True)
    version = subprocess.run([args.ffmpeg, "-version"], capture_output=True, text=True, check=True).stdout.splitlines()[0]
    receipt = {"schemaVersion": 1, "result": "EXACT_FROZEN_CROPS", "createdUtc": datetime.now(timezone.utc).isoformat(),
               "source": str(video), "sourceSha256": video_hash, "config": str(config_path), "configSha256": sha(config_path),
               "ffmpeg": version, "pillow": pillow_version, "targets": [],
               "limits": "Camera registration remains estimated; original glass tint, blur and rain remain. No full frames or raw movie written to tracked files."}
    prepared = copy.deepcopy(config)
    failures = 0
    with tempfile.TemporaryDirectory(prefix="target-extraction-", dir=output) as scratch:
        for target, prepared_target in zip(config["targets"], prepared["targets"]):
            destination = output / "targets" / (target["id"] + ".jpg")
            reused = reusable_crop(target, output, [path.resolve() for path in args.reuse_reference])
            entry = {"id": target["id"], "seconds": target["videoSeconds"], "sourceCrop": target["sourceCrop"],
                     "expectedCropSha256": target["cropSha256"], "expectedSourceFrameSha256": target["sourceFrameSha256"]}
            if reused is not None:
                candidate = reused
                entry.update({"method": "COPIED_FROZEN_CROP", "reusedFrom": str(reused),
                              "sourceFrameCheck": "NOT REEXTRACTED; frozen crop bytes match."})
            else:
                candidate = Path(scratch) / (target["id"] + ".jpg")
                entry.update({"method": "RECONSTRUCTED", **reconstruct(target, video, candidate, args.ffmpeg)})
            actual_hash = sha(candidate)
            entry["actualCropSha256"] = actual_hash
            exact = actual_hash == target["cropSha256"] and entry.get("sourceFrameMatchesFrozen", True)
            if exact and destination.exists() and sha(destination) != target["cropSha256"]:
                # Existing pixels are never overwritten merely because their
                # filename resembles the target. Leave both versions reviewable.
                exact = False
                entry["destinationConflict"] = "Existing target bytes differ; left unchanged. Select a fresh --output directory."
            if exact:
                if candidate.resolve() != destination:
                    shutil.copyfile(candidate, destination)
                entry["result"] = "EXACT"
                prepared_target["cropPath"] = path_for_manifest(destination)
            else:
                failures += 1
                destination = output / "targets" / (target["id"] + ".candidate-" + actual_hash[:12] + ".jpg")
                if candidate.resolve() != destination:
                    shutil.copyfile(candidate, destination)
                entry["result"] = "VARIANCE_NOT_FROZEN"
                entry["variance"] = "Expected and actual hashes differ, or existing output conflicts. Encoder/library variance is possible but is not proven; do not replace the frozen comparison."
            entry["output"] = str(destination)
            receipt["targets"].append(entry)
    receipt_path = output / "target-preparation-receipt.json"
    if failures:
        receipt["result"] = "VARIANCE_NOT_FROZEN"
    else:
        prepared["preparationReceipt"] = path_for_manifest(receipt_path)
        write_json(output / "targets-prepared.json", prepared)
    write_json(receipt_path, receipt)
    print(json.dumps({"result": receipt["result"], "receipt": str(receipt_path), "targets": len(config["targets"]), "variances": failures}))
    return 2 if failures else 0


if __name__ == "__main__":
    raise SystemExit(main())
