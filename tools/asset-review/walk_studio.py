"""Offline Genesis 9 gait fitting in Blender, metres, +Z up and -Y forward."""
from pathlib import Path
import json
from math import atan2, cos, sin, pi, sqrt, radians
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
V = Vector
UNIT = Matrix.Identity(3)
Z = V((0.,0.,1.))
PERIOD = 26
STRIDE = 1.16
COUNT = PERIOD*6


def rx(a):
    return Matrix.Rotation(a,3,'X')


def ry(a):
    return Matrix.Rotation(a,3,'Y')


def rz(a):
    return Matrix.Rotation(a,3,'Z')


def ease(v):
    v = min(1.,max(0.,v))
    return v*v*(3.-2.*v)


def route(s):
    # Two tangents joined with a circular turn. Input is travelled distance.
    r, start, angle = 2.63, 1.61, 1.26
    yaw = min(angle, max(0.,(s-start)/r))
    extra = max(0., s-start-r*angle)
    x = -1.15+r*(1.-cos(yaw))+sin(yaw)*extra
    y = 3.40-min(s,start)-r*sin(yaw)-cos(yaw)*extra
    return V((x,y,0.)),yaw


def sole(s,side):
    pos, angle = route(s)
    return pos+rz(angle) @ V((.067*side,.027,0)),angle


def foot_step(i,side,source):
    # Follow a fixed contact in world space until toe-off and roll over the
    # ball of the foot. The swing leg advances to the next planted contact.
    cycles = i/PERIOD
    q = (cycles - (.5 if side<0 else 0) + .274) % 1.-.274
    anchor = (cycles-q)*STRIDE
    a,ya = sole(anchor,side)
    b,yb = sole(anchor+STRIDE,side)
    u = ease((q-.307)/.412)
    base = a.lerp(b,u)
    angle = ya+(yb-ya)*u
    toe_out = .078*side
    yaw = rz(angle+toe_out)
    roll = .815*ease((q-.112)/.226)
    down = .235*(1.-ease((q+.265)/.096))
    swing = ease((q-.306)/.094)*(1.-ease((q-.57)/.145))
    if q > .306:
        roll *= 1.-ease((q-.422)/.186)
        down = .235*ease((q-.51)/.135)
    theta = roll-down
    toes = roll*(1.-ease((q-.305)/.092))
    # Ankle, metatarsal and heel offsets from this rig's actual bare foot.
    pivot = V((0.,-.135,.019)) if theta>0. else V((0.,.025,0.))
    ank = V((0.,0.,.0669))
    mid = pivot+rx(theta) @ (ank-pivot)
    if q>.306:
        lift = max(0.,source-.105)
        toe_height = .198*sin(theta)+.077*cos(theta)-.018+.027
        mid.z += swing*max(.009, .0669+.86*lift-mid.z, toe_height-mid.z)
        mid.y -= .052*swing
    p = base+yaw @ mid
    pos,heading = route(cycles*STRIDE)
    return rz(-heading) @ (p-pos), rz(angle-heading+toe_out) @ rx(theta) @ rz(-side*.259), toes


def skeleton(scene,rig):
    # The Diffeomorphic import already merged the eight skinned meshes.
    # Bind the independently created hair curves to the head as well.
    for key in ('Short chestnut crop','Fitted brow strands'):
        ob = scene.objects[key]
        assert ob.parent is None
        world = ob.matrix_world.copy()
        ob.parent, ob.parent_type, ob.parent_bone = rig, 'BONE', 'head'
        bpy.context.view_layer.update()
        ob.matrix_world = world
    root = bpy.data.objects.new('Walker',None)
    scene.collection.objects.link(root)
    rig.parent = root
    rig.show_in_front = False
    rig.hide_render = False
    # Keep fitted shapes, remove dependency on the importer for playback.
    for o in scene.objects:
        if o.type == 'MESH':
            key = o.data.shape_keys
            if key and key.animation_data:
                key.animation_data_clear()
            for m in o.modifiers:
                if m.type=='SUBSURF':
                    m.levels = 0
                    m.render_levels = 1
    if rig.animation_data:
        rig.animation_data_clear()
    for bone in rig.pose.bones:
        for constraint in bone.constraints:
            constraint.mute = True
        bone.rotation_mode = 'QUATERNION'
        bone.matrix_basis = Matrix.Identity(4)
    return root


