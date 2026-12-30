"""Bake locally acquired Everyday Motion Pack and Casual Character Collection clips.
blender -b --factory-startup --disable-autoexec -P tools/story/retarget_family.py -- catalog output
Never publish the downloaded clips or bake. The story loads the local layer optionally.
"""
import bpy
from mathutils import Matrix
import math
from pathlib import Path
import struct
import re
import sys

catalog, output = map(Path, sys.argv[sys.argv.index('--')+1:])
output.mkdir(exist_ok=True,parents=True)

joints = ['Spine','Spine1','Spine2','Neck','Head']
for side in ['L ', 'R ']:
    joints += [side+b for b in ['Clavicle','UpperArm','Forearm','Hand']]
    joints += [side+'Finger'+str(i) for i in range(5)]


def motion(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path.resolve()),use_anim=True)
    rig, = [ob for ob in bpy.data.objects if ob.type=='ARMATURE']
    scene = bpy.context.scene
    lo,hi = map(int,rig.animation_data.action.frame_range)
    rate = scene.render.fps / scene.render.fps_base
    assert 1 < hi-lo < 1800
    if rig.name=='Rig':
        # This source has two spinal segments. The missing middle track stays neutral.
        table = ['spine','spine','chest','neck','head']
        for side in ('L','R'):
            table.extend(b+'.'+side for b in ('shoulder','upperArm','forearm','hand','thumb01',
                'indexFinger01','middleFinger01','ringFinger01','pinky01'))
        bones=[rig.pose.bones['B-'+name] for name in table]
    else:
        bones = [rig.pose.bones['Bip001 '+name] for name in joints]
    scene.frame_set(lo)
    def point(i):
        return rig.matrix_world @ bones[i].head
    right = (point(15)-point(6)).normalized()
    up = (point(3)-point(0)).normalized()
    forward = up.cross(right).normalized()
    axes = Matrix((right, right.cross(forward).normalized(), forward))
    assert abs(axes.determinant()+1)<.001
    first = {}
    data = bytearray(struct.pack('<if',hi-lo+1,rate))
    peaks = [0]*len(bones)
    for frame in range(lo,hi+1):
        scene.frame_set(frame)
        for i,b in enumerate(bones):
            # Remove parent travel including the chair offset. Convert a rotation
            # from the initial parent basis into the performer's canonical axes.
            parent = (rig.matrix_world @ b.parent.matrix).to_quaternion().to_matrix()
            here = (rig.matrix_world @ b.matrix).to_quaternion().to_matrix()
            local = parent.transposed() @ here
            if frame==lo:
                first[i] = (axes @ parent, local.transposed())
            basis,inv = first[i]
            q = (basis @ local @ inv @ basis.transposed()).to_quaternion().normalized()
            if rig.name=='Rig' and i==1:
                q.identity()
            if q.w<0:
                q.negate()
            peaks[i] = max(peaks[i],round(math.degrees(q.angle),1))
            data.extend(struct.pack('<4f',q.x,q.y,q.z,q.w))
    print(path.name, hi-lo+1, rate, peaks)
    return data


def keys(name):
    curves={}
    text=(catalog/'face'/name).read_text(encoding='utf-8-sig')
    for block in text.split('  m_EulerCurves:')[1].split('  m_PositionCurves:')[0].split('  - curve:')[1:]:
        key = re.search(r'    path: (.+)',block)
        vals = re.findall(r'time: ([\d.]+)\s+value: \{x: ([-.\d]+), y: ([-.\d]+), z: ([-.\d]+)\}',block)
        if key and vals:
            curves[key.group(1)] = [tuple(map(float,v)) for v in vals]
    return curves


def face():
    blink=keys('A_CharacterBlink.anim')
    upper,lower=[blink['L '+x+' Eyelid'] for x in ('Upper','Lower')]
    assert len(upper)==len(lower)==3
    rows=[]
    for i in range(3):
        # Original keys have zero tangents. Normalize both lid excursions to
        # the single closure control on each side of a fitted portrait.
        rows.extend([upper[i][0],sum((k[i][1]-k[0][1])/(k[1][1]-k[0][1]) for k in (upper,lower))*.5])
    for clip in ['Smile_01','Surprised_01','Sad_01']:
        c=keys('A_Character_'+clip+'.anim')
        rows.extend([(c['L Eyebrow'][0][3]-c['R Eyebrow'][0][3])/50,
                     (60-c.get('L Upper Eyelid',[(0,60)])[0][1])/50])
    print('Facial curves',rows)
    return struct.pack('<12f',*rows)


buf=bytearray(b'ACT1'+face())
for sex in ['male','female']:
    for act in ['talk_sit','handshake']:
        buf.extend(motion(catalog/'hands1'/('@'+sex+'_'+act+'.FBX')))
buf.extend(motion(catalog/'stand'/'HumanM@Talk01.fbx'))
(output/'acting.bin').write_bytes(buf)
