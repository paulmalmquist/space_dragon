"""Opening room prop sources for Blender. One use of build creates one static slot.

Reconstructed from Runtime/ContactHome.cs, Build(). Metres, Z up, front -Y.
Local origin on the floor, in the middle of the footprint. The room, rug,
interactive panel and collider proxies all stay in Unity. No readable content.
"""
from math import cos, sin, pi, radians
import bmesh
import bpy
from mathutils import Vector

# The old palette comes directly from ContactHome. The live oak surface
# is represented here by its Walnut swatch for offline comparisons.
SWATCHES = {
    "linen": "f3ebd7", "wood walnut": "75462c", "steel": "262932", "gold": "d69a59",
    "blue": "375469", "terracotta": "be6f49", "fern": "274938", "leaf": "537348",
    "turquoise": "4a8583", "rose": "814563", "bark": "746453", "onyx": "111820",
    "cocoa": "593728", "wood cocoa": "593728",
    "brass": "e4af71", "metal": "545867", "black": "141922", "glass": "111820",
    "coffee": "311a15", "paper": "ddd2b7", "shade": "24364a", "teal": "356f76",
    "jacket": "c2b9a1", "led": "aaddbd", "leaf light": "7f9a63", "soil": "493328",
}
BINDINGS = ("gold", "terracotta", "turquoise", "rose", "linen")
# Roughness and metallic values of new finishes.
SURFACE = {
    "brass": (.28, .78), "metal": (.34, .78), "steel": (.36, .57),
    "glass": (.12, .28), "coffee": (.12, .15), "black": (.25, .28),
    "fern": (.48, 0), "leaf": (.45, 0), "leaf light": (.43, 0),
    "wood walnut": (.38, 0), "wood cocoa": (.43, 0), "blue": (.41, .08),
}


def linear(srgb):
    n = int(srgb, 16) / 255
    return n / 12.92 if n <= .04045 else ((n + .055) / 1.055) ** 2.4


class Parts:
    def __init__(self, old):
        self.old = old
        self.palette = {}

    def material(self, finish):
        if finish not in self.palette:
            name = finish.removeprefix("glaze ")
            rgb = SWATCHES[name]
            material = bpy.data.materials.new(finish)
            material.use_nodes = True
            shader = material.node_tree.nodes["Principled BSDF"]
            rgba = tuple(linear(rgb[i:i+2]) for i in (0, 2, 4)) + (1.,)
            material.diffuse_color = rgba
            shader.inputs["Base Color"].default_value = rgba
            rough, metal = SURFACE.get(finish, (.19 if finish.startswith("glaze ") else .59, 0))
            shader.inputs["Roughness"].default_value = .74 if self.old else rough
            shader.inputs["Metallic"].default_value = 0 if self.old else metal
            self.palette[finish] = material
        return self.palette[finish]

    def add(self, name, finish, mesh, at):
        mesh.materials.append(self.material(finish))
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.location = at
        return obj

    def box(self, name, finish, at, size, bevel=0, segments=1):
        mesh = bpy.data.meshes.new(name)
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1, calc_uvs=False)
        bmesh.ops.scale(bm, vec=size, verts=list(bm.verts))
        if bevel:
            bmesh.ops.bevel(bm, geom=list(bm.verts) + list(bm.edges),
                            offset=bevel, affect='EDGES', segments=segments, profile=.5)
        bm.normal_update()
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        return self.add(name, finish, mesh, at)

    def loft(self, name, finish, at, rings, smooth=True):
        # Each sketch winds counterclockwise looking back down the axis.
        n = len(rings[0])
        vertices = [p for ring in rings for p in ring]
        faces = [(i+k, i+(k+1)%n, i+(k+1)%n+n, i+k+n)
                 for i in range(0, len(vertices)-n, n) for k in range(n)]
        faces.extend((tuple(reversed(range(n))), tuple(range(len(vertices)-n, len(vertices)))))
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        if smooth:
            for face in mesh.polygons[:-2]:
                face.use_smooth = True
        return self.add(name, finish, mesh, at)

    def turned(self, name, finish, at, profile, n=32):
        angles = [i * 2*pi/n for i in range(n)]
        rings = [[(r*cos(a), r*sin(a), z) for a in angles] for r, z in profile]
        return self.loft(name, finish, at, rings, not self.old)

    def round(self, finish, at, r, top, h):
        self.turned("Round", finish, at, [(r, -h/2), (top, h/2)], 20)


