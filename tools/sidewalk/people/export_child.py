"""Bake a clothed SD-200 walk study into a private, skinned SIDEWALK player asset.

Run Blender in background with factory startup, offline, autoexec disabled.
Arguments after -- are the existing Luke/Third walk blend and NEW destination.
Only evaluated character data, selected Daz maps and retargeted keys are read.
The input scenes are never saved.
"""
import hashlib
import struct
import sys
from pathlib import Path
from subprocess import check_output

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from junior_swing import response
from groom_density import root_shadow

assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
src, dest = map(Path, sys.argv[sys.argv.index('--')+1:])
src, dest = src.resolve(), dest.resolve()
assert not dest.exists() and dest.suffix == '.bin'
digest = hashlib.sha256(src.read_bytes()).hexdigest()
luke = digest == '7c73b1014d905aebe1b2b23715c1857a0825f3ac556df81f4f6343885486d23b'
assert luke or digest == '056d30cf700e7436c5f9889d772fc06adb64129257ac322798d03e57c4e4fc9c'
bpy.ops.wm.open_mainfile(filepath=str(src), load_ui=False, use_scripts=False)
s = bpy.context.scene
assert s.get('third_walk') and bool(s.get('luke_walk')) == luke
rig = s.objects['Ty for Genesis 9']
assert len(rig.data.bones) == 236 and s.frame_end == 186
# Metres. Left-handed +Z forward, Y up. Reverse triangle winding once.
J = Matrix(((-1,0,0),(0,0,1),(0,-1,0)))
basis = J * rig.scale.x


def field(data, name, size, t='f'):
    a = np.empty((len(data),size),t)
    data.foreach_get(name, a.ravel())
    return a


def pack(fmt, *v):
    f.write(struct.pack('<'+fmt, *v))


def array(a, dtype='<f4'):
    assert np.all(np.isfinite(a))
    f.write(np.ascontiguousarray(a,dtype).tobytes())


def label(name):
    b = name.encode('ascii')
    assert len(b) < 128
    f.write(bytes([len(b)]) + b)


def center(ob):
    return basis @ (rig.matrix_world.inverted() @ ob.matrix_world @ Vector(
        field(ob.data.vertices,'co',3).mean(0)))


def joints():
    global links, names, bind
    s.frame_set(1)
    rig.data.pose_position = 'REST'
    bpy.context.view_layer.update()
    # Collapse helper and facial joints that are never keyed. Preserve all
    # bending and twisting limb joints, including the original fingers.
    skip = {'lowerfacerig','upperfacerig','upperteeth','lowerteeth'}
    names, parent, bind, links = [], {}, {}, {}
    for b in rig.data.bones:
        name = b.name
        p = links[b.parent.name] if b.parent else None
        if ('(drv)' in name or name in skip or name.startswith('tongue')
                or 'toe' in name and not name.endswith('_toes')
                or p == 'head' and name not in ('l_eye','r_eye','lowerjaw')
                or p == 'lowerjaw'):
            links[name] = p
            continue
        links[name], parent[name] = name, p
        names.append(name)
        bind[name] = basis @ b.head_local
    if not luke:
        names.append('ponytail')
        parent['ponytail'] = 'head'
        bind['ponytail'] = center(s.objects['Junior | Violet tie'])
    names.append('hem')
    parent['hem'] = 'spine1'
    bind['hem'] = Vector((0,.637,0))
    pack('i', len(names))
    for name in names:
        label(name)
        p = parent[name]
        pack('i3f', names.index(p) if p else -1, *(bind[name]-bind[p] if p else bind[name]))
    rig.data.pose_position = 'POSE'
    # The heavy strand evaluator isn't used for the sampled cards. Keep
    # only its tie motion when extracting the pair of pendulum tracks.
    if not luke:
        for mod in s.objects['Junior | Honey blonde'].modifiers:
            mod.show_viewport = False
    swing = np.zeros((186,3)) if luke else response(s, s.objects['Junior | Violet tie'])
    keyframes = []
    for i in range(186):
        s.frame_set(i+1)
        absolute = {}
        data = []
        for name in names:
            p = parent[name]
            if name in ('ponytail','hem'):
                local = Matrix.Translation(bind[name]-bind[p])
                if name == 'ponytail':
                    # Apply the fitted pendulum about the elastic.
                    from mathutils import Euler
                    local @= (J @ Euler(swing[i]).to_matrix() @ J.transposed()).to_4x4()
            else:
                b = rig.pose.bones[name]
                rot = J @ (b.matrix @ b.bone.matrix_local.inverted()).to_3x3() @ J.transposed()
                mat = rot.to_4x4()
                mat.translation = basis @ b.head
                absolute[name] = mat
                local = absolute[p].inverted() @ mat if p else mat
            q = local.to_quaternion()
            data.append((*local.translation,q.x,q.y,q.z,q.w))
        keyframes.append(data)
    array(keyframes)
    s.frame_set(1)
    rig.data.pose_position = 'REST'
    bpy.context.view_layer.update()
    print('Joints',len(names),'frames',len(keyframes),flush=True)


