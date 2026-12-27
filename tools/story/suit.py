# Grows a suit of armor over one body: a smooth undersuit, plates cut clean along
# drawn shapes, light in the seams. Original Space Dragon designs.
#   blender -b --factory-startup -P suit.py -- <who> <body.sdm> <out.sdm>
import bpy, bmesh, sys, math, struct, json
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,'/home/claude/story/tools'); import sdm
who,src,dst=sys.argv[sys.argv.index('--')+1:][:3]
A=sdm.read(src); B={n:A['world'][i][:3,3] for i,n in enumerate(A['name'])}; idx={n:i for i,n in enumerate(A['name'])}
H=A['v'][:,1].max(); U=H/1.81                                # one adult metre, scaled to this body
KID=who in('luke','luna','lyla'); SMALL=who in('luna','lyla')
v=A['v']; body=A['parts'][0][1]; W=np.zeros((len(v),len(A['name'])))
for k in range(4): np.add.at(W,(np.arange(len(v)),A['bi'][:,k]),A['bw'][:,k])
hand=sum(W[:,idx[n]] for n in A['name'] if 'Hand' in n or 'Finger' in n)
# --- the smooth body under everything
def tomesh(name,V,F):
    me=bpy.data.meshes.new(name); me.from_pydata([tuple(x) for x in V],[],[tuple(int(i) for i in f) for f in F]); me.update(); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
bpy.ops.wm.read_factory_settings(use_empty=True)
used=np.unique(body); rem=np.full(len(v),-1); rem[used]=np.arange(len(used)); o=tomesh('b',v[used],rem[body])
bpy.context.view_layer.objects.active=o; o.select_set(True)
bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-4); bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0); bm.to_mesh(o.data); bm.free()
vox=.0125 if not KID else (.0100 if not SMALL else .0082)
m=o.modifiers.new('r','REMESH'); m.mode='VOXEL'; m.voxel_size=vox; m.use_smooth_shade=True
s=o.modifiers.new('s','SMOOTH'); s.factor=.5; s.iterations=22 if not KID else 16
dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg))
bm=bmesh.new(); bm.from_mesh(me)
# keep the largest piece only, then even triangles
seen=set(); parts=[]
for f in bm.verts:
    if f in seen: continue
    st=[f]; comp=[]; seen.add(f)
    while st:
        x=st.pop(); comp.append(x)
        for e in x.link_edges:
            y=e.other_vert(x)
            if y not in seen: seen.add(y); st.append(y)
    parts.append(comp)
parts.sort(key=len); bmesh.ops.delete(bm,geom=[x for c in parts[:-1] for x in c],context='VERTS'); bmesh.ops.triangulate(bm,faces=bm.faces); bm.normal_update()
S=np.array([x.co[:] for x in bm.verts]); SN=np.array([x.normal[:] for x in bm.verts]); bm.verts.index_update(); SF=np.array([[x.index for x in f.verts] for f in bm.faces]); bm.free()
mid=S.mean(0); 
if np.mean(np.einsum('ij,ij->i',SN,S-np.array([0,1,0])*0-mid))<0: SN=-SN; SF=SF[:,::-1]
# weights from the nearest skin
tree=BVHTree.FromPolygons([tuple(x) for x in v],[tuple(int(i) for i in f) for f in body])
def carry(P):
    out=np.zeros((len(P),W.shape[1]))
    for i,p in enumerate(P):
        q,_,f,_=tree.find_nearest(Vector(p)); a,b,c=body[f]; e0,e1,e2=v[b]-v[a],v[c]-v[a],np.array(q)-v[a]; d00,d01,d11,d20,d21=e0@e0,e0@e1,e1@e1,e2@e0,e2@e1; den=d00*d11-d01*d01
        if abs(den)<1e-14: out[i]=W[a]; continue
        y=(d11*d20-d01*d21)/den; z=(d00*d21-d01*d20)/den; y,z=np.clip(y,0,1),np.clip(z,0,1); x=max(0,1-y-z); out[i]=(W[a]*x+W[b]*y+W[c]*z)/(x+y+z)
    return out
SW=carry(S)
E=np.concatenate([SF[:,[0,1]],SF[:,[1,2]],SF[:,[2,0]]]); deg=np.bincount(E.reshape(-1),minlength=len(S))
for _ in range(10):
    acc=np.zeros_like(SW); np.add.at(acc,E[:,0],SW[E[:,1]]); np.add.at(acc,E[:,1],SW[E[:,0]]); SW=.5*SW+.5*acc/np.maximum(deg,1)[:,None]
SW/=SW.sum(1,keepdims=True)
# --- a suit fits closer than pajamas: draw the shell in toward the bones
def profile(P,a,b,rad,t0,t1):
    d=b-a; L=np.linalg.norm(d); d=d/L; t=(P-a)@d/L; r=P-a-(t*L)[:,None]*d; R=np.linalg.norm(r,axis=1); return t,r,R,np.interp(t,np.linspace(t0,t1,len(rad)),rad)