def pose(rig, sample, i, previous):
    phase = (i%PERIOD)/PERIOD
    frame = i+1
    _,heading = route(i*STRIDE/PERIOD)
    look = route((i+13)*STRIDE/PERIOD)[1]-heading
    bones = rig.data.bones
    hip = bones['hip'].head_local
    def rest(name):
        return bones[name].head_local.copy()
    def rot(name,rel):
        r = bones[name].matrix_local.to_3x3()
        q = (r.transposed() @ rel @ r).to_quaternion()
        if name in previous and previous[name].dot(q)<0:
            q.negate()
        previous[name] = q.copy()
        pb = rig.pose.bones[name]
        pb.rotation_quaternion = q
        pb.keyframe_insert('rotation_quaternion',frame=frame,group=name)

    beat = cos(phase*2*pi)
    pelvis = rz(.072*sin(phase*2*pi)+.28*sample['pelvis']) @ ry(-.044*beat)
    rot('pelvis',pelvis)
    pelvis_root = rest('pelvis')
    sway = .021*beat+.19*sample['balance']
    offset = V((sway,-.008, -.005+.88*sample['rise']))
    legs = []
    for prefix, side in (('l_',1),('r_',-1)):
        thigh,knee,foot = [rest(prefix+n) for n in ('thigh','shin','foot')]
        target,angle,flex = foot_step(i,side,sample[prefix+'swing'])
        joint = pelvis_root+pelvis @ (thigh-pelvis_root)
        a,b = knee-thigh, foot-knee
        d = target-joint-offset
        reach = a.length+b.length-.0024
        # Soften near full extension without stretching either segment.
        ceiling = sqrt(max(.001,reach**2-d.x*d.x-d.y*d.y))+target.z-joint.z
        offset.z = (offset.z+ceiling-sqrt((offset.z-ceiling)**2+.000024))*.5
        legs.append((prefix,side,a,b,joint,target,angle,flex))
    ctrl = rig.pose.bones['hip']
    ctrl.location = bones['hip'].matrix_local.to_3x3().transposed() @ offset
    ctrl.keyframe_insert('location',frame=frame,group='hip')
    for prefix,side,a,b,joint,target,angle,flex in legs:
        line = target-joint-offset
        along = (a.length_squared-b.length_squared+line.length_squared)/(2*line.length)
        axis = line.normalized()
        pole = V((.092*side,-1.,0.))
        bow = (pole-axis*axis.dot(pole)).normalized()
        femur = axis*along + bow*sqrt(max(0.,a.length_squared-along**2))
        upper = a.rotation_difference(femur).to_matrix()
        lower = b.rotation_difference(line-femur).to_matrix()
        rot(prefix+'thigh',pelvis.transposed() @ upper)
        rot(prefix+'shin',upper.transposed() @ lower)
        rot(prefix+'foot',lower.transposed() @ angle)
        rot(prefix+'toes',rz(side*.259) @ rx(-flex) @ rz(-side*.259))
    chest = rz(.65*sample['shoulders']-.048*sin(phase*2*pi)+look*.27)
    chest = chest @ ry(-.014*beat) @ rx(.044-.008*cos(phase*4*pi))
    spine = chest.to_quaternion()
    part = UNIT.to_quaternion().slerp(spine,.25).to_matrix()
    for j in range(1,5):
        rot('spine'+str(j),part)
    head = rz(.018*sin(phase*2*pi-.44)+.69*look) @ ry(-.009*beat) @ rx(-.003+.008*sin(phase*4*pi))
    neck = (chest.transposed() @ head).to_quaternion()
    for name,weight in (('neck1',.35),('neck2',.34),('head',.31)):
        rot(name,UNIT.to_quaternion().slerp(neck,weight).to_matrix())
    for prefix,side in (('l_',1),('r_',-1)):
        def bone(n):
            return rest(prefix+n)
        a,b,c = map(bone,('upperarm','forearm','hand'))
        arm = V(sample[prefix+'upperarm'])
        fore = V(sample[prefix+'forearm'])
        arm.x += .012*side
        arm.y = arm.y*1.31-.023
        fore.x += .008*side
        fore.y = fore.y*1.16+.007
        upper = (b-a).rotation_difference(arm).to_matrix()
        lower = (c-b).rotation_difference(fore).to_matrix()
        rot(prefix+'upperarm',chest.transposed() @ upper)
        rot(prefix+'forearm',upper.transposed() @ lower)
        rot(prefix+'hand',lower.transposed() @ rz(side*.19) @ rx(.05+.038*side*beat) @ lower)
        for digit,bend in (('index',.39),('mid',.51),('ring',.58),('pinky',.61)):
            for knuckle,f in enumerate((.66,1.,.49),1):
                # Close the pads toward the palm, with a loose cascade.
                name = prefix+digit+str(knuckle)
                axes = bones[name].matrix_local.to_3x3()
                rot(name,axes @ rx(bend*f*(1.+.07*beat*side)) @ axes.transposed())
    return offset


