"""Bake a fitted root shadow from the actual SD-200 hair and brow locations."""
import bpy
import numpy as np
from mathutils.kdtree import KDTree


def root_shadow(rig, basis, color, luke):
    size = len(color)
    model = basis.to_4x4() @ rig.matrix_world.inverted()
    body = bpy.context.scene.objects['Ty for Genesis 9 Mesh']
    mesh = body.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    mesh.calc_loop_triangles()
    tr = model @ body.matrix_world
    pos = np.array([tuple(tr@v.co) for v in mesh.vertices])
    uv = np.array([tuple(c.uv) for c in mesh.uv_layers.active.data])*size-.5
    slots = {i for i,mat in enumerate(mesh.materials) if 'Head' in mat.name}
    rng = np.random.default_rng(1590)
    for hair in rig.children_recursive:
        if hair.type!='CURVES' or hair.hide_render:
            continue
        brow = hair.name.startswith('Fitted brow')
        if brow:
            tint = np.array((80,46,27) if luke else (112,79,55))
            width = .00245
        else:
            tint = np.array((60,39,29) if luke else (92,62,38))
            width = .0042
        transform = model @ hair.matrix_world
        tree = KDTree(len(hair.data.curves))
        for i,c in enumerate(hair.data.curves):
            tree.insert(transform@c.points[0].position,i)
        tree.balance()
        distances = np.array([tree.find(p)[2] for p in pos])
        opacity = np.zeros((size,size))
        for tri in mesh.loop_triangles:
            if tri.material_index not in slots:
                continue
            indices = list(tri.vertices)
            if min(distances[indices])>width*3.5:
                continue
            a,b,c = uv[list(tri.loops)]
            u,v = b-a,c-a
            den = u[0]*v[1]-u[1]*v[0]
            if abs(den)<1e-7:
                continue
            x0,y0 = np.maximum(0,np.floor(np.minimum(np.minimum(a,b),c)-2)).astype(int)
            x1,y1 = np.minimum(size,np.ceil(np.maximum(np.maximum(a,b),c)+3)).astype(int)
            y,x = np.mgrid[y0:y1,x0:x1]
            s = ((x-a[0])*v[1]-(y-a[1])*v[0])/den
            t = ((y-a[1])*u[0]-(x-a[0])*u[1])/den
            # Small dilation at UV boundaries keeps the mip chain continuous.
            pick = (s>=-.08)&(t>=-.08)&((s+t)<=1.08)
            s,t = s[pick,None],t[pick,None]
            A,B,C = pos[indices]
            points = A+s*(B-A)+t*(C-A)
            gap = np.array([tree.find(p)[2] for p in points])
            weight = np.clip((width-gap)/(width*.64),0.,1.)
            weight *= weight*(3.-2.*weight)
            if not brow:
                # Fade the short underlayer approaching temples and sideburns.
                weight *= .67+.33*np.clip((points[:,1]-.979)/.047,0,1)
            pix = (y[pick],x[pick])
            opacity[pix] = np.maximum(opacity[pix],weight)
        for _ in range(2):
            opacity = .4*opacity + .15*(np.roll(opacity,1,0)+np.roll(opacity,-1,0)
                                       +np.roll(opacity,1,1)+np.roll(opacity,-1,1))
        opacity *= .31 if brow else .958
        copper = tint[None,None,:]*rng.uniform(.88,1.13,(size,size,1))
        color[:,:,:3] = color[:,:,:3]+(copper-color[:,:,:3])*opacity[:,:,None]
        print(hair.name,'root shadow coverage',np.count_nonzero(opacity>.28),flush=True)