thick={'paul':1.0,'maria':.88,'luke':1.06,'luna':1.34,'lyla':1.34}[who]*U
def fit():
    hipy,neck=B['L Thigh'][1],B['Neck'][1]; h=(S[:,1]-hipy)/(neck-hipy); tw=sum(SW[:,idx[n]] for n in ('Pelvis','Spine','Spine1','Spine2','L Clavicle','R Clavicle')); 
    k={'paul':(.90,.83,.88,.98,1),'maria':(.95,.86,.90,.97,1),'luke':(.92,.88,.90,.97,1),'luna':(.94,.95,.95,.98,1),'lyla':(.92,.90,.92,.97,1)}[who]; f=np.interp(h,(-.08,.26,.45,.75,1),k); g=1+(f-1)*np.clip(tw,0,1); c=np.interp(S[:,1],[hipy,B['Spine1'][1],neck],[B['Pelvis'][2],B['Spine1'][2],B['Neck'][2]])
    S[:,0]*=g; S[:,2]=c+(S[:,2]-c)*(1+(g-1)*.9)
    for sd in 'LR':
        n=lambda k:SW[:,idx[sd+' '+k]]
        for w_,a,b,rad in ((n('Thigh'),B[sd+' Thigh'],B[sd+' Calf'],(.098,.090,.080,.068,.060)),(n('Calf'),B[sd+' Calf'],B[sd+' Foot'],(.060,.063,.060,.050,.045)),(n('UpperArm'),B[sd+' UpperArm'],B[sd+' Forearm'],(.066,.058,.052,.047,.044)),(n('Forearm'),B[sd+' Forearm'],B[sd+' Hand'],(.044,.047,.043,.036,.031))):
            t,r,R,T_=profile(S,a,b,np.array(rad)*thick,0,1); hit=w_>.02; med=np.ones(len(S)); bins=np.clip((t*12).astype(int),0,11)
            for q in range(12):
                m_=hit&(bins==q)&(w_>.4)
                if m_.sum()>6: med[bins==q]=np.median(R[m_])
            med2=np.interp(t,(np.arange(12)+.5)/12,[np.median(med[bins==q]) if (bins==q).any() else 1 for q in range(12)]); z=np.clip(T_/np.maximum(med2,1e-3),.55,1.02); z=1+(z-1)*np.clip(w_*1.15,0,1); S[hit]+=(r*(z-1)[:,None])[hit]
fit()
for _ in range(6):                                            # settle, and new normals
    acc=np.zeros_like(S); np.add.at(acc,E[:,0],S[E[:,1]]); np.add.at(acc,E[:,1],S[E[:,0]]); S+=.45*(acc/np.maximum(deg,1)[:,None]-S)
fn=np.cross(S[SF[:,1]]-S[SF[:,0]],S[SF[:,2]]-S[SF[:,0]]); sg0=np.sign((np.stack([SN[SF[:,0]]]).squeeze()*fn).sum()); SN=np.zeros_like(S); [np.add.at(SN,SF[:,k],fn*sg0) for k in range(3)]; SN/=np.maximum(np.linalg.norm(SN,axis=1,keepdims=True),1e-9)
if sg0<0: SF=SF[:,::-1]
# --- body coordinates
def seg(P,a,b):
    d=b-a; L=np.linalg.norm(d); d=d/L; t=(P-a)@d; r=P-a-t[:,None]*d; return t/L,r,L,d
def limb(P,a,b,front):
    """Along the bone, and around it: 0 faces `front`."""
    t,r,L,d=seg(P,a,b); f=front-d*(front@d); f/=np.linalg.norm(f); s=np.cross(d,f); ang=np.arctan2(r@s,r@f); return t*L,ang,np.linalg.norm(r,axis=1),L
def poly(xy,pts,r=.012):
    """Signed distance inside a drawn outline, corners rounded."""
    pts=np.array(pts,float); q=xy; n=len(pts); d=np.full(len(q),1e9); s=np.ones(len(q)); j=n-1
    for i in range(n):
        e=pts[j]-pts[i]; w=q-pts[i]; b=w-e*np.clip((w@e)/(e@e),0,1)[:,None]; d=np.minimum(d,(b*b).sum(1)); c1=q[:,1]>=pts[i][1]; c2=q[:,1]<pts[j][1]; c3=e[0]*w[:,1]>e[1]*w[:,0]; f=(c1&c2&c3)|(~c1&~c2&~c3); s=np.where(f,-s,s); j=i
    return -(s*np.sqrt(d))
def rect(u,w,u0,u1,w0,w1,r):
    cu,cw=(u0+u1)/2,(w0+w1)/2; a=np.abs(u-cu)-(u1-u0)/2+r; b=np.abs(w-cw)-(w1-w0)/2+r; return -(np.minimum(np.maximum(a,b),0)+np.hypot(np.maximum(a,0),np.maximum(b,0))-r)