def pixels(image_name, n):
    path = Path(bpy.path.abspath(bpy.data.images[image_name].filepath)).resolve()
    assert path.is_file() and 'my daz 3d library' in str(path).lower()
    raw = check_output(['ffmpeg','-loglevel','error','-threads','2','-i',str(path),
        '-vf',f'scale={n}:{n}:flags=lanczos,vflip','-threads','2','-f','rawvideo',
        '-pix_fmt','rgba','pipe:1'])
    return np.frombuffer(raw,'u1').reshape(n,n,4).copy()


def tex(name, rgba):
    assert rgba.shape[0] == rgba.shape[1] and rgba.shape[2]==4
    label(name)
    pack('i',len(rgba))
    array(np.clip(rgba,0,255), 'u1')


def srgb(x):
    return np.clip(np.power(np.maximum(x,0),1/2.2)*255,0,255)


def maps():
    pack('i',9)
    for part, number, size in [('Head',1,1024),('Body',2,256),('Arms',4,512)]:
        color = pixels(f'G9Feminine02_{part}_D_100{number}.jpg',size)
        color[:,:,:3] = np.clip(color[:,:,:3]*[1.104,1.115,1.127],0,255)
        if part=='Head':
            root_shadow(rig,basis,color,luke)
        tex(part,color)
    tex('Normal',pixels('G9Feminine02_Head_NM_1001.jpg',1024))
    iris = pixels('Genesis9_Eyes_Iris_16.png',1024).astype(float)
    whites = pixels('Genesis9_Eyes_Sclera_01',1024).astype(float)
    # The Daz split iris occupies a 2:1 file while the sclera uses the
    # whole 1:1 UDIM. Only the top row belongs to these fitted eye shells.
    iris[512:] = (iris[::2]+iris[1::2])*.5
    iris[:512,:,3] = 0
    y,x = np.mgrid[:1024,:1024]
    # Enlarge the fitted iris under the lids and aim both visual axes at
    # a common point ahead. Leave the full sclera and eye shell unchanged.
    u,v = x%512-256 - np.where(x<512,10,-10), y-756
    r = np.sqrt(u*u+v*v)
    pull = .81 + .07*np.clip((r-60)/48,0,1)
    xx = np.clip(np.rint(np.where(x<512,256,768)+pull*u),0,1023).astype(int)
    yy = np.clip(np.rint(768+pull*v),0,1023).astype(int)
    iris = iris[yy,xx]
    iris[:,:,:3] *= [.78,.57,.43] if luke else [.90,.77,.61]
    edge = np.exp(-((r-114)/18)**2)
    iris[:,:,:3] *= (1.-.39*edge[:,:,None])
    shade = .92-.22*np.clip((r-117)/65,0,1)
    whites[:,:,:3] *= shade[:,:,None]*[1.,1.03,1.06]
    eye = (whites+(iris-whites)*iris[:,:,3:]/255.)
    # A small wet catch light in addition to the dynamic specular lobe.
    d = (u+40)**2 + (v-48)**2
    shine = np.minimum(1, .93*np.exp(-d/152.)+.21*np.exp(-d/720.))
    eye += (246.-eye)*shine[:,:,None]
    eye[:,:,3]=255
    tex('Eye',eye)
    lash = pixels('Genesis9_Eyelashes01_C',1024)
    lash[:,:,3] = lash[:,:,0]
    lash[:,:,:3] = [78,48,31] if luke else [85,57,39]
    tex('Lash',lash)
    # Sample the two interleaved stripes of the portrait's woven check.
    k = np.arange(256)/256.
    t = np.minimum(k,1-k)
    stripes = np.tile([.009,.018,.047],(256,1))
    stripes[(t>.01)&(t<.039)] = [.450,.012,.015]
    stripes[(t>.385)&(t<.46)] = [.015,.112,.079]
    plaid = np.full((256,256,4),255.)
    plaid[:,:,:3] = srgb(.5*(stripes[:,None,:]+stripes[None,:,:]))
    tex('Check',plaid)
    palette = np.full((256,256,4),255.)
    for mat in bpy.data.materials:
        if not mat.name.startswith(('Trainer | ','Luke | ','Junior | ')):
            continue
        shader = next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if mat.node_tree else None
        if shader:
            paint[mat.name] = tuple(shader.inputs['Base Color'].default_value[:3])
    for j, color in enumerate(paint.values()):
        y, x = divmod(j,8)
        palette[32*y:32*y+32,32*x:32*x+32,:3] = srgb(color)
    assert len(paint) <= 64
    tex('Cloth',palette)
    rng = np.random.default_rng(61)
    # Parallel fine tones give each tapered strip several strands. Keep a
    # range of dark roots and pale ends, even after mip filtering.
    hair = np.full((256,256,4),255.)
    base = [.052,.022,.009] if luke else [.184,.096,.035]
    value = np.linspace(.46,1.56,256)[None,:]*rng.uniform(.58,1.4,(1,256))
    value = value*np.linspace(.78,1.19,256)[:,None]
    hair[:,:,:3] = srgb(value[:,:,None]*base)
    tex('Hair',hair)
    print('Baked selected material maps',flush=True)


