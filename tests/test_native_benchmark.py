"""Check Windows launcher wiring across the scene generators and runtime, without Unity."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
UNITY = ROOT / "unity/SpaceDragon/Assets/SpaceDragon"


def source(path):
    return (UNITY / path).read_text(encoding="utf-8")


class NativeBenchmarkTests(unittest.TestCase):
    def test_both_launcher_modes_bypass_the_campaign(self):
        script = (ROOT / "tools/unity/benchmark-windows.ps1").read_text(encoding="utf-8")
        benchmark = source("Runtime/FirstContactNativeBenchmark.cs")
        for flag in ("--space-dragon-benchmark", "--home-review"):
            self.assertIn(f"'{flag}'", script)
            self.assertIn(f'"{flag}"', benchmark)
        host = source("Runtime/FrontDoor/FrontDoorHost.cs")
        boot = host.split("static void Boot()", 1)[1].split("new GameObject", 1)[0]
        self.assertIn("if (FirstContactNativeBenchmark.Requested) return;", boot)
        contact = source("Runtime/FirstContactExperience.cs")
        self.assertIn("nativeBenchmarkRun ? new FirstContactCheckpoint() : storage.Load()", contact)
        self.assertRegex(contact, r"(?s)if \(!nativeBenchmarkRun\)\s*\{[^#]*StoryNight\.Begin\(")
        self.assertRegex(contact, r"(?s)bool SaveCheckpoint\(\)\s*\{[^;]*nativeBenchmarkRun[^;]*return true;")

    def test_only_the_title_build_needs_another_scene_before_measurement(self):
        benchmark = source("Runtime/FirstContactNativeBenchmark.cs")
        title = re.search(r'/([^/"]+)\.unity"', source("Editor/FrontDoor/FrontDoorProject.cs")).group(1)
        scene = re.search(r'/([^/"]+)\.unity"', source("Editor/FirstContactProject.cs")).group(1)
        self.assertIn(f'const string ContactScene = "{scene}"', benchmark)
        before_lookup = benchmark.split("FindFirstObjectByType<FirstContactExperience>()", 1)[0]
        route = before_lookup.split(f'if (SceneManager.GetActiveScene().name == "{title}")', 1)[1]
        self.assertIn("Application.CanStreamedLevelBeLoaded(ContactScene)", route)
        self.assertLess(route.index("DontDestroyOnLoad(gameObject)"),
                        route.index("LoadSceneAsync(ContactScene, LoadSceneMode.Single)"))
        self.assertIn("!load.isDone && Time.realtimeSinceStartupAsDouble < readyDeadline", route)
        self.assertIn("SceneManager.GetActiveScene().name != ContactScene", route)