def mirror(p): return [(-x,y) for x,y in p]
X=S[:,0]; Y=S[:,1]; Z=S[:,2]; far=-np.ones(len(S))
part=np.argmax(SW,1); names=np.array(A['name'])[part]
arm=np.array(['Arm' in n or 'Hand' in n or 'Finger' in n or 'Forearm' in n for n in names]); legs=np.array([('Thigh' in n or 'Calf' in n or 'Foot' in n or 'Toe' in n) for n in names]); trunk=~arm&~legs
hipY=B['L Thigh'][1]; neckY=B['Neck'][1]; shW=abs(B['L UpperArm'][0]); TH=neckY-hipY; cz=lambda y: np.interp(y,[hipY,B['Spine1'][1],neckY],[B['Pelvis'][2],B['Spine1'][2],B['Neck'][2]])
front=(SN[:,2]>-.15)&(Z>cz(Y)-.005); back=(SN[:,2]<.15)&(Z<cz(Y)+.005); xy=np.stack([X/shW,(Y-hipY)/TH],1); scale=(shW+TH)/2
regions=[]                                                    # name, field, thickness, weights, kind, glow edge
def add(name,D,T,w,kind='plate',edge=True): regions.append((name,D,T*U**.8,w,kind,edge))
SP2={'Spine2':1.}; SP1={'Spine1':1.}; SP={'Spine':.6,'Spine1':.4}; PE={'Pelvis':1.}
fd=lambda pts,mask,r=.03: np.where(mask&(trunk|legs),poly(xy,pts)*scale,-1)
soft=who in('maria','luna','lyla')
if who=='paul':
    pec=[(.07,.99),(.40,1.03),(.72,.94),(.86,.72),(.60,.56),(.13,.60),(.07,.70)]
    add('pecL',fd(pec,front),.013,SP2); add('pecR',fd(mirror(pec),front),.013,SP2)
    ab=[(-.30,.53),(.30,.53),(.27,.41),(-.27,.41)]; add('ab1',fd(ab,front),.008,SP1); add('ab2',fd([(-.265,.375),(.265,.375),(.24,.26),(-.24,.26)],front),.008,SP); add('ab3',fd([(-.235,.225),(.235,.225),(.20,.10),(-.20,.10)],front),.008,{'Spine':.7,'Pelvis':.3})
    fl=[(.36,.52),(.72,.55),(.70,.34),(.62,.16),(.32,.13)]; add('flL',fd(fl,front),.008,SP1); add('flR',fd(mirror(fl),front),.008,SP1)
    add('blade',fd([(-.13,1.02),(.13,1.02),(.10,.18),(-.10,.18)],back),.011,SP2); bl=[(.19,1.0),(.62,.98),(.80,.70),(.52,.50),(.19,.56)]; add('scL',fd(bl,back),.012,SP2); add('scR',fd(mirror(bl),back),.012,SP2); lo=[(.17,.50),(.55,.44),(.58,.20),(.17,.16)]; add('loL',fd(lo,back),.009,SP1); add('loR',fd(mirror(lo),back),.009,SP1)
    add('belt',np.where(trunk|legs,rect(Y,np.zeros(len(S)),hipY-.005*U,hipY+.062*U,-1,1,.004),-1),.010,PE)
    rs=.118
elif who=='maria':
    pec=[(-.66,.93),(-.30,1.01),(0,.93),(.30,1.01),(.66,.93),(.78,.70),(.50,.545),(0,.50),(-.50,.545),(-.78,.70)]; add('bust',fd(pec,front),.009,SP2)
    add('waist',fd([(-.42,.47),(0,.43),(.42,.47),(.34,.27),(0,.21),(-.34,.27)],front),.006,SP1); add('hipF',np.where(trunk|legs,poly(np.stack([X/shW,(Y-hipY)/TH],1),[(-.95,.17),(-.45,.155),(0,.09),(.45,.155),(.95,.17),(.80,-.02),(.30,-.06),(0,-.12),(-.30,-.06),(-.80,-.02)])*scale*np.where(SN[:,2]>-2,1,1),-1),.007,PE)
    add('back',fd([(-.55,.98),(0,.92),(.55,.98),(.62,.66),(.22,.44),(0,.30),(-.22,.44),(-.62,.66)],back),.009,SP2); rs=.112
elif who=='luke':
    pec=[(-.72,.95),(-.28,1.02),(.28,1.02),(.72,.95),(.62,.66),(.22,.50),(-.22,.50),(-.62,.66)]; add('chest',fd(pec,front),.009,SP2)
    for i,(a,b) in enumerate(((.44,.32),(.28,.16))): add('ab%d'%i,fd([(-.40,a),(.40,a),(.36,b),(-.36,b)],front),.006,SP1 if i==0 else SP)
    add('pack',fd([(-.46,.98),(.46,.98),(.52,.58),(.28,.40),(-.28,.40),(-.52,.58)],back),.016,SP2); add('tail',fd([(-.20,.34),(.20,.34),(.16,.14),(-.16,.14)],back),.007,SP)
    add('belt',np.where(trunk|legs,rect(Y,np.zeros(len(S)),hipY-.004,hipY+.050,-1,1,.004),-1),.007,PE); rs=.108