paint = {'Nail':(.68,.39,.29),'Mouth':(.065,.012,.013),'Teeth':(.76,.645,.535),
         'Brow':(.056,.027,.014) if luke else (.118,.067,.034)}


def swatch(name):
    row, col = divmod(list(paint).index(name),8)
    return ((col+.5)/8,(row+.5)/8)


def surface(name):
    if name in paint and name!='Luke | Navy check':
        return 'Cloth', swatch(name)
    if name.startswith('Ty | '):
        part = name.split(' | ')[1]
        return ('Body' if part=='Legs' else part), None
    if name in ('Fingernails','Toenails'):
        return 'Cloth', swatch('Nail')
    if name.startswith('Eye '):
        return 'Eye', None
    if name.startswith('Eyelashes'):
        return 'Lash', None
    if name == 'Luke | Navy check':
        return 'Check', None
    if name == 'Mouth Cavity':
        return 'Cloth', swatch('Mouth')
    raise ValueError(name)


def add(surface, coords, normals, uv, bones, weights, faces, shapes=None):
    assert len(coords) == len(normals) == len(weights) == len(uv)
    assert np.allclose(weights.sum(1),1,atol=.0001)
    assert faces.min()>=0 and faces.max()<len(coords)
    groups.setdefault(surface,[]).append((coords,normals,uv,bones,weights,faces,shapes))


def shape_displacements(ob, basis_xyz, axes):
    if not ob.data.shape_keys:
        return None
    keys = ob.data.shape_keys
    if 'Soft blink' not in keys.key_blocks and 'Jaw follow' not in keys.key_blocks:
        return None
    keys.animation_data_clear()
    result = []
    for nameset in (('Soft blink',),('Small smile','Cheek lift','Smile lids','Jaw follow')):
        keys_used = [k for k in keys.key_blocks if k.name in nameset]
        for k in keys_used:
            k.value = 1
        ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        result.append((field(ev.data.vertices,'co',3)-basis_xyz) @ axes.T)
        for k in keys_used:
            k.value = 0
    return np.stack(result)


def influences(ob, m, coords):
    index = {n:i for i,n in enumerate(names)}
    bones = np.zeros((len(m.vertices),4),'u1')
    weights = np.zeros(bones.shape,'f')
    if ob.parent_bone:
        bones[:,0] = index[ob.parent_bone]
        weights[:,0] = 1
        return bones, weights
    vgroups = {g.index:index[links[g.name]] for g in ob.vertex_groups
               if links.get(g.name) and rig.data.bones[g.name].use_deform}
    loose = ob.name.endswith(('Cardigan','Shirt'))
    for i, v in enumerate(m.vertices):
        data = {}
        for g in v.groups:
            if g.group in vgroups and g.weight > .00001:
                bone = vgroups[g.group]
                data[bone] = data.get(bone,0)+g.weight
        if loose and coords[i,1]<.61:
            data[index['hem']] = min(.30,(.61-coords[i,1])*3.)
        if not data:
            data[index['head']] = 1
        for j, (b, w) in enumerate(sorted(data.items(),key=lambda q:-q[1])[:4]):
            bones[i,j],weights[i,j] = b,w
    return bones, weights/weights.sum(axis=1)[:,None]


