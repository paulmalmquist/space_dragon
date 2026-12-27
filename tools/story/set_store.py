# The little neighborhood grocery. Made up: no real store, no real brands.
# Its own coordinates: the door is at the origin, inside is +z, the parking lot is -z.
import sys, os; sys.path.insert(0,'/home/claude/story/tools')
from setlib import *
W='/home/claude/story/work/'; ART=W+'store/art/'
def pic(name,path,rough=.5,coat=0):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=image(path); nt.links.new(t.outputs['Color'],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; b.inputs['Coat Weight'].default_value=coat; return m
def crust(name,a='#7a3f16',b_='#bd7731',c_='#e6b56c',flour=.0,seed=0.):
    """Baked dough: darker where it stuck out in the oven."""
    m=mat(name,rough=.8); nt=m.node_tree; b=nt.nodes['Principled BSDF']; g=nt.nodes.new('ShaderNodeNewGeometry'); mp=nt.nodes.new('ShaderNodeMapping'); mp.inputs['Location'].default_value=(seed,seed*2,0); nt.links.new(g.outputs['Position'],mp.inputs['Vector'])
    def noise(s,d): q=nt.nodes.new('ShaderNodeTexNoise'); q.inputs['Scale'].default_value=s; q.inputs['Detail'].default_value=d; q.inputs['Roughness'].default_value=.62; nt.links.new(mp.outputs['Vector'],q.inputs['Vector']); return q.outputs[0]
    lin=lambda h: tuple((lambda v:(v/12.92) if v<=.04045 else ((v+.055)/1.055)**2.4)(int(h.lstrip('#')[i:i+2],16)/255) for i in (0,2,4))
    r=nt.nodes.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=.30; e[0].color=(*lin(a),1); e[1].position=.74; e[1].color=(*lin(c_),1); k=e.new(.52); k.color=(*lin(b_),1); nt.links.new(noise(13,6),r.inputs['Fac']); col=r.outputs['Color']
    if flour:
        f=nt.nodes.new('ShaderNodeMapRange'); f.inputs['From Min'].default_value=.50; f.inputs['From Max'].default_value=.72; f.inputs['To Max'].default_value=flour; nt.links.new(noise(30,4),f.inputs['Value']); x=nt.nodes.new('ShaderNodeMix'); x.data_type='RGBA'; nt.links.new(f.outputs['Result'],x.inputs['Factor']); nt.links.new(col,x.inputs['A']); x.inputs['B'].default_value=(.86,.78,.66,1); col=x.outputs['Result']
    nt.links.new(col,b.inputs['Base Color']); bp=nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=.5; bp.inputs['Distance'].default_value=.004; nt.links.new(noise(70,3),bp.inputs['Height']); nt.links.new(bp.outputs['Normal'],b.inputs['Normal']); return m
# ---------------------------------------------------------------- goods
class Goods:
    """Every box, can and carton in one mesh, wearing one sheet of made-up labels."""
    def __init__(s): s.v=[]; s.f=[]; s.uv=[]
    def quad(s,p,uv): o=len(s.v); s.v+=p; s.f.append(tuple(range(o,o+len(p)))); s.uv+=uv
    def cell(s,cx,cy,w,h): return cx*512/4096,1-(cy*512+h)/4096,(cx*512+w)/4096,1-cy*512/4096
    def box(s,x,y,z,w,h,d,face,cell,turn=0):
        """face: the way the front looks, as (dx,dz). x,y,z is the middle of the bottom."""
        u0,v0,u1,v1=cell; e=.004; a=math.atan2(face[0],face[1])+turn; fx,fz=math.sin(a),math.cos(a); rx,rz=-fz,fx                 # the shopper's right
        def Q(i,j,k): return P(x+rx*w/2*i+fx*d/2*k,y+h*j,z+rz*w/2*i+fz*d/2*k)
        s.quad([Q(-1,0,1),Q(1,0,1),Q(1,1,1),Q(-1,1,1)],[(u0,v0),(u1,v0),(u1,v1),(u0,v1)])
        side=lambda A: s.quad(A,[(u0+e,v0+e),(u0+e*3,v0+e),(u0+e*3,v1-e),(u0+e,v1-e)])
        side([Q(1,0,1),Q(1,0,-1),Q(1,1,-1),Q(1,1,1)]); side([Q(-1,0,-1),Q(-1,0,1),Q(-1,1,1),Q(-1,1,-1)]); s.quad([Q(-1,1,1),Q(1,1,1),Q(1,1,-1),Q(-1,1,-1)],[(u0+e,v1-e*2),(u1-e,v1-e*2),(u1-e,v1-e),(u0+e,v1-e)])
    def can(s,x,y,z,r,h,cell,turn,n=14):
        u0,v0,u1,v1=cell
        for i in range(n):
            a,b=turn+2*math.pi*i/n,turn+2*math.pi*(i+1)/n; A,B=(x-r*math.sin(a),z+r*math.cos(a)),(x-r*math.sin(b),z+r*math.cos(b)); q0,q1=u0+(u1-u0)*i/n,u0+(u1-u0)*(i+1)/n
            s.quad([P(A[0],y,A[1]),P(B[0],y,B[1]),P(B[0],y+h,B[1]),P(A[0],y+h,A[1])],[(q0,v0),(q1,v0),(q1,v1),(q0,v1)])
        g=(5.5/8,1-6.5/8); o=len(s.v); s.v+=[P(x-r*.96*math.sin(turn+2*math.pi*i/n),y+h-.002,z+r*.96*math.cos(turn+2*math.pi*i/n)) for i in range(n)]; s.f.append(tuple(range(o,o+n))); s.uv+=[g]*n
    def carton(s,x,y,z,w,h,face,cell):
        s.box(x,y,z,w,h*.78,w,face,cell); u0,v0,u1,v1=cell; a=math.atan2(face[0],face[1]); fx,fz=math.sin(a),math.cos(a); rx,rz=-fz,fx; t=v1-.004
        def Q(i,j,k): return P(x+rx*w/2*i+fx*w/2*k,y+h*j,z+rz*w/2*i+fz*w/2*k)
        c=[(u0+.004,t-.01),(u1-.004,t-.01),(u1-.004,t),(u0+.004,t)]
        s.quad([Q(-1,.78,1),Q(1,.78,1),Q(1,.93,0),Q(-1,.93,0)],c); s.quad([Q(1,.78,-1),Q(-1,.78,-1),Q(-1,.93,0),Q(1,.93,0)],c); s.quad([Q(-1,.93,0),Q(1,.93,0),Q(1,1,0),Q(-1,1,0)],c); s.quad([Q(1,.93,0),Q(-1,.93,0),Q(-1,1,0),Q(1,1,0)],c)
    def make(s,name,m):
        me=bpy.data.meshes.new(name); me.from_pydata(s.v,[],s.f); u=me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv',np.array(s.uv,np.float32).reshape(-1)); me.update(); o=obj(name,me,m); bm=bmesh.new(); bm.from_mesh(me); 
        bm.to_mesh(me); bm.free(); return o
def row(g,kind,x0,x1,y,z,face,r,along):
    """One shelf's length of the same few things, pulled to the front, with a gap here and there."""
    t=x0
    while t<x1-.05:
        i=r.randrange(100); run=r.randint(3,7)
        if kind=='cereal': w,h,d=.19,.285,.062; c=g.cell(i%10%8,i%10//8,340,512)
        elif kind=='flat': w,h,d=.215,.143,.06; c=g.cell(i%8,2,512,340)
        elif kind=='can': w=.080; c=g.cell(i%8,3,512,256)
        elif kind=='carton': w=.098; c=g.cell(i%3,4,256,512)
        for k in range(run):
            if t+w>x1: return
            q=t+w/2; t+=w+.004+r.uniform(0,.006)
            if r.random()<.05: continue
            back=r.uniform(0,.03) if r.random()>.12 else r.uniform(.05,.15); X,Z=(q,z-face[1]*back) if along=='x' else (z-face[0]*back,q)
            if kind=='can':
                for lv in range(2 if r.random()<.8 else 1): g.can(X,y+.112*lv,Z,.0375,.110,c,math.pi-math.atan2(face[0],face[1])+r.uniform(-.7,.7))
            elif kind=='carton': g.carton(X,y,Z,w-.004,.245,face,c)
            elif kind=='flat':
                for lv in range(2): g.box(X,y+.145*lv,Z,w,h,d,face,c,r.uniform(-.03,.03))
            else: g.box(X,y,Z,w,h,d,face,c,r.uniform(-.035,.035))
        t+=r.uniform(.0,.02)
# ---------------------------------------------------------------- fruit
def one(model,tris,pick=None):
    """A scanned fruit, light enough to have a few hundred of, centered on itself."""
    q=prop(model,0,0,0,pick=pick); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in q]; bpy.context.view_layer.objects.active=q[0]
    if len(q)>1: bpy.ops.object.join()
    o=q[0]; me=o.data; n=len(me.polygons)
    if n>tris: m=o.modifiers.new('d','DECIMATE'); m.ratio=tris/n
    dg=bpy.context.evaluated_depsgraph_get(); new=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); new.transform(o.matrix_world); v=np.array([x.co for x in new.vertices]); mid=(v.min(0)+v.max(0))/2; new.transform(Matrix.Translation(-Vector(mid))); size=v.max(0)-v.min(0); mats=[s.material for s in o.material_slots]; bpy.data.objects.remove(o)
    for p in new.polygons: p.use_smooth=True
    return new,size,mats
