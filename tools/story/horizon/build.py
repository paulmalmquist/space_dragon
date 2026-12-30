"""Recompile the four HORIZON Windows assemblies against a verified local SKYLINE player.

The original Unity export, licensed local scenery and voice launchers stay local.
The output is a fresh directory of managed assemblies, never a live player.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parents[2] / "unity/SpaceDragon/Assets/SpaceDragon"
SKYLINE = "43e00a8f8532a6ef82e7f09ea09bef637dc3a030e5779a1b61d0e7fb0770d3aa"
SOURCES = {
    "Traversal.Core": ("Traversal/Core", ["Campaign.Core"]),
    "Playground": ("Playground/Runtime", ["Family", "Traversal.Core"]),
    "Story": ("Runtime/Story", ["Family", "OfflineFilm"]),
    "Dogfight": ("Runtime/Dogfight", ["Family", "FirstContact", "NightShift", "OfflineFilm"]),
}


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("base", type=Path, help="Local Space Dragon SKYLINE folder")
    cli.add_argument("out", type=Path, help="New staging directory outside the player")
    cli.add_argument("--sdk", type=Path, default=Path(
        "C:/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor/Data/DotNetSdk"))
    args = cli.parse_args()
    root = args.base.resolve(strict=True)
    dest = args.out.resolve()
    sdk = args.sdk.resolve(strict=True)
    if dest.is_relative_to(root):
        cli.error("Choose a staging directory outside SKYLINE")
    manifest = root / "sha256.json"
    if digest(manifest) != SKYLINE:
        cli.error("Unexpected SKYLINE manifest")
    player = root / "Play/SpaceDragonStory_Data/Managed"
    for name, expected in json.loads(manifest.read_text(encoding="utf8")).items():
        if name.startswith(("Play/", "Voice/")) or name.endswith(".cmd"):
            if digest(root / name) != expected.lower():
                cli.error(f"Modified input {name}")
    dest.mkdir(parents=True, exist_ok=False)
    common = (HERE / "references.txt").read_text().splitlines()
    built = {}
    for name, (folder, refs) in SOURCES.items():
        dll = dest / f"SpaceDragon.{name}.dll"
        options = ["-target:library", "-langversion:9.0", "-optimize+", "-debug:portable",
                   "-nostdlib+", "-nologo", "-utf8output", "-RuntimeMetadataVersion:v4.0.30319",
                   "-nowarn:0169,0649,0282,1701,1702"]
        options.extend((HERE / "windows.rsp").read_text().splitlines())
        options.extend(f'-r:"{(player / ref).as_posix()}"' for ref in common)
        for ref in refs:
            base = dest if ref in SOURCES else player
            options.append(f'-r:"{base.as_posix()}/SpaceDragon.{ref}.dll"')
        if name == "Dogfight":
            setter = ASSETS / folder / "Resources/TripoHull/setter.bytes"
            options.append(f'-resource:"{setter.as_posix()}",Evenfall.Setter')
        options.append(f'-out:"{dll.as_posix()}"')
        files = sorted((ASSETS / folder).glob("*.cs"))
        if name == "Dogfight":
            # Partial class order controls generated method identities. Match
            # the order of the original player plus the two integration passes.
            last = ["FoldRuins.cs", "ShieldGlow.cs", "CabinHardware.cs"]
            files = [p for p in files if p.name not in last]
            files.extend(ASSETS / folder / filename for filename in last)
        if not files:
            cli.error(f"Missing source folder {folder} in this checkout")
        options.extend(f'"{path.as_posix()}"' for path in files)
        rsp = dll.with_suffix(".rsp")
        rsp.write_text(chr(10).join(options), encoding="utf8")
        subprocess.run([sdk / "dotnet.exe", sdk / "sdk/8.0.318/Roslyn/bincore/csc.dll",
                        "-noconfig", "@" + str(rsp)], cwd=dest, check=True)
        for path in (dll, dll.with_suffix(".pdb")):
            built[path.name] = digest(path)
        print(name, len(files), built[dll.name], flush=True)
    (dest / "managed.json").write_text(json.dumps(built, indent=2), encoding="utf8")


if __name__ == "__main__":
    main()
