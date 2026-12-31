"""Build a separate clothed child-size review rig from the local court study.

No photograph inputs. Run in a fresh offline Blender process. The fitted
stock figure, morphs and materials stay in the private review folder.
"""
from pathlib import Path
import sys
import json
import bpy
import numpy as np
from mathutils import Matrix, Vector as V

sys.path.insert(0, str(Path(__file__).resolve().parent))
import walk_retarget as walk
from walk_studio import rz, ease

SCALE = .626
STRIDE = 1.19
FPS = 36


def fade(v):
    t = np.clip(v, 0., 1.)
    return t*t*(3.-2.*t)


def figure(points, hair=False):
    """Continuous rest-space warp in mm, shared by the skin, rig and followers."""
    x,y,z = (points*1000.).T
    u = abs(x)
    shoulder = fade((z-950)/380)
    arm = fade((u-143)/130)
    a = x*(1.-.071*shoulder-.018*arm)
    b = y*(1.-.071*shoulder)
    c = z-26*shoulder + arm*(1341-z)*.049 - 26*arm*(1.-shoulder)
    # Protect the contact solution below the pelvis and the cuff-to-hand fit.
    # Ease from the collar into the wider cranium, keeping a narrow neck.
    face = fade((-y-25)/53)
    head = fade((z-1431+46*face)/95)*fade((172-u)/62)
    if hair:
        head = np.maximum(head, fade((y-65)/29))
    neck = fade((z-1350)/85)*(1.-head)*fade((109-u)/38)
    a *= 1.-.18*neck
    b *= 1.-.17*neck
    def bell(cx,cz,sx,sz):
        return np.exp(-((u-cx)/sx)**2-((z-cz)/sz)**2)
    # A high, broad forehead, shorter lower face and rounded cheeks. Use
    # one deformation for the eye, lid edge, wet line and lash attachments.
    cheek = bell(48,1566,24,31)*face
    orbit = bell(31,1600,23,15)*face
    brow = bell(27,1620,31,13)*face
    tip = bell(0,1571,20,24)*face
    chin = bell(0,1491,39,34)*face
    jaw = bell(50,1507,27,32)
    mouth = bell(0,1530,42,20)*face
    smile = bell(24,1530,12,13)*face
    temple = bell(0,1662,70,52)*face
    ear = fade((u-77)/20)*bell(93,1577,36,52)
    hx = x*(1.414-.045*jaw-.069*chin-.185*tip-.371*mouth-.079*ear) + .069*(u-31)*orbit*np.sign(x)
    hy = y*1.29 + 11*tip + 13*chin + 8*mouth + 5*brow - 9*cheek - 4*orbit - 9*temple + 4*smile
    hz = 1578 + 1.141*(z-1600) + .31*np.maximum(0.,z-1606)
    hz += 7*tip + 1*mouth + 5.6*smile + .62*(z-1600)*orbit + 2*chin - .2*ear*(z-1575)
    # Round the submental arc and ease into the narrower neck.
    join = fade((1550-z)/64) * fade((y+78)/63) * fade((98-y)/31)
    hx *= 1.-.26*join
    hy += 3.8*mouth + 3*chin + 2.0*cheek + 3.2*bell(12,1591,17,16)*face + 3.3*bell(29,1536,7,7)*face
    hz += fade((y+100)/93)*bell(12,1478,54,43)*10.
    hz += (u-25)*.09*orbit + 4*jaw + 2*chin + 4.3*brow
    hx += (1.45*cheek+5.1*bell(40,1512,23,26))*np.sign(x)
    return np.stack((a+(hx-a)*head, b+(hy-b)*head, c+(hz-c)*head), axis=1)*.001


def transform_data(ob, local):
    def warp(points, key):
        xyz = np.empty((len(points),3), dtype='f')
        points.foreach_get(key, xyz.ravel())
        mat = np.array(local)
        inv = np.linalg.inv(mat)
        for i in range(0,len(points),48000):
            q = xyz[i:i+48000]
            warped = figure(q@mat[:3,:3].T+mat[:3,3], hair=ob.parent_type=='BONE')
            q[:] = warped@inv[:3,:3].T+inv[:3,3]
        points.foreach_set(key, xyz.ravel())
    if ob.type == 'CURVES':
        warp(ob.data.attributes['position'].data, 'vector')
        radii = ob.data.attributes.get('radius')
        if radii:
            buf = np.empty(len(radii.data),dtype='f')
            radii.data.foreach_get('value',buf)
            buf *= .86 if ob.name=='Fitted brow strands' else 1.31
            radii.data.foreach_set('value',buf)
    elif ob.type == 'MESH':
        warp(ob.data.vertices, 'co')
        if ob.data.shape_keys:
            for shape in ob.data.shape_keys.key_blocks:
                warp(shape.data, 'co')
        ob.data.update()