def mesh(ob, far):
    face = ob.name.startswith(('Genesis 9','Ty for'))
    shoe = ob.name.startswith('Sneaker')
    if ob.name.startswith('Genesis 9 Tear') or (far and ob.name.startswith('Genesis 9 Eyelashes')):
        return
    # Decimate only the render copy in this offline process. Keep tread vertices
    # and both toe weights intact at near range.
    mod = None
    if far or (not face and not shoe and len(ob.data.vertices)>500):
        mod = ob.modifiers.new('Screen mesh','DECIMATE')
        mod.ratio = (.14 if face else .073) if far else (.35 if 'Leggings' in ob.name or 'Trousers' in ob.name else .24 if 'Shirt' in ob.name else .20)
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    m = ev.data
    mat = (basis.to_4x4() @ rig.matrix_world.inverted() @ ev.matrix_world)
    axes = np.array(mat.to_3x3())
    verts = field(m.vertices,'co',3)
    xyz = verts@axes.T + np.array(mat.translation)
    normals = field(m.vertices,'normal',3) @ axes.T
    normals /= np.maximum(np.linalg.norm(normals,axis=1,keepdims=True),1e-7)
    bones, weights = influences(ob,m,xyz)
    if shoe and not far:
        group = ob.vertex_groups['Outsole'].index
        ids = [v.index for v in m.vertices if any(g.group==group for g in v.groups)]
        assert len(ids) == 54
        sequence = np.array(list(zip(ids[:27],ids[::-1]))).ravel()
        toe = names.index('l_toes' if ob.name.endswith('.L') else 'r_toes')
        toe_w = ((bones==toe)*weights).sum(1)
        soles[ob.name] = np.column_stack([xyz,toe_w])[sequence]
    mats = [x.name for x in m.materials]
    uv = field(m.uv_layers.active.data,'uv',2) if m.uv_layers.active else np.zeros((len(m.loops),2),'f')
    corners = field(m.loops,'vertex_index',1,'i').ravel()
    m.calc_loop_triangles()
    triangles = field(m.loop_triangles,'loops',3,'i')[:,::-1]
    slots = field(m.loop_triangles,'material_index',1,'i').ravel()
    shapes = None if far else shape_displacements(ob,verts,axes)
    for j, name in enumerate(mats):
        loops = triangles[slots==j].ravel()
        if not len(loops) or name.startswith('EyeMoisture'):
            continue
        key, fixed = surface(name)
        vertex = corners[loops]
        if key=='Check' and ob.name.endswith('Shirt'):
            # A collapsed front UV seam made the vertical thread zig-zag.
            # Fit a continuous wrap to the rest-space torso after reduction.
            x,y,z = xyz[vertex].T
            angle = np.arctan2(-x,z*1.17)*8/(2*np.pi)
            blend = np.clip((z-.025)/.04,0,1)*np.clip((.07-np.abs(x))/.03,0,1)
            raw = uv[loops,0]
            fitted = angle+8*np.round((raw-angle)/8)
            uv[loops,0] = raw+(fitted-raw)*blend
        if fixed is None:
            merged = np.concatenate([vertex[:,None],uv[loops]],axis=1)
            _, keep, inv = np.unique(merged,axis=0,return_index=True,return_inverse=True)
            vid, texcoord = vertex[keep], uv[loops[keep]]
        else:
            vid, inv = np.unique(vertex,return_inverse=True)
            texcoord = np.tile(fixed,(len(vid),1))
        add(key,xyz[vid],normals[vid],texcoord,bones[vid],weights[vid],inv.reshape(-1,3),
            shapes[:,vid] if shapes is not None else None)
    if mod:
        ob.modifiers.remove(mod)


def unit(arr):
    return arr/np.maximum(np.linalg.norm(arr,axis=-1,keepdims=True),1e-7)


