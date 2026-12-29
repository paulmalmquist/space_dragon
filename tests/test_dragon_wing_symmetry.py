"""SD-185: the dragon's wings (and the burners on their tips) stay mirror images. Needs the LFS model."""
import pathlib, subprocess, sys, unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
MODEL = ROOT / 'unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/dragon-oscar-v001.glb'


class DragonWingSymmetryTest(unittest.TestCase):
    def test_wing_mirror_fix_keeps_burners_symmetric(self):
        if not MODEL.exists() or MODEL.read_bytes()[:4] != b'glTF':
            self.skipTest('Oscar GLB is a git LFS pointer here; run git lfs pull to check it')
        try:
            import numpy  # noqa: F401
        except ImportError:
            self.skipTest('numpy not installed')
        run = subprocess.run([sys.executable, str(ROOT / 'tools/dragon_wing_symmetry/check.py'), str(MODEL)],
                             capture_output=True, text=True, cwd=ROOT)
        self.assertEqual(run.returncode, 0, run.stdout + run.stderr)


if __name__ == '__main__':
    unittest.main()