def heap(name,src,spots,seed,scale=1.0,flat=False,upright=None):
    r=random.Random(seed); me0,size,mats=src; bm=bmesh.new()
    for x,y,z in spots:
        t=me0.copy(); k=scale*r.uniform(.92,1.06); rot=(Euler((r.uniform(-.35,.35),r.uniform(-.35,.35),r.uniform(0,6.28))) if flat else Euler((r.uniform(0,6.28),r.uniform(0,6.28),r.uniform(0,6.28))) if upright is None else Euler((upright[0]+r.uniform(-.12,.12),upright[1]+r.uniform(-.12,.12),upright[2]+r.uniform(-.25,.25)))).to_matrix().to_4x4()
        t.transform(Matrix.Translation(P(x,y,z))@rot@Matrix.Scale(k,4)); bm.from_mesh(t); bpy.data.meshes.remove(t)
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); [me.materials.append(m) for m in mats]; return o
def slope(x0,x1,z0,z1,y0,y1,s,layers,seed):
    """Places for round things in a bin that leans toward whoever is shopping. y0 at z0, y1 at z1."""
    r=random.Random(seed); out=[]
    for l in range(layers):
        k=0; z=z0+s*.5+(s*.25 if l%2 else 0)
        while z<z1-s*.35:
            x=x0+s*.5+(s*.5 if k%2 else 0)+(s*.25 if l%2 else 0)
            while x<x1-s*.35: 
                t=(z-z0)/(z1-z0); bulge=.05*math.sin(math.pi*(x-x0)/(x1-x0))*math.sin(math.pi*t); out.append((x+r.uniform(-1,1)*s*.07,y0+(y1-y0)*t+s*.46+l*s*.72+bulge+r.uniform(-1,1)*s*.05,z+r.uniform(-1,1)*s*.07)); x+=s*.98
            z+=s*.87; k+=1
    return out
