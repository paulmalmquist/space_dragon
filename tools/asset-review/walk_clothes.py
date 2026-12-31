"""A local running outfit for the generic Ty walk study."""
import bpy
from math import sin, cos, pi


def cloth(name, rgb, rough=.75):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*rgb,1.)
    n = m.node_tree.nodes.get('Principled BSDF')
    n.inputs['Base Color'].default_value = m.diffuse_color
    n.inputs['Roughness'].default_value = rough
    n.inputs['Sheen Weight'].default_value = .14
    return m


def refit_shorts(scene, rig):
    """Replace only the fitted shorts when revisiting an existing walk."""
    old = scene.objects['Track shorts']
    mesh = old.data
    assert old.parent == rig and old.type == 'MESH' and mesh.users == 1
    mats = list(mesh.materials)
    bpy.data.objects.remove(old, do_unlink=True)
    bpy.data.meshes.remove(mesh)
    for mat in mats:
        if mat.users == 0:
            bpy.data.materials.remove(mat)
    return shorts(scene, rig)


def shorts(scene, rig):
    # Cross sections in rig-local millimetres. Match the Ty hip and seat
    # under the actual shirt hem. Relax the outer seam over the hip joint.
    # Height, outer half-width, centre gap, front, back, rise into seat.
    rings = [
        (545, 181, 10, 82,  97, 0), (549, 181, 10, 82,  97, 0),
        (555, 180, 10, 81,  96, 0), (558, 180, 10, 81,  96, 0),
        (568, 180, 10, 82,  96, 0), (585, 181,  9, 84,  97, 0),
        (610, 183,  7, 89,  97, 0), (635, 185,  6, 93,  98, 0),
        (660, 187,  4, 96,  98, 0), (685, 189,  3, 98,  99, 0),
        (701, 190,  0,100, 100, 0), (711, 191,  0,101, 102,.15),
        (722, 191,  0,102, 105,.35),(737, 191,  0,106, 110,.59),
        (753, 190,  0,110, 116,.77),(769, 189,  0,112, 122,.89),
        (785, 186,  0,114, 126,.96),(800, 181,  0,117, 127, 1),
        (815, 176,  0,115, 126, 1), (830, 172,  0,112, 124, 1),
        (845, 169,  0,110, 122, 1), (875, 166,  0,109, 120, 1)]
    vertices, faces, indices, skin = [], [], [], []
    N = 72
    for side in (1,-1):
        for row,(h,width,gap,front,back,rise) in enumerate(rings):
            base = len(vertices)
            arc_limit = pi*(1.-.5*rise)
            inside = cos(arc_limit)
            free = min(1., max(0., (830-h)/80.))
            upper = min(1., max(0., (h-773.)/46.))
            for j in range(N+1):
                t = pi*(2*j/N-1)
                arc = arc_limit*t/pi
                x = gap+(width-gap)*(cos(arc)-inside)/(1.-inside)
                y = .5*(back-front)+.5*(back+front)*sin(arc)
                # Leave clearance under the vents at the back of the shirt.
                x *= 1.-upper*(.023+.046*max(0.,sin(2*arc)))
                y *= 1.-upper*.052
                if sin(arc)<0:
                    y -= max(0.,1-abs(h-775.)/61.)*3.*sin(2*arc)**2
                # Offset the hem above the knee. Small irregular gathers
                # near the inseam and pocket, with a longer hanging fold.
                z = h+free*(3*sin(3*t+side)+4*cos(t)+4*sin(t))
                fold = 2.1*sin(8*t+.009*h+side)*cos(3*t+.004*h)
                fold += 1.6*sin(13*t+.013*h+side)*sin(2*t-.008*h)
                fold += 3.5*sin(.086*h+5*t+side)*max(0.,1-abs(h-720)/73.)*sin(t)**2
                fold *= free*min(1.,x/48.)
                # Room over the outside of the quadriceps during toe-off.
                fullness = max(0.,1.-abs(h-605.)/61.)
                fold += 8.*fullness*max(0.,cos(arc+.80))**4
                x += fold*cos(arc)
                y += fold*sin(arc)
                if j==0 or j==N:
                    x,z = gap,h-4*free
                vertices.append((side*x*.001,y*.001,z*.001))
                # The femur starts at z=863. Blend continuously toward the
                # pelvis, keeping the front and back centre seams welded.
                thigh = min(1.,max(0.,(881-h)/310.))
                thigh *= thigh*(3.-2.*thigh)
                thigh *= min(1.,x/55.+max(0.,(701-h)/65.))
                skin.append(('l_thightwist1' if side==1 else 'r_thightwist1',thigh))
                if row and j:
                    k = base+j
                    face = (k-N-2,k-N-1,k,k-1)
                    faces.append(face if side==1 else tuple(reversed(face)))
                    stripe = row == 2 or (j in (N//2,N//2+1) and h < 830)
                    indices.append(1 if stripe else 2 if row == 3 else 0)
    mesh = bpy.data.meshes.new('Track shorts')
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    ob = bpy.data.objects.new('Track shorts',mesh)
    scene.collection.objects.link(ob)
    ob.parent = rig
    for mat in (cloth('Midnight twill',(.024,.046,.092)),cloth('Hem',(.042,.079,.14)),
                cloth('Binding',(.11,.183,.25))):
        mesh.materials.append(mat)
    for poly,index in zip(mesh.polygons,indices):
        poly.material_index = index
        poly.use_smooth = True
    gr = {k:ob.vertex_groups.new(name=k) for k in ('l_thightwist1','r_thightwist1','pelvis')}
    assert all(rig.data.bones[k].use_deform for k in gr)
    for j,(name,w) in enumerate(skin):
        gr['pelvis'].add([j],1.-w,'REPLACE')
        gr[name].add([j],w,'REPLACE')
    weld = ob.modifiers.new('Stitch seam','WELD')
    weld.merge_threshold = .00002
    mod = ob.modifiers.new('Leg motion','ARMATURE')
    mod.object = rig
    mod.use_deform_preserve_volume = True
    sub = ob.modifiers.new('Soften folds','SUBSURF')
    sub.levels = sub.render_levels = 1
    hem = ob.modifiers.new('Inside hem','SOLIDIFY')
    hem.thickness = .0015
    return ob


def outfit(scene,rig,shoes):
    old = scene.objects['G9 Base Shorts Mesh']
    old.hide_render = old.hide_viewport = True
    shorts(scene,rig)
    skin = scene.objects['Ty for Genesis 9 Mesh']
    hide = skin.vertex_groups.new(name='Under clothing')
    ids = []
    for v in skin.data.vertices:
        x,y,z = skin.matrix_world @ v.co
        if (.593<z<.856 and abs(x)<.194) or (shoes and z<.106):
            ids.append(v.index)
    hide.add(ids,1.,'REPLACE')
    mask = skin.modifiers.new('Under clothing','MASK')
    mask.vertex_group = hide.name
    mask.invert_vertex_group = True
    mask.use_smooth = True
    tee = scene.objects['G9 Base Shirt Mesh']
    for slot in tee.material_slots:
        slot.material = cloth('Atlantic cotton',(.045,.155,.199))
    # Leave room for the waistband just below the shirt hem.
    for v in tee.data.vertices:
        x,y,z = tee.matrix_world @ v.co
        if z<.924:
            gain = 1.+.060*min(1.,(.924-z)/.095)
            v.co.x *= gain
            v.co.y *= gain
    if shoes:
        import walk_shoes
        walk_shoes.create(scene,rig)