else:
    add('chest',fd([(-.62,.92),(-.2,1.0),(.2,1.0),(.62,.92),(.70,.66),(.40,.48),(-.40,.48),(-.70,.66)],front),.010 if who=='luna' else .008,SP2)
    add('tum',fd([(-.46,.42),(.46,.42),(.48,.24),(.28,.10),(-.28,.10),(-.48,.24)],front),.009 if who=='luna' else .006,SP1)
    add('back',fd([(-.52,.94),(.52,.94),(.56,.56),(.30,.34),(-.30,.34),(-.56,.56)],back),.010,SP2); add('belt',np.where(trunk|legs,rect(Y,np.zeros(len(S)),hipY-.012,hipY+.030,-1,1,.004),-1),.008,PE); rs=.116
fwd=np.array([0,0,1.])
for sd,sg in (('L',-1),('R',1)):
    sh,el,wr=B[sd+' UpperArm'],B[sd+' Forearm'],B[sd+' Hand']; hp,kn,an,to=B[sd+' Thigh'],B[sd+' Calf'],B[sd+' Foot'],B[sd+' Toe0']; on=arm&(X*sg>0); lg=legs&(X*sg>0)
    outw=np.array([sg*1.,.55,0]); c=sh+np.array([sg*.012,.018,0])*U
    near=np.linalg.norm(S-c,axis=1); D=np.where((X*sg>0)&(((S-c)@(outw/np.linalg.norm(outw)))>-.030*U),rs*U-near,-1); add('pad'+sd,D,.018 if who=='paul' else .013,{sd+' UpperArm':.62,sd+' Clavicle':.38})
    u,a,r,L=limb(S,sh,el,outw); R=np.median(r[on&(u>0)&(u<L)]) if (on&(u>0)&(u<L)).any() else .05
    if not SMALL: add('up'+sd,np.where(on,rect(u,a*R,rs*U+.018*U,L*.86,-R*2.2,R*2.2,.012*U),-1),.008,{sd+' UpperArm':1.})
    u,a,r,L=limb(S,el,wr,outw); R=np.median(r[on&(u>0)&(u<L)])
    add('fo'+sd,np.where(on,rect(u,a*R,L*.16,L*.90,-R*2.35,R*2.35,.014*U),-1),.011,{sd+' Forearm':1.})
    if who in('paul','luke'): add('fi'+sd,np.where(on,rect(u,(np.pi-np.abs(a))*R,L*.22,L*.82,-R*.62,R*.62,.010*U),-1),.007,{sd+' Forearm':1.})
    ec=el-fwd*.02*U; 
    u,a,r,L=limb(S,hp,kn,fwd+np.array([sg*.55,0,0])); R=np.median(r[lg&(u>L*.2)&(u<L)])
    add('th'+sd,np.where(lg|trunk,rect(u,a*R,L*.20,L*.80,-R*1.75,R*1.75,.026*U),-1),.011,{sd+' Thigh':1.})
    if who=='paul': add('tb'+sd,np.where(lg,rect(u,(np.pi-np.abs(a))*R,L*.26,L*.76,-R*.95,R*.95,.022*U),-1),.008,{sd+' Thigh':1.})
    kc=kn+fwd*.035*U; D=np.where(lg&(SN[:,2]>-.2),.066*U*(1.08 if SMALL else 1)-np.linalg.norm((S-kc)*np.array([1.0,.82,.6]),axis=1),-1); add('kn'+sd,D,.015,{sd+' Calf':.55,sd+' Thigh':.45})
    u,a,r,L=limb(S,kn,an,fwd); R=np.median(r[lg&(u>L*.1)&(u<L*.9)])
    add('sh'+sd,np.where(lg,rect(u,a*R,L*.23,L*.93,-R*1.9,R*1.9,.022*U),-1),.012,{sd+' Calf':1.})
    if not SMALL: add('ca'+sd,np.where(lg,rect(u,(np.pi-np.abs(a))*R,L*.18,L*.80,-R*.80,R*.80,.020*U),-1),.008,{sd+' Calf':1.})
    ft=lg&(Y<an[1]+.01*U); L2=np.linalg.norm(to-an); q=(S-an)@np.array([0,0,1.]); D=np.where(ft,np.minimum(Y-.020*U,np.minimum(q-(-.10*U),(to[2]-an[2]+.10*U)-q)),-1); D=np.where(ft,np.minimum(D,an[1]-.004*U-Y+.0*q),-1); add('bt'+sd,D,.007,{sd+' Foot':.8,sd+' Toe0':.2},edge=False)