def tv(p):
    # Unity anchor (-7.2315, .08, -.35). Width points along Unity Z.
    box = p.box
    if p.old:
        box("Panel", "steel", (0,.0985,1.426), (1.837,.115,1.058))
        box("Screen", "onyx", (0,.0355,1.426), (1.786,.015,1.007))
        box("Bar", "steel", (0,.0535,2.016), (1.086,.079,.067))
        box("Receiver", "steel", (0,-.0035,.699), (.46,.22,.111))
        for s in (-1,1):
            box("Shelf", "cocoa", (0,-.0075,.341+s*.274), (1.52,.297,.043))
            for e in (-1,1):
                box("Leg", "steel", (.716*s,-.0075-e*.115,.3), (.029,.028,.60))
        for i in range(3):
            p.round(BINDINGS[i], (-.214+i*.213,-.0295,.179), .058,.083,.176)
        return

    # Thin anodized frame and subtly inset polished glass. A rear mounting
    # plate carries the speaker. This assembly attaches to the existing wall.
    box("Wall plate", "steel", (0,.15,1.453), (.524,.012,.884), .004)
    box("Vent housing", "onyx", (0,.107,1.34), (1.39,.08,.8), .024, 3)
    box("Metal perimeter", "metal", (0,.061,1.426), (1.837,.039,1.058), .009, 3)
    box("Inner bezel", "black", (0,.04,1.426), (1.831,.013,1.052), .005, 2)
    box("Display glass", "glass", (0,.033,1.426), (1.786,.01,1.007), .003, 2)
    box("Brushed lip", "steel", (0,.034,.908), (1.806,.01,.014), .003, 2)
    box("Status light", "led", (.775,.0285,.908), (.011,.0015,.002))
    for s in (-1,1):
        box("Bar bracket", "steel", (s*.21,.098,1.976), (.041,.049,.119), .003)
    box("Soundbar", "metal", (0,.054,2.016), (1.086,.078,.067), .018, 3)
    box("Grille", "onyx", (0,.018,2.016), (1.073,.018,.058), .008, 2)
    for j in range(10):
        box("Grille slot", "steel", (0,.0088,1.996+.0045*j), (1.042,.001,.0018))

    # Two open boards with softly rounded edges on a powder-coated frame.
    for h in (.067, .615):
        box("Walnut board", "wood cocoa", (0,-.0075,h), (1.52,.297,.043), .006, 3)
        for s in (-1,1):
            box("Shelf support", "steel", (s*.716,-.0075,h-.028), (.027,.238,.017), .002)
    for s in (-1,1):
        for e in (-1,1):
            x, y = .716*s, -.0075-e*.115
            box("Square tube", "steel", (x,y,.306), (.029,.028,.589), .002, 2)
            box("Ferrule", "brass", (x,y,.014), (.03,.029,.014), .001)
            box("Rubber glide", "onyx", (x,y,.005), (.025,.024,.01), .001)

    # AV controls are unlabelled. Vents sit on the receiver lid.
    for x in (-.18,.18):
        for y in (-.087,.077):
            box("Receiver pad", "onyx", (x,y,.643), (.037,.034,.015), .003)
    box("Receiver", "steel", (0,-.001,.702), (.46,.204,.105), .007, 2)
    box("Faceplate", "black", (0,-.106,.702), (.454,.016,.1), .005, 2)
    box("Sensor", "glass", (-.025,-.116,.707), (.212,.005,.041), .002)
    box("Indicator", "led", (-.116,-.1185,.708), (.01,.001,.003))
    for x, r in ((-.184,.013), (.164,.032)):
        dial = p.turned("Control", "metal", (x,-.113,.702),
                        [(r,0),(r,.012),(r-.003,.015)], 24)
        dial.rotation_euler.x = pi/2
    for i in range(25):
        box("Air slot", "onyx", (-.132+.011*i,.022,.7545), (.004,.1,.001))

    # Three glazed vessels, each with a rolled lip and an inner wall.
    for i, finish in enumerate(BINDINGS[:3]):
        waist = (.070,.062,.078)[i]
        p.turned("Ceramic", "glaze "+finish, (-.214+.213*i,-.0295,.0885),
                 [(.05,0),(.054,.004),(.054,.011),(waist,.043),(.08,.125),
                  (.081,.166),(.083,.169),(.083,.175),(.08,.178),(.076,.178),
                  (.074,.175),(.074,.124),(waist-.008,.043),(.046,.017)])


