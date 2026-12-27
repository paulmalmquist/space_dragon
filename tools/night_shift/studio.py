"""Matched Cycles proof images. These are studio sets, never game captures."""
import math
import os
import bpy
from mathutils import Vector
from finish import reset, readback, meshes, wood, align, author, STREET, SURFACES
from exam import strip_comments


BAYS = {'fence': 3.0, 'pickets': 2.12}


def surface(name, colour, rough=.68, scan=None, tiles=(1, 1), calm=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    shader = nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*colour, 1)
    shader.inputs['Roughness'].default_value = rough
    if scan:
        scale = nodes.new('ShaderNodeMapping')
        scale.inputs['Scale'].default_value = (*tiles, 1)
        links.new(nodes.new('ShaderNodeTexCoord').outputs['UV'], scale.inputs[0])
        def sample(channel):
            tex = nodes.new('ShaderNodeTexImage')
            tex.image = bpy.data.images.load(str(SURFACES/f'{scan}-{channel}.webp'))
            if channel == 'normal':
                tex.image.colorspace_settings.name = 'Non-Color'
            links.new(scale.outputs[0], tex.inputs[0])
            return tex.outputs[0]
        tint = nodes.new('ShaderNodeVectorMath')
        tint.operation = 'MULTIPLY'
        tint.inputs[1].default_value = colour
        if calm:                                             # keep a quarter of a blotchy scan's contrast
            tint.operation = 'MULTIPLY_ADD'
            tint.inputs[1].default_value = [c*.25 for c in colour]
            tint.inputs[2].default_value = calm
        links.new(sample('albedo'), tint.inputs[0])
        links.new(tint.outputs[0], shader.inputs['Base Color'])
        n = nodes.new('ShaderNodeNormalMap')
        n.inputs['Strength'].default_value = .55
        links.new(sample('normal'), n.inputs['Color'])
        links.new(n.outputs[0], shader.inputs['Normal'])
    return mat


def board(at, dims, mat):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at)
    bpy.context.object.dimensions = dims
    bpy.context.object.data.materials.append(mat)


def plane(at, dims, mat, wall=False):
    bpy.ops.mesh.primitive_plane_add(size=1, location=at,
                                    rotation=(math.pi/2 if wall else 0, 0, 0))
    bpy.context.object.scale = (*dims, 1)
    bpy.context.object.data.materials.append(mat)


def light(pos, aim, width, height, watts, tint):
    bpy.ops.object.light_add(type='AREA', location=pos)
    obj = bpy.context.object
    obj.rotation_euler = (Vector(aim)-obj.location).to_track_quat('-Z', 'Y').to_euler()
    obj.data.shape = 'RECTANGLE'
    obj.data.size, obj.data.size_y = width, height
    obj.data.energy, obj.data.color = watts, tint