# --- cutting
def cut(V,N,Wt,F,D,lev):
    """Split every triangle the line D=lev runs through. Returns the side above."""
    d=D-lev; V=list(V); keep=[]; cache={}; N=list(N); Wt=list(Wt); D=list(D)
    def mid(a,b):
        k=(a,b) if a<b else (b,a)
        if k not in cache:
            t=(lev-D[k[0]])/(D[k[1]]-D[k[0]]); t=min(max(t,.001),.999); V.append(V[k[0]]*(1-t)+V[k[1]]*t); N.append(N[k[0]]*(1-t)+N[k[1]]*t); Wt.append(Wt[k[0]]*(1-t)+Wt[k[1]]*t); D.append(lev); cache[k]=len(V)-1
        return cache[k]
    low=[]
    for a,b,c in F:
        s=(d[a]>0,d[b]>0,d[c]>0); n=sum(s)
        if n==3: keep.append((a,b,c)); continue
        if n==0: low.append((a,b,c)); continue
        while not ((n==1 and s[0]) or (n==2 and not s[0])): a,b,c=b,c,a; s=(d[a]>0,d[b]>0,d[c]>0)
        p,q=mid(a,b),mid(a,c)
        if n==1: keep.append((a,p,q)); low+=[(p,b,c),(p,c,q)]
        else: low.append((a,p,q)); keep+=[(p,b,c),(p,c,q)]
    return np.array(V),np.array(N),np.array(Wt),np.array(keep,int).reshape(-1,3),np.array(low,int).reshape(-1,3),np.array(D)
pieces=[]                                                     # verts, normals, weights(dict or array), faces, kind
def const(w,n): a=np.zeros((n,W.shape[1])); [a.__setitem__((slice(None),idx[k]),x) for k,x in w.items()]; return a
gap=.0062*U**.8; bev=.0042*U**.8; ring=(.0010*U**.8,.0050*U**.8)
taken=np.full(len(S),-1.)                                     # plates drawn first win their ground
for name,D,T,w,kind,edge in regions:
    D=np.minimum(D,-taken-gap*1.0) if name.startswith(('up','fo','th','sh','fl','ab','lo','waist','tum','ca','tb','fi','tail','belt')) else D
    near=np.where((D[SF]>-.03).any(1)&(D[SF]>-.9).all(1))[0]
    if len(near)<6: print('  nothing for',name); continue
    f=SF[near]; use=np.unique(f); m=np.full(len(S),-1); m[use]=np.arange(len(use)); V0,N0,W0,F0,D0=S[use],SN[use],SW[use],m[f],D[use]
    V1,N1,W1,F1,_,D1=cut(V0,N0,W0,F0,D0,0.0)
    if len(F1)<4: print('  too small',name); continue
    V2,N2,W2,F2,L2_,D2=cut(V1,N1,W1,F1,D1,bev); F=np.concatenate([F2,L2_]); N2=N2/np.linalg.norm(N2,axis=1,keepdims=True); up=np.where(D2>=bev-1e-9,T,T-bev*.85)
    top=V2+N2*up[:,None]; low=V2-N2*.002
    e=np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]); k=set(map(tuple,e)); rim=[(a,b) for a,b in e if (b,a) not in k and D2[a]<1e-6 and D2[b]<1e-6]; n=len(V2); sk=[]
    for a,b in rim: sk+=[(b,a,a+n),(b,a+n,b+n)]
    pieces.append((name,np.concatenate([top,low]),const(w,2*n),np.concatenate([F,np.array(sk,int).reshape(-1,3)]),kind))
    taken=np.maximum(taken,D)
    if edge and name.startswith(('pec','bust','chest','fo','sh','blade','back','pack','pad','belt','tum')):
        V3,N3,W3,F3,_,D3=cut(V0,N0,W0,F0,D0,-ring[1]); 
        if len(F3): 
            V4,N4,W4,_,F4,D4=cut(V3,N3,W3,F3,D3,-ring[0]); N4=N4/np.linalg.norm(N4,axis=1,keepdims=True); pieces.append((name+'.light',V4+N4*.0022*U,.5*W4+.5*const(w,len(V4)),F4,'glow'))
# the emblem: a small ring with a line curving back into it
em=np.stack([X,Y-(hipY+TH*(.80 if who!='maria' else .74))],1)/U/(1.0 if not SMALL else 1.25); r0=.030
D=np.where(front&trunk,np.maximum(.0052-np.abs(np.hypot(em[:,0],em[:,1])-r0*.62),0)*0-1,-1.)
def emblem(q):
    x,y=q[:,0],q[:,1]; a=np.abs(np.hypot(x,y)-r0*.60); th=np.linspace(-.35,3.5,26); c=np.stack([r0*(1.28)*np.cos(th)*np.linspace(1,.92,26),r0*1.28*np.sin(th)*np.linspace(1,.92,26)-r0*.05],1); d=np.full(len(q),1e9)
    for p0,p1 in zip(c,c[1:]): e=p1-p0; w_=q-p0; d=np.minimum(d,np.linalg.norm(w_-e*np.clip((w_@e)/(e@e),0,1)[:,None],axis=1))
    return .0046-np.minimum(a,d)
