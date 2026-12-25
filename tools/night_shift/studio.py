"""Matched Cycles proof images. These are studio sets, never game captures."""
import math
import os
import bpy
from mathutils import Vector
from finish import reset, readback, meshes, wood, align, author, SURFACES
from exam import strip_comments


def surface(name, colour, rough=.68, scan=None, tiles=(1, 1)):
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


def surroundings(scene, key, neutral):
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
    scene.render.resolution_x = 1024 if key != 'shelves' else 816
    scene.render.resolution_y = 968 if key == 'shelves' else 832 if key == 'tv' else 690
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