def space(scene):
    """Low orbit: a blue world below, its thin air, a few rocks, and stars."""
    import random
    from mathutils import noise
    rng = random.Random(4)
    scene.world.color = (.0015,.0022,.005)

    def ball(at, radius, mat, seg=96):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg//2, radius=radius, location=at)
        bpy.ops.object.shade_smooth()
        bpy.context.object.data.materials.append(mat)
        return bpy.context.object

    world = bpy.data.materials.new('World below')
    world.use_nodes = True
    nodes, links = world.node_tree.nodes, world.node_tree.links
    cloud, ramp = nodes.new('ShaderNodeTexNoise'), nodes.new('ShaderNodeValToRGB')
    cloud.inputs['Scale'].default_value, cloud.inputs['Detail'].default_value = .11, 9
    links.new(nodes.new('ShaderNodeTexCoord').outputs['Object'], cloud.inputs[0])
    links.new(cloud.outputs[0], ramp.inputs[0])
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[0].color = .46, (.012,.055,.13,1)
    ramp.color_ramp.elements[1].position, ramp.color_ramp.elements[1].color = .63, (.75,.80,.84,1)
    links.new(ramp.outputs[0], nodes['Principled BSDF'].inputs['Base Color'])
    nodes['Principled BSDF'].inputs['Roughness'].default_value = .65
    ball((13,-70,-88), 60, world, 192)
    air = bpy.data.materials.new('Air')
    air.use_nodes = True
    nodes, links = air.node_tree.nodes, air.node_tree.links
    nodes.remove(nodes['Principled BSDF'])
    rim, mix = nodes.new('ShaderNodeLayerWeight'), nodes.new('ShaderNodeMixShader')
    rim.inputs['Blend'].default_value = .12
    glow = nodes.new('ShaderNodeEmission')
    glow.inputs['Color'].default_value, glow.inputs['Strength'].default_value = (.16,.44,1,1), 1.1
    links.new(rim.outputs['Facing'], mix.inputs[0])
    links.new(nodes.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[1])
    links.new(glow.outputs[0], mix.inputs[2])
    links.new(mix.outputs[0], nodes['Material Output'].inputs['Surface'])
    ball((13,-70,-88), 60.9, air, 192)
    stone = surface('Rock', (.20,.17,.145), .92)
    for at, size in (((14.2,-10.6,-1.9),1.05), ((19.4,-21.6,-2.9),.95), ((10.6,-33.2,-3.6),2.0), ((25.5,-24.5,-6.4),.7)):
        rock = ball(at, 1, stone, 64)
        turn = Vector([rng.uniform(0,50) for _ in range(3)])
        for v in rock.data.vertices:
            v.co *= size*(1+.30*noise.fractal(v.co*1.1+turn,1,2,6,noise_basis='PERLIN_ORIGINAL'))
    star = bpy.data.materials.new('Star')
    star.use_nodes = True
    star.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value = (.9,.94,1,1)
    star.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 2.2
    verts, faces = [], []
    for _ in range(620):
        d = Vector((rng.gauss(0,1),-abs(rng.gauss(0,1))-.1,rng.gauss(0,1)))
        c, r, k = d.normalized()*170, rng.choice((.07,.07,.10,.16)), len(verts)
        verts += [c+Vector(p)*r for p in ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1))]
        faces += [tuple(k+i for i in f) for f in ((0,2,4),(2,1,4),(1,3,4),(3,0,4),(2,0,5),(1,2,5),(3,1,5),(0,3,5))]
    data = bpy.data.meshes.new('Stars')
    data.from_pydata(verts, [], faces)
    data.materials.append(star)
    scene.collection.objects.link(bpy.data.objects.new('Stars', data))
    bpy.ops.object.light_add(type='SUN')
    sun = bpy.context.object
    sun.rotation_euler = Vector((5.5,-4.2,-5.2)).to_track_quat('-Z','Y').to_euler()
    sun.data.energy, sun.data.angle, sun.data.color = 3.4, .03, (1,.95,.88)
    # Wide soft lights, because bare metal shows whatever is around it.
    light((-4.5,4,4.5),(0,0,.4),5,4,820,(1,.95,.87))
    light((1.5,2.5,-4.5),(0,0,.4),7,6,330,(.36,.60,1))
    light((4.5,-4,3.4),(0,0,.4),4,2,520,(.80,.89,1))
    light((3.6,5.6,1.2),(0,0,.4),2.2,4.2,300,(1,.93,.84))


def bush(at, size, mat, rng):
    """One clipped plant: a lumpy ball, wide or tall as asked."""
    from mathutils import noise
    bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=20, radius=.5, location=at)
    o = bpy.context.object
    turn = Vector([rng.uniform(0, 50) for _ in range(3)])
    for v in o.data.vertices:
        big, small = noise.noise(v.co*4+turn), noise.noise(v.co*17+turn)
        v.co *= 1+.16*big+.13*small
        v.co = Vector((v.co.x*size[0], v.co.y*size[1], v.co.z*size[2]))
    bpy.ops.object.shade_smooth()
    o.data.materials.append(mat)


