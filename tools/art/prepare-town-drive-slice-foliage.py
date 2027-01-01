"""Prepare two small distant tree-line cards from locally supplied drive footage.

This is deterministic local image processing, not a model/generator upload.
The source movies and extracted frames remain in ignored local storage. Only the
masked, composited foliage derivatives and their provenance enter Unity Assets.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import subprocess
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, __version__ as pillow_version

REPO = Path(__file__).resolve().parents[2]
OUTPUT = REPO / "unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Art/v005/Enclosure"
SOURCE_SHA = "e71ecd70c1c6591a607d1c99960a2e0a4aa3e3d79174fa16e6e69b1222e064b0"

# Every placement and crop is deliberately authored; there is no scatter/random
# seed. Crop rectangles use the auto-rotated1080x1920 source image coordinates.
RECIPES = [
    {
        "id": "broadleaf-line-a", "seconds": 14.5,
        "crops": [[18, 20, 410, 650], [330, 30, 765, 660]],
        "placements": [
            {"crop": 0, "box": [-30, 104, 400, 520], "mirror": False},
            {"crop": 1, "box": [240, 30, 730, 536], "mirror": False},
            {"crop": 0, "box": [637, 102, 1050, 524], "mirror": True},
        ],
    },
    {
        "id": "broadleaf-line-b", "seconds": 14.5,
        "crops": [[5, 42, 370, 630], [245, 35, 755, 675]],
        "placements": [
            {"crop": 1, "box": [-45, 115, 470, 558], "mirror": False},
            {"crop": 0, "box": [236, 38, 620, 535], "mirror": True},
            {"crop": 1, "box": [548, 75, 1060, 530], "mirror": True},
        ],
    },
]


def sha(path: Path) -> str:
    value = hashlib.sha256()
    with path.open("rb") as handle:
        for block in iter(lambda: handle.read(1024 * 1024), b""):
            value.update(block)
    return value.hexdigest()


def smooth(value: np.ndarray) -> np.ndarray:
    value = np.clip(value, 0, 1)
    return value * value * (3 - 2 * value)


def masked_crown(frame: Image.Image, bounds: list[int]) -> Image.Image:
    crop = frame.crop(bounds).convert("RGB")
    rgb = np.asarray(crop, dtype=np.float32)
    # A three-pixel median only replaces local bright outliers, reducing small
    # wet-glass highlights without smoothing all leaf edges. Larger optical
    # glare/softness is deliberately not claimed to be reconstructable.
    median = np.asarray(crop.filter(ImageFilter.MedianFilter(3)), dtype=np.float32)
    highlight = (rgb.mean(2) - median.mean(2)) > 18
    rgb[highlight] = median[highlight]
    maximum = rgb.max(2)
    alpha = 1 - smooth((maximum - 145) / 58)
    blue_sky = smooth((rgb[:, :, 2] - rgb[:, :, 0] - 5) / 22)
    blue_sky *= smooth((rgb[:, :, 2] - rgb[:, :, 1] - 1) / 16)
    alpha *= 1 - blue_sky
    height, width = alpha.shape
    x = np.linspace(-1, 1, width)[None, :]
    y = np.linspace(0, 1, height)[:, None]
    # A broad rounded crown envelope trims frame-edge truncation. Its little
    # outline notches are deterministic; photographic alpha supplies fine edges.
    top = (.09 + .32 * x * x + .012 * np.sin(x * 17)
           + .006 * np.sin(x * 47 + .4) + .003 * np.sin(x * 91 + .8))
    envelope = smooth((y - top) / .012)
    envelope *= smooth((1.04 - np.abs(x)) / .13)
    envelope *= 1 - smooth((y - .88) / .12)
    # Conservatively cap pale mixed-edge brightness without subtractive
    # unpremultiplication: the latter made black compression-shaped specks.
    edge_scale = np.minimum(1, 148 / np.maximum(rgb.max(2), 1))
    rgb *= edge_scale[:, :, None]
    alpha *= envelope
    foliage = (rgb[:, :, 1] > rgb[:, :, 0] + 1) & (rgb[:, :, 1] < 170)
    # Mild correction of the green/cyan window cast: foliage gains a little
    # warmth; neutral bark stays neutral. This is a visual correction, not an
    # estimated physical camera response or recovered true reflectance.
    rgb[foliage, 0] *= 1.02
    rgb[foliage, 1] *= 1.035
    rgb[foliage, 2] *= .94
    rgba = np.dstack([np.clip(rgb, 0, 255), np.clip(alpha * 255, 0, 255)]).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def build(recipe: dict, frame: Image.Image) -> Image.Image:
    crowns = [masked_crown(frame, bounds) for bounds in recipe["crops"]]
    output = Image.new("RGBA", (1024, 512), (80, 91, 78, 0))
    for placement in recipe["placements"]:
        crown = crowns[placement["crop"]]
        if placement["mirror"]:
            crown = crown.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        left, top, right, bottom = placement["box"]
        crown = crown.resize((right-left, bottom-top), Image.Resampling.LANCZOS)
        output.alpha_composite(crown, (left, top))
    # Preserve a thin transparent gutter to make clamped texture edges safe.
    data = np.asarray(output).copy()
    data[:2, :, 3] = data[-2:, :, 3] = 0
    data[:, :2, 3] = data[:, -2:, 3] = 0
    return Image.fromarray(data, "RGBA")


def preview(files: list[Path], target: Path, cutout: bool = False) -> None:
    board = Image.new("RGB", (1024, 1104), "#c5cdd1")
    draw = ImageDraw.Draw(board)
    for index, path in enumerate(files):
        top = index * 552
        draw.rectangle((0, top, 1024, top+40), fill="#253137")
        label = "alpha cutout 0.42 over neutral sky" if cutout else "actual RGBA derivative over neutral sky"
        draw.text((16, top+13), path.name + " | " + label, fill="white")
        picture = Image.open(path).convert("RGBA")
        if cutout:
            picture.putalpha(picture.getchannel("A").point(lambda value: 255 if value >= 107 else 0))
        board.paste(picture, (0, top+40), picture)
    target.parent.mkdir(parents=True, exist_ok=True)
    board.save(target, quality=92)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--video", type=Path, default=REPO / "assets/reference/videos/IMG_5754.MOV")
    parser.add_argument("--cache-dir", type=Path, default=REPO / "artifacts/unity-town-drive-slice-v005/foliage-source")
    parser.add_argument("--output", type=Path, default=OUTPUT)
    parser.add_argument("--verify", action="store_true")
    args = parser.parse_args()
    receipt = args.output / "provenance.json"
    if args.verify:
        data = json.loads(receipt.read_text(encoding="utf-8"))
        assert data["sourceVideoSha256"] == SOURCE_SHA
        assert data["recipeSha256"] == sha(Path(__file__))
        for item in data["assets"]:
            path = args.output / item["file"]
            assert sha(path) == item["sha256"]
            assert path.stat().st_size == item["bytes"]
            image = Image.open(path)
            assert image.mode == "RGBA" and image.size == (1024, 512)
            alpha = np.asarray(image)[:, :, 3]
            assert np.count_nonzero(alpha == 0) > alpha.size * .20
            assert not alpha[0].any() and not alpha[-1].any()
            assert not alpha[:, 0].any() and not alpha[:, -1].any()
        print("PASS: two local 1024x512 RGBA foliage derivatives, source/recipe hashes and transparent borders.")
        return
    assert sha(args.video) == SOURCE_SHA, "Wrong source movie; do not silently change recorded footage."
    args.cache_dir.mkdir(parents=True, exist_ok=True)
    args.output.mkdir(parents=True, exist_ok=True)
    ffmpeg_version = subprocess.check_output(["ffmpeg", "-version"], text=True).splitlines()[0]
    assets, sources, files = [], [], []
    for recipe in RECIPES:
        frame_path = args.cache_dir / f"IMG_5754-{recipe['seconds']:.1f}s.png"
        command = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-ss", str(recipe["seconds"]), "-i", str(args.video), "-frames:v", "1", str(frame_path)]
        subprocess.run(command, check=True)
        frame = Image.open(frame_path).convert("RGB")
        assert frame.size == (1080, 1920)
        image = build(recipe, frame)
        output = args.output / (recipe["id"] + ".png")
        image.save(output, optimize=True)
        files.append(output)
        alpha = np.asarray(image)[:, :, 3]
        sources.append({"videoSeconds": recipe["seconds"], "sourceFrameSha256": sha(frame_path), "sourceFrameStored": "ignored cache only", "sourcePixelSize": [1080,1920], "cropsXYXY": recipe["crops"], "compositePlacements": recipe["placements"]})
        assets.append({"id": recipe["id"], "file": output.name, "size": [1024,512], "mode": "RGBA", "bytes": output.stat().st_size, "sha256": sha(output), "transparentPixelsFraction": float(np.mean(alpha == 0)), "opaqueAtHalfCutoffFraction": float(np.mean(alpha >= 128))})
    record = {"schemaVersion":1, "assetId":"town-drive-slice-v005-enclosure-cards", "sourceVideo":"assets/reference/videos/IMG_5754.MOV", "sourceVideoSha256":SOURCE_SHA, "authority":"Owner SD-052 and SD-088 explicitly permit local footage-derived game textures.", "recipe":"tools/art/prepare-town-drive-slice-foliage.py", "recipeSha256":sha(Path(__file__)), "ffmpeg":ffmpeg_version, "sources":sources, "assets":assets, "processing":["Local auto-rotated frame extraction at 14.5 seconds; the inspected 14.0-second candidate was rejected for motion blur.", "Only upper crown crops are used, excluding all visible vehicles, plates, people, signs, houses and cabin.", "Selective 3px median of small bright outliers; luminance/blue-sky alpha key and conservative edge-brightness cap; deterministic rounded crown envelope to avoid frame-edge rectangles.", "Mild foliage-only warmth correction, authored non-random crown positions/mirroring, Lanczos reduction and 2px transparent border."], "limits":["Far-distance card artwork only: use behind 3D planting, not as nearby trees or a surveyed panorama.", "Source blur, some wet-glass softness and baked lighting remain; no claim of recovered sharp detail or physical albedo.", "Crown outlines/composition are edited derivatives, not a literal seamless captured panorama.", "Prefer clamped alpha-cutout at 0.42, no cast shadows, fog-aware unlit shading or restrained ambient-lit shading; photographic pixels already carry lighting."], "publication":"Only these masked foliage derivatives/provenance are tracked. Raw movies, full frames and preview board remain ignored. No external upload/generator used."}
    record["pillow"] = pillow_version
    record["numpy"] = np.__version__
    receipt.write_text(json.dumps(record, indent=2)+"\n", encoding="utf-8")
    preview(files, args.cache_dir / "foliage-preview.jpg")
    preview(files, args.cache_dir / "foliage-cutout-preview.jpg", cutout=True)
    print(json.dumps({"assets":assets,"preview":str(args.cache_dir/'foliage-preview.jpg')},indent=2))


if __name__ == "__main__":
    main()
