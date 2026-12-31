"""Local walking study. Call create(scene) once, with one Blender unit per metre.

Z up, pavement at zero. The north (+Y) and east (+X) walls face the cameras.
No operators, file access, lighting, camera, timing or render-setting changes.
"""

from math import cos, sin, pi, tau
from random import Random

import bpy
from mathutils import Vector


_ID = "sd.walk.court.1"

# sRGB swatches for an unlit material preview and the matching Principled surface.
_COLORS = {
    "Grout": "928672", "Marble dust": "d3c4ac", "Shell": "d9cbb6",
    "Oolite": "d5c7b0", "Sand": "d7c7ae", "Edge": "bcac95",
    "Quarry": "b87251", "Apricot": "c58665", "Fired clay": "ac6449",
    "Limewash": "e4d7bd", "Chalk": "f3e9d1", "Buff": "c1ab89",
    "Reveal": "776351", "Cedar": "a9673d", "Sapwood": "c28551",
    "Heartwood": "8e4d2c", "Bronze": "393934", "Bay": "354c48",
    "Sod": "738748", "Reed": "819e46", "Straw": "afae60",
    "Fern": "41653d", "Olive": "637d3c", "Pine": "294e3b",
    "Jade": "417759", "Lime": "88a849", "Wax": "6b996b",
    "Bark": "89705a", "Palm fibre": "9f8766", "Mulch": "584639",
    "Flame": "dc6336", "Amber": "f7aa41",
}
_STONE = ("Marble dust", "Shell", "Oolite", "Sand")
_CLAY = ("Quarry", "Apricot", "Fired clay")
_WOOD = ("Cedar", "Sapwood", "Heartwood")
_Z = Vector((0, 0, 1))


def _material(name):
    def linear(byte):
        c = byte / 255
        return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4

    color = tuple(map(linear, bytes.fromhex(_COLORS[name]))) + (1,)
    mat = bpy.data.materials.new("Court | " + name)
    mat.use_nodes = True
    mat.diffuse_color = color
    mat.roughness = .48 if name in (*_WOOD, "Jade", "Wax", "Bronze") else .79
    nodes = mat.node_tree.nodes
    bsdf = nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = mat.roughness
    if name in (*_STONE, "Limewash", "Sod"):
        # Soft tonal variation in world metres, independent of the mesh bounds.
        links = mat.node_tree.links
        coord = nodes.new("ShaderNodeTexCoord")
        noise = nodes.new("ShaderNodeTexNoise")
        ramp = nodes.new("ShaderNodeValToRGB")
        coord.location, noise.location, ramp.location = (-960, 250), (-740, 250), (-490, 250)
        noise.inputs["Scale"].default_value = 2.1 if name == "Sod" else 13
        noise.inputs["Detail"].default_value = 2.5
        spread = .41 if name == "Sod" else .12
        for elem, scale in zip(ramp.color_ramp.elements, (1 - spread, 1 + spread)):
            elem.color = tuple(c * scale for c in color[:3]) + (1,)
        links.new(coord.outputs["Object"], noise.inputs["Vector"])
        links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
        links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


class _Batch:
    """One mesh per architectural assembly or planting layer."""

    def __init__(self):
        self.verts, self.faces, self.indices, self.slots = [], [], [], {}

    def add(self, material, points, faces):
        base = len(self.verts)
        self.verts.extend(points)
        index = self.slots.setdefault(material, len(self.slots))
        for face in faces:
            self.faces.append(tuple(base + i for i in face))
            self.indices.append(index)

    def face(self, material, *points):
        self.add(material, points, (range(len(points)),))

    def box(self, material, x0, y0, z0, x1, y1, z1):
        pts = [(x, y, z) for z in (z0, z1)
               for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))]
        self.add(material, pts, ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4),
                                 (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)))

    def panel(self, material, x, y, w, h):
        # Flush, coplanar strips. No displacement or overlapping floor faces.
        def rect(x0, y0, x1, y1):
            return ((x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0))
        g = .003
        ring = rect(x, y, x + w, y + h) + rect(x + g, y + g, x + w - g, y + h - g)
        self.add("Grout", ring, ((0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)))
        self.face(material, *ring[4:])

    def build(self, name, collection, materials):
        me = bpy.data.meshes.new("Court | " + name)
        me.from_pydata(self.verts, [], self.faces)
        for slot in self.slots:
            if slot not in materials:
                materials[slot] = _material(slot)
            me.materials.append(materials[slot])
        me.polygons.foreach_set("material_index", self.indices)
        me.update()
        collection.objects.link(bpy.data.objects.new(me.name, me))


