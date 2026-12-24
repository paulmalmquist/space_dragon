"""Fetch one Poly Haven asset at 1k, with its license facts beside it.

    python fetch.py poly_wool_herringbone texture out/
    python fetch.py sofa_02 model out/

Poly Haven's assets are CC0. Its API asks every program to say who it is, so keep the User-Agent.
"""
import hashlib
import json
import pathlib
import sys
import urllib.request

AGENT = {"User-Agent": "SpaceDragonFamilyGame/asset-trial (non-commercial)"}


def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=60).read()


def main(asset, kind, out):
    folder = pathlib.Path(out) / asset
    info = json.loads(get(f"https://api.polyhaven.com/info/{asset}"))
    files = json.loads(get(f"https://api.polyhaven.com/files/{asset}"))
    record = {"id": asset, "name": info["name"], "authors": info["authors"], "license": "CC0-1.0",
              "page": f"https://polyhaven.com/a/{asset}", "files": []}
    if kind == "model":
        model = files["gltf"]["1k"]["gltf"]
        wanted = {f"{asset}.gltf": model, **model["include"]}
    else:
        wanted = {f"{name}.jpg": files[name]["1k"]["jpg"] for name in ("Diffuse", "nor_gl", "Rough", "AO") if name in files}
    for name, item in wanted.items():
        data = get(item["url"])
        if hashlib.md5(data).hexdigest() != item["md5"]:
            raise SystemExit(f"Damaged download: {name}")
        target = folder / name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        record["files"].append({"path": name, "bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()})
    (folder / "license.json").write_text(json.dumps(record, indent=1) + "\n", encoding="utf-8")
    print(asset, "by", ", ".join(record["authors"]), "·", sum(f["bytes"] for f in record["files"]) // 1024, "KB · CC0")


if __name__ == "__main__":
    main(*sys.argv[1:4])