cy=hipY+TH*(.80 if who!='maria' else .74); half=.052*U*(1 if not SMALL else 1.25); n=52; gx,gy=np.meshgrid(np.linspace(-half,half,n),np.linspace(-half,half,n)); st=BVHTree.FromPolygons([tuple(x) for x in S],[tuple(int(i) for i in f) for f in SF]); G=[]; GN=[]
for x,y in zip(gx.ravel(),gy.ravel()):
    h=st.ray_cast(Vector((x,cy+y,1)),Vector((0,0,-1))); G.append(h[0][:] if h[0] else (x,cy+y,0)); q=np.array(h[1][:]) if h[1] else np.array([0,0,1.]); GN.append(q if q[2]>0 else -q)
G,GN=np.array(G),np.array(GN); GF=np.array([[i*n+j,i*n+j+1,(i+1)*n+j] for i in range(n-1) for j in range(n-1)]+[[i*n+j+1,(i+1)*n+j+1,(i+1)*n+j] for i in range(n-1) for j in range(n-1)]); De=emblem(np.stack([gx.ravel(),gy.ravel()],1)/half*.052)*half/.052
Tt={'paul':.0135,'maria':.0095,'luke':.0095,'luna':.0105,'lyla':.0085}[who]*U**.8
V5,N5,W5,F5,_,_=cut(G,GN,np.zeros((len(G),1)),GF,De,0.0); N5=N5/np.linalg.norm(N5,axis=1,keepdims=True); 
q=np.cross(V5[F5[0,1]]-V5[F5[0,0]],V5[F5[0,2]]-V5[F5[0,0]]); F5=F5 if q[2]>0 else F5[:,::-1]
from mathutils.kdtree import KDTree
kd=KDTree(len(S)); [kd.insert(Vector(x),i) for i,x in enumerate(S)]; kd.balance()
def smooth_normal(p):
    q=np.zeros(3)
    for co,i,dist in kd.find_n(Vector(p),24): q+=SN[i]*math.exp(-(dist/(.02*U))**2)
    return q/np.linalg.norm(q)
NE=np.array([smooth_normal(p) for p in V5]); pieces.append(('emblem',V5+NE*(Tt+.0032*U),const(SP2,len(V5)),F5,'glow'))
# undersuit: the shell itself, lighter, plus the real hands as gloves
o2=tomesh('u',S,SF); d=o2.modifiers.new('d','DECIMATE'); d.ratio=min(1,(9000 if not KID else 7000)/len(SF)); dg=bpy.context.evaluated_depsgraph_get(); mu=bpy.data.meshes.new_from_object(o2.evaluated_get(dg)); bm=bmesh.new(); bm.from_mesh(mu); bmesh.ops.triangulate(bm,faces=bm.faces); bm.verts.index_update(); bm.normal_update(); VU=np.array([x.co[:] for x in bm.verts]); NU=np.array([x.normal[:] for x in bm.verts]); FU=np.array([[x.index for x in f.verts] for f in bm.faces]); bm.free()
WU=carry(VU); hU=sum(WU[:,idx[n]] for n in A['name'] if 'Hand' in n or 'Finger' in n); keep=(hU[FU]<.62).any(1); FU=FU[keep]; pieces.append(('under',VU+NU*.0008,WU,FU,'under'))
gl=body[(hand[body]>.35).all(1)]; use=np.unique(gl); m=np.full(len(v),-1); m[use]=np.arange(len(use)); VN=A['n'][use]; pieces.append(('glove',v[use]+VN*.0032*U**.7,W[use],m[gl],'under'))
hf=A['parts'][1][1]; hd=B['Head'][1]; nw=W[:,idx['Neck']]+W[:,idx['Spine2']]+W[:,idx['L Clavicle']]+W[:,idx['R Clavicle']]; nf=hf[(nw[hf]>.30).all(1)&(v[hf][:,:,1].max(1)<hd+.012*U)&(np.hypot(v[hf][:,:,0],v[hf][:,:,2]-B['Neck'][2]).max(1)<np.where(v[hf][:,:,2].min(1)>B['Neck'][2]-.02*U,.13,.066 if who=='maria' else .085)*U*(1.25 if SMALL else 1))]
if len(nf): use=np.unique(nf); m=np.full(len(v),-1); m[use]=np.arange(len(use)); pieces.append(('neck',v[use]+A['n'][use]*.0032*U**.7,W[use],m[nf],'under'))
# collar ring and wrist cuffs hide the joins
def torus(c,ax,r,t,w,kind,nm,ell=(1,1),nn=40,k=10):
    ax=ax/np.linalg.norm(ax); a=np.cross(ax,[0,0,1.] if abs(ax[2])<.9 else [1.,0,0]); a/=np.linalg.norm(a); b=np.cross(ax,a); V=[];F=[]
    for i in range(nn):
        p=2*math.pi*i/nn; d=a*math.cos(p)*ell[0]+b*math.sin(p)*ell[1]
        for j in range(k): q=2*math.pi*j/k; V.append(c+d*(r+t*math.cos(q))+ax*t*1.5*math.sin(q))
    for i in range(nn):
        for j in range(k): x,y,z,w_=i*k+j,((i+1)%nn)*k+j,((i+1)%nn)*k+(j+1)%k,i*k+(j+1)%k; F+=[(x,y,z),(x,z,w_)]
    V=np.array(V); F=np.array(F); f=F[0]; q=np.cross(V[f[1]]-V[f[0]],V[f[2]]-V[f[0]]); F=F if q@(V[f[0]]-c)>0 else F[:,::-1]; pieces.append((nm,V,const(w,len(V)),F,kind))
