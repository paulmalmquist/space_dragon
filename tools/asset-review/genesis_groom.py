"""Static short cut on the fitted G9 Ty benchmark. All x/y/z here in millimetres."""
import bpy
import numpy as np
from portrait_fit import groom, smooth


def normalized(p):
    return p / np.maximum(1e-6, np.linalg.norm(p, axis=1, keepdims=True))


def roots(scene, rng):
    body = scene.objects['Ty for Genesis 9 Mesh']
    dep = bpy.context.evaluated_depsgraph_get()
    ev = body.evaluated_get(dep)
    me = ev.data
    points = np.empty((len(me.vertices),3),'f')
    me.vertices.foreach_get('co', points.ravel())
    points = points @ np.array(ev.matrix_world.to_3x3()).T * 1000.
    points += np.array(ev.matrix_world.translation)*1000.
    me.calc_loop_triangles()
    ids = np.empty((len(me.loop_triangles),3),'i')
    me.loop_triangles.foreach_get('vertices', ids.ravel())
    ids = ids[(points[:,2]>1450)[ids].all(axis=1)]
    t = points[ids]
    cross = np.cross(t[:,1]-t[:,0], t[:,2]-t[:,0])
    area = np.linalg.norm(cross,axis=1)*.5
    select = rng.choice(len(t),size=round(2.05*area.sum()),p=area/area.sum())
    samples = t[select]
    uv = rng.random((len(samples),2,1))
    uv[uv.sum(axis=1)[:,0]>1.] = 1.-uv[uv.sum(axis=1)[:,0]>1.]
    p = samples[:,0]+np.sum(uv*(samples[:,1:]-samples[:,:1]),axis=1)
    x,y,z = p.T
    # Front hairline, widow's peak, temple corners, sideburn taper and nape.
    az = np.degrees(np.arctan2(abs(x),-y))
    line = np.interp(az,[0,12,30,43,50,55,60,63,66,70,78,92,105,112,124,142,167,180],
                      [1607,1611,1613,1609,1596,1584,1578,1576,1541,1544,1568,
                       1571,1569,1550,1504,1483,1474,1479])
    line += 1.1*np.sin(x*.35+y*.23)+.78*np.cos(x*.72-y*.32)+.77*np.sin(.86*y)
    depth = z-line
    keep = (rng.random(len(select))<smooth((depth+5.)/12.)) & (abs(x)<82)
    keep &= (z>1574) | (y>32.) | ((y<-17.) & (abs(x)>64.))
    # Reject inner surfaces and ear folds.
    normal = normalized(cross[select])
    radial = normalized((p-[0.,4.,1559.])/[79.,97.,103.])
    keep &= (normal*radial).sum(1)>.39
    return p[keep],normalized(normal[keep]*.7+radial[keep]*.3),depth[keep]


def crop(scene):
    rng = np.random.default_rng(401)
    p,n,depth = roots(scene,rng)
    x,y,z = p.T
    side = smooth((abs(x)-36.)/34.)
    crown = smooth((z-1576.)/63.)*(1.-.74*side)
    fade = smooth((depth+2.)/23.)
    tufts = np.sin(.238*x+.17*y+.79*np.sin(y*.21))*np.cos(.16*y+.05*z)
    swirl = np.sin(y*.192-x*.17+np.sin(.33*x))
    forward = smooth((-y+11.)/78.)
    part = np.tanh((x+35.-.14*y)/5.)
    flow = np.column_stack([1.17*part+.38*swirl,
             .64-.97*crown+.43*tufts-.15*side,
             -.8+1.14*crown+.41*forward+.51*swirl])
    flow += rng.normal(0,.062,flow.shape)
    direction = normalized(flow - n*(flow*n).sum(1,keepdims=True))
    transverse = normalized(np.cross(direction,n))
    loose = rng.random(len(x))<.04
    length = (6.+10.*fade+25.*crown+5.3*tufts+16*forward*crown)
    length *= (.64+.36*smooth((depth+1.)/11.))*rng.uniform(.83,1.14,len(x))
    lift = (1.3+fade*2.6+14.1*crown+5.3*tufts*crown)*rng.uniform(.86,1.08,len(x))
    lift += loose*rng.uniform(1.,6.,len(x))
    u = np.linspace(0,1,10)[None,:]
    along = length[:,None]*u
    arc = lift[:,None]*np.sin(2.31*u) - along**2/183. - .38
    wave = (tufts*2.9+swirl*1.8)[:,None]*np.sin(u*4.2)*u
    wave += .42*np.sin(u*9+rng.uniform(0,6.28,(len(x),1)))*u
    q = p[:,None,:]+n[:,None,:]*arc[:,:,None]
    q += direction[:,None,:]*along[:,:,None]+transverse[:,None,:]*wave[:,:,None]
    q[:,:,2] -= (1.4+4.8*forward[:,None]*crown[:,None])*(u**2.25)
    r = rng.uniform(.031,.052,(len(p),1))*(1.-.95*u**3.2)
    r *= (.76+.24*fade)[:,None]
    assert 20000<len(p)<175000
    obj = groom(scene,'Short chestnut crop',[q*.001],[r*.001],(.017,.007,.0038),.446)
    # Short highlights alternate naturally with darker guard hairs.
    t = obj.data.materials[0].node_tree
    bsdf = next(a for a in t.nodes if a.type == 'BSDF_HAIR_PRINCIPLED')
    hair = t.nodes.new('ShaderNodeHairInfo')
    hair.location = -900,180
    ramp = t.nodes.new('ShaderNodeValToRGB')
    ramp.location = -625,180
    ramp.color_ramp.elements[0].color = (.004,.0016,.0007,1)
    ramp.color_ramp.elements[1].color = (.037,.013,.0075,1)
    ramp.color_ramp.elements.new(.83).color = (.013,.005,.0023,1)
    t.links.new(hair.outputs['Random'],ramp.inputs['Fac'])
    t.links.new(ramp.outputs[0],bsdf.inputs['Color'])
    print('Strands',len(p),flush=True)
