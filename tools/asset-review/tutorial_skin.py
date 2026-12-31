"""Photo 5 local Cycles experiment, SD-200. See portraits.md for provenance.
Run with Blender --factory-startup --offline-mode -b -P thisfile -- source.glb
output.png width samples azimuth control|skin|portrait|body. Never modifies a source.
"""
import sys
import hashlib
import runpy
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
SOURCES = {
    'photo-5-everyday.glb': '1a59ed5c63feb14e6ebbd413bb57d60228248d712b97749c7e8416a59820445c',
    'photo-5-suit.glb': '361e1aa6ca3c6cd61a26dc606faaa397ca0a6fefea87d755129483675489eab6',
}


class Graph:
    def __init__(self, tree):
        self.t = tree

    def make(self, kind, label, x, y):
        n = self.t.nodes.new('ShaderNode' + kind)
        n.label = n.name = label
        n.location = x, y
        n.width = 185
        return n

    def put(self, node, name, source):
        pin = node.inputs[name]
        if isinstance(source, bpy.types.NodeSocket):
            self.t.links.new(source, pin)
        else:
            for link in list(pin.links):
                self.t.links.remove(link)
            pin.default_value = source

    def ramp(self, source, name, x, y, a, b):
        n = self.make('ValToRGB', name, x, y)
        n.width = 235
        self.put(n, 0, source)
        for elem, (pos, level) in zip(n.color_ramp.elements, (a, b)):
            elem.position = pos
            elem.color = level, level, level, 1
        n.color_ramp.interpolation = 'EASE'
        return n.outputs[0]

    def noise(self, source, label, x, y, scale, detail):
        n = self.make('TexNoise', label, x, y)
        self.put(n, 'Vector', source)
        self.put(n, 'Scale', scale)
        self.put(n, 'Detail', detail)
        self.put(n, 'Distortion', .16)
        return n.outputs['Fac']

    def multiply(self, left, right, name, x, y, amount=1.):
        n = self.make('MixRGB', name, x, y)
        n.blend_type = 'MULTIPLY'
        for i, item in enumerate((amount, left, right)):
            self.put(n, i, item)
        return n.outputs[0]


def light(scene):
    # The same environment, camera and softboxes for all three comparisons.
    world = scene.world
    t = world.node_tree
    t.nodes.clear()
    g = Graph(t)
    tex = g.make('TexEnvironment', 'Studio HDRI', -500, 80)
    path = Path(bpy.utils.system_resource('DATAFILES')) / 'studiolights/world/interior.exr'
    tex.image = bpy.data.images.load(str(path))
    tex.image.pack()
    lp = g.make('LightPath', 'Backdrop only', -500, 390)
    mix = g.make('MixRGB', 'Neutral background', -200, 200)
    g.put(mix, 0, lp.outputs['Is Camera Ray'])
    g.put(mix, 1, tex.outputs[0])
    g.put(mix, 2, (.61, .73, .84, 1))
    bg = g.make('Background', 'Studio fill', 50, 200)
    g.put(bg, 0, mix.outputs[0])
    g.put(bg, 1, .17)
    g.put(g.make('OutputWorld', 'World', 290, 200), 0, bg.outputs[0])
    for item in scene.objects:
        if item.type == 'LIGHT':
            item.data.energy = {'Window': 15., 'Catch': 2.47, 'Bounce': 2.46, 'Top': 4.5}[item.name]
    scene.objects['Window'].location.x = -.68
    scene.objects['Window'].rotation_euler = (Vector((0., -.09, 1.01)) -
        scene.objects['Window'].location).to_track_quat('-Z','Y').to_euler()
    scene.objects["Catch"].location = (-.257, -1.02, 1.32)
    scene.objects["Catch"].data.size = .051
    scene.objects["Catch"].data.size_y = .068
    scene.cycles.max_bounces = 7
    scene.cycles.transmission_bounces = 5
    scene.cycles.transparent_max_bounces = 16
    scene.cycles.seed = 23
    scene.cycles.use_adaptive_sampling = False
    scene.render.threads = 10


