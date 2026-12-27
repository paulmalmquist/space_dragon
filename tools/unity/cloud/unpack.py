"""Extract only the verified WebGL player into an empty local build directory."""
import json
from pathlib import Path, PurePosixPath
import re
import shutil
import sys
from zipfile import ZipFile


def unpack(source, revision, output):
    if not re.fullmatch(r"[0-9a-f]{40}", revision):
        raise ValueError("Expected the full commit used for the build")
    with ZipFile(source) as archive:
        names = archive.namelist()
        if len(set(names)) != len(names) or sum(i.file_size for i in archive.infolist()) > 4 * 1024**3:
            raise ValueError("Duplicate entries or too large an export")
        roots = [n[:-len("index.html")] for n in names if PurePosixPath(n).name == "index.html"
                 and n[:-len("index.html")] + "build-code-word.json" in names]
        if len(roots) != 1:
            raise ValueError("Expected one WebGL index with a player build stamp")
        prefix = roots[0]
        stamp = json.loads(archive.read(prefix + "build-code-word.json").decode("utf-8-sig"))
        if stamp["commit"] != revision or not re.fullmatch("[A-Z]{3,12}", stamp["codeWord"]):
            raise ValueError("WebGL build code word or revision is missing or incorrect")
        player = [name for name in names if name.startswith(prefix) and not name.endswith("/")]
        if not any(name.startswith(prefix + "Build/") and ".wasm" in name for name in player):
            raise ValueError("Missing WebAssembly player")
        output.mkdir(parents=True, exist_ok=False)
        for name in player:
            path = PurePosixPath(name[len(prefix):])
            if path.is_absolute() or ".." in path.parts or "\\" in name or ":" in name:
                raise ValueError("Invalid path in export")
            dest = output / path
            dest.parent.mkdir(parents=True, exist_ok=True)
            with archive.open(name) as src, dest.open("xb") as file:
                shutil.copyfileobj(src, file)
        print(f"{stamp['codeWord']} · Unity WebGL · {revision[:12]} · {len(player)} player files")


if __name__ == "__main__":
    unpack(sys.argv[1], sys.argv[2], Path("unity/SpaceDragon/Builds/Web"))