def outdoors(scene, key, neutral):
    """A sunny Florida verge: road, grass, sidewalk and hedge. The steel fence stands on a store's concrete."""
    import random
    rng = random.Random(7)
    scene.world.use_nodes = True
    nodes, links = scene.world.node_tree.nodes, scene.world.node_tree.links
    air = nodes.new('ShaderNodeTexSky')
    kinds = air.bl_rna.properties['sky_type'].enum_items.keys()
    air.sky_type = next(k for k in ('NISHITA', 'SINGLE_SCATTERING') if k in kinds)
    air.sun_disc = False
    air.sun_elevation, air.sun_rotation = math.radians(41), math.radians(-128 if not neutral else 128)
    links.new(air.outputs[0], nodes['Background'].inputs['Color'])
    nodes['Background'].inputs['Strength'].default_value = .105
    bpy.ops.object.light_add(type='SUN')
    sun = bpy.context.object
    side = 1 if not neutral else -1
    sun.rotation_euler = Vector((-.60*side, .46, -.66)).to_track_quat('-Z', 'Y').to_euler()
    sun.data.energy, sun.data.angle, sun.data.color = 3.1, .0093, (1, .945, .86)
    if neutral:
        plane((0, 0, 0), (100, 100), surface('Cyclorama', (.40, .41, .41)))
        return
    leaf = [surface('Leaf', c, .62, 'grass', (9, 5)) for c in ((.62, 1.45, .38), (.78, 1.62, .40), (.48, 1.20, .42), (.98, 1.62, .42))]
    if key == 'pickets':
        plane((0, 0, 0), (60, 60), surface('Yard', (1.9, 1.86, 1.78), .85, 'concrete', (24, 24), (.250, .243, .225)))
        for row in range(3):
            for i in range(-9, 10):
                tall = rng.uniform(.7, 1.9) if row else rng.uniform(.5, 1.1)
                x, y = i*.82+rng.uniform(-.15, .15), 1.5+row*1.7
                board((x, y, .15), (.34, .34, .30), surface('Pot', (.045, .042, .040), .7))
                bush((x, y, .28+tall/2), (rng.uniform(.6, .95), rng.uniform(.6, .9), tall), leaf[rng.randrange(4)], rng)
        plane((0, 11, 3.6), (60, 7.2), surface('Store', (.60, .55, .47), .85, 'plaster', (20, 3)), True)
        return
    plane((0, 0, 0), (120, 120), surface('Verge', (1.02, 1.62, .66), .9, 'grass', (75, 75)))
    plane((0, -14.95, .004), (120, 26.8), surface('Street', (1.05, 1.05, 1.06), .78, 'asphalt', (45, 10)))
    board((0, -1.50, .015), (120, .16, .05), surface('Edge', (.46, .45, .42), .85))
    behind = 1.32 if key == 'fence' else 4.6
    if key != 'fence':
        for i in range(-16, 17):
            board((i*1.52, 2.54, .02), (1.507, 1.4, .06), surface('Walk', (2.1, 2.05, 1.95), .85, 'concrete', (.6, .6), (.285, .277, .255)))
    for i in range(-30, 31):
        bush((i*.55+rng.uniform(-.08, .08), behind+.45+rng.uniform(-.06, .06), .62), (.95, 1.0, rng.uniform(1.25, 1.42)), leaf[rng.randrange(3)], rng)
    for i in range(-5, 6):
        x, y, tall = i*6.4+rng.uniform(-1.6, 1.6), 17+rng.uniform(-2, 3), rng.uniform(5.5, 8.5)
        for _ in range(7):
            bush((x+rng.uniform(-1.6, 1.6), y+rng.uniform(-1, 1), tall*.62+rng.uniform(-1.1, 1.5)), (rng.uniform(2.6, 3.8), 3, rng.uniform(2.0, 3.0)), leaf[rng.randrange(4)], rng)
        board((x, y, tall*.27), (.28, .28, tall*.54), surface('Trunk', (.17, .13, .10), .9))


def row(scene, long):
    """One bay of fence says little, so show ten, today's and the new one alike.

    A bay has a post at both ends. Two in the same place would go black here, so each bay leaves its second to the next.
    """
    import bmesh
    for part in meshes():
        bm = bmesh.new()
        bm.from_mesh(part.data)
        left = {v for v in bm.verts if v.co.x < long/2-.12}
        edge = list(left)
        while edge:
            near = {e.other_vert(v) for v in edge for e in v.link_edges}-left
            left |= near
            edge = list(near)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in left], context='VERTS')
        short = part.data.copy()
        bm.to_mesh(short)
        bm.free()
        for i in range(-5, 4):
            if len(short.polygons):
                bay = bpy.data.objects.new('Bay', short)
                bay.location.x = i*long
                scene.collection.objects.link(bay)
        part.location.x = 4*long


