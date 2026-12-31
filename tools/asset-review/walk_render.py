"""Offline private walk review. The source has baked keys, no importer needed."""
from pathlib import Path
import sys
from time import perf_counter
import bpy

src,folder,frames = [Path(p).resolve() for p in sys.argv[sys.argv.index('--')+1:]]
assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False,use_scripts=False)
scene = bpy.context.scene
assert scene['review'].startswith('Generic Ty in courtyard') and scene.frame_end==155
assert scene.render.fps==30 and scene.render.engine=='CYCLES'
for im in bpy.data.images:
    if im.source=='FILE' and not im.packed_file:
        assert Path(bpy.path.abspath(im.filepath)).is_file(),im.name
folder.mkdir(parents=True,exist_ok=True)
frames.mkdir(parents=True,exist_ok=True)
dest = folder/'Stride.blend'
scene.frame_set(1)
if dest!=src:
    assert not dest.exists() and not list(frames.glob('*.png'))
    bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True,relative_remap=True)
scene.render.use_persistent_data=True
scene.render.image_settings.file_format='PNG'
scene.render.image_settings.color_mode='RGB'
start = perf_counter()
for j in range(1,scene.frame_end+1):
    file = frames/f'{j:04d}.png'
    if file.exists():
        continue
    scene.frame_set(j)
    scene.render.filepath=str(file)
    bpy.ops.render.render(write_still=True)
    if j%5==0 or j==1:
        print('FRAME',j,round(perf_counter()-start,2),flush=True)