def keys(scene,rig,root,cadence):
    scene.frame_start,scene.frame_end = 1,COUNT
    scene.render.fps,scene.render.fps_base = 24,1.
    prev = {}
    camera = scene.camera
    camera.data.lens = 54
    camera.data.sensor_fit = 'VERTICAL'
    camera.data.sensor_height = 30.
    for i in range(COUNT+1):
        sample = cadence[i%PERIOD]
        pos,yaw = route(STRIDE*i/PERIOD)
        root.location = pos + Z*.018
        root.rotation_euler.z = yaw
        root.keyframe_insert('rotation_euler',frame=i+1)
        root.keyframe_insert('location',frame=i+1)
        pose(rig,sample,i,prev)
        focus = pos+V((0.,0.,.85))
        angle = -.20 - .30*ease(i/52.) + .48*ease((i-56.)/90.)
        camera.location = pos + rz(angle) @ V((0.,-3.82,1.10))
        camera.rotation_euler = (focus-camera.location).to_track_quat('-Z','Y').to_euler()
        camera.keyframe_insert('location',frame=i+1)
        camera.keyframe_insert('rotation_euler',frame=i+1)
    scene.frame_set(1)


def lighting(scene):
    for ob in list(scene.objects):
        if ob.type=='LIGHT':
            ob.hide_render = True
            ob.hide_viewport = True
    world = bpy.data.worlds.new('Courtyard sky')
    scene.world = world
    bg = world.node_tree.nodes.get('Background')
    bg.inputs[0].default_value = (.68,.81,1.,1.)
    bg.inputs[1].default_value = .78
    sun = bpy.data.lights.new('Afternoon',type='SUN')
    sun.energy = 3.2
    sun.angle = .083
    sun.color = (1.,.923,.818)
    lamp = bpy.data.objects.new(sun.name,sun)
    scene.collection.objects.link(lamp)
    lamp.rotation_euler = V((2.7,5.2,-6)).to_track_quat('-Z','Y').to_euler()
    scene.view_settings.exposure = .04
    scene.render.resolution_x = 520
    scene.render.resolution_y = 650
    scene.cycles.samples = 4
    scene.cycles.max_bounces = 3
    scene.cycles.diffuse_bounces = 1
    scene.cycles.glossy_bounces = 1
    scene.cycles.use_denoising = True
    scene.render.use_persistent_data = True