def build():
    s=clean(); r=random.Random(3)
    plaster=mat('plaster','#f4e4bf',.92); green=mat('green','#3f7a63',.6); trim=mat('trim','#efe6d2',.5); cedar=mat('cedar',rough=.65,tex='weathered_planks',scale=1.5,tint='#f4c890',bump=.35,val=1.9,sat=.8,rot=90)
    oak=mat('oak',rough=.55,tex='oak_veneer_01',scale=1.1,tint='#f0c48c',bump=.2); oak2=mat('oak2',rough=.55,tex='oak_veneer_01',scale=1.1,tint='#e8b678',bump=.2,rot=90); floor=mat('floor',rough=.30,tex='terrazzo_tiles',scale=2.2,tint='#fff4e2',bump=.05,sat=.7,val=1.05); ceil=mat('ceiling','#f6efe0',.9)
    steel=mat('steel','#8d9297',.35,1); black=mat('black','#17191c',.45); white=mat('white','#f3f1ea',.5); brick=mat('brick',rough=.85,tex='red_brick_03',scale=1.7,tint='#ffe6d0',bump=.6,val=1.1); rubber=mat('rubber','#22252a',.7); brass=mat('brass','#c8963f',.28,1); lampglow=mat('lampglow','#fff1d6',.4,emit='#ffd9a0',power=9); tube_=mat('tubeglow','#ffffff',.4,emit='#fff2dc',power=5.5); cool=mat('coolglow','#ffffff',.4,emit='#e4f2ff',power=3.2); red=mat('red','#c23a2e',.45); chalk=mat('chalk','#26302c',.9)
    labels=pic('labels',ART+'goods.png',.42)
    # --- shell
    box('floor',floor,0,-.05,8.5,22.4,.1,17.4,bevel=0)
    for x in (-11.1,11.1): box('wall.side',plaster,x,2.7,8.5,.2,3.4,17,bevel=0); box('wall.wain',cedar,x-math.copysign(.03,x),.5,8.5,.2,1.0,17,bevel=0); box('wall.cap',oak,x-math.copysign(.09,x),1.02,8.5,.08,.06,17)
    box('wall.back',plaster,0,2.7,17.1,22,3.4,.2,bevel=0); box('wall.wain',cedar,0,.5,17.07,22,1.0,.2,bevel=0); box('wall.cap',oak,0,1.02,17.0,22,.06,.08)
    box('ceiling',ceil,0,4.45,8.5,22.2,.1,17.2,bevel=0)
    for z in (3.2,6.6,10.0,13.4): box('beam',oak,0,4.28,z,22,.26,.16,bevel=.01)
    # storefront: brick piers, frames, no glass to draw
    for x in (-10.6,-5.9,5.9,10.6): box('pier',brick,x,2.2,0,.8,4.4,.36,bevel=0)
    box('header',cedar,0,3.75,0,22,1.3,.30,bevel=0)
    for a,b in ((-10.2,-6.3),(-5.5,-1.45),(1.45,5.5),(6.3,10.2)):
        box('sill',brick,(a+b)/2,.24,0,b-a,.48,.30,bevel=0); box('frame',black,(a+b)/2,.51,0,b-a,.06,.12); box('frame',black,(a+b)/2,3.08,0,b-a,.06,.12); n=3
        for i in range(n+1): box('frame',black,a+(b-a)*i/n,1.8,0,.05,2.6,.11)
    for x in (-1.40,1.40): box('frame',black,x,1.55,0,.10,3.1,.14)
    box('frame',black,0,2.52,0,2.8,.10,.14); box('frame',black,0,3.08,0,2.8,.06,.14); box('mat',rubber,0,.008,1.2,2.4,.016,1.7,bevel=.004)
    # --- hanging signs
    for name,x,y,z,turn in (('apple',-5.2,3.05,6.6,0),('bread',-6.5,3.1,13.4,0),('cereal',3.1,3.05,6.6,0),('milk',9.0,3.05,10.0,0),('carrot',-9.6,3.0,6.6,0),('fish',6.1,3.05,10.0,0)):
        m=pic('sign.'+name,ART+f'sign_{name}.png',.7); g=Goods(); 
        for f in ((0,-1),(0,1)): g.box(x,y-.42,z+f[1]*.012,.84,.84,.02,f,(0,0,1,1))
        g.make('sign',m); [tube('signrope',black,[(x+q,y+.42,z),(x+q,4.2,z)],.006,6) for q in (-.34,.34)]
    # bunting over the fruit
    fl=[mat('flag%d'%i,c,.8) for i,c in enumerate(('#d9483b','#f2b632','#3f8f7a','#3f7fb5','#e8873a'))]
    for z0,z1 in ((3.2,6.6),(6.6,10.0)):
        a,b=np.array([-10.6,3.9,z0]),np.array([-.6,3.9,z1]); n=26; pts=[tuple(a+(b-a)*t-np.array([0,.62*4*t*(1-t),0])) for t in np.linspace(0,1,40)]; tube('string',white,pts,.004,6)
        for i in range(n):
            t=(i+.5)/n; q=a+(b-a)*t-np.array([0,.62*4*t*(1-t),0]); d=(b-a)/np.linalg.norm(b-a)*.12; me=bpy.data.meshes.new('flag'); me.from_pydata([P(*(q-d)),P(*(q+d)),P(*(q-np.array([.02,.27,.02])))],[],[(0,1,2)]); obj('flag',me,fl[i%5]); me=bpy.data.meshes.new('flag'); e=np.array([.004,0,.012]); me.from_pydata([P(*(q-d+e)),P(*(q-np.array([.02,.27,.02])+e)),P(*(q+d+e))],[],[(0,1,2)]); obj('flag',me,fl[i%5])
    # --- fruit: two islands that lean toward the shopper on both sides
    fruit={k:one(*v) for k,v in dict(apple=('food_apple_01',150),lemon=('lemon',120),lime=('food_lime_01',100),pear=('food_pears_asian_01',140),avocado=('food_avocado_01',140,None),kiwi=('food_kiwi_01',96,None),pom=('food_pomegranate_01',170),onion=('yellow_onion',140),yam=('sweet_potato',130),lychee=('food_lychee_01',60),banana=('bananas',1100,('bananas_bunch',))).items()}
    print({k:(np.round(v[1],3).tolist(),len(v[0].polygons)) for k,v in fruit.items()})
    def island(cx,cz,w,d,name):
        box('table',oak,cx,.36,cz,w-.12,.72,d-.12,bevel=.01)
        for i in range(int(w/.16)): box('slat',cedar,cx-w/2+.08+i*.16+.0,.40,cz-d/2+.03,.145,.66,.02,bevel=.004); box('slat',cedar,cx-w/2+.08+i*.16,.40,cz+d/2-.03,.145,.66,.02,bevel=.004)
        for q in (-1,1): box('lip',oak2,cx,.77,cz+q*(d/2-.02),w,.14,.035); box('endp',oak2,cx+q*w/2,.90,cz,.04,.40,d)
        box('ridge',oak,cx,1.02,cz,w,.42,.05)
    def bin_(cx0,cx1,cz,d,side,kind,s,layers,seed,scale=1,flat=False,extra=None):
        z0=cz+side*(d/2-.04); z1=cz+side*.05; sp=[(x,y,z0+(z1-z0)*t) for x,y,t in [(x,y,(z-0)/1.0) for x,y,z in slope(cx0+.03,cx1-.03,0,1,.72,1.03,s,1,seed)]] if False else [(x,y,cz+side*(d/2-.04-(z))) for x,y,z in slope(cx0+.03,cx1-.03,0,d/2-.09,.73,1.0,s,layers,seed)]
        if extra: sp=[q for q in sp if extra(*q)]
        heap('fruit.'+kind,fruit[kind],sp,seed,scale,flat); box('bed',black,(cx0+cx1)/2,.80,cz+side*(d/4),cx1-cx0,.10,d/2-.1,pitch=side*-math.degrees(math.atan2(.27,d/2-.09)),bevel=0); box('divider',oak2,cx1,.94,cz+side*d/4,.022,.30,d/2-.05,pitch=side*-math.degrees(math.atan2(.27,d/2-.09)))
    island(-5.2,5.0,3.6,1.8,'a'); x=-7.0
    for i,(k,sz) in enumerate((('apple',.078),('lemon',.066),('lime',.058))): bin_(x+i*1.2,x+(i+1)*1.2,5.0,1.8,-1,k,sz,2,10+i)
    for i,(k,sz) in enumerate((('pear',.080),('apple',.078),('pom',.088))): bin_(x+i*1.2,x+(i+1)*1.2,5.0,1.8,1,k,sz,2,20+i)
    island(-5.2,8.8,3.6,1.8,'b')
    # the bananas get a whole side, with a hollow where something landed
    def bananas(side,seed,hole):
        rr=random.Random(seed); sp=[]
        for j in range(4):
            for i in range(20):
                X=-6.88+i*.172+rr.uniform(-.02,.02)+(.08 if j%2 else 0); t=(j+.45)/4; Z=8.8+side*(.88-t*.80)
                if X>-3.52: continue
                if hole and math.hypot(X+5.2,(Z-(8.8+side*.48))*1.05)<.42: continue
                sp.append((X,.845+.27*t+.075+rr.uniform(-.012,.012),Z))
        return sp
    for side,hole in ((-1,True),(1,False)):
        me0,size,mats=fruit['banana']; heap('fruit.banana',(me0,size,mats),bananas(side,7+side,hole),31+side,1.0,upright=(side*-.34,0,(0 if side<0 else math.pi)))
        box('bed',black,-5.2,.80,8.8+side*.45,3.55,.10,.80,pitch=side*-18,bevel=0)
    # along the left wall: roots and small things, in tiers of crates
    for i,(k,sz) in enumerate((('onion',.080),('yam',.085),('kiwi',.056),('avocado',.074),('lychee',.042),('pear',.080),('onion',.080))):
        z=3.2+i*1.24; box('stand',oak,-10.55,.30,z,.86,.60,1.2,bevel=.01); box('crate',cedar,-10.45,.72,z,.86,.03,1.14,tilt=-14); 
        for q in (-1,1): box('crateside',cedar,-10.45,.80,z+q*.57,.86,.20,.022,tilt=-14)
        box('cratelip',oak2,-10.03,.70,z,.024,.16,1.16,tilt=-14); box('crateback',cedar,-10.87,.98,z,.024,.22,1.16,tilt=-14)
        sp=[(-10.06-b,y-.03,z-.55+a) for a,y,b in slope(0,1.10,0,.78,.70,.90,sz,2 if sz>.05 else 3,40+i)]; heap('fruit.'+k,fruit[k],sp,50+i,1)
    # --- shelves of everything else
    g=Goods()
    def gondola(x,z0,z1,kinds,dirs=(-1,1)):
        L=z1-z0; box('gond.core',white,x,.98,(z0+z1)/2,.05,1.90,L,bevel=0); box('gond.base',green,x,.07,(z0+z1)/2,.92,.14,L); 
        for e in (z0,z1): box('gond.end',oak,x,.98,e,.94,1.96,.04)
        for lv,y in enumerate((.15,.56,.97,1.38)):
            for d in dirs:
                box('gond.shelf',white,x+d*.245,y-.012,(z0+z1)/2,.44,.022,L-.05,bevel=.003,seg=1); box('gond.tag',green,x+d*.468,y-.010,(z0+z1)/2,.006,.045,L-.06,bevel=0)
                row(g,kinds[(lv+(0 if d<0 else 2))%len(kinds)],z0+.04,z1-.04,y,x+d*.40,(d,0),r,'z')
        box('gond.top',oak,x,1.95,(z0+z1)/2,.94,.03,L)
    gondola(1.7,6.2,13.0,('cereal','cereal','flat','cereal')); gondola(4.7,6.2,13.0,('can','flat','cereal','can')); gondola(7.7,6.2,13.0,('flat','can','cereal','flat'))
    # milk on the right wall, with its own cool light
    box('cooler.back',white,10.96,1.2,9.6,.06,2.4,7.0,bevel=0); box('cooler.top',white,10.55,2.36,9.6,.86,.24,7.0); box('cooler.base',steel,10.55,.12,9.6,.86,.24,7.0)
    for z in (6.1,13.1): box('cooler.end',white,10.55,1.2,z,.86,2.4,.06)
    for y in (.26,.72,1.18,1.64): box('cooler.shelf',white,10.62,y-.012,9.6,.62,.022,6.9,bevel=.003,seg=1); row(g,'carton',6.2,13.0,y,10.36,(-1,0),r,'z'); 
    box('cooler.light',cool,10.16,2.22,9.6,.05,.04,6.8,bevel=0)
    # --- bread, all along the back on the left, with a dark place under the bottom shelf
    crusts=[crust('crust1',flour=.8,seed=1.),crust('crust2','#8a4a1a','#c98439','#eebf78',seed=4.),crust('crust3','#5a2c10','#96571f','#cf9148',flour=.55,seed=9.)]; cut_=mat('slash','#ecc98f',.85)
    def loaf(x,y,z,L,H,D,m,turn,slashes):
        bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=20,v_segments=12,radius=1); ph=r.uniform(0,6)
        for q in bm.verts:
            c=q.co.copy(); n=1+.035*math.sin(5*c.x+ph)+.03*math.sin(7*c.y+ph*2); q.co=Vector((math.copysign(abs(c.x)**.82,c.x)*L/2*n,math.copysign(abs(c.y)**.88,c.y)*D/2*n,(max(c.z,-.42)+.42)/1.42*H*n))
        me=bpy.data.meshes.new('loaf'); bm.to_mesh(me); bm.free(); [setattr(p,'use_smooth',True) for p in me.polygons]; o=obj('loaf',me,m); o.location=P(x,y,z); o.rotation_euler=Euler((0,0,turn))
        for k in range(slashes):
            t=(k+.5)/slashes*1.3-.65; bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=10,v_segments=6,radius=1)
            for q in bm.verts: q.co=Vector((q.co.x*.013+t*L/2+q.co.y*.022,q.co.y*D*.30,q.co.z*.006+H*(1-.55*t*t)*(1-.16*q.co.y**2)*1.0))
            me=bpy.data.meshes.new('slash'); bm.to_mesh(me); bm.free(); [setattr(p,'use_smooth',True) for p in me.polygons]; o=obj('loaf.slash',me,cut_); o.location=P(x,y,z); o.rotation_euler=Euler((0,0,turn))
    bx0,bx1,bz=-9.7,-3.3,16.55
    box('bread.back',cedar,(bx0+bx1)/2,1.25,16.96,bx1-bx0,2.5,.05,bevel=0)
    for x in (bx0,-7.57,-5.43,bx1): box('bread.side',oak2,x,1.22,bz,.05,2.44,.80)
    for lv,(y,d) in enumerate(((.40,.86),(.86,.74),(1.30,.64),(1.72,.56))):
        box('bread.shelf',oak,(bx0+bx1)/2,y-.02,16.95-d/2,bx1-bx0,.04,d); box('bread.lip',oak2,(bx0+bx1)/2,y+.03,16.95-d,bx1-bx0,.07,.022)
        x=bx0+.26
        while x<bx1-.2:
            if min(abs(x-q) for q in (-7.57,-5.43))<.17: x+=.12; continue
            k=(int((x-bx0)/1.07)+lv)%4; z=16.95-d*.5
            if k==0: loaf(x,y,z,.27,.125,.25,crusts[0],r.uniform(-.3,.3),2); x+=.30
            elif k==1: loaf(x,y,z,.17,.115,.36,crusts[1],r.uniform(-.12,.12),0); x+=.20
            elif k==2: loaf(x,y,z,.42,.10,.15,crusts[2],math.pi/2+r.uniform(-.1,.1),4); x+=.18
            else: loaf(x,y,z,.24,.12,.24,crusts[2],r.uniform(-1,1),3); x+=.27
    box('bread.top',oak,(bx0+bx1)/2,2.46,16.6,bx1-bx0+.1,.05,.8)
    for i in range(24): box('bread.awn',red if i%2 else trim,bx0+(i+.5)*(bx1-bx0)/24,2.62,16.30,(bx1-bx0)/24,.012,.95,pitch=-24,bevel=0)
    # a low table of croissants and buns in front, to walk behind
    cro=one('croissant',420); bun=one('hamburger_buns',900); box('low.table',oak,-6.5,.40,12.55,2.6,.05,.8); [box('low.leg',oak2,-6.5+a*1.2,.19,12.55+b*.32,.06,.38,.06) for a in (-1,1) for b in (-1,1)]
    heap('bake.cro',cro,[(-7.55+i*.17+(.08 if j%2 else 0),.47+l*.045,12.32+j*.115) for l in range(2) for j in range(4) for i in range(6-l)],71,1,upright=(0,0,0)); heap('bake.bun',bun,[(-6.05+i*.30,.47,12.42+j*.26) for j in range(2) for i in range(3)],72,1,upright=(0,0,0))
    prop('wicker_basket_02',-4.4,0,12.75,20,1.0); prop('carrot_cake',-5.05,.425,12.55,10,1.0)
    # --- till, bell, and the machine that wants to help
    for x in (4.6,7.6):
        box('till',oak,x,.45,3.1,.80,.90,2.4,bevel=.012); box('till.top',steel,x,.915,3.1,.84,.03,2.44); box('till.belt',rubber,x,.935,2.75,.52,.012,1.5,bevel=0); box('till.wing',oak2,x+.75,.42,3.75,.70,.84,.9); prop('CashRegister_01',x+.75,.84,3.75,-90,.95)
    tube('bell.post',brass,[(5.45,.84,4.12),(5.45,1.62,4.12),(5.30,1.70,4.12)],.012,10); lathe('bell',brass,5.30,1.52,4.12,[(.0,.13),(.022,.125),(.034,.10),(.042,.05),(.062,.0),(.056,.0),(.036,.05),(.0,.11)],24)
    box('kiosk.base',white,-2.9,.46,2.7,.62,.92,.52,bevel=.02); box('kiosk.scan',black,-2.9,.935,2.62,.40,.03,.34,bevel=.004); box('kiosk.neck',steel,-2.9,1.10,2.90,.07,.36,.05); box('kiosk.head',white,-2.9,1.40,2.90,.50,.36,.07,bevel=.02,pitch=-12); box('kiosk.tray',steel,-3.55,.80,2.7,.62,.03,.50); box('kiosk.leg',white,-3.55,.39,2.7,.50,.78,.40,bevel=.02)
    # --- by the door: flowers, chalkboard, carts put away
    for i,(f,x,z) in enumerate((('flower_gazania',-9.4,1.3),('flower_ursinia',-8.6,1.2),('periwinkle_plant',-7.8,1.3),('flower_gazania',-7.0,1.2))): lathe('bucket',steel,x,0,z,[(0,.0),(.13,.0),(.165,.30),(.172,.31),(.158,.30),(.12,.04)],28); prop(f,x,.17,z,40*i,1.0)
    prop('pachira_aquatica_01',9.8,0,1.4,30,1.0); prop('standing_chalkboard_01',-1.95,0,4.35,200,.9); prop('metal_trash_can',2.4,0,1.1,0,.9); prop('wooden_crate_01',-8.7,0,11.9,15,1.0); prop('wooden_crate_02',-3.05,0,10.6,-20,1.0)
    # --- lamps
    for x,z in ((-6.4,5.0),(-4.0,5.0),(-6.4,8.8),(-4.0,8.8),(-8.2,15.3),(-6.5,15.3),(-4.8,15.3)):
        lathe('shade',green,x,2.52,z,[(.045,.20),(.06,.19),(.12,.13),(.20,.03),(.205,.0),(.196,.0),(.115,.12),(.0,.17)],32); lathe('bulb',lampglow,x,2.53,z,[(0,0),(.03,.01),(.042,.04),(.03,.08),(0,.11)],14); tube('cord',black,[(x,2.70,z),(x,4.3,z)],.006,6)
    for x in (.2,3.2,6.2,9.2): box('strip',tube_,x,3.72,9.6,.10,.05,6.4,bevel=0); box('strip.top',white,x,3.78,9.6,.16,.07,6.5); [tube('cord',black,[(x,3.8,z),(x,4.3,z)],.005,6) for z in (7,12.2)]
    for x in (4.6,7.6): box('strip',tube_,x,3.72,3.0,2.0,.05,.10,bevel=0); box('strip.top',white,x,3.78,3.0,2.1,.07,.16)
    g.make('goods',labels)
    return s
