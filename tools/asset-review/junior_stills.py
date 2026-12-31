"""Still proofs from the saved scene, leaving the camera animation intact on disk."""
import sys
from pathlib import Path
from mathutils import Vector as V, Matrix
import bpy

def proofs(scene, folder, names):
    assert scene['review'].startswith('Junior courtyard')
    rig = scene.objects['Ty for Genesis 9']
    camera = scene.camera
    camera.animation_data_clear()
    scene.render.use_persistent_data = True
    scene.render.resolution_x,scene.render.resolution_y = 720,900
    scene.cycles.samples = 14
    for key, frame, angle, distance in (
            ('Walk', 13, -.50, 2.48),
            ('Front', 10, -.026, .76),
            ('Quarter', 4, .69, .82),
            ('Profile', 9, -1.57, .86),
            ('Rear', 10, 2.74, .89),
            ('Side', 29, -1.57, 2.48)):
        if names and key not in names:
            continue
        dest = folder/(key+'.png')
        assert not dest.exists(),str(dest)
        scene.frame_set(frame)
        if distance > 1:
            target = rig.parent.location+V((.0,-.023,.566))
        else:
            target = rig.matrix_world @ rig.pose.bones['head'].head + V((0.,.003,.036))
        camera.location = target+Matrix.Rotation(angle,3,'Z') @ V((0.,-distance,distance*.053))
        camera.rotation_euler = (target-camera.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath = str(dest)
        bpy.ops.render.render(write_still=True)

if __name__=='__main__':
    assert bpy.app.background and not bpy.app.online_access
    folder,*names = sys.argv[sys.argv.index('--')+1:]
    proofs(bpy.context.scene,Path(folder).resolve(),names)
