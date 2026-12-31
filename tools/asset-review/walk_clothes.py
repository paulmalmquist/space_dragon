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


def shorts(scene,rig):
    # Two leg openings transition to a common seat and waistband. Duplicate
    # centre seam vertices have matching positions and common pelvis weights.
    rings = [(551,91,0),(554,91,0),(562,90,0),(566,90,0),(595,91,0),
             (643,91,0),(680,94,0),(701,95,0),(724,96,.22),(745,96,.63),
             (772,94,1),(792,88,1),(820,78,1),(865,75,1)]
    vertices, faces, indices, skin = [],[],[],[]
    N = 56
    for side in (1,-1):
        for row,(h,r,f) in enumerate(rings):
            base = len(vertices)
            for j in range(N+1):
                t = pi*(2*j/N-1)
                outer = cos(t)
                fold = (.8+1.8*(h<780))*sin(t*9+h*.014+side)*sin(4*t+.014*h)
                width = r+fold
                half = .5*t
                x = (1-f)*(94+width*outer)+f*(2*r+fold)*cos(half)
                y = (1-f)*(r+1+fold)*sin(t)+f*(1.22*r+fold)*sin(half)
                z = h+(1-f)*(3*sin(t*3+side)+3*outer)
                if j==0 or j==N:
                    x = (1-f)*max(0,94-r)
                    y = f*(1.22*r)*(-1 if j==0 else 1)
                    z = h
                if h>=772:
                    y += 5.
                if h<643:
                    y += 7.*(643-h)/92.
                vertices.append((side*x*.001,y*.001,z*.001))
                thigh = min(1.,max(0.,(775-h)/108.))
                skin.append(('l_thightwist1' if side==1 else 'r_thightwist1',thigh*min(1,x/15)))
                if row and j:
                    k = base+j
                    face = (k-N-2,k-N-1,k,k-1)
                    faces.append(face if side==1 else tuple(reversed(face)))
                    indices.append(1 if row==2 or (j in (28,29) and h<792) else 2 if row==3 else 0)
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