def shelves(p):
    # Build one of the pair. Anchors (-6.05, .08, 2.75175) and (-1.95, .08, 2.75175).
    box = p.box
    if p.old:
        box("Back", "steel", (0,.10925,1.22), (1.38,.06,2.31))
        box("Base", "linen", (0,-.00675,.4), (1.39,.23,.80))
        for s in (-1,1):
            box("Side", "linen", (s*.68,.00525,1.19), (.064,.221,2.356))
    else:
        box("Back", "steel", (0,.12125,1.22), (1.38,.036,2.31), .003)
        box("Plinth", "linen", (0,.006,.039), (1.344,.201,.078), .003)
        box("Cabinet", "linen", (0,.017,.432), (1.324,.204,.724), .004)
        for s in (-1,1):
            box("Side", "linen", (s*.68,.00525,1.19), (.064,.221,2.356), .004, 2)
            box("Bolection", "paper", (s*.68,-.108,1.208), (.041,.007,2.258), .002)
            x = s*.323
            box("Inset door", "paper", (x,-.096,.429), (.641,.024,.704), .003)
            for e in (-1,1):
                box("Stile", "linen", (x+.289*e,-.113,.429), (.061,.018,.703), .002)
                box("Rail", "linen", (x,-.113,.429+.316*e), (.518,.018,.071), .002)
            for z in (.56,.68):
                box("Pull foot", "brass", (s*.045,-.127,z), (.012,.019,.016), .002)
            box("Pull", "brass", (s*.045,-.134,.62), (.011,.01,.147), .003, 2)
        box("Crown", "linen", (0,-.004,2.357), (1.416,.267,.036), .004, 2)
    for row in range(4):
        z = .81 + row*.51
        box("Shelf", "linen", (0,-.01675,z), (1.324,.245,.052), 0 if p.old else .003, 2)
        if not p.old:
            box("Reed", "paper", (0,-.134,z-.012), (1.315,.01,.009), .002)
        if row == 3:
            continue

        # Preserve the count, heights, colour order and stagger of all 21
        # books. Each binding has two boards around a recessed page block.
        for b in range(7):
            h = .2 + ((row*7+b*3)%9)*.024
            x = (.09 if row == 1 else -.56) + b*.077
            cover = BINDINGS[(row+b)%len(BINDINGS)]
            if p.old:
                box("Book", cover, (x,-.04075,z+.027+h/2), (.071,.17,h))
                continue
            base = z+.026
            y = -.04075 + .008*sin(b*1.71+.8*row)
            thick = .071 + .004*cos(b*2.2+row)
            box("Pages", "paper", (x,y+.006,base+h/2), (thick-.009,.149,h-.014), .002)
            for s in (-1,1):
                box("Board", cover, (x+s*(thick-.005)*.5,y,base+h/2),
                    (.005,.17,h), .001)
            box("Spine", cover, (x,y-.078,base+h/2), (thick,.015,h), .006, 2)
            trim = "jacket" if cover == "linen" else "paper"
            for t in ((.16,.19,.81) if b%2 else (.14,.86)):
                box("Binding rib", trim, (x,y-.0855,base+t*h),
                    (thick-.013,.0014,.0025))