def proportion(rig):
    attachments = []
    for ob in rig.children_recursive:
        if ob.hide_render or ob.name.startswith('Sneaker.'):
            continue
        local = rig.matrix_world.inverted() @ ob.matrix_world
        if ob.parent_type=='BONE':
            attachments.append((ob,ob.matrix_world.copy()))
        transform_data(ob,local)
    # Move joint origins and tails with the rest geometry. Preserve roll.
    rig.hide_viewport = False
    rig.hide_set(False)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    bones = list(rig.data.edit_bones)
    q = figure(np.array([tuple(v) for bone in bones for v in (bone.head,bone.tail)]))
    for bone,(a,b) in zip(bones,q.reshape(-1,2,3)):
        bone.head, bone.tail = a,b
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.context.view_layer.update()
    for ob,mat in attachments:
        ob.matrix_world = mat
    rig.scale = (SCALE,)*3
    rig.data.pose_position = 'POSE'
    rig.hide_set(True)
    bpy.context.view_layer.update()


def surface(scene):
    body = scene.objects['Ty for Genesis 9 Mesh']
    # A soft malar flush on the fitted mesh, independent of its texture.
    x,y,z = np.array([tuple(v.co) for v in body.data.vertices]).T*1000
    cheek = np.exp(-((abs(x)-43)/24)**2-((z-1565)/22)**2)*fade((-y-39)/29)
    lip = np.exp(-(x/24)**2-((z-1532)/10)**2)*fade((-y-90)/10)
    eye = np.exp(-((abs(x)-30)/24)**2-((z-1602)/20)**2)*fade((-y-53)/29)
    pigment = np.ones((len(x),4),dtype='f')
    pigment[:,:3] += cheek[:,None]*[.14,-.14,-.12] + lip[:,None]*[.04,-.14,-.045] + eye[:,None]*[.09,.11,.1]
    attr = body.data.attributes.new('Skin warmth','FLOAT_COLOR','POINT')
    attr.data.foreach_set('color',pigment.ravel())
    materials = [m for m in body.data.materials if 'four maps' in m.name]
    assert len(materials)==4
    for mat in materials:
        tree = mat.node_tree
        for n in tree.nodes:
            if n.type != 'TEX_IMAGE':
                continue
            src = Path(bpy.path.abspath(n.image.filepath))
            dst = src.parent.parent/'Feminine_02'/src.name.replace('Masculine01','Feminine02')
            assert dst.exists(), str(dst)
            tex = bpy.data.images.load(str(dst),check_existing=False)
            tex.colorspace_settings.name = n.image.colorspace_settings.name
            n.image = tex
            if '_D_' in dst.name:
                tree.nodes.active = n
        tree.nodes['Tangent space'].inputs['Strength'].default_value = .34
        tree.nodes['Diffuse adjustment'].inputs[2].default_value = .015
        tree.nodes['Complexion'].inputs[2].default_value = (1.09,.96,.91,1.)
        tree.nodes['Skin'].inputs['Subsurface Scale'].default_value = .00077
        if 'Head' in mat.name:
            from tutorial_skin import Graph
            graph = Graph(tree)
            tint = graph.make('Attribute','Cheek tone',-105,1110)
            tint.attribute_name = attr.name
            skin = tree.nodes['Skin']
            color = skin.inputs['Base Color'].links[0].from_socket
            graph.put(skin,'Base Color',graph.multiply(color,tint.outputs['Color'],'Warmth',214,1060))
    eyes = scene.objects['Genesis 9 Eyes Mesh']
    centre = figure(np.array([[.03232,-.086,1.60053]]))[0]*SCALE*1000
    eyes['iris_preview'] = [centre[0],centre[2],.957,1.1]
    eyes['iris_color'] = [.083,.044,.017]
    for im in list(bpy.data.images):
        if im.name=='Genesis9_Eyes_Iris_10':
            file = Path(bpy.path.abspath(im.filepath))
            other = bpy.data.images.load(str(file.with_name('Genesis9_Eyes_Iris_16.png')))
            im.user_remap(other)
    brow = scene.objects['Fitted brow strands'].data.materials[0]
    brow.diffuse_color = (.152,.078,.036,1.)
    for n in brow.node_tree.nodes:
        if n.type=='BSDF_HAIR_PRINCIPLED':
            n.inputs['Color'].default_value = (.057,.024,.012,1.)


def reset(scene):
    rig = scene.objects['Ty for Genesis 9']
    for obj in (rig,rig.parent,scene.camera):
        obj.animation_data_clear()
    rig.parent.matrix_basis = Matrix.Identity(4)
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    rig.data.pose_position = 'REST'
    bpy.context.view_layer.update()
    return rig