def complexion(mat):
    # ArtSyndrom3 6:44–11:37. The MakeHuman source has albedo but no G9
    # R, NM or SO textures. Use metre-scaled signals for these channels.
    t = mat.node_tree
    img = next(n.image for n in t.nodes if n.type == 'TEX_IMAGE')
    t.nodes.clear()
    g = Graph(t)
    b = g.make('BsdfPrincipled', 'Skin | Cycles', 575, 445)
    b.width = 265
    g.put(g.make('OutputMaterial', 'Surface', 950, 445), 0, b.outputs[0])
    d = g.make('TexImage', 'MakeHuman diffuse', -1390, 650)
    d.image = img
    vc = g.make('VertexColor', 'Cheek and lid tones', -1390, 300)
    vc.layer_name = 'Color'
    base = g.multiply(d.outputs[0], vc.outputs[0], 'Region tint', -1140, 570)
    bc = g.make('BrightContrast', 'Adjust diffuse', -890, 570)
    g.put(bc, 0, base)
    g.put(bc, 1, -.005)
    g.put(bc, 2, .033)
    tone = g.multiply(bc.outputs[0], (.975, .919, .883, 1), 'Complexion', -655, 570)
    uv = g.make('TexCoord', 'Metre coordinates', -1390, -30).outputs['Object']
    broken = g.noise(uv, 'Colour breakup', -1130, 80, 265., 4.)
    variation = g.ramp(broken, 'Dapple', -890, 80, (.22, .65), (.73, 1.))
    tone = g.multiply(tone, variation, 'Subtle pigmentation', -348, 610, .35)
    local = g.make('Attribute', 'Lips, cheeks and nose', -648, 907)
    local.attribute_name = 'Surface tint'
    cheek = g.multiply(tone, local.outputs[0], 'Tissue tone', -92, 650)
    seeds = g.make('TexVoronoi','Small freckles',-1410,1250)
    g.put(seeds,'Scale',257.)
    g.put(seeds,'Vector',uv)
    freckle = g.ramp(seeds.outputs['Distance'],'Scattered pigment',-1130,1240,(.017,.74),(.24,0.))
    cloud = g.noise(uv, 'Broken coverage', -1420, 890, 193., 1.7)
    localize = g.ramp(cloud,'Faint marks',-1130,890,(.441,.03),(.638,.82))
    weight = g.multiply(freckle,localize,'Pigment strength',-810,1220)
    zones = g.make('Attribute', 'Cheekbones', -817, 1431)
    zones.attribute_name = 'Freckles'
    weight = g.multiply(weight,zones.outputs['Fac'],'Cheek and nose mask',-535,1258)
    g.put(b,'Base Color',g.multiply(cheek,(.48,.31,.205,1.),'Freckles',235,812,weight))
    split = g.make('SeparateColor', 'Diffuse blue', -646, 285)
    g.put(split, 0, bc.outputs[0])
    scatter = g.ramp(split.outputs['Blue'], 'Thin tissue response', -340, 301,
                     (.054, .91), (.314, .30))
    g.put(b, 'Subsurface Weight', scatter)
    g.put(b, 'Subsurface Radius', (1., .42, .24))
    g.put(b, 'Subsurface Scale', .00128)
    g.put(b, 'IOR', 1.411)
    pores = g.make('TexVoronoi', 'Pore centres', -1125, -357)
    g.put(pores, 'Vector', uv)
    g.put(pores, 'Scale', 2600.)
    p = g.ramp(pores.outputs['Distance'], 'Pore depressions', -858, -390,
               (.018, .97), (.356, .05))
    f = g.noise(uv, 'Fine skin relief', -1130, -822, 1750., 3.5)
    mix = g.make('MixRGB', 'Combine relief', -535, -675)
    g.put(mix, 0, .372)
    g.put(mix, 1, f)
    g.put(mix, 2, p)
    height = mix.outputs[0]
    bump = g.make('Bump', 'Pore normal', -27, -632)
    bump.invert = True
    g.put(bump, 'Strength', .53)
    g.put(bump, 'Distance', .000071)
    g.put(bump, 'Height', height)
    g.put(b, 'Normal', bump.outputs[0])
    spec = g.ramp(height, 'Specular occlusion', -18, -310, (.236, .565), (.663, .092))
    g.put(b, 'Specular IOR Level', spec)
    r = g.ramp(broken, 'Roughness | linear', -326, -43, (.21, .32), (.733, .568))
    film = g.make('Attribute', 'Surface oil', -322, -326)
    film.attribute_name = 'Oil'
    g.put(b, 'Roughness', g.multiply(r, film.outputs['Fac'], 'Regional gloss', 26, -23))
    mat['source'] = 'HM08 colour + procedural roughness, normals and specular occlusion'


def xyz(obj):
    co = np.empty(len(obj.data.vertices) * 3, np.float32)
    obj.data.vertices.foreach_get('co', co)
    return co.reshape(-1, 3)


def tint(obj):
    # Stored as geometry attributes. No family photographs enter the file.
    x, depth, h = (xyz(obj)*1000).T
    x = np.abs(x)
    def fall(u, v, a, b):
        return np.exp(-((x-u)/a)**2 - ((h-v)/b)**2)*np.clip((-depth-76)/24, 0, 1)
    lip = fall(0, 964.6+.008*x*x, 20, 8.)
    blush = fall(37, 999, 19, 11)
    nose = fall(0, 995, 11, 14)
    oil = 1.-.28*lip-.21*nose-.07*fall(0, 1043, 29, 29)
    tone = np.ones((len(x),4),'f')
    tone[:,:3] -= lip[:,None]*[.15,.243,.138] + blush[:,None]*[.017,.063,.059]
    tone[:,:3] -= nose[:,None]*[.015,.091,.044]
    spots = np.clip(1.74*fall(29.,1003.,23.,11.)+fall(0.,1004.,20.,15.),0.,1.)
    obj.data.attributes.new('Freckles','FLOAT','POINT').data.foreach_set('value',spots.astype('f'))
    obj.data.attributes.new('Surface tint','FLOAT_COLOR','POINT').data.foreach_set('color',tone.ravel())
    obj.data.attributes.new('Oil','FLOAT','POINT').data.foreach_set('value',oil.astype('f'))