def lights():
    sky(PH+'hdris/qwantani_mid_morning_puresky.hdr',1.1,rot=140)
    sun(.42,-.46,.78,(1,.86,.66),6.5,.8,'sun')
    for x,z in ((-6.4,5.0),(-4.0,5.0),(-6.4,8.8),(-4.0,8.8),(-8.2,15.3),(-6.5,15.3),(-4.8,15.3)): point(x,2.47,z,(1,.77,.50),46,.05,'pendant')
    area(-5,4.3,7,-5,0,7,8,8,(1,.90,.76),300,'fill1'); area(5,4.3,9,5,0,9,9,9,(1,.95,.88),420,'fill2'); area(-6.5,4.3,14.5,-6.5,0,14.5,6,3,(1,.86,.68),130,'fill3'); area(4,4.3,3,4,0,3,9,4,(1,.94,.84),170,'fill4')
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]; build(); lights(); bpy.ops.wm.save_as_mainfile(filepath=W+'store.blend')
    print('TRIS',sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in bpy.data.objects if o.type=='MESH')); q=int(a[0])
    for v in open(a[1]).read().split('\n'):
        k=v.split()
        if len(k)>=8: shoot(W+f'{k[0]}.jpg',tuple(map(float,k[1:4])),tuple(map(float,k[4:7])),float(k[7]),int(a[2]) if len(a)>2 else 960,int(a[2])*9//16 if len(a)>2 else 540,q,exposure=float(k[8]) if len(k)>8 else 0)