nk=B['Neck']*.55+B['Head']*.45; hu=np.unique(hf); q=v[hu][(np.abs(v[hu][:,1]-nk[1])<.012*U)&(W[hu][:,idx['Neck']]>.3)]
rr=np.percentile(np.hypot(q[:,0]-nk[0],q[:,2]-nk[2]),70) if len(q)>5 else .060*U; rr=min(max(rr,.050*U),.074*U*(1.2 if SMALL else 1)); print('  collar',round(rr/U,3),len(q)); cc=np.array([nk[0],0,q[:,2].mean() if len(q)>5 else nk[2]])+np.array([0,nk[1],0])
torus(cc+np.array([0,-.030,.002])*U,np.array([0,1,-.22]),rr*1.22,.0115*U,SP2,'plate','collar',(1,1.06)); torus(cc+np.array([0,-.014,.0])*U,np.array([0,1,-.22]),rr*1.14,.0040*U,{'Spine2':.6,'Neck':.4},'glow','collar.light',(1,1.05))
for sd,sg in (('L',-1),('R',1)):
    wr,el=B[sd+' Hand'],B[sd+' Forearm']; ax=wr-el; ax/=np.linalg.norm(ax); q=S[(np.abs((S-wr)@ax+.012*U)<.010*U)&(X*sg>0)&arm]; rr=np.percentile(np.linalg.norm((q-wr)-((q-wr)@ax)[:,None]*ax,axis=1),75) if len(q) else .028*U
    torus(wr-ax*.012*U,ax,rr*1.12,.0080*U,{sd+' Forearm':.7,sd+' Hand':.3},'plate','cuff'+sd); torus(wr+ax*.002*U,ax,rr*1.08,.0034*U,{sd+' Forearm':.4,sd+' Hand':.6},'glow','cuff.light'+sd)
    # light under the boots, light in the palms
    an,to=B[sd+' Foot'],B[sd+' Toe0']; c=np.array([(an[0]+to[0])/2,.0045*U,an[2]*.35+to[2]*.65]); nn=28; V=np.array([c]+[c+np.array([math.cos(p)*.034*U,0,math.sin(p)*.060*U]) for p in np.linspace(0,2*math.pi,nn,endpoint=False)]); F=np.array([(0,i+1,(i+1)%nn+1) for i in range(nn)]); q=np.cross(V[F[0,1]]-V[0],V[F[0,2]]-V[0]); F=F if q[1]<0 else F[:,::-1]; V[:,1]-=.0045*U+.002; pieces.append(('sole'+sd,V,const({sd+' Foot':1.},len(V)),F,'glow'))
    f2=B[sd+' Finger2']; f1,f4=B[sd+' Finger1'],B[sd+' Finger4']; al=(f2-wr)/np.linalg.norm(f2-wr); ac=(f1-f4)/np.linalg.norm(f1-f4); pn=np.cross(al,ac); pn=pn if pn[1]<0 else -pn; c=wr*.42+f2*.58; h=tree.ray_cast(Vector(c+pn*.08*U),Vector(-pn)); c=(np.array(h[0][:]) if h[0] else c)+pn*.0055*U; V=np.array([c+pn*.002*U]+[c+(al*math.cos(p)+ac*math.sin(p))*.0165*U for p in np.linspace(0,2*math.pi,nn,endpoint=False)]); F=np.array([(0,i+1,(i+1)%nn+1) for i in range(nn)]); q=np.cross(V[F[0,1]]-V[0],V[F[0,2]]-V[0]); F=F if q@pn>0 else F[:,::-1]; pieces.append(('palm'+sd,V,const({sd+' Hand':1.},len(V)),F,'glow'))