def lashes(obj):
    t = obj.active_material.node_tree
    g = Graph(t)
    b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
    path = g.make('TexCoord', 'Lash coordinates', -980, 300)
    softness = g.noise(path.outputs['Object'], 'Subtle variation', -760, 300, 850., 1.)
    g.put(b,'Alpha',g.ramp(softness, 'Reduce lash darkness', -515, 300, (0., .26), (1., .83)))

def configure_review(scene, src, dest):
    light(scene)
    cam = scene.camera
    if abs(float(sys.argv[-1])) >= 25:
        pivot = Vector((0., -.043, 1.003))
        cam.location.y += .033
        cam.rotation_euler = (pivot-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.data.lens = 85.
    scene['review'] = mode + ' | private still study, HM08, no Daz assets'
    if mode == 'control':
        return
    if mode in ('portrait', 'body'):
        from portrait_fit import fit
        fit(scene, src, xyz)
    for name in ('Head', 'Neck and hands'):
        obj = scene.objects[name]
        tint(obj)
        complexion(obj.active_material)
    lashes(scene.objects['Lash arcs'])
    for name in ('Soft knit','Technical weave'):
        if name not in scene.objects:
            continue
        obj = scene.objects[name]
        t = obj.active_material.node_tree
        g = Graph(t)
        b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
        uv = g.make('TexCoord', 'Fabric coordinates', -1300, -420).outputs['Object']
        fleck = g.noise(uv, 'Thread dye', -1010, -480, 1310., 3.3)
        pattern = g.ramp(fleck,'Fine weave',-766,-445,(.29,.16),(.695,1.))
        base = b.inputs['Base Color']
        tint_map = base.links[0].from_socket if base.is_linked else tuple(base.default_value)
        tint_layer = g.multiply(tint_map, pattern, 'Thread variation', -446, -292,.49)
        g.put(b, 'Base Color', tint_layer)
        g.put(b, 'Sheen Weight', .105)
        detail = g.make('Bump', 'Fibre relief', -413, -646)
        g.put(detail, 'Distance', .000176)
        g.put(detail, 'Strength', .353)
        g.put(detail, 'Height', fleck)
        g.put(b, 'Normal', detail.outputs[0])
        if name=='Soft knit':
            mod = obj.modifiers.new('Smooth collar edge', 'SUBSURF')
            mod.levels = mod.render_levels = 1
    if mode in ('portrait','body'):
        t = scene.objects['Sclera and iris'].active_material.node_tree
        b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
        g = Graph(t)
        pin = b.inputs['Base Color']
        g.put(b, 'Base Color', g.multiply(pin.links[0].from_socket,(.71,.717,.728,1.),'Scleral shadow',-244,610))
        g.put(b, 'Subsurface Weight', .36)
        g.put(b, 'Subsurface Scale', .00057)
    if mode == 'body':
        target = Vector((0., 0., .573))
        camera = scene.camera
        camera.location = target + (camera.location - Vector((0., -.076, 1.003))).normalized()*3.25
        camera.rotation_euler = (target - camera.location).to_track_quat('-Z','Y').to_euler()
        camera.data.lens = 77.
    for img in bpy.data.images:
        if img.source == 'FILE' and not img.packed_file:
            img.pack()
    scene.render.image_settings.color_mode = 'RGB'
    # Pack textures so the two local scenes can be inspected independently.
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                view = area.spaces.active
                view.region_3d.view_perspective = 'CAMERA'
                view.overlay.show_overlays = False
                view.shading.color_type = 'TEXTURE'
    bpy.context.view_layer.objects.active = scene.objects['Head']


if __name__ == '__main__':
    mode = sys.argv.pop()
    assert mode in ('control','skin','portrait','body')
    model, output, width, samples, angle = sys.argv[sys.argv.index('--')+1:]
    path = Path(model)
    assert hashlib.sha256(path.read_bytes()).hexdigest() == SOURCES[path.name]
    assert not Path(output).exists() and not Path(output).with_suffix('.blend').exists()
    Path(output).resolve().parent.mkdir(parents=True, exist_ok=True)
    runpy.run_path(str(ROOT/'softbox.py'), init_globals={'configure_review': configure_review})