def _deck(stone, lawn, rng):
    # Large rectangular shell-limestone pavers laid in half bond. A clay
    # soldier course and limestone coping define a single uninterrupted pad.
    for row in range(20):
        x = -4.2
        lengths = [.84] * 10 if row % 2 == 0 else [.42] + [.84] * 9 + [.42]
        for w in lengths:
            stone.panel(rng.choice(_STONE), x, -6 + row * .60, w, .60)
            x += w
    for x in (-4.36, 4.2):
        for i in range(60):
            stone.panel(rng.choice(_CLAY), x, -6 + i * .20, .16, .20)
    for y in (-6.16, 6):
        for i in range(44):
            stone.panel(rng.choice(_CLAY), -4.36 + i * 8.72 / 44, y, 8.72 / 44, .16)
    for x in (-4.58, 4.36):
        for i in range(14):
            stone.panel("Edge", x, -6.16 + i * .88, .22, .88)
    for y in (-6.38, 6.16):
        for i in range(10):
            stone.panel("Edge", -4.58 + i * .916, y, .916, .22)
    lawn.box("Sod", -42, -42, -.13, 42, 42, -.025)
    for x in (-4.58, 4.58):
        stone.face("Edge", (x, -6.38, -.08), (x, 6.38, -.08), (x, 6.38, 0), (x, -6.38, 0))
    for y in (-6.38, 6.38):
        stone.face("Edge", (-4.58, y, -.08), (4.58, y, -.08), (4.58, y, 0), (-4.58, y, 0))


def _architecture(wall, cedar, rng):
    # Local coordinates run along each wall, then outward from the court.
    def run(east, mat, u, v, h, du, dv, dh):
        x, y, w, d = (v + 7.05, u, dv, du) if east else (u, v + 7.78, du, dv)
        batch = cedar if mat in _WOOD else wall
        batch.box(mat, x, y, h, x + w, y + d, h + dh)

    for east, start, stop, top in ((False, -12, 7.29, 2.32), (True, -12, 7.78, 2.15)):
        run(east, "Limewash", start, 0, -.06, stop - start, .24, top + .06)
        run(east, "Buff", start, -.032, -.05, stop - start, .045, .25)
        run(east, "Reveal", start, -.015, top, stop - start, .27, .028)
        run(east, "Chalk", start, -.045, top + .028, stop - start, .33, .085)
        for i in range(1, 7):
            run(east, "Buff", start + 2.91 * i, -.009, .20, .018, .012, top - .20)
        # Shadowed cedar screens at the garden entrances.
        pos = -5.8 if east else -4.8
        run(east, "Bay", pos, -.066, -.042, 3.75, .079, top + .34)
        for i in range(32):
            run(east, rng.choice(_WOOD), pos + .04 + i * .116, -.154, .015,
                .066, .10, top + .25)
        run(east, "Bronze", pos - .035, -.174, top + .26, 3.82, .19, .067)
        for end in (pos - .26, pos + 3.75):
            run(east, "Chalk", end, -.19, -.06, .26, .45, top + .48)

    # An open cedar canopy along the east wall. Dark stand-offs keep the
    # end grain clear of the paving. The seat is 450 mm above its terrace.
    wall.box("Buff", 4.58, -2.44, -.10, 7.04, 2.78, 0)
    for y in (-2.27, 2.45):
        for x in (4.85, 6.77):
            wall.box("Bronze", x - .10, y - .10, 0, x + .10, y + .10, .14)
            cedar.box("Heartwood", x - .08, y - .08, .14, x + .08, y + .08, 2.55)
    for x in (4.85, 6.77):
        cedar.box("Cedar", x - .081, -2.54, 2.55, x + .081, 2.78, 2.76)
    for i in range(18):
        y = -2.46 + .30 * i
        cedar.box(rng.choice(_WOOD), 4.55, y, 2.76, 7.13, y + .082, 2.91)
    for y in (-1.28, .07, 1.42):
        wall.box("Buff", 5.86, y, 0, 6.32, y + .18, .336)
        wall.box("Bronze", 5.78, y, .336, 6.41, y + .18, .39)
    for i in range(6):
        cedar.box(rng.choice(_WOOD), 5.78 + i * .107, -1.54, .39,
                  5.876 + i * .107, 1.85, .45)
    for mid in (-1.885, 2.045):
        wall.box("Limewash", 5.4, mid - .245, -.005, 6.72, mid + .245, .57)
        wall.box("Mulch", 5.46, mid - .185, .57, 6.66, mid + .185, .585)


