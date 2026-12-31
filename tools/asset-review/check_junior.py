"""Reopen the private rig. Check both captured strides, dress and local materials."""
from pathlib import Path
import sys
import json
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

sys.path.insert(0,str(Path(__file__).resolve().parent))
from check_stride import measure


def verify(file):
    stats = measure(file)
    scene = bpy.context.scene
    assert scene['review'].startswith('Junior courtyard')
    assert scene.unit_settings.scale_length == 1.
    assert scene.frame_end == 186 and stats['landings']==12
    assert stats['max_flat_drift_mm']<.5
    fps,period,distance = scene['walk_cycle']
    assert fps == stats['fps'] and period==62
    rig = scene.objects['Ty for Genesis 9']
    assert abs(scene.objects['Walker'].location.y-(2.45-185*distance/period*rig.scale.x))<.0001
    images = [im for im in bpy.data.images if im.source=='FILE']
    for im in images:
        path = Path(bpy.path.abspath(im.filepath)).resolve()
        assert 'photo-' not in str(path).lower() and 'reference' not in str(path).lower(), im.name
        if not im.packed_file:
            assert 'my daz 3d library' in str(path).lower(), str(path)
    assert all(ob.type!='IMAGE' and not ob.name.startswith('Photo') for ob in scene.objects)
    body = scene.objects['Ty for Genesis 9 Mesh']
    clothes = [scene.objects['Junior | '+k] for k in ('Cardigan','Sleeves','Leggings')]
    assert all(o.parent==rig and not o.hide_render and o.find_armature()==rig for o in clothes)
    for ob in clothes:
        assert all(abs(1.-sum(g.weight for g in v.groups))<.001 for v in ob.data.vertices)
    hair = scene.objects['Junior | Honey blonde']
    assert hair.parent_bone=='head' and hair.parent==rig
    scene.frame_set(1)
    rig.data.pose_position = 'REST'
    deps = bpy.context.evaluated_depsgraph_get()
    model = body.evaluated_get(deps)
    mask = np.array([abs(poly.center.x)>.48 for poly in model.data.polygons])
    assert mask.any()
    skull = max((model.matrix_world@v.co).z for v in model.data.vertices)
    floor = min((scene.objects['Sneaker.L'].matrix_world@v.co).z for v in scene.objects['Sneaker.L'].data.vertices)
    rest = [ob.evaluated_get(deps) for ob in rig.children_recursive if ob.type=='MESH' and not ob.hide_render]
    stats.update(bones=len(rig.data.bones), meshes=len(rest), file_bytes=file.stat().st_size,
                 base_triangles=sum(len(o.data.loop_triangles) for o in rest),
                 materials=len({m.name for o in rest for m in o.data.materials}),
                 image_files=len(images), external_files=sum(1 for im in images if not im.packed_file),
                 rig_scale=rig.scale.x, height_m=skull-floor, hair_strands=len(hair.data.curves),
                 step_m=distance*rig.scale.x/4, steps_per_minute=4*60*fps/period)
    rig.data.pose_position = 'POSE'
    problems = []
    for f in range(1,63):
        scene.frame_set(f)
        deps = bpy.context.evaluated_depsgraph_get()
        cardigan,skin,pants = [BVHTree.FromObject(ob,deps) for ob in (clothes[0],body,clothes[2])]
        parts = [sum(int(mask[j]) for i,j in item.overlap(skin)) for item in (cardigan,pants)]
        hits = parts+[len(cardigan.overlap(pants))]
        if any(hits):
            problems.append((f,hits))
    stats['overlaps'] = problems
    print(json.dumps(stats,indent=2,default=float),flush=True)
    assert not problems
    return stats


if __name__=='__main__':
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    source, report = [Path(a).resolve() for a in sys.argv[sys.argv.index('--')+1:]]
    stats = verify(source)
    report.write_text(json.dumps(stats,indent=2,default=float)+'\n')