def unify(scene):
    skin = scene.objects['Ty for Genesis 9 Mesh']
    head = skin.material_slots['Ty | Head | four maps'].material
    base = next(n.image for n in head.node_tree.nodes if n.type=='TEX_IMAGE' and '_D_' in n.image.name)
    directory = Path(bpy.path.abspath(base.filepath)).parent
    for region,tile in (('Arms',1004),('Legs',1003)):
        mat = head.copy()
        mat.name = f'Ty | {region} | four maps'
        for n in mat.node_tree.nodes:
            if n.type!='TEX_IMAGE':
                continue
            file = directory/Path(bpy.path.abspath(n.image.filepath)).name.replace('_Head_',f'_{region}_').replace('1001',str(tile))
            assert file.exists(),str(file)
            space = n.image.colorspace_settings.name
            n.image = bpy.data.images.load(str(file),check_existing=False)
            n.image.colorspace_settings.name = space
            n.image.pack()
        skin.material_slots[region].material = mat
    for m in skin.data.materials:
        m.diffuse_color = (.63,.35,.235,1.)
        if 'four maps' in m.name:
            m.node_tree.nodes.active = next(n for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and '_D_' in n.image.name)
    for key in ('Short chestnut crop','Fitted brow strands'):
        scene.objects[key].data.materials[0].diffuse_color = (.051,.023,.012,1.)


def soles(scene):
    deps = bpy.context.evaluated_depsgraph_get()
    result = []
    for foot in ('Sneaker.L','Sneaker.R'):
        ob = scene.objects[foot].evaluated_get(deps)
        vv = ob.data.vertices
        co = np.empty(len(vv)*3,dtype='f')
        vv.foreach_get('co',co)
        m = np.array(ob.matrix_world)
        result.append(co.reshape(-1,3) @ m[:3,:3].T + m[:3,3])
    return np.array(result)


def ground(scene,rig,folder):
    # Seat the lowest lug by changing vertical hip translation only.
    pb = rig.pose.bones['hip']
    axis = rig.data.bones['hip'].matrix_local.to_3x3().transposed() @ Z
    report = []
    for frame in range(1,COUNT+2):
        scene.frame_set(frame)
        pos = soles(scene)
        low = pos[:,:,2].min(axis=1)
        dz = .00015-float(low.min())
        pb.location += axis*dz
        pb.keyframe_insert('location',frame=frame,group='hip')
        report.append([frame,*list(low),dz])
    np.savetxt(folder/'ground.csv',report,delimiter=',',header='frame,L,R,correction')
    print('Ground extrema:',np.min(report,axis=0),np.max(report,axis=0),flush=True)
    scene.frame_set(1)


def save_walk(scene,dest):
    assert not dest.exists()
    scene.render.resolution_x,scene.render.resolution_y = 576,720
    scene['review'] = 'Generic Ty, local courtyard walk. No production use or likeness approval.'
    scene.render.filepath = '//Stills/Walk-'
    scene.sync_mode = 'FRAME_DROP'
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                space = area.spaces.active
                space.shading.type = 'SOLID'
                space.shading.color_type = 'TEXTURE'
                space.overlay.show_overlays = False
                space.region_3d.view_perspective = 'CAMERA'
                space.region_3d.view_camera_zoom = 0.
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True,relative_remap=True)


def main():
    src,folder,mode = sys.argv[sys.argv.index('--')+1:]
    folder = Path(folder).resolve()
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    bpy.ops.wm.open_mainfile(filepath=str(Path(src).resolve()), load_ui=False,use_scripts=False)
    scene = bpy.context.scene
    assert scene.get('review','').startswith('Genesis 9 stock')
    rig = scene.objects['Ty for Genesis 9']
    assert len(rig.pose.bones)==236
    root = skeleton(scene,rig)
    unify(scene)
    import walk_court, walk_clothes
    walk_clothes.outfit(scene,rig,mode not in ('probe','eevee'))
    walk_court.create(scene)
    keys(scene,rig,root,json.loads((folder/'cadence.json').read_text()))
    lighting(scene)
    if mode not in ('probe','eevee'):
        ground(scene,rig,folder)
    if mode=='route':
        save_walk(scene,folder/'Courtyard.blend')
        return
    if mode in ('probe','eevee','dressed'):
        if mode=='eevee':
            scene.render.engine='BLENDER_EEVEE'
            scene.eevee.taa_render_samples=6
        for i in (10,50,82,134):
            scene.frame_set(i)
            scene.render.filepath = str(folder/f'{mode}{i}.png')
            bpy.ops.render.render(write_still=True)
        return


if __name__=='__main__':
    main()
