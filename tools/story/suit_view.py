import bpy, sys, math, numpy as np
sys.path.insert(0,'/home/claude/story/tools'); from setlib import *; import sdm
who=sys.argv[sys.argv.index('--')+1]; look=dict(paul=('#141518','#ff2a12','#1a1b1f'),maria=('#6a3aa8','#d9b6ff','#2b1c40'),luke=('#1f4f9e','#ffb03a','#14202f'),luna=('#f07aa8','#ffd9ea','#7a3352'),lyla=('#d9dde2','#bfeaff','#4a5058'))[who]
s=clean(); d=np.load(f'/home/claude/story/work/suit-{who}.npz'); mm={'under':mat('u',look[2],.6),'plate':mat('p',look[0],.28,.35 if who!='luna' else 0,coat=.3),'glow':mat('g',look[1],.4,emit=look[1],power=5)}
for k in ('under','plate','glow'):
    F=d[k]; use=np.unique(F); r=np.full(len(d['v']),-1); r[use]=np.arange(len(use)); me=bpy.data.meshes.new(k); me.from_pydata([P(*x) for x in d['v'][use]],[],[(int(a),int(c),int(b)) for a,b,c in r[F]]); me.update(); n=np.array([P(*x) for x in d['n'][use]])
    for p in me.polygons: p.use_smooth=True
    me.normals_split_custom_set_from_vertices([tuple(x) for x in n]); obj(k,me,mm[k])
A=sdm.read(f"/home/claude/story/out/{'luna' if who=='lyla' else who}.sdm"); F=A['parts'][1][1]; use=np.unique(F); r=np.full(len(A['v']),-1); r[use]=np.arange(len(use)); me=bpy.data.meshes.new('head'); me.from_pydata([P(*x) for x in A['v'][use]],[],[(int(a),int(c),int(b)) for a,b,c in r[F]]); me.update(); uv=me.uv_layers.new(name='UVMap'); hd=mat('head','#d9a68a',.5); nt=hd.node_tree; t=nt.nodes.new('ShaderNodeTexImage'); t.image=image('/home/claude/story/out/'+dict(paul='paul',maria='maria',luke='luke',luna='girl',lyla='girl')[who]+'_head.jpg'); nt.links.new(t.outputs['Color'],nt.nodes['Principled BSDF'].inputs['Base Color'])
for l in me.loops: uv.data[l.index].uv=A['uv'][use][l.vertex_index]
for p in me.polygons: p.use_smooth=True
obj('head',me,hd)
H=A['v'][:,1].max(); s.world.node_tree.nodes['Background'].inputs[0].default_value=(.10,.12,.16,1) if 'Background' in s.world.node_tree.nodes else (0,0,0,1)
area(1.6,H*1.5,2.2,0,H*.55,0,1.2,1.2,(1,.93,.84),130*H*H/3.3); area(-2,H*1.0,1.6,0,H*.5,0,1,1.6,(.6,.75,1),60*H*H/3.3); area(.4,H*1.4,-2.2,0,H*.6,0,1.4,1.0,(.75,.85,1),120*H*H/3.3)
box('g',mat('gr','#39404a',.7),0,-.05,0,6,.1,6,bevel=0)
for i,(e) in enumerate(((.55,H*.62,2.05*H/1.2),(-.7,H*.62,-1.95*H/1.2))): shoot(f'/home/claude/story/work/suit-{who}-{i}.jpg',e,(0,H*.5,0),36,480,640,20)
