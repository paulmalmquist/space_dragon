#!/usr/bin/env python3
"""Fetch the SD-198 real-looking asset slice from Poly Haven (CC0) into the Unity project.

The files land in a git-ignored folder, so the repository keeps only this script, the manifest
and the provenance record. Every file is checked against the MD5 that Poly Haven's API publishes.

    python tools/real-slice/fetch.py            # fetch what is missing
    python tools/real-slice/fetch.py --dry-run  # list files and total size only
"""
from __future__ import annotations

import argparse
import hashlib
import json
import sys
import time
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = Path(__file__).with_name("manifest.json")
API = "https://api.polyhaven.com"
AGENT = {"User-Agent": "space-dragon-asset-fetch/1.0"}
TEXTURE_MAPS = {"Diffuse": "diff", "nor_gl": "nor_gl", "arm": "arm"}


def get_json(url: str) -> dict:
    for attempt in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=60) as r:
                return json.load(r)
        except Exception:  # network hiccup: retry with backoff
            if attempt == 3:
                raise
            time.sleep(2 ** attempt)
    raise RuntimeError(url)


def md5(path: Path) -> str:
    h = hashlib.md5()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def download(url: str, dest: Path, expected: str) -> None:
    if dest.exists() and md5(dest) == expected:
        return
    dest.parent.mkdir(parents=True, exist_ok=True)
    tmp = dest.with_suffix(dest.suffix + ".part")
    for attempt in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=300) as r, tmp.open("wb") as f:
                while chunk := r.read(1 << 20):
                    f.write(chunk)
            if md5(tmp) != expected:
                raise IOError(f"checksum mismatch for {url}")
            tmp.replace(dest)
            return
        except Exception:
            if attempt == 3:
                raise
            time.sleep(2 ** attempt)


def plan(manifest: dict) -> list[tuple[str, str, Path, int, str]]:
    """(asset id, url, destination, size, md5) for every file."""
    out_root = ROOT / manifest["destination"]
    jobs: list[tuple[str, str, Path, int, str]] = []

    h = manifest["hdri"]
    f = get_json(f"{API}/files/{h['id']}")["hdri"][h["resolution"]]["hdr"]
    jobs.append((h["id"], f["url"], out_root / "Sky" / f"{h['id']}_{h['resolution']}.hdr", f["size"], f["md5"]))

    for t in manifest["textures"]:
        files = get_json(f"{API}/files/{t['id']}")
        for key, suffix in TEXTURE_MAPS.items():
            f = files[key][t["resolution"]]["jpg"]
            jobs.append((t["id"], f["url"], out_root / "Surfaces" / t["id"] / f"{t['id']}_{suffix}_{t['resolution']}.jpg", f["size"], f["md5"]))

    for m in manifest["models"]:
        g = get_json(f"{API}/files/{m['id']}")["gltf"][m["resolution"]]["gltf"]
        folder = out_root / "Models" / m["id"]
        jobs.append((m["id"], g["url"], folder / f"{m['id']}.gltf", g["size"], g["md5"]))
        for rel, inc in g.get("include", {}).items():
            jobs.append((m["id"], inc["url"], folder / rel, inc["size"], inc["md5"]))
    return jobs


def provenance(manifest: dict) -> dict:
    ids = [manifest["hdri"]["id"]] + [t["id"] for t in manifest["textures"]] + [m["id"] for m in manifest["models"]]
    assets = []
    for asset_id in ids:
        info = get_json(f"{API}/info/{asset_id}")
        assets.append({
            "id": asset_id,
            "url": f"https://polyhaven.com/a/{asset_id}",
            "name": info.get("name"),
            "authors": info.get("authors"),
            "polycount": info.get("polycount"),
        })
    return {
        "schemaVersion": 1,
        "provider": "Poly Haven",
        "credit": "Powered by Poly Haven",
        "license": manifest["license"],
        "licenseUrl": manifest["licenseUrl"],
        "retrieved": time.strftime("%Y-%m-%d"),
        "assets": assets,
    }


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--dry-run", action="store_true")
    args = ap.parse_args()
    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    jobs = plan(manifest)
    total = sum(j[3] for j in jobs)
    print(f"{len(jobs)} files, {total / 1048576:.1f} MB")
    if args.dry_run:
        for asset_id, _, dest, size, _ in jobs:
            print(f"  {size / 1048576:7.2f} MB  {dest.relative_to(ROOT)}")
        return 0
    for i, (asset_id, url, dest, size, digest) in enumerate(jobs, 1):
        download(url, dest, digest)
        print(f"[{i}/{len(jobs)}] {dest.relative_to(ROOT)}")
    record = provenance(manifest)
    out = ROOT / manifest["destination"] / "provenance.json"
    out.write_text(json.dumps(record, indent=2) + "\n", encoding="utf-8")
    (Path(__file__).with_name("provenance.json")).write_text(json.dumps(record, indent=2) + "\n", encoding="utf-8")
    print("provenance written")
    return 0


if __name__ == "__main__":
    sys.exit(main())