def cards(ob, far):
    """Subsample each groom population separately to preserve flyaways and ties."""
    data = ob.data
    brow = ob.name.startswith('Fitted brow')
    if far and brow:
        return
    xyz = field(data.attributes['position'].data,'vector',3)
    lengths = np.array([len(c.points) for c in data.curves])
    start = np.cumsum(lengths)-lengths
    pose = basis.to_4x4() @ rig.matrix_world.inverted() @ ob.matrix_world
    rng = np.random.default_rng(178)
    for n in np.unique(lengths):
        tail = not luke and n==22
        samples = min(n,3 if far else (8 if not luke and not brow else 5))
        use = np.flatnonzero(lengths==n)
        budget = 72 if brow else (580 if far else 2350)
        count = min(len(use),max(3,int(budget*len(use)/len(lengths))))
        roots = start[rng.choice(use,count,replace=False)]
        p = xyz[roots[:,None]+np.linspace(0,n-1,samples).round().astype(int)] @ np.array(pose.to_3x3()).T
        p += np.array(pose.translation)
        tangent = unit(np.gradient(p, axis=1))
        normal = unit(p - (np.array(bind['head'])+[0,.054,0]))
        if tail:
            normal = unit(p-p.mean(0))
        side = unit(np.cross(tangent,normal))
        if not brow:
            phi = rng.normal(0,.39,(count,1,1))
            side = unit(side*np.cos(phi)+np.cross(tangent,side)*np.sin(phi))
        normal = unit(np.cross(side,tangent))
        # Seat the wider underlayer flush to the scalp. A second, finer layer
        # carries the outline so card ends don't read as blunt blocks.
        width = .00013 if brow else (.0084 if far else .00270)
        if not brow:
            center = np.array(bind['head'])+[0,.052,-.004]
            outward = unit((p-center)/[.075,.111,.087])
            if not tail:
                normal = unit(.23*normal+.77*outward)
        half = rng.uniform(.57,1.13,(count,1,1))*width*np.linspace(1.,.12,samples)[None,:,None]**.67
        if not brow and not far:
            dense = rng.random((count,1,1))<.46
            half *= np.where(dense,1.10,.38)
            if not tail:
                p -= outward*np.where(dense,.0012,-.00028)
                if luke:
                    # The fine layer carries the fringe. Shorten and taper the
                    # broad underlayer before it reaches the forehead.
                    front = np.clip((p[:,:,2:3]-.042)/.032,0,1)
                    tips = np.linspace(0,1,samples)[None,:,None]**1.6
                    half *= 1.-front*(.18+.74*tips)
                    p[:,:,1:2] += front*tips*np.where(dense,.004,.001)
        coords = np.stack([p-half*side,p+half*side],axis=2).reshape(-1,3)
        normals = np.repeat(normal.reshape(-1,3),2,axis=0)
        if brow:
            uv = np.tile(swatch('Brow'),(len(coords),1))
        else:
            u = rng.uniform(.045,.945,(count,1,1))+np.array([-.031,.031])
            uv = np.empty((count,samples,2,2))
            uv[:,:,:,0] = u
            uv[:,:,:,1] = np.linspace(.03,.96,samples)[None,:,None]
            uv = uv.reshape(-1,2)
        bones = np.zeros((len(coords),4),'u1')
        weights = np.zeros(bones.shape,'f')
        bones[:,0] = names.index('head')
        weights[:,0] = 1
        if tail:
            bones[:,1] = names.index('ponytail')
            weights[:,1] = np.clip(uv[:,1]*1.8-.12,0,1)
            weights[:,0] -= weights[:,1]
        row = np.arange(0,len(coords),2).reshape(-1,samples)[:,:-1].ravel()
        faces = (row[:,None]+[0,1,2,2,1,3]).reshape(-1,3)
        add('Cloth' if brow else 'Hair',coords,normals,uv,bones,weights,faces)


def write_lod():
    total = 0
    pack('i',len(groups))
    for key, segments in groups.items():
        label(key)
        offsets = np.cumsum([0]+[len(seg[0]) for seg in segments])
        count = int(offsets[-1])
        pack('i',count)
        for i in range(5):
            array(np.concatenate([seg[i] for seg in segments]), 'u1' if i==3 else '<f4')
        faces = np.concatenate([seg[5]+delta for seg,delta in zip(segments,offsets)])
        assert faces.max()<count
        pack('i',faces.size)
        array(faces,'<i4')
        has_shapes = any(seg[6] is not None for seg in segments)
        pack('?',has_shapes)
        if has_shapes:
            array(np.concatenate([seg[6] if seg[6] is not None else np.zeros((2,len(seg[0]),3))
                                  for seg in segments],axis=1))
        print(' ',key,count,'vertices',len(faces),'triangles',flush=True)
        total += len(faces)
    print('LOD total',total,'triangles',flush=True)


with dest.open('xb') as f:
    f.write(b'SDC1')
    joints()
    maps()
    soles = {}
    for far in (False,True):
        groups = {}
        for ob in rig.children_recursive:
            if ob.hide_render:
                continue
            if ob.type=='MESH':
                mesh(ob,far)
            elif ob.type=='CURVES':
                cards(ob,far)
        write_lod()
    for side in ('L','R'):
        array(soles['Sneaker.'+side])
    f.write(b'DONE')
print(dest.name,dest.stat().st_size,hashlib.sha256(dest.read_bytes()).hexdigest(),flush=True)