def surroundings(scene, key, neutral):
    if key in STREET:
        scene.world = bpy.data.worlds.new('Day')
        return outdoors(scene, key, neutral)
    car = key in ('traffic', 'sedan', 'van')
    scene.world = bpy.data.worlds.new('Day')
    scene.world.color = (.27,.32,.41) if car or neutral else (.095,.116,.15)
    if neutral:
        plane((0,0,0), (100,100), surface('Cyclorama', (.48,.49,.49)))
    elif key == 'fighter':
        space(scene)
    elif car:
        plane((0,0,0), (150,150), surface('Street', (.72,.73,.75),.76,'asphalt',(55,55)))
        board((0,5,.08), (100,.24,.16), surface('Kerb',(.50,.48,.45)))
        board((0,6.62,.06), (100,3,.14), surface('Sidewalk',(.35,.35,.34)))
        board((0,8.2,1.9), (100,.25,3.8), surface('Concrete',(.32,.35,.36)))
        for i in range(-20,21):
            board((i*1.25,8.05,1.9), (.018,.08,3.8), surface('Joint',(.14,.16,.16)))
    else:
        depth = {'tv':.158, 'sofa':.76, 'desk':1.87, 'shelves':.145}[key]
        plane((0,-1,0), (13,10), surface('Oak',(.92,.72,.58),.46,'wood',(7,5.4)))
        plane((0,depth,2), (12,4), surface('Plaster',(.83,.79,.72),.8,'plaster',(6,2)),True)
        trim = surface('Trim', (.81,.75,.67),.42)
        board((0,depth-.012,.055), (12,.024,.11),trim)
        board((0,depth-.014,.113), (12,.029,.009),trim)
        if key == 'desk':
            # Both bookcases are the original code versions in both desk shots.
            import furniture
            for dx in (-2.05, 2.05):
                prior = set(meshes())
                furniture.build('shelves', True)
                for part in set(meshes())-prior:
                    part.location += Vector((dx, 1.72, 0))
            board((0,1.82,1.45),(2.3,.06,1.80),trim)
            for i in range(8):
                board((0,1.77,.75+.209*i),(2.10,.036,.159), surface('Blind',(.56,.53,.49)))
        if key in ('tv','shelves'):
            board((-1.52,depth-.026,1.5),(.073,.05,3),trim)
    if car:
        light((4,-3,6),(0,0,.6),5,2,850,(1,.92,.76))
        light((-3,1,4),(0,0,.5),5,.65,980,(.84,.92,1))
        light((2,4,3),(0,0,.6),4,1.5,620,(.78,.87,1))
        light((0,-5,1.5),(0,0,.8),4,.6,165,(1,.97,.93))
    elif key == 'fighter':
        if neutral:
            light((-3,4,5),(0,0,.4),3,4,560,(1,.99,.98))
            light((4,1,3),(0,0,.4),3,4,270,(.88,.92,1))
    elif neutral:
        light((-3,-4,5),(0,0,1),3,4,495,(1,.99,.98))
        light((4,-1,3),(0,0,.5),3,4,240,(.88,.92,1))
    else:
        light((-2.75,-1.28,2.5),(0,0,.69),.84,1.62,211,(1,.72,.49))
        light((3.1,-2.4,2.75),(0,0,.85),2.35,2.6,141,(.65,.81,1))
        light((0,-3.1,2.55),(0,0,.85),3,1,47,(1,.95,.87))
        light((-.4,-.08,3.2),(0,0,.2),1.15,.48,44,(1,.93,.78))


def render(path, key, neutral):
    scene = bpy.context.scene
    if key in BAYS:
        row(scene, BAYS[key])
    surroundings(scene, key, neutral)
    # Camera, light, exposure and framing are fixed for each pair.
    pos, z, lens = {
        'sofa': ((1.56,-3.68,1.36),.56,39),
        'desk': ((1.45,-3.79,1.93),.88,37),
        'shelves': ((1.09,-3.68,1.47),1.19,40),
        'tv': ((-1.24,-3.52,1.41),1.01,40),
        'traffic': ((6.53,-6.27,2.62),.87,53),
        'fighter': ((-2.85,4.15,2.30),.42,46),
        'sedan': ((6.35,-6.10,2.25),.66,54),
        'van': ((6.75,-6.45,2.60),.93,52),
        'mailbox': ((1.62,-2.50,1.58),.86,47),
        'bin': ((1.55,-2.30,1.60),.50,50),
        'pole': ((2.00,-4.15,1.62),3.40,20),
        'fence': ((2.75,-3.55,1.52),.72,36),
        'pickets': ((3.30,-5.90,1.62),2.62,25),
    }[key]
    if neutral:
        pos = (-pos[0],pos[1],pos[2]+.45)
    bpy.ops.object.camera_add(location=pos)
    cam = scene.camera = bpy.context.object
    cam.rotation_euler = (Vector((0,0,z))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.lens = lens
    scene.view_settings.view_transform = 'AgX'
    scene.render.image_settings.file_format = 'JPEG'
    scene.render.image_settings.quality = 95
    tall = key in ('shelves', 'pole', 'pickets')
    scene.render.resolution_x = 816 if tall else 1024
    scene.render.resolution_y = 968 if tall else 832 if key == 'tv' else 690
    scene.render.resolution_percentage = 57 if neutral else 100
    scene.cycles.samples = 16 if neutral else 64
    if os.getenv('PROOF_QUICK'):
        scene.cycles.samples = 4
        scene.render.resolution_percentage = 45
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    strip_comments(path)


def preview(brief, out, work):
    key = brief['id']
    for neutral in (False, True):
        for old, label in [(True,'before'), (False,'after')]:
            if old:
                reset()
                author(key, True, work)
                wood(key, True)
                align(meshes(), brief['size'], .08)
            else:
                readback(out/'lod0.gltf')
            render(work / (label + ('-neutral' if neutral else '') + '.jpg'), key, neutral)
