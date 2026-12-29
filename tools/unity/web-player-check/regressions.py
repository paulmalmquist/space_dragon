"""Reproduce the three failed imports without modifying a checkout or launching Unity."""
import json
from pathlib import Path
import shutil
import subprocess
import tempfile

root = Path(__file__).resolve().parents[3]
project = root / "tools/unity/web-player-check"
unity = Path("unity/SpaceDragon")
runtime = unity / "Assets/SpaceDragon/Runtime"


def main():
    subprocess.run(["dotnet", "build", str(project), "--nologo"], cwd=root, check=True)
    with tempfile.TemporaryDirectory() as path:
        copy = Path(path)
        for pattern in ("Assets/**/*.cs", "Assets/**/*.asmdef", "Packages/manifest.json"):
            for src in (root / unity).glob(pattern):
                dest = copy / src.relative_to(root)
                dest.parent.mkdir(exist_ok=True, parents=True)
                shutil.copyfile(src, dest)
        for directory in ("dogfight-compile", "journey-compile", "playground-compile",
                          "buildstamp/compile", "story-compile", "contact-compile", "look-shapes"):
            folder = Path("tools/unity") / directory
            for src in (root / folder).rglob("*.cs"):
                if "obj" in src.parts:
                    continue
                dest = copy / src.relative_to(root)
                dest.parent.mkdir(exist_ok=True, parents=True)
                shutil.copyfile(src, dest)

        def check(*expected):
            run = subprocess.run(["dotnet", "run", "--no-build", "--project", str(project)],
                                 cwd=copy, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            if run.returncode != int(bool(expected)) or any(s not in run.stdout for s in expected):
                raise SystemExit(run.stdout or "Unexpected check result")
            print("PASS", ", ".join(expected) or "clean player")

        check()
        mirror = copy / runtime.parent / "TownDrive/Runtime/TownDriveRearView.cs"
        original = mirror.read_text()
        mirror.write_text(original.replace("#if UNITY_STANDALONE_WIN && !UNITY_EDITOR", "#if true"))
        check("TownDriveRearView.cs", "CS0103", "OfflineFilm")
        mirror.write_text(original)
        camera = copy / runtime / "Dogfight/ChaseCameraState.cs"
        original = camera.read_text()
        camera.write_text(original.replace('InternalsVisibleTo("SpaceDragon.Dogfight.Tests")',
                                           'InternalsVisibleTo("WrongAssembly")'))
        check("SmoothnessMeterTests.cs", "Follow")
        camera.write_text(original)
        story = copy / runtime / "Story/SpaceDragon.Story.asmdef"
        original = story.read_text()
        asm = json.loads(original)
        asm["defineConstraints"] = ["UNITY_EDITOR || UNITY_STANDALONE_WIN"]
        story.write_text(json.dumps(asm))
        check("WebGL requires the title, First Contact and The Hum")
        asm = json.loads(original)
        asm["references"] = ["Unity.InputSystem"]
        story.write_text(json.dumps(asm))
        check("StoryLook.cs", "CS0234", "CS0246")
        story.write_text(original)
        manifest = copy / unity / "Packages/manifest.json"
        original = manifest.read_text()
        data = json.loads(original)
        del data["dependencies"]["com.unity.modules.screencapture"]
        manifest.write_text(json.dumps(data))
        check("StoryShots.cs", "StoryStage.View.cs", "ScreenCapture")
        manifest.write_text(original)
        probe = copy / runtime / "AccidentalDesktopCode.cs"
        probe.write_text("using UnityEditor; class Probe { string[] args = System.Environment.GetCommandLineArgs(); }")
        check("AccidentalDesktopCode.cs", "UnityEditor", "GetCommandLineArgs")
        probe.write_text("#if UNITY_EDITOR\nusing UnityEditor;\n#endif\n#if UNITY_STANDALONE_WIN\n"
                         "class Probe { string[] args = System.Environment.GetCommandLineArgs(); }\n#endif\n")
        check()


if __name__ == "__main__":
    main()