def plant(p):
    base = Vector((.97,.025,1.105))
    if p.old:
        p.round("terracotta", (.97,.025,.877), .127,.134,.014)
        p.round("linen", (.97,.025,.992), .095,.127,.219)
        p.round("bark", (.97,.025,1.103), .116,.116,.004)
    else:
        p.turned("Saucer", "glaze terracotta", (.97,.025,.87),
                 [(.123,0),(.127,.002),(.134,.016),(.13,.018),(.124,.012),(.12,.009)])
        p.turned("Stoneware", "glaze linen", (.97,.025,.878),
                 [(.09,0),(.094,.003),(.096,.017),(.109,.065),(.123,.174),
                  (.124,.193),(.128,.203),(.128,.216),(.125,.22),(.118,.22),
                  (.115,.217),(.115,.203),(.093,.05)])
        p.turned("Potting soil", "soil", (.97,.025,1.07),
                 [(.11,0),(.116,.028),(.103,.031),(.052,.035)])
    for i in range(16):
        a = radians(i*137.5 - 3.03*77)
        t = (i+1)/16
        outward = Vector((sin(a),cos(a),0))
        side = Vector((cos(a),-sin(a),0))
        up = Vector((0,0,1))
        reach = outward * ((.09+.63*t)*.44)
        elbow = .48*reach + up*(.44*(.63-.24*t))
        tip = reach + up*(.44*(1-.84*t))
        finish = "leaf" if i%3 == 0 else "fern"
        if p.old:
            # ContactHome.Blade uses two planes, each drawn on both sides.
            vertices = [pos+side*(s*.071*.44*w)
                        for pos,w in ((Vector(),.35),(elbow,1),(tip,.035)) for s in (-1,1)]
            mesh = bpy.data.meshes.new("Blade")
            mesh.from_pydata(vertices, [], [(0,1,3,2),(2,3,5,4)])
            mesh.update()
            p.add("Blade", finish, mesh, base)
            continue
        # Closed, tapered blades curving out from the centre. A keel and
        # a shallow channel catch a different highlight as the camera moves.
        control = 2*elbow - .5*tip
        rings = []
        for j in range(8):
            u = j/7
            pos = 2*(1-u)*u*control + u*u*tip
            direction = ((1-u)*control + u*(tip-control)).normalized()
            normal = direction.cross(side)
            w = .03*(.36*(1-u) + .82*sin(u*pi)**.8 + .024)
            rings.append([pos+side*(l*w)+normal*(k*w)
                          for l,k in ((-1,.2), (0,-.24), (1,.2), (0,.09))])
        p.loft("Rosette", "leaf light" if i%5 == 0 else finish,
               base-up*.006, rings)


def mug(p):
    if p.old:
        p.round("bark", (-.914,-.215,.873), .089,.089,.006)
        p.round("terracotta", (-.92,-.225,.957), .059,.071,.164)
        p.round("steel", (-.92,-.225,1.04), .064,.064,.003)
        p.box("Handle", "terracotta", (-1.031,-.225,.96), (.019,.031,.109))
        for h in (.908,1.007):
            p.box("Handle", "terracotta", (-1.008,-.225,h), (.057,.031,.019))
        return
    p.turned("Coaster", "bark", (-.914,-.215,.87), [(.087,0),(.089,.002),(.089,.005),(.088,.006)])
    p.turned("Cafe mug", "glaze terracotta", (-.92,-.225,.876),
             [(.047,0),(.053,.002),(.059,.016),(.067,.072),(.071,.157),
              (.07,.163),(.068,.165),(.065,.163),(.064,.158),(.056,.034),(.05,.019)])
    p.turned("Coffee", "coffee", (-.92,-.225,1.014),
             [(.065,0),(.065,.009),(.063,.01),(.061,.009)])
    rings = []
    for i in range(17):
        a = pi*i/16
        x, z = -.056 - sin(a)*.057, cos(a)*.052
        rings.append([(x-.012*sin(a)*cos(t), .015*sin(t), z+.012*cos(a)*cos(t))
                      for t in [j*pi/5 for j in range(10)]])
    p.loft("Loop handle", "glaze terracotta", (-.92,-.225,.956), rings)