def _axis(angle):
    return Vector((cos(angle), sin(angle), 0))


def _stem(mesh, material, start, end, r0, r1, sides=5):
    direction = (end - start).normalized()
    u = direction.orthogonal().normalized()
    v = direction.cross(u)
    radial = [cos(tau * i / sides) * u + sin(tau * i / sides) * v for i in range(sides)]
    mesh.add(material, [p + r * d for p, r in ((start, r0), (end, r1)) for d in radial],
             [(i, (i + 1) % sides, sides + (i + 1) % sides, sides + i)
              for i in range(sides)])


def _palm(stems, fans, x, y, height, size, rng):
    # Cabbage palms. The older fronds droop, while new fans open upright.
    root = Vector((x, y, -.045))
    lean = _axis(rng.random() * tau) * (.08 * height)
    trunk = root
    sections = int(height * 4)
    for i in range(sections):
        t = (i + 1) / sections
        end = root + lean * sin(t * pi / 2) + _Z * (height * t)
        r = size * (.127 + .055 * (1 - t) ** 8 + .038 * t ** 9)
        _stem(stems, "Palm fibre" if i % 3 == 0 else "Bark", trunk, end, r * .98, r * 1.07, 8)
        trunk = end
    phase = rng.uniform(0, tau)
    for i in range(21):
        a = phase + i * 2.39996 + rng.uniform(-.12, .12)
        elevation = -.56 + i * .096 + rng.uniform(-.13, .13)
        f, side = _axis(a), _axis(a + pi / 2)
        forward = cos(elevation) * f + sin(elevation) * _Z
        bend = cos(elevation) * _Z - sin(elevation) * f
        size_i = size * rng.uniform(.8, 1.13)
        base = trunk + _Z * (.026 * i - .19) + f * .05
        joint = base + size_i * (.83 * forward + .12 * _Z)
        _stem(stems, "Olive", base, joint, .047 * size_i, .016 * size_i, 4)
        color = rng.choice(("Pine", "Fern", "Olive") if i < 13 else ("Olive", "Fern", "Reed"))
        # The leaf is folded along a radial pleat at each change of direction.
        pleats = 14
        rim, tips = [], []
        for j in range(pleats + 1):
            q = (j / pleats - .5) * 2.16
            ray = cos(q) * forward + sin(q) * side
            pleat = (.045 if j % 2 else -.023) * bend
            span = size_i * (1.07 - .25 * abs(q))
            rim.append(joint + span * (.58 * ray + pleat - .12 * _Z))
            tips.append(joint + span * (rng.uniform(.9, 1.18) * ray + pleat - .37 * _Z))
        for j in range(pleats):
            a0, a1 = rim[j], rim[j + 1]
            fans.face(color, joint, a0, a1)
            fans.face(color, a0, tips[j], tips[j].lerp(tips[j + 1], .68), a1)


def _foliage(leaves, root, size, rng, flower=False):
    # Three pairs of swept sections with raised central ribs. Vary the pitch
    # through the crown to avoid a row of identical star-shaped plants.
    angle = rng.uniform(0, tau)
    for i in range(9):
        a = angle + 2.4 * i
        front, side = _axis(a), _axis(a + pi / 2)
        length = size * rng.uniform(.81, 1.18)
        reach = (.83 - .071 * i) * length
        rise = (.41 + .085 * i) * length
        width = rng.uniform(.064, .105) * length
        material = rng.choice(("Pine", "Jade", "Fern") if i < 5 else ("Jade", "Wax", "Olive"))
        previous = None
        for t, breadth in ((.29, .20), (.59, .90), (.84, 1)):
            center = root + front * (reach * t * t) + _Z * (rise * t + length * t * (1 - t))
            span = side * (width * breadth)
            rib = center + .24 * width * breadth * _Z
            p, q = center - span, center + span
            if previous is None:
                leaves.face(material, root, p, q)
            else:
                left, mid, right = previous
                leaves.face(material, left, p, rib, mid)
                leaves.face(material, mid, rib, q, right)
            previous = (p, rib, q)
        tip = root + front * reach + _Z * rise
        leaves.face(material, p, tip, rib)
        leaves.face(material, rib, tip, q)
    if flower:
        end = root + _Z * (1.05 * size) + _axis(angle) * (.23 * size)
        _stem(leaves, "Reed", root, end, .012 * size, .008 * size, 4)
        for j in range(5):
            a = angle + .38 * j
            base = end + _Z * (.023 * size * j)
            direction = _axis(a) + _Z * (.32 + .4 * j)
            tip = base + direction * ((.26 - .031 * j) * size)
            _stem(leaves, "Flame" if j < 3 else "Amber", base, tip, .036 * size, .002 * size, 4)


