"""Clothed Ty material comparison, working only on the fitted private .blend."""
import bpy
import math
import sys
from pathlib import Path
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from tutorial_skin import Graph
from tutorial_maps import four_maps


def studio(scene, angle, width, samples, target):
    # Keep the camera, HDRI orientation, exposure and light sizes fixed between tests.
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.use_adaptive_sampling = False
    scene.cycles.seed = 33
    scene.cycles.max_bounces = 9
    scene.cycles.transparent_max_bounces = 24
    scene.cycles.transmission_bounces = 6
    scene.cycles.diffuse_bounces = 3
    scene.cycles.glossy_bounces = 4
    scene.cycles.sample_clamp_indirect = 6
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.render.resolution_percentage = 100
    scene.render.resolution_x = width
    scene.render.resolution_y = round(width*1.125)
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGB'
    scene.render.film_transparent = False
    scene.render.filepath = str(target)
    world = scene.world = bpy.data.worlds.new('Soft daylight')
    t = world.node_tree
    t.nodes.clear()
    g = Graph(t)
    hdri = g.make('TexEnvironment', 'Window fill', -610, 100)
    hdri.image = bpy.data.images.load(str(Path(bpy.utils.system_resource('DATAFILES'))/
                                      'studiolights/world/interior.exr'))
    cam_ray = g.make('LightPath', 'Backdrop only', -630, 456)
    mix = g.make('MixRGB', 'Slate', -270, 230)
    g.put(mix, 0, cam_ray.outputs['Is Camera Ray'])
    g.put(mix, 1, hdri.outputs[0])
    g.put(mix, 2, (.35, .43, .54, 1))
    bg = g.make('Background','Interior', -12, 235)
    g.put(bg, 0, mix.outputs[0])
    g.put(bg, 1, .22)
    g.put(g.make('OutputWorld','Surface', 242, 236), 0, bg.outputs[0])
    look = Vector((0, -.052, 1.511))

    def place(data, p):
        ob = bpy.data.objects.new(data.name, data)
        scene.collection.objects.link(ob)
        ob.location = p
        ob.rotation_euler = (look-ob.location).to_track_quat('-Z','Y').to_euler()
        return ob

    def soft(name, p, size, power, color, aspect):
        lamp = bpy.data.lights.new(name, 'AREA')
        lamp.energy, lamp.color = power, color
        lamp.shape, lamp.size, lamp.size_y = 'RECTANGLE', size, size*aspect
        place(lamp, p)

    soft('Daylight', (-.525, -.74, 1.895), .52, 16., (1,.93,.85), 1.44)
    soft('Window pane', (-.195, -.89, 1.69), .067, 3., (1., .99, .97), 1.39)
    soft('Card', (.52, -.62, 1.56), .8, 6., (.71,.83,1.), 1.12)
    soft('Hair light', (.315, .342, 1.932), .36, 12., (1.,.876,.743), 1.76)
    lens = bpy.data.cameras.new('Portrait')
    lens.lens = 105
    a = math.radians(angle)
    scene.camera = place(lens, look+Vector((1.03*math.sin(a),-1.03*math.cos(a),.022)))


def brow_hair(scene):
    # The 06 fiber mesh has 975 separate strips. Reconstruct the six original
    # cross sections per hair, preserving the actual fitted arch and direction.
    import numpy as np
    from portrait_fit import groom
    o = scene.objects['G9 Eyebrows Fiber Style 06 Mesh']
    me = o.data
    assert len(me.polygons) == 975*15 and len(me.vertices) == 975*24
    polys = np.array([p.vertices[:] for p in me.polygons]).reshape(975,5,12)
    verts = np.array([(o.matrix_world @ v.co)[:] for v in me.vertices])
    roots = []
    for strip in polys:
        rows = [set(row) for row in strip]
        rings = [rows[0]-rows[1]] + [a & b for a,b in zip(rows,rows[1:])] + [rows[-1]-rows[-2]]
        assert all(len(s)==4 for s in rings)
        samples = verts[[list(s) for s in rings]]
        if np.ptp(samples[0], axis=0).sum() < np.ptp(samples[-1], axis=0).sum():
            samples = samples[::-1]
        roots.append(samples.mean(axis=1))
    u = np.linspace(0,1,6)[None,:]
    r = np.random.default_rng(21).uniform(.000049,.000084,(975,1))*(1-.93*u**1.8)
    groom(scene, 'Fitted brow strands', [np.array(roots)], [r], (.009,.004,.0025), .467)
    o.hide_render = True
    o.hide_set(True)