def desk(p):
    # Unity anchor (-4, .08, 1). ContactHome.BuildScreen remains the only
    # display, at local depth .244, height 1.36, width 1.2, height .675.
    box = p.box
    if p.old:
        box("Top", "wood walnut", (0,0,.833), (2.6,1.1,.074))
        box("Monitor", "onyx", (0,.28,1.36), (1.245,.065,.72))
        box("Riser", "steel", (0,.30,.951), (.089,.085,.161))
        box("Foot", "steel", (0,.28,.882), (.39,.225,.024))
        box("Keyboard", "onyx", (0,-.30,.885), (1,.35,.03))
        for s in (-1,1):
            box("Cabinet", "blue", (s,0,.40), (.55,1.013,.80))
            for i in range(4):
                box("Reveal", "steel", (s,-.52,.11+i*.191), (.49,.03,.012))
                box("Pull", "gold", (s,-.522,.198+i*.191), (.18,.048,.017))
    else:
        box("Walnut desktop", "wood walnut", (0,0,.833), (2.6,1.1,.074), .011, 3)
        box("Apron", "shade", (0,.373,.741), (1.52,.044,.123), .004)
        for s in (-1,1):
            box("Toe kick", "shade", (s,.031,.042), (.493,.89,.084), .007)
            box("Case", "blue", (s,.028,.437), (.55,.957,.72), .006, 2)
            box("Drawer inset", "shade", (s,-.454,.437), (.514,.013,.712))
            for end in (-1,1):
                box("Edge", "blue", (s+end*.263,-.468,.437), (.024,.041,.72), .003, 2)
            for i in range(4):
                z = .17+i*.178
                box("Front", "blue", (s,-.483,z), (.493,.046,.17), .005, 2)
                for e in (-1,1):
                    box("Pull mount", "brass", (s+.068*e,-.518,z+.022), (.015,.029,.014), .003, 2)
                box("Pull", "brass", (s,-.536,z+.022), (.18,.019,.017), .006, 3)

        box("Panel back", "metal", (0,.279,1.36), (1.245,.052,.72), .014, 3)
        box("Front bezel", "onyx", (0,.255,1.36), (1.238,.019,.713), .007, 2)
        box("Screen backing", "glass", (0,.2455,1.36), (1.201,.002,.676))
        box("Status light", "led", (.563,.245,1.011), (.009,.0015,.002))
        box("Stand", "metal", (0,.30,.957), (.089,.085,.168), .012, 3)
        box("Foot", "metal", (0,.28,.882), (.39,.225,.024), .01, 3)
        box("Stand insert", "black", (0,.266,.893), (.192,.098,.004), .001)
        box("Keyboard", "onyx", (0,-.30,.885), (1,.35,.03), .012, 3)
        box("Switch plate", "metal", (0,-.30,.900), (.958,.306,.006), .002)
    for i in range(13):
        for j in range(4):
            x,y = -.42+i*.07,-.404+j*.07
            if p.old:
                box("Key", "linen", (x,y,.906), (.06,.056,.012))
            else:
                finish = "linen" if 0 < i < 12 and j else "paper"
                if (i,j) == (0,3):
                    finish = "terracotta"
                box("Blank keycap", finish, (x,y,.909), (.061,.057,.016), .005, 2)
    mug(p)
    plant(p)


def build(which, old=False):
    """Add one centred model to the caller's empty Blender scene."""
    {"desk": desk, "shelves": shelves, "tv": tv}[which](Parts(old))
    bpy.context.view_layer.update()
