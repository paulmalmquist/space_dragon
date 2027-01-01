"""Bake two blinks and three eye-led glances into the fitted child rig."""
from math import radians
from pathlib import Path
import sys

import bpy
from mathutils import Matrix
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from genesis_eyes import LID, WET, smooth


def blink_shapes(scene):
    """Close the fitted lids against each other and carry the tear rim and lash cards.

    The eye and skin already have socket corrections. All shape displacements
    below are relative to that fitted face, in unscaled armature millimetres.
    """
    skin, film, lash = objects = [scene.objects[name+' Mesh'] for name in
                                 ('Ty for Genesis 9','Genesis 9 Tear','Genesis 9 Eyelashes')]
    base = [ob.data.shape_keys.key_blocks[key] for ob,key in
            zip(objects,('Relaxed lids','Socket fit','Socket fit'))]
    assert all(k.value==1. for k in base)
    xyz = [np.array([v.co[:] for v in k.data])*1000 for k in base]
    face, tear, hair = xyz
    displacements = [np.zeros_like(p) for p in xyz]
    arc = [np.zeros_like(p) for p in xyz]
    lid_delta, film_delta, hair_delta = displacements
    upper = np.zeros(len(hair),bool)
    for poly in lash.data.polygons:
        upper[list(poly.vertices)] = poly.material_index==1
    for side,pre,offset,shift in [(1,'l_',0,0),(-1,'r_',11865,140)]:
        rim = LID+offset
        seal = WET+shift
        assert np.max(abs(face[rim]-tear[seal]))<.01
        # A low curved meeting line. The upper lid travels most of the way.
        rails = [face[rim[:16]],face[rim[np.r_[0,31:14:-1]]]]
        def offsets(u,top):
            hi,lo = rails
            def interp(a,col):
                return np.interp(u,side*a[:,0],a[:,col])
            gap = np.maximum(0.,interp(hi,2)-interp(lo,2))
            t = np.clip(gap/17.,0.,1.)
            z = gap*(-.84 if top else .235)
            y = ((interp(lo,1)-interp(hi,1))*(.8 if top else -.2)
                 - (2.45 if top else 1.71)*t)
            return y,z,t

        for top,bone in ((True,'upper'),(False,'lower')):
            group = skin.vertex_groups[pre+'eyelid'+bone].index
            weighted = [(v.index,g.weight) for v in skin.data.vertices
                        for g in v.groups if g.group==group and g.weight>0]
            ids,w = map(np.array,zip(*weighted))
            # Use the native blend from lid to brow, preserving the edge at
            # the two canthi while the upper surface wraps over the cornea.
            dy,dz,t = offsets(side*face[ids,0],top)
            w = smooth(w)
            lid_delta[ids,1] += (dy - (3.4 if top else .5)*t*(1.-w))*w
            lid_delta[ids,2] += dz*w
            arc[0][ids,1] -= (1.25 if top else .36)*t*w
            ids = (side*hair[:,0]>0)&(upper==top)
            u = side*hair[ids,0]
            dy,dz,t = offsets(u,top)
            if top:
                rail = rails[0]
                tip = np.clip((np.interp(u,side*rail[:,0],rail[:,1])-hair[ids,1])/6.,0.,1.)
                # Fold the upper lashes towards the cheek.
                dz -= 5.9*tip*t
                dy += 1.5*tip*t
            hair_delta[ids,1] = dy
            hair_delta[ids,2] = dz
            arc[2][ids,1] = -(1.25 if top else .36)*t
        ids = np.where(tear[:,0]*side>0)[0]
        dist = np.linalg.norm(tear[ids,None,:]-tear[seal],axis=2)
        w = (dist+.0001)**-3
        w /= w.sum(axis=1,keepdims=True)
        film_delta[ids] = w @ lid_delta[rim]
        arc[1][ids] = w @ arc[0][rim]
    pairs = []
    for ob,rest,p,delta,wrap in zip(objects,base,xyz,displacements,arc):
        keys = []
        for name,d in [('Soft blink',delta),('Lid arc',wrap)]:
            key = ob.shape_key_add(name=name,from_mix=False)
            key.relative_key = rest
            key.data.foreach_set('co',np.ascontiguousarray((p+d)*.001,dtype='f').ravel())
            keys.append(key)
        pairs.append(keys)
    return pairs


def bell(frame, start, peak, release, end):
    def ease(x):
        t = max(0.,min(1.,x))
        return t*t*(3.-2.*t)
    return ease((frame-start)/(peak-start))*ease((end-frame)/(end-release))


def glance(scene):
    """Eyes lead each glance, then settle as the neck catches up."""
    assert scene.render.fps==36 and scene.frame_end==186
    bones = scene.objects['Ty for Genesis 9'].pose.bones
    keys = blink_shapes(scene)
    joints = ('neck1','neck2','head','l_eye','r_eye')
    rest = {k:bones[k].bone.matrix_local.to_3x3() for k in joints}
    def rotation(yaw,pitch,tilt=0.):
        return (Matrix.Rotation(radians(yaw),3,'Z') @
                Matrix.Rotation(radians(pitch),3,'X') @
                Matrix.Rotation(radians(tilt),3,'Y'))
    # Cache the existing keyed head stabilization before adding any keys.
    old = []
    for i in range(1,188):
        scene.frame_set(i)
        old.append({k:bones[k].rotation_quaternion.copy() for k in joints})
    for i,pose in enumerate(old,1):
        def beat(*times):
            return bell(i,*times)
        near = beat(12,29,37,55)
        down = beat(65,78,89,103)
        across = beat(107,129,141,163)
        yaw = -12*near+4*down-21*across
        pitch = -3.5*near+5.4*down-5.3*across
        tilt = -2.8*near+1.25*down+3.1*across
        # Fixate briefly at each target. Start a return saccade before the
        # head reaches neutral. Positive pitch looks down in this rig.
        a = beat(10,14,38,43)
        b = beat(62,66,87,92)
        c = beat(105,110,141,147)
        eye_yaw = np.clip(-18*a+8*b-28*c-yaw,-16.,13.)
        eye_pitch = -6*a+10*b-8*c-pitch
        blink = max(beat(37,40,41,46),beat(104,107,108,114))
        closure = blink+(1.-blink)*max(0.,.014*eye_pitch)
        for close,arc in keys:
            close.value,arc.value = closure,4*closure*(1.-closure)
            close.keyframe_insert('value',frame=i)
            arc.keyframe_insert('value',frame=i)
        for name,w in zip(joints,(.26,.31,.43,1.,1.)):
            if name.endswith('_eye'):
                turn = rotation(eye_yaw,eye_pitch+2.5*blink)
            else:
                turn = rotation(yaw*w,pitch*w,tilt*w)
            axes = rest[name]
            bone = bones[name]
            bone.rotation_quaternion = pose[name] @ (axes.transposed() @ turn @ axes).to_quaternion()
            bone.keyframe_insert('rotation_quaternion',frame=i,group=name)
    scene.frame_set(1)
