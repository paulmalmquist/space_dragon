"""Canvas trainers for Ty's Genesis 9 rest pose. Call create(scene, rig).

Coordinates below are millimetres along the ankle-to-ball line. The meshes
are rig-local metres, with the tread 18 mm below the barefoot rest plane.
"""

from bisect import bisect_right
from math import cos, pi, sin, tau

import bpy
from mathutils import Vector


# Station, medial extent, lateral extent and instep in the foot's own frame.
_LAST = (
    (-57, -7, 9, 53), (-54, -19, 20, 71), (-47, -28, 29, 83),
    (-37, -34, 34, 88), (-25, -37, 37, 87), (-10, -39, 39, 82),
    (5, -40, 40, 80), (22, -39, 41, 83), (36, -38, 42, 95),
    (49, -38, 43, 100), (62, -39, 45, 95), (78, -42, 47, 85),
    (92, -47, 48, 75), (107, -51, 50, 65), (118, -53, 50, 58),
    (126, -54, 49, 54), (133, -54, 48, 51), (140, -54, 47, 48),
    (147, -54, 46, 46), (155, -54, 44, 45), (164, -54, 41, 44),
    (174, -54, 36, 43), (184, -53, 30, 41), (194, -50, 23, 39),
    (202, -45, 13, 36), (209, -37, 1, 32), (213, -27, -9, 27),
)
_T = [row[0] for row in _LAST]
_COLORS = {
    "Canvas": "e4dcca", "Suede": "bfaf93", "Chalk": "f7f1e4", "Toe": "eee5d4",
    "Foxing": "e4d6b9", "Gum": "9b6940", "Tread": "755030", "Pine": "30594f",
    "Weave": "e8dfcb", "Brass": "9d8157", "Piping": "b5a284", "Stitch": "f6eed9",
}


def _mat(name):
    m = bpy.data.materials.new("Trainer | " + name)
    m.use_nodes = True
    m.diffuse_color = tuple(((i / 255 + .055) / 1.055) ** 2.4
                            for i in bytes.fromhex(_COLORS[name])) + (1,)
    m.roughness = .42 if name == "Brass" else .79
    m.metallic = .45 if name == "Brass" else 0
    shader = m.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = m.diffuse_color
    shader.inputs["Roughness"].default_value = m.roughness
    shader.inputs["Metallic"].default_value = m.metallic
    return m


def _profile(t):
    i = max(0, min(len(_T) - 2, bisect_right(_T, t) - 1))
    a, b = _LAST[i:i + 2]
    k = (t - a[0]) / (b[0] - a[0])
    lo, hi, top = (x + k * (y - x) for x, y in zip(a[1:], b[1:]))
    return .5 * (lo + hi), .5 * (hi - lo), top


def _rise(t):
    return 13 * (max(0, t - 150) / 63) ** 2 + 5 * (max(0, -t - 28) / 29) ** 2


def _surface(t, angle, extra=0):
    center, width, top = _profile(t)
    floor = 4 + _rise(t)
    return Vector((center + (width - 1 + extra) * sin(angle), t,
                   floor + (top - floor + extra) * max(0, cos(angle)) ** .78))