def customise(skin):
    body = bpy.data.objects['Ty for Genesis 9 Mesh']
    for region, tile in [('Head',1001),('Body',1002)]:
        paths = [skin/f'G9Masculine01_{region}_{slot}_{tile}.jpg' for slot in ('D','NM','R','SO')]
        assert all(p.is_file() for p in paths)
        mat = four_maps(paths)
        mat.name = f'Ty | {region} | four maps'
        mat.node_tree.nodes['Complexion'].inputs[2].default_value = (.88,.797,.719,1.)
        body.material_slots[region].material = mat
    brow_hair(bpy.context.scene)
    for m in bpy.data.materials:
        if m.name.startswith('EyeMoisture'):
            for n in m.node_tree.nodes:
                if n.type == 'NORMAL_MAP':
                    n.inputs['Strength'].default_value = .065
                if n.type == 'GROUP' and 'Thin Wall' in n.name:
                    n.inputs['Glossy Roughness'].default_value = .022
        if m.name.startswith('Eyelashes'):
            tree = m.node_tree
            n = next(n for n in tree.nodes if n.type == 'GROUP' and 'Transparent' in n.name)
            print('Lash connections', [(s.name,s.is_linked) for s in n.inputs])
            pin = next((s for s in n.inputs if s.is_linked and s.type in ('VALUE','RGBA')), None)
            if pin:
                g = Graph(tree)
                factor = .32 if 'Lower' in m.name else .64
                g.put(n, pin.name, g.ramp(pin.links[0].from_socket, 'Soft lash edge',
                              n.location.x-290, n.location.y-315, (0.,0.),(1.,factor)))


def clearance(scene):
    from mathutils.bvhtree import BVHTree
    body = scene.objects['Ty for Genesis 9 Mesh']
    tee = scene.objects['G9 Base Shirt Mesh']
    wrap = tee.modifiers.new('Shirt clearance', 'SHRINKWRAP')
    wrap.target = body
    wrap.wrap_method = 'NEAREST_SURFACEPOINT'
    wrap.wrap_mode = 'OUTSIDE'
    wrap.offset = .003
    bpy.context.view_layer.update()
    deps = bpy.context.evaluated_depsgraph_get()
    tree = BVHTree.FromObject(body, deps)
    transform = body.matrix_world.inverted() @ tee.matrix_world
    gaps = []
    for v in tee.evaluated_get(deps).data.vertices:
        if (tee.matrix_world @ v.co).z < 1.23:
            continue
        p = transform @ v.co
        q, normal, _, _ = tree.find_nearest(p)
        gaps.append((p-q).dot(normal))
    print('Upper shirt check',len(gaps),min(gaps),sum(d<0 for d in gaps),flush=True)


def main():
    model, library, image, version, width, samples, angle = sys.argv[sys.argv.index('--')+1:]
    image = Path(image).resolve()
    assert version in ('before','after','hair') and image.suffix == '.png'
    assert not image.exists() and not image.with_suffix('.blend').exists()
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    bpy.ops.wm.open_mainfile(filepath=str(Path(model).resolve()), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    assert scene.get('review','').startswith('Genesis 9 stock')
    for garment in ['G9 Base Shirt Mesh','G9 Base Shorts Mesh']:
        ob = scene.objects[garment]
        assert ob.type=='MESH' and not ob.hide_render and not ob.hide_get()
    for ob in scene.objects:
        if ob.type == 'MESH':
            for mod in ob.modifiers:
                if mod.type == 'SUBSURF':
                    print('Subdivision', ob.name, mod.levels, mod.render_levels, flush=True)
                    mod.render_levels = min(mod.render_levels, 2 if 'Genesis 9 Mesh' in ob.name else 1)
                    mod.quality = 3
            print('Geometry',ob.name, len(ob.data.edges),len(ob.data.polygons),
                  [(m.type,m.name) for m in ob.modifiers], flush=True)
        if ob.type == 'ARMATURE':
            print('Expression properties', [k for k in ob.keys() if 'smil' in k.lower() or 'happy' in k.lower()])
        if ob.type == 'MESH' and ob.data.shape_keys:
            print('Morphs', [k.name for k in ob.data.shape_keys.key_blocks][:40])
    clearance(scene)
    studio(scene, float(angle), int(width), int(samples), image)
    if version != 'before':
        customise(Path(library)/'Runtime/Textures/DAZ/Characters/Genesis9/Base/Masculine_01')
    if version == 'hair':
        from genesis_groom import crop
        crop(scene)
    scene.render.use_simplify = True
    scene.render.simplify_subdivision_render = 2
    if hasattr(scene.cycles,'texture_limit_render'):
        scene.cycles.texture_limit_render = '2048'
    sys.stdout.flush()
    if int(samples) >= 24:
        for screen in bpy.data.screens:
            for area in screen.areas:
                if area.type == 'VIEW_3D':
                    view = area.spaces.active
                    view.region_3d.view_perspective = 'CAMERA'
                    view.overlay.show_overlays = False
        # The local Daz library supplies original image files.
        bpy.ops.wm.save_as_mainfile(filepath=str(image.with_suffix('.blend')), compress=True, relative_remap=True)
    bpy.ops.render.render(write_still=True)
    assert image.is_file()


if __name__ == '__main__':
    main()