def _tuft(blades, foot, height, count, rng):
    for i in range(count):
        a = rng.random() * tau
        d, side = _axis(a), _axis(a + pi / 2)
        h = height * rng.uniform(.48, 1.10)
        start = foot + d * (height * rng.random() * .20)
        width = .012 if height < .14 else .021
        tip = start + h * (_Z + rng.uniform(.14, .92) * d)
        color = rng.choice(("Olive", "Reed", "Reed", "Straw", "Fern"))
        if height < .14:
            blades.face(color, start - side * width, start + side * width, tip)
        else:
            mid = start.lerp(tip, .43) + .22 * h * _Z
            blades.face(color, start - side * width, start + side * width, mid + side * width,
                        mid - side * width)
            blades.face(color, mid - side * width, mid + side * width, tip)


def _garden(trunks, fans, leaves, grass, rng):
    for x, y, h, r in ((-5.8, 7.04, 3.17, 1.03), (3.25, 7.29, 3.65, .79),
                       (4.45, 7.42, 3.10, .73), (6.58, 4.69, 4.28, 1.09),
                       (6.46, -4.55, 3.58, 1.04), (-1.21, 10.9, 4.94, 1.21),
                       (-9.4, 11, 4.95, 1.33), (10.5, .8, 5.39, 1.35),
                       (9.18, -7.78, 4.31, 1.25)):
        _palm(trunks, fans, x, y, h, r, rng)
    for y in (-1.885, 2.045):
        for j in range(4):
            _foliage(leaves, Vector((5.64 + j * .275, y, .576)), rng.uniform(.40, .59), rng, j == 2)
    # Leave the west and south camera lanes open. Offset each line of plants
    # and break the rhythm with separate groups of longer ornamental grasses.
    for east, start, count in ((False, -8, 24), (True, -8, 9), (True, 3.22, 6)):
        for i in range(count):
            u = start + i * .604 + rng.uniform(-.08, .08)
            v = (6.1 if east else 7.19) + rng.uniform(-.17, .17)
            size = rng.uniform(.68, 1.15) * (.79 if i % 7 in (0, 4) else 1)
            p = Vector((v, u, -.028) if east else (u, v, -.028))
            _foliage(leaves, p, size, rng, i % 6 in (1, 2))
            for j in range(4):
                across = u + j * .145
                depth = (5.28 if east else 6.64) + rng.uniform(-.11, .11)
                foot = Vector((depth, across, -.029) if east else (across, depth, -.029))
                _tuft(grass, foot, rng.uniform(.21, .46), 17, rng)
    for i in range(1300):
        u = rng.uniform(-7.6, 7.6)
        if i % 2:
            x, y = u, rng.uniform(6.4, 7.5)
        else:
            x, y = rng.uniform(4.60, 6.5), u
            if -2.46 < y < 2.8:
                continue
        _tuft(grass, Vector((x, y, -.026)), rng.uniform(.046, .112), 5, rng)


def create(scene):
    """Add a deterministic courtyard to this scene. Return its collection."""
    for child in scene.collection.children:
        if child.get("walk_court") == _ID:
            return child
    rng = Random(2135)
    collection = bpy.data.collections.new("Walk study | Garden court")
    materials = {}
    batches = {name: _Batch() for name in ("Limestone", "Lawn", "Garden walls",
                                           "Cedar", "Trunks", "Palmettos", "Tropicals", "Grass")}
    _deck(batches["Limestone"], batches["Lawn"], rng)
    _architecture(batches["Garden walls"], batches["Cedar"], rng)
    _garden(batches["Trunks"], batches["Palmettos"], batches["Tropicals"], batches["Grass"], rng)
    for name, batch in batches.items():
        batch.build(name, collection, materials)
    collection["walk_court"] = _ID
    scene.collection.children.link(collection)
    return collection
