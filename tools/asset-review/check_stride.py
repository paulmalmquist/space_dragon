"""Compare the first court study and the captured walk on the same rig."""
from pathlib import Path
import sys
import json
import hashlib
from time import perf_counter
from math import degrees

import bpy
import numpy as np

sys.path.insert(0,str(Path(__file__).resolve().parent))
from walk_studio import soles


def measure(file):
    bpy.ops.wm.open_mainfile(filepath=str(file.resolve()),load_ui=False,use_scripts=False)
    scene = bpy.context.scene
    rig = scene.objects['Ty for Genesis 9']
    assert len(rig.pose.bones)==236
    for image in bpy.data.images:
        if image.source=='FILE' and not image.packed_file:
            assert Path(bpy.path.abspath(image.filepath)).is_file(), image.name
    feet = []
    for name in ('Sneaker.L','Sneaker.R'):
        ob = scene.objects[name]
        group = ob.vertex_groups['Outsole'].index
        feet.append([v.index for v in ob.data.vertices if any(g.group==group for g in v.groups)])
    assert all(len(ids)==54 for ids in feet)
    lowest, knee, root, swing, displacement = [],[],[],[],[]
    fps = scene.render.fps/scene.render.fps_base
    start = perf_counter()
    for f in range(1,scene.frame_end+1):
        scene.frame_set(f)
        shoe = soles(scene)
        root.append(list(scene.objects['Walker'].location))
        tread = np.array([shoe[j,ids] for j,ids in enumerate(feet)])
        lowest.append(shoe[:,:,2].min(axis=1)*1000)
        # The broad central part of the sole is clear of upturned ends.
        flat = [np.count_nonzero(v[:,2]<.0004)>=26 for v in tread]
        if f>1:
            for j in (0,1):
                if flat[j] and prior[j]:
                    displacement.append(np.linalg.norm(tread[j,:,:2]-last[j,:,:2],axis=1).max()*1000)
        last,prior = tread,flat
        angles,wrist = [],[]
        for pre in ('l_','r_'):
            def joint(name):
                return rig.pose.bones[pre+name].head
            angles.append(degrees((joint('shin')-joint('thigh')).angle(joint('foot')-joint('shin'))))
            wrist.append((joint('hand').y-rig.pose.bones['hip'].head.y)*rig.scale.y*1000)
        knee.append(angles)
        swing.append(wrist)
    duration = perf_counter()-start
    k = np.array(knee)
    low = np.array(lowest)
    touch = low.min(axis=1)
    speed = np.abs(np.diff(k,axis=0))*fps
    # Detect entry from free swing by the entire shoe, independent of phase.
    # Count the primary strike only. If a sole bounces above .5 mm
    # after striking, it must clear 10 mm before the next swing counts.
    entry = []
    for foot in range(2):
        swinging = False
        for i,h in enumerate(low[:,foot]):
            if h>10:
                swinging = True
            if swinging and h<=.5:
                entry.append((i-1,foot))
                swinging = False
    at_contact = [speed[max(0,i-1):i+2,j].max() for i,j in entry]
    assert min(touch)>=0 and max(touch)<.25 and len(entry)>=8 and displacement
    m = dict(file=file.name,sha256=hashlib.sha256(file.read_bytes()).hexdigest(),frames=scene.frame_end,
             seconds=scene.frame_end/fps,fps=fps,pose_evaluation_seconds=duration,
             path_m=np.linalg.norm(np.diff(root,axis=0),axis=1).sum(),
             clearance_mm=[touch.min(),touch.max()],swing_mm=low.max(axis=0).tolist(),
             flat_frame_pairs=len(displacement),max_flat_drift_mm=max(displacement),
             wrist_range_mm=np.ptp(swing,axis=0).tolist(),landings=len(entry),
             max_knee_deg_per_s=speed.max(),max_landing_knee_deg_per_s=max(at_contact),
             median_landing_knee_deg_per_s=np.median(at_contact),
             max_knee_deg_per_s2=np.abs(np.diff(k,n=2,axis=0)).max()*fps**2)
    assert len(entry)==(10 if fps==30 else 12)
    if fps==30:
        assert scene.frame_end==155 and max(displacement)<.5
        for trace in [k,low,np.array(swing)]:
            assert np.allclose(trace[:-62],trace[62:],atol=.005)
    return m


if __name__=='__main__':
    assert bpy.app.background and not bpy.app.online_access
    base,take,out = map(Path,sys.argv[sys.argv.index('--')+1:])
    metrics = [measure(f) for f in (base,take)]
    print(json.dumps(metrics,indent=2,default=float))
    out.write_text(json.dumps(metrics,indent=2,default=float)+'\n')