def bake(scene, rig, take):
    assert len(take)==62 and len(rig.data.bones)==236
    def rest(name):
        return rig.data.bones[name].head_local.copy()
    # Keep both captured cycles. Reduce reach and allow room for sleeves.
    data = walk.targets(scene,rest,take,stride=STRIDE)
    scene.frame_start,scene.frame_end = 1,3*len(take)
    scene.render.fps,scene.render.fps_base = FPS,1.
    scene['walk_cycle'] = [float(FPS),float(len(take)),2*STRIDE]
    scene['walk_camera_scale'] = .632
    root, camera = rig.parent, scene.camera
    camera.data.lens = 56
    previous = {}
    for i in range(scene.frame_end+1):
        frame = i+1
        j = (i+6)%len(take)
        pos = V((-.42,2.45-SCALE*STRIDE*i/walk.PERIOD,0.))
        root.location = pos
        root.keyframe_insert('location',frame=frame)
        walk.pose(rig,rest,frame,previous,take[j],data[j],clearance=.091)
        angle = -.22-1.35*ease((i-28)/88.)
        camera.location = pos + rz(angle) @ V((0.,-2.48,.70))
        target = pos+V((0.,-.025,.565))
        camera.rotation_euler = (target-camera.location).to_track_quat('-Z','Y').to_euler()
        camera.keyframe_insert('location',frame=frame)
        camera.keyframe_insert('rotation_euler',frame=frame)
    scene.frame_set(1)
    scene['review'] = 'Junior courtyard study | CMU 08_03 adapted | private review only'
    scene.render.resolution_x,scene.render.resolution_y = 640,800
    scene.render.resolution_percentage = 100
    scene.cycles.samples = 8
    scene.render.filepath = '//Frames/Junior-'
    scene.render.use_persistent_data = True



def build(source, take, folder):
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    assert source.is_file() and take.is_file()
    folder.mkdir(exist_ok=True,parents=True)
    dst = folder/'Junior.blend'
    assert not dst.exists() and not (folder/'Walk.blend').exists()
    bpy.ops.wm.open_mainfile(filepath=str(source),load_ui=False,use_scripts=False)
    scene = bpy.context.scene
    assert scene['review'].startswith('Generic Ty in courtyard | CMU')
    import junior_groom, junior_knit, walk_preview
    rig = reset(scene)
    surface(scene)
    costume = junior_knit.dress(rig)
    hair = junior_groom.groom(rig)
    assert len(costume)==3 and len(hair)==4
    bpy.context.view_layer.update()
    proportion(rig)
    bake(scene,rig,json.loads(take.read_text()))
    # Keep a small fill relative to the subject as it crosses the court.
    window = bpy.data.objects.new('Sky reflection',bpy.data.lights.new('Sky reflection','AREA'))
    scene.collection.objects.link(window)
    window.parent = rig.parent
    window.data.shape = 'RECTANGLE'
    window.data.size,window.data.size_y = .125,.082
    window.data.energy = 4.9
    window.location = V((-.36,-1.16,1.42))
    window.rotation_euler = (V((0.,0.,1.))-window.location).to_track_quat('-Z','Y').to_euler()
    # A second area light is restricted to reflections in the tear film.
    eyes = scene.objects['Genesis 9 Eyes Mesh']
    window = window.copy()
    window.data = window.data.copy()
    scene.collection.objects.link(window)
    window.name = 'Small window'
    eye_light = bpy.data.collections.new('Eye reflection')
    eye_light.objects.link(eyes)
    window.light_linking.receiver_collection = eye_light

    from tutorial_skin import Graph
    for side in ['Left','Right']:
        graph = Graph(eyes.material_slots['EyeMoisture '+side+'-1'].material.node_tree)
        gloss = graph.make('BsdfAnisotropic','Window reflection',-540,-1100)
        graph.put(gloss,'Roughness',.055)
        graph.put(gloss,'Color',(.026,.026,.026,1.))
        wet = graph.make('AddShader','Wet surface',-180,-1110)
        graph.put(wet,0,graph.t.nodes['Tear film'].outputs[0])
        graph.put(wet,1,gloss.outputs[0])
        graph.put(graph.t.nodes['Transmit light'],1,wet.outputs[0])

    window.data.size,window.data.size_y = .236,.158
    window.data.energy = 25.
    window.visible_diffuse = False
    window.visible_transmission = False
    window.location = V((-.59,-.95,1.28))
    window.rotation_euler = (V((0.,0.,1.))-window.location).to_track_quat('-Z','Y').to_euler()
    scene.cycles.max_bounces = 5
    scene.cycles.transparent_max_bounces = 12
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    bpy.context.preferences.filepaths.save_version = 0
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                space = area.spaces.active
                space.shading.type = 'SOLID'
                space.overlay.show_overlays = False
                space.region_3d.view_perspective = 'CAMERA'
                space.region_3d.view_camera_zoom = 0.
    bpy.ops.wm.save_as_mainfile(filepath=str(dst),compress=True,relative_remap=True)
    walk_preview.configure(scene)
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Walk.blend'),compress=True,relative_remap=True)


if __name__=='__main__':
    build(*(Path(a).resolve() for a in sys.argv[sys.argv.index('--')+1:]))
