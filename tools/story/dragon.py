# The pod's own picture of the dragon: the real design (Oscar Creativo's dragon, CC BY 4.0,
# with the project's fitted armor), thinned to a ghost the game can light point by point.
import bpy, bmesh, sys, math, struct, numpy as np
D='/home/claude/together/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/'
bpy.ops.wm.read_factory_settings(use_empty=True)
for f in ('dragon-oscar-v001.glb','dragon-oscar-mechanical-v004.glb'): bpy.ops.import_scene.gltf(filepath=D+f)
act=next((a for a in bpy.data.actions if a.name.startswith('Glide')),None); sc=bpy.context.scene; print('ACTIONS',[a.name for a in bpy.data.actions])
arms=[o for o in bpy.data.objects if o.type=='ARMATURE']
for a in arms:
    a.animation_data_create(); a.animation_data.action=act
print('ACTION',act.frame_range[:] if act else None,[a.name for a in arms]); sc.frame_set(int(act.frame_range[0]+(act.frame_range[1]-act.frame_range[0])*.30))
dg=bpy.context.evaluated_depsgraph_get(); V=[];N=[];K=[];F=[];base=0
ms=[o for o in bpy.data.objects if o.type=='MESH' and len(o.data.polygons)>100]
def kind(n):
    n=n.lower()
    if any(k in n for k in('feather','forearm','arm_','hand','shoulder')) and 'spine' not in n: return 1
    if any(k in n for k in('thigh','leg_','foot','toes')): return 2
    return 0
for o in ms:
    me=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); me.transform(o.matrix_world); t=bpy.data.objects.new('t',me); sc.collection.objects.link(t)
    for g in o.vertex_groups: t.vertex_groups.new(name=g.name)
    goal=1500 if 'CUERNOS' in o.name or 'DIENTES' in o.name else 3400 if 'Armor' in o.name else max(300,len(me.polygons)*.085); m=t.modifiers.new('d','DECIMATE'); m.ratio=min(1,(goal*(.45 if 'DIENTES' in o.name else 1))/len(me.polygons)); dg2=bpy.context.evaluated_depsgraph_get(); q=bpy.data.meshes.new_from_object(t.evaluated_get(dg2),preserve_all_data_layers=True,depsgraph=dg2); bpy.data.objects.remove(t)
    bm=bmesh.new(); bm.from_mesh(q); bmesh.ops.triangulate(bm,faces=bm.faces); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-3); bm.normal_update(); lay=bm.verts.layers.deform.active; names=[g.name for g in o.vertex_groups]; bm.verts.index_update()
    for v in bm.verts:
        d=v[lay] if lay else {}; w=max(d.items(),key=lambda x:x[1])[0] if lay and len(d) else None; V.append(v.co[:]); N.append(v.normal[:]); K.append(kind(names[w]) if w is not None and w<len(names) else 0)
    F+=[[x.index+base for x in f.verts] for f in bm.faces]; base+=len(bm.verts); bm.free()
V=np.array(V);N=np.array(N);K=np.array(K);F=np.array(F); V=np.stack([-V[:,0],V[:,2],-V[:,1]],1); N=np.stack([-N[:,0],N[:,2],-N[:,1]],1); lo,hi=V.min(0),V.max(0); print('DRAGON verts',len(V),'tris',len(F),'bounds',lo.round(2),hi.round(2),'parts',np.bincount(K)); c=(lo+hi)/2; V=(V-c)/ (hi-lo).max()
E=set()
for a,b,c_ in F:
    for i,j in((a,b),(b,c_),(c_,a)): E.add((min(i,j),max(i,j)))
b=[b'DRG1',struct.pack('<ii',len(V),F.size),V.astype('<f4').tobytes(),np.concatenate([np.clip(np.round(N*127),-127,127).astype(np.int8),K[:,None].astype(np.int8)],1).tobytes(),F.astype('<u2').tobytes()]; open('/home/claude/story/out/dragon.dat','wb').write(b''.join(b)); np.savez('/home/claude/story/work/dragon.npz',v=V,n=N,k=K,f=F)