# --- where the light starts, and how far each bit is from there
def chain(P):
    """Distance along the body from where the ribbon first touches."""
    out=np.full(len(P),1e9)
    pts=lambda *n:[B[k] for k in n]; spine=[B['Neck'],B['Spine2'],B['Spine'],B['Pelvis']]
    def walk(line,start):
        d=np.full(len(P),1e9); acc=start
        for a,b in zip(line,line[1:]):
            t,r,L,_=seg(P,a,b); tc=np.clip(t,0,1); q=np.linalg.norm(P-(a+(b-a)*tc[:,None]),axis=1); val=acc+tc*L; near=q<d; res[near&(q<best)]=val[near&(q<best)]; np.minimum(best,q,out=best); acc+=L
        return acc
    best=np.full(len(P),1e9); res=np.zeros(len(P)); a=lambda s:pts(s+' Finger2',s+' Hand',s+' Forearm',s+' UpperArm'); l=lambda s:pts(s+' Thigh',s+' Calf',s+' Foot',s+' Toe0'); up=[B['Spine2'],B['Neck']]; dn=[B['Spine2'],B['Spine'],B['Pelvis']]
    if who=='paul': e=max(walk(a('L'),0),walk(a('R'),0)); walk(up,e+.05); p=walk(dn,e+.05); walk(l('L'),p); walk(l('R'),p)
    elif who=='lyla': e=walk(a('R'),0); walk(up,e+.03); walk(a('L')[::-1],e+.05); p=walk(dn,e+.03); walk(l('L'),p); walk(l('R'),p)
    elif who=='luna': e=walk(l('L')[::-1],0); walk(l('R')[::-1],0); p=walk(dn[::-1],e); walk(up,p); walk(a('L')[::-1],p); walk(a('R')[::-1],p)
    else: walk(up,.04); p=walk(dn,.0); walk(a('L')[::-1],.06); walk(a('R')[::-1],.06); walk(l('L'),p); walk(l('R'),p)
    return res
# --- write
FL=np.array([[-1,0,0],[0,1,0],[0,0,1.]]); kinds=['under','plate','glow']; Vs=[];Ns=[];Ws=[];Us=[];Fs={k:[] for k in kinds}; Fl={k:[] for k in kinds}; base=0; count={}
for name,V,w,F,kind in pieces:
    if len(F)==0: continue
    mesh=bpy.data.meshes.new(name); mesh.from_pydata([tuple(x) for x in V],[],[tuple(int(i) for i in f) for f in F]); mesh.update()
    for p in mesh.polygons: p.use_smooth=True
    mesh.set_sharp_from_angle(angle=math.radians(33 if kind=='plate' else 60)); nl=len(mesh.loops); nr=np.empty(nl*3); mesh.corner_normals.foreach_get('vector',nr); nr=nr.reshape(-1,3); vi=np.empty(nl,int); mesh.loops.foreach_get('vertex_index',vi)
    key=np.concatenate([vi[:,None],np.round(nr*40).astype(int)],1); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1,3); P=V[vi[first]]; Vs.append(P); Ns.append(nr[first]); Ws.append(w[vi[first]])
    th=np.arctan2(P[:,0],P[:,2]+.001); Us.append(np.stack([P[:,0]*.9+P[:,2]*.75,P[:,1]],1)/.16); fl=chain(P[inv].mean(1)); Fs[kind].append(inv+base); Fl[kind].append(fl); base+=len(P); count[kind]=count.get(kind,0)+len(inv)
Vs=np.concatenate(Vs);Ns=np.concatenate(Ns);Ws=np.concatenate(Ws);Us=np.concatenate(Us); top=np.argsort(-Ws,1)[:,:4]; tw=np.take_along_axis(Ws,top,1); tw/=tw.sum(1,keepdims=True); q=np.round(tw*255).astype(int); q[:,0]+=255-q.sum(1)
T=np.cross(np.array([0,1.,0]),Ns); T/=np.maximum(np.linalg.norm(T,axis=1,keepdims=True),1e-6); f8=lambda x:np.clip(np.round(x*127),-127,127).astype(np.int8); n=len(Vs)
b=[b'SUIT',struct.pack('<ii',n,3),Vs.astype('<f4').tobytes(),np.concatenate([f8(Ns),np.zeros((n,1),np.int8)],1).tobytes(),np.concatenate([f8(T),np.full((n,1),127,np.int8)],1).tobytes(),Us.astype('<f4').tobytes(),top.astype(np.uint8).tobytes(),q.astype(np.uint8).tobytes()]
for k in kinds:
    F=np.concatenate(Fs[k]); fl=np.concatenate(Fl[k]); o_=np.argsort(fl,kind='stable'); F=F[o_]; fl=fl[o_]
    b.append(struct.pack('<i',F.size)); b.append(F.astype('<u4').tobytes()); b.append(fl.astype('<f4').tobytes())
fl=chain(v[body].mean(1)); o_=np.argsort(fl,kind='stable'); b.append(struct.pack('<i',body.size)); b.append(body[o_].astype('<u2').tobytes()); b.append(fl[o_].astype('<f4').tobytes())
data=b''.join(b); open(dst,'wb').write(data); print('SUIT',who,'verts',n,'tris',count,'reach',round(max(np.concatenate(Fl[k]).max() for k in kinds),2),'bytes',len(data),'pieces',len(pieces))
np.savez('/home/claude/story/work/suit-'+who+'.npz',v=Vs,n=Ns,**{k:np.concatenate(Fs[k]) for k in kinds})