class _Shoe:
    def __init__(self):
        self.vertices, self.faces, self.colors = [], [], []
        self.sole, self.sock = set(), set()

    def row(self, points, tag=None):
        start = len(self.vertices)
        self.vertices.extend(points)
        result = list(range(start, len(self.vertices)))
        if tag is not None:
            tag.update(result)
        return result

    def face(self, color, indices):
        self.faces.append(indices)
        self.colors.append(color)

    def join(self, color, old, new, loop=False):
        if old is None:
            return
        for i in range(0 if not loop else -1, len(old) - 1):
            self.face(color, (old[i], old[i+1], new[i+1], new[i]))

    def tube(self, color, path, radius, sides=5):
        previous = None
        for i, point in enumerate(path):
            d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
            u = d.cross(Vector((0, 0, 1))).normalized()
            v = d.cross(u)
            row = self.row([point + radius * (cos(j*tau/sides)*u + sin(j*tau/sides)*v)
                            for j in range(sides)])
            self.join(color, previous, row, True)
            previous = row

    def sole_unit(self):
        # Cut the bottom into transverse quads so bending never relies on
        # the tessellation of one long sole polygon.
        previous = None
        for height, pad, material in (
                (-18, .1, "Tread"), (-16.6, 1.8, "Tread"), (-12, 2.4, "Gum"),
                (-11, 2.2, "Gum"), (-10, 2.5, "Foxing"), (-6.5, 2.5, "Foxing"),
                (-5, 2.5, "Pine"), (3.9, 2.2, "Foxing"), (6, .8, "Toe"),
                (6, -2.4, "Toe")):
            points = []
            for side in (1, -1):
                for t in (_T if side == 1 else reversed(_T)):
                    center, width, _ = _profile(t)
                    # Turn the lip in at both ends as well as on the sides.
                    # Otherwise the two end faces of the return have no area.
                    inset = (1.4 if t == _T[0] else -1.4 if t == _T[-1] else 0) if pad < 0 else 0
                    points.append((center + side * (width + pad), t + inset, height + _rise(t)))
            row = self.row(points, self.sole if previous is None else None)
            if previous is None:
                for i in range(len(_T) - 1):
                    self.face("Tread", (row[i], row[-1-i], row[-2-i], row[i+1]))
            self.join(material, previous, row, True)
            previous = row

    def upper(self):
        previous = None
        for t in _T:
            row = self.row([_surface(t, i * pi / 24) for i in range(-12, 13)])
            if previous is None:
                self.face("Suede", row[::-1])
            self.join("Suede" if t <= -25 else "Toe" if t > 164 else "Canvas", previous, row)
            previous = row
        self.face("Toe", row)
        # Contrast quarter patches and the double-stitched toe cap.
        for side in (-1, 1):
            for start, width, material in ((1, 20, "Pine"), (27, 5, "Suede")):
                previous = None
                for i in range(6):
                    a = .66 + i * .168
                    t = start + 47 * i / 5
                    row = self.row([_surface(t + j * width / 3, side * a, 1.15)
                                    for j in range(4)])
                    self.join(material, previous, row if side < 0 else row[::-1])
                    previous = row if side < 0 else row[::-1]
            self.tube("Stitch", [_surface(t, side * 1.40, .42) for t in _T], .55, 4)
        for t, mat in ((163, "Piping"), (166, "Stitch"), (-25, "Piping")):
            self.tube(mat, [_surface(t, i * .12, .43) for i in range(-12, 13)], .72, 4)
        # A slightly proud tongue, two suede facings, brass eyelets and real
        # crossed cords. The curves follow the last across the instep.
        for start, end, lift, material in ((-.48, .48, 1.3, "Weave"), (-.63, -.34, 2.4, "Suede"),
                                            (.34, .63, 2.4, "Suede")):
            previous = None
            for t in (32, 39, 49, 60, 72, 84, 96, 108, 120, 130):
                row = self.row([_surface(t, start + (end - start)*i/6, lift) for i in range(7)])
                self.join(material, previous, row)
                previous = row
        for i in range(6):
            t = 46 + 15 * i
            for side in (-1, 1):
                self.face("Brass", self.row([_surface(t + 3.6*sin(a), .46*side + .091*cos(a), 3)
                                             for a in (j * tau / 10 for j in range(10))]))
                if i < 5:
                    path = [_surface(t + j*1.875, side*.46*(1-j/4),
                                     4.2 + (1 if side < 0 else 4) * sin(pi*j/8))
                            for j in range(9)]
                    self.tube("Chalk", path, 1.9)
        self.tube("Chalk", [_surface(121, .115*i, 4.8) for i in range(-4, 5)], 2.1)

    def ankle(self):
        previous = None
        for z, w, depth, front, material in (
                (47, 34, 40, 3, "Canvas"), (69, 39, 51, 5, "Canvas"),
                (78, 40, 51, 5, "Suede"), (85, 40, 50, 6, "Pine"),
                (88, 38, 49, 6, "Pine"), (86, 35, 47, 6, "Chalk"),
                (103, 33, 44, 1, "Weave"), (117, 32, 43, -2, "Weave"),
                (119, 33, 44, -2, "Chalk"), (122, 33, 44, -2, "Pine"),
                (125, 33, 44, -2, "Chalk"), (127, 33, 44, -2, "Pine"),
                (134, 33, 44, -2, "Chalk"), (135, 32, 43, -2, "Chalk"),
                (134, 26, 36, -2, "Weave")):
            row = self.row([(-2 + w*cos(a), front + depth*sin(a), z)
                            for a in (i*tau/36 for i in range(36))], self.sock)
            self.join(material, previous, row, True)
            previous = row

    def link(self, collection, rig, materials, side):
        prefix = "l_" if side == 1 else "r_"
        names = (prefix + "foot", prefix + "toes")
        name = "Sneaker.L" if side == 1 else "Sneaker.R"
        mesh = bpy.data.meshes.new(name)
        positions = [(side*(.112266 + .001*(.96238*x + .27173*t)),
                      .046055 + .001*(.27173*x - .96238*t), .001*z)
                     for x, t, z in self.vertices]
        mesh.from_pydata(positions, [], [f[::-1] if side == 1 else f for f in self.faces])
        for m in materials.values():
            mesh.materials.append(m)
        slots = {n: i for i, n in enumerate(materials)}
        mesh.polygons.foreach_set("material_index", [slots[c] for c in self.colors])
        mesh.polygons.foreach_set("use_smooth", [c not in ("Tread", "Gum") for c in self.colors])
        mesh.update()
        ob = bpy.data.objects.new(name, mesh)
        collection.objects.link(ob)
        ob.parent = rig
        foot, toes = (ob.vertex_groups.new(name=n) for n in names)
        parent = rig.data.bones[names[0]].parent
        shin = ob.vertex_groups.new(name=parent.name) if parent and "shin" in parent.name.lower() else None
        ob.vertex_groups.new(name="Outsole").add(sorted(self.sole), 1, "REPLACE")
        for i, (x, t, z) in enumerate(self.vertices):
            k = max(0, min(1, (t - 104) / 63))
            bend = k*k*(3 - 2*k)
            cuff = max(0, min(1, (z - 72) / 35)) if i in self.sock and shin else 0
            if bend:
                toes.add([i], bend, "REPLACE")
            if cuff:
                shin.add([i], cuff, "REPLACE")
            if bend + cuff < 1:
                foot.add([i], 1 - bend - cuff, "REPLACE")
        ob.modifiers.new("Walk", "ARMATURE").object = rig


def create(scene, rig):
    """Bind a matched pair to Ty. Use each Outsole group for ground checks."""
    for item in scene.collection.children:
        if item.get("walk_shoes") == rig:
            return item
    for side in ("l_", "r_"):
        for bone in ("foot", "toes"):
            if not rig.data.bones.get(side + bone):
                raise ValueError("Ty rest rig missing " + side + bone)
    pair = bpy.data.collections.new("Walk study | Court shoes")
    pair["walk_shoes"] = rig
    materials = {name: _mat(name) for name in _COLORS}
    form = _Shoe()
    form.sole_unit()
    form.upper()
    form.ankle()
    for side in (1, -1):
        form.link(pair, rig, materials, side)
    scene.collection.children.link(pair)
    return pair
