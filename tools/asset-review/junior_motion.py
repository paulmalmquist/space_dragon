"""Create a second private walk study from the original offline Junior file."""
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from junior_arms import smooth_arms
from junior_glance import glance
from junior_swing import swing


def build(src, dest):
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    assert src.is_file() and src.name == dest.name == 'Junior.blend'
    assert src != dest and not dest.exists()
    bpy.ops.wm.open_mainfile(filepath=str(src), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    assert scene['review'].startswith('Junior courtyard study')
    assert scene.render.fps == 36 and (scene.frame_start, scene.frame_end) == (1, 186)
    assert 'viewport' not in scene and 'second_walk' not in scene
    scene.frame_set(1)
    smooth_arms(scene)
    glance(scene)
    # The acceleration of the tie must include the new head turns.
    swing(scene)
    scene.frame_set(1)
    scene['second_walk'] = 'Smoothed arms, eye-led glances, two blinks and loose ponytail motion'
    dest.parent.mkdir(parents=True, exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0
    assert not dest.exists()
    bpy.ops.wm.save_as_mainfile(filepath=str(dest), compress=True, relative_remap=True)


if __name__ == '__main__':
    build(*(Path(p).resolve() for p in sys.argv[sys.argv.index('--')+1:]))
