# The back yard on the first night: porch light, moon on the lake, a gap in the fence.
import sys, os; sys.path.insert(0,'/home/claude/story/tools')
from setlib import *
W='/home/claude/story/work/'; G=-.10
LAND=(5.55,3.75)                                            # where it came down
def ground(x,z):
    """Height of the lawn. The story reads the same numbers at run time."""
    d=math.hypot(x-LAND[0],z-LAND[1]); dent=-.15*max(0,1-(d/1.02)**2)**1.0 if d<1.02 else 0; rim=.055*math.exp(-((d-1.12)/.17)**2)
    lump=.012*math.sin(x*1.7+z*.6)+.010*math.sin(z*2.3-x*.9)
    edge=min(1,max(0,(x-2.9)/.8)) if abs(z)<4 else 1
    return G+dent+rim+lump*edge
def bush(name,m,x,z,w,h,d,n,seed,y=None,leaf=.07,round=.62):
    """A dense shrub: leaves over a lumpy shell."""
    r=np.random.default_rng(seed); u=r.normal(size=(n,3)); u/=np.linalg.norm(u,axis=1,keepdims=True); u[:,1]=np.abs(u[:,1])*.96+.02*r.random(n); u/=np.linalg.norm(u,axis=1,keepdims=True)
    q=np.sign(u)*np.abs(u)**round; lum=1+.10*np.sin(u[:,0]*9+seed)+.08*np.sin(u[:,2]*11+u[:,1]*7); rad=(r.random(n)**.35)*.34+.66
    p=q*lum[:,None]*rad[:,None]*np.array([w/2,h,d/2]); p[:,1]=np.maximum(p[:,1],.02); nrm=u+r.normal(size=(n,3))*.42+np.array([0,.35,0]); nrm/=np.linalg.norm(nrm,axis=1,keepdims=True)
    side=np.cross(nrm,r.normal(size=(n,3))); side/=np.linalg.norm(side,axis=1,keepdims=True); tip=np.cross(nrm,side); s=leaf*(.7+.6*r.random(n))[:,None]
    shape=[(-.5,0,0),(-.1,.27,.06),(.28,.20,.03),(.55,0,-.05),(.28,-.20,.03),(-.1,-.27,.06),(.08,0,-.02)]; base=np.array([x,(ground(x,z) if y is None else y),z])
    v=np.concatenate([(base+p+s*(tip*a+side*b+nrm*c))[:,None] for a,b,c in shape],1).reshape(-1,3); f=[]
    for i in range(n):
        o=i*7; f+=[(o,o+1,o+6),(o+1,o+2,o+6),(o+2,o+3,o+6),(o+3,o+4,o+6),(o+4,o+5,o+6),(o+5,o,o+6)]
    me=bpy.data.meshes.new(name); me.from_pydata([P(*a) for a in v],[],f); me.update()
    for k in me.polygons: k.use_smooth=True
    return obj(name,me,m)
def build():
    s=clean()
    stucco=mat('stucco','#d8cdb6',.9,tex='white_stucco_02',scale=2.2,tint='#ecdcc0',bump=.5,sat=.4,val=1.3); trim=mat('trim','#efe9dc',.45); ivory=mat('ivory','#efe8da',.5)
    lawn=mat('lawn',rough=.95,tex='lawn',scale=1.9,tint='#b4d892',bump=.5,val=1.25,sat=1.1); soil=mat('soil',rough=.98,tex='brown_mud_leaves_01',scale=1.4,tint='#7d6656',bump=.8,sat=.5,val=.55)
    slab=mat('slab',rough=.7,tex='patio_tiles',scale=2.2,tint='#c9b7a2',bump=.5,sat=.55,val=.95); stone=mat('stone',rough=.8,tex='slab',scale=1.2,tint='#cfc8ba',bump=.3)
    cedar=mat('cedar',rough=.8,tex='weathered_planks',scale=1.6,tint='#f2d9bd',bump=.5,val=1.75,sat=.8,rot=0); post=mat('postwood',rough=.75,tex='weathered_planks',scale=1.4,tint='#f0cda6',bump=.4,val=1.9)
    play=mat('playwood',rough=.6,tex='oak_veneer_01',scale=1.3,tint='#d9a26a',bump=.2,rot=90); play2=mat('playwood2',rough=.6,tex='oak_veneer_01',scale=1.3,tint='#d9a26a',bump=.2)
    slide=mat('slide','#2f8f8a',.28); canvas=mat('canvas','#d8553e',.85); canvas2=mat('canvas2','#f0e4cc',.85); rope=mat('rope','#c9b48c',.9); seat=mat('seat','#2b4f7c',.45)
    steel=mat('steel','#1d2025',.4,.4); black=mat('black','#101215',.4); brass=mat('brass','#c79a55',.3,1); roof=mat('roof',rough=.8,tex='clay_roof_tiles_02',scale=2.0,tint='#d8b49c',bump=.8,val=.8)
    leaf=mat('leaf','#3f6a3a',.55); leaf2=mat('leaf2','#567d3f',.55); leaf3=mat('leaf3','#2f5440',.55); fern=mat('fern','#2f5a40',.6); bark=mat('bark',rough=.9,tex='bark_willow',scale=1.0,tint='#d9c3a8',bump=.6,val=1.6); sand=mat('sand','#bfa987',.85)
    gold=mat('window','#ffcf8c',.5,emit='#ffb765',power=2.6); mist=mat('mist','#c9c2b7',.5); cocoa=mat('cocoa','#5a4030',.7); terra=mat('terra','#a8603f',.7); ink=mat('ink','#141d29',.25); poolw=mat('poolwater','#1b7f86',.1)
    shutter=mat('garage','#b9bdb9',.6); scarlet=mat('scarlet','#b8372f',.5); white=mat('white','#f2efe8',.45); water=mat('lake','#05090d',.06)
    paints=dict(default=stucco,Plaster=stucco,Linen=trim,Walnut=cedar,Steel=steel,Gold=gold,Blue=mat('blue','#375469',.6),Terracotta=terra,Fern=fern,Leaf=leaf2,Turquoise=mat('turq','#4a8583',.5),Rose=terra,Ink=ink,Sand=sand,Sky=mist,Pool=poolw,Bark=bark,Orange=terra,Plum=cocoa,Granite=stone,Mist=mist,Scarlet=scarlet,Onyx=black,Ivory=ivory,Cocoa=cocoa); mats={'Lime_plaster':stucco,'Cut_oak':cedar,'Lamp-shade':gold}
    # --- lawn, with the place it came down
    from landing import torn
    xs=np.concatenate([np.arange(-.55,2.6,.35),np.arange(2.6,4.0,.10),np.arange(4.0,7.12,.045),np.arange(7.12,8.6,.10),np.arange(8.6,10.6,.3)]); zs=np.concatenate([np.arange(-11,-5.2,.8),np.arange(-5.2,.6,.3),np.arange(.6,2.2,.10),np.arange(2.2,5.36,.045),np.arange(5.4,11.2,.8)])
    r=random.Random(5); nr_=np.random.default_rng(5); soiled=torn(*np.meshgrid(xs,zs,indexing='ij')); bumps=nr_.normal(0,1,soiled.shape); k3=np.array([.25,.5,.25])
    for ax in (0,1): bumps=np.apply_along_axis(lambda q:np.convolve(q,k3,'same'),ax,bumps)
    v=[P(x,ground(x,z)+float(.020*soiled[i,j]*bumps[i,j]),z) for i,x in enumerate(xs) for j,z in enumerate(zs)]; n=len(zs); f=[(i*n+j,i*n+j+1,(i+1)*n+j+1,(i+1)*n+j) for i in range(len(xs)-1) for j in range(n-1)]
    me=bpy.data.meshes.new('lawn'); me.from_pydata(v,[],f); me.update(); 
    if me.polygons[0].normal.z<0: me.flip_normals()
    for p in me.polygons: p.use_smooth=True
    at=me.attributes.new('soil','FLOAT','POINT'); at.data.foreach_set('value',soiled.reshape(-1).astype(np.float32))
    turf=mat('turf',rough=.95,tex='lawn',scale=1.9,tint='#b4d892',bump=.5,val=1.25,sat=1.1); nt=turf.node_tree; bs=nt.nodes['Principled BSDF']; green=bs.inputs['Base Color'].links[0].from_socket
    ge=nt.nodes.new('ShaderNodeNewGeometry'); mp=nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(1/.9,)*3; nt.links.new(ge.outputs['Position'],mp.inputs['Vector']); te=nt.nodes.new('ShaderNodeTexImage'); te.image=image(PH+'textures/brown_mud_leaves_01/color.jpg'); te.projection='BOX'; te.projection_blend=.15; nt.links.new(mp.outputs['Vector'],te.inputs['Vector'])
    hs=nt.nodes.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value=.62; hs.inputs['Value'].default_value=.62; nt.links.new(te.outputs['Color'],hs.inputs['Color'])
    def noise(scale,detail):
        q=nt.nodes.new('ShaderNodeTexNoise'); q.inputs['Scale'].default_value=scale; q.inputs['Detail'].default_value=detail; q.inputs['Roughness'].default_value=.68; nt.links.new(ge.outputs['Position'],q.inputs['Vector']); return q.outputs[0]
    def do(op,a,b):
        q=nt.nodes.new('ShaderNodeMath'); q.operation=op
        for i,w in enumerate((a,b)):
            if isinstance(w,(int,float)): q.inputs[i].default_value=w
            else: nt.links.new(w,q.inputs[i])
        return q.outputs[0]
    fa=nt.nodes.new('ShaderNodeAttribute'); fa.attribute_name='soil'; rag=do('ADD',do('MULTIPLY',do('SUBTRACT',noise(9,5),.5),1.1),do('MULTIPLY',do('SUBTRACT',noise(48,3),.5),.55)); fac=do('ADD',fa.outputs['Fac'],do('MULTIPLY',rag,do('MULTIPLY',do('MINIMUM',do('MULTIPLY',fa.outputs['Fac'],5),1),1)))
    mr=nt.nodes.new('ShaderNodeMapRange'); mr.interpolation_type='SMOOTHSTEP'; mr.inputs['From Min'].default_value=.40; mr.inputs['From Max'].default_value=.62; nt.links.new(fac,mr.inputs['Value'])
    mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; nt.links.new(mr.outputs['Result'],mx.inputs['Factor']); nt.links.new(green,mx.inputs['A']); nt.links.new(hs.outputs['Color'],mx.inputs['B']); nt.links.new(mx.outputs['Result'],bs.inputs['Base Color'])
    o=obj('lawn',me,turf)
    # what it threw up: crumbs, clods, and a few pieces of turf the right way up or not
    earth=mat('earth',rough=.98,tex='brown_mud_leaves_01',scale=.7,tint='#d8bfa6',bump=.8,sat=.6,val=.85)
    def lump(kind,k,x,z,flat,sub,grassy=False):
        bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=sub,radius=k); ph=[r.uniform(0,6.28) for _ in range(6)]
        for q in bm.verts:
            c=q.co/k; w=1+.20*math.sin(3.1*c.x+ph[0])+.17*math.sin(4.3*c.y+ph[1])+.14*math.sin(5.7*c.z+ph[2])+.09*math.sin(9*c.x+7*c.y+ph[3])+r.uniform(-.07,.07); q.co*=w; q.co.z*=flat
        me=bpy.data.meshes.new(kind); bm.to_mesh(me); bm.free(); c=obj(kind,me,earth)
        for p in me.polygons: p.use_smooth=sub>1
        if grassy:
            me.materials.append(lawn)
            for p in me.polygons:
                if p.normal.z>.55: p.material_index=1
        c.location=P(x,ground(x,z)+k*flat*.34,z); c.rotation_euler=Euler((r.uniform(-.35,.35),r.uniform(-.35,.35),r.uniform(0,6.28)))
    def spot(mean,spread):
        while True:
            a=r.uniform(0,2*math.pi); d=mean+abs(r.gauss(0,spread))*(1 if r.random()<.72 else -1)
            if d>.66: return LAND[0]+d*math.cos(a),LAND[1]+d*math.sin(a)
    for i in range(230): lump('clod',r.uniform(.006,.017),*spot(1.08,.30),.75,1)
    for i in range(78): lump('clod',r.uniform(.018,.044),*spot(1.06,.20),.66,2)
    for i in range(11): lump('clod',r.uniform(.050,.078),*spot(1.10,.12),.55,2)
    for i in range(9): lump('clod',r.uniform(.060,.105),*spot(1.24,.16),.36,2,True)
    # --- the house's back wall, patio and cover
    for sgn in (-1,1):
        box('hw.low',stucco,-.47,.27,2*sgn,.14,.76,2.0,bevel=0); box('hw.high',stucco,-.47,2.331,2*sgn,.14,.54,2.0,bevel=0); box('hw.a',stucco,-.47,1.355,1.137*sgn,.14,1.41,.21,bevel=0); box('hw.b',stucco,-.47,1.355,2.865*sgn,.14,1.41,.27,bevel=0)
        box('hw.sill',trim,-.385,.68,1.971*sgn,.10,.07,1.66); 
        for e in (-1,1): box('hw.case',trim,-.39,1.377,(1.971+e*.76)*sgn,.05,1.40,.07)
        box('hw.casetop',trim,-.39,2.07,1.971*sgn,.05,.08,1.6); box('hw.jamb',trim,-.42,1.27,1.02*sgn,.12,2.55,.08); box('hw.glass',mat('lit','#ffcf9a',.4,emit='#ff9f4d',power=.55) if sgn else None,-.50,1.377,1.971*sgn,.01,1.35,1.46,bevel=0)
    box('hw.head',trim,-.42,2.58,0,.12,.12,2.2); box('hw.side',stucco,-4,1.25,3.06,7.1,2.7,.08,bevel=0); box('hw.side2',stucco,-4,1.25,-3.06,7.1,2.7,.08,bevel=0)
    R=house(['Room_ceiling'],paints,mats)
    for q in R:
        if any(k in q.name for k in ('Terracotta','Bark')): q.data.materials[0]=roof
        elif 'Linen' not in q.name: bpy.data.objects.remove(q)
        else: cut(q,lambda x,y,z:y<2.62 and x<-.6)
    box('patio',slab,1.15,-.075,0,3.3,.11,3.0,bevel=.012); box('patio2',slab,.97,-.077,2.66,2.94,.105,2.32,bevel=.012); box('patio3',slab,.52,-.078,-2.05,1.95,.105,1.10,bevel=.012); box('sill.out',trim,-.33,.03,0,.36,.09,1.94)
    house(['Covered_patio'],paints,mats)
    for z in (3.654,-2.502): box('porch.post',trim,1.9,1.29,z,.10,2.74,.10); box('porch.foot',trim,1.9,.03,z,.17,.12,.17)
    lathe('sconce',black,-.31,2.02,1.31,[(0,0),(.05,.0),(.055,.02),(.055,.03),(.02,.05)]); lathe('sconce.glass',mat('sconce','#fff0d8',.4,emit='#ffbe78',power=26),-.31,2.06,1.31,[(.035,0),(.045,.04),(.045,.16),(.03,.19),(0,.19)]); lathe('sconce.cap',black,-.31,2.25,1.31,[(.06,0),(.05,.03),(0,.05)])
    prop('outdoor_table_chair_set_01',.86,-.022,2.72,90,1.0); prop('garden_gnome',2.42,ground(2.42,-1.75)-.01,-1.80,-35,.72); prop('watering_can_metal_01',2.35,-.025,1.18,30,1.3); prop('garden_hose_wall_mounted_01',-.385,.62,-2.62,-90,.95); prop('planter_box_01',1.35,-.025,-1.92,0,.95); bush('flowers',leaf2,1.35,-1.92,.80,.30,.32,420,91,y=.36,leaf=.05)
    for i,x in enumerate((1.4,2.65,3.9)): box('step',stone,x,G+.012,-2.7,.72,.05,.80,yaw=r.uniform(-4,4),bevel=.012)
    # --- fences: boards, and the hole where one section was
    r=random.Random(11)
    def fence(x0,z0,x1,z1,gap=None):
        L=math.hypot(x1-x0,z1-z0); yaw=-math.degrees(math.atan2(z1-z0,x1-x0)); n=int(L/.145)
        for i in range(n):
            t=(i+.5)/n; x,z=x0+(x1-x0)*t,z0+(z1-z0)*t
            if gap and gap[0]<x<gap[1]: continue
            h=1.62+r.uniform(-.012,.012); box('board',cedar,x,G+h/2+.02,z,.136,h,.019,yaw=yaw,tilt=r.uniform(-.5,.5),bevel=.003,seg=1)
        for y in (.22,1.30):
            for a,b in (([x0,gap[0]],[gap[1],x1]) if gap else ([x0,x1],)): 
                za,zb=(z0,z1) if z0!=z1 else (z0,z0); m=((a+b)/2,(za+zb)/2); box('rail',post,m[0],G+y+.09,m[1]-(.03 if z0==z1 else 0),math.hypot(b-a,zb-za),.085,.04,yaw=yaw,bevel=.004)
        k=max(2,int(L/2.1)+1)
        for i in range(k):
            t=i/(k-1); x,z=x0+(x1-x0)*t,z0+(z1-z0)*t; box('fpost',post,x,G+.86,z-(.05 if z0==z1 else 0),.092,1.78,.092,bevel=.008); box('fcap',post,x,G+1.77,z-(.05 if z0==z1 else 0),.12,.025,.12,bevel=.008)
    fence(-.45,5.2,10.02,5.2,gap=(4.50,6.62)); fence(-.45,3.08,-.45,5.15)
    for x in (4.47,6.65): box('fpost',post,x,G+.86,5.15,.092,1.78,.092,bevel=.008); box('fcap',post,x,G+1.77,5.15,.12,.025,.12,bevel=.008)
    P2=house(['Pool_fence_and_deck','Pool_surface'],paints,mats)
    for q in P2: cut(q,lambda x,y,z:z>4.9 or (x>5.4 and z>4.6) or (abs(x-7.8)<.9 and 3.3<z<5.0 and False))
    # --- neighbours, palms, the lake
    box('garage',stucco,7.7,1.6,7.1,4.0,3.4,2.8,bevel=.01); box('garage.door',shutter,7.7,1.16,5.66,3.0,2.5,.06); 
    for i in range(6): box('garage.line',steel,7.7,.32+i*.36,5.62,3.0,.012,.012,bevel=0)
    def gable(name,x0,x1,z0,z1,y,h,over=.35,along='x',m2=None):
        """A pitched roof with closed ends."""
        m2=m2 or stucco; cx,cz=(x0+x1)/2,(z0+z1)/2; t=.09
        def prism(nm,mm,X0,X1,Z0,Z1,Y,H,th):
            if along=='x': tri=[(Z0,Y),((Z0+Z1)/2,Y+H),(Z1,Y)]; pts=[(X0,yy,zz) for zz,yy in tri]+[(X1,yy,zz) for zz,yy in tri]
            else: tri=[(X0,Y),((X0+X1)/2,Y+H),(X1,Y)]; pts=[(xx,yy,Z0) for xx,yy in tri]+[(xx,yy,Z1) for xx,yy in tri]
            me=bpy.data.meshes.new(nm); me.from_pydata([P(*q) for q in pts],[],[(0,1,2),(5,4,3),(0,3,4,1),(1,4,5,2),(2,5,3,0)]); me.update()
            bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); return obj(nm,me,mm)
        prism(name+'.end',m2,x0,x1,z0,z1,y-.02,h*.96,0); sl=math.atan2(h,((z1-z0) if along=='x' else (x1-x0))/2)
        for sgn in (-1,1):
            half=((z1-z0) if along=='x' else (x1-x0))/2; L=half/math.cos(sl)+over
            me=bpy.data.meshes.new(name); X0,X1=(x0-over,x1+over) if along=='x' else (z0-over,z1+over); w=[]
            for u in (X0,X1):
                for d,e in ((0,0),(L,0),(L,-t),(0,-t)):
                    off=sgn*d*math.cos(sl); yy=y+h-d*math.sin(sl)+e+.05; w.append((u,yy,cz+off) if along=='x' else (cx+off,yy,u))
            me.from_pydata([P(*q) for q in w],[],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]); me.update(); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); obj(name,me,roof)
    gable('garage.roof',5.7,9.7,5.72,8.5,3.28,.95,.30)
    # The room set continues through the ground floor into the kitchen. Only
    # the wall above its ceiling faces the playroom. Keep the other sides full height.
    shell=box('home.up',stucco,-12.2,2.85,0,9.2,5.9,6.3,bevel=0)
    bm=bmesh.new(); bm.from_mesh(shell.data)
    front=next(face for face in bm.faces if face.normal.x < -.99)  # game +X
    for edge in list(front.edges):
        low,high=sorted(edge.verts,key=lambda v:v.co.z)
        if high.co.z-low.co.z > 1:
            bmesh.utils.edge_split(edge,low,(2.60-G)/5.9)
    # Join the two new vertices at ceiling height and discard just the lower face.
    ends=[v for v in front.verts if abs(v.co.z+shell.location.z-2.60)<.001]
    bmesh.utils.face_split(front,*ends)
    lower=next(f for f in bm.faces if f.normal.x < -.99 and f.calc_center_median().z+shell.location.z < 2.60)
    bm.faces.remove(lower)
    bm.to_mesh(shell.data); bm.free(); shell.data.update()
    gable('home.roof',-16.8,-7.6,-3.15,3.15,5.75,1.65,.45)
    box('home.band',trim,-7.57,2.95,0,.06,.16,6.34); 
    for z,lit in ((-1.55,True),(1.55,False)):
        box('home.case',trim,-7.56,4.55,z,.07,1.42,1.30); box('home.win',gold if lit else ink,-7.52,4.55,z,.05,1.26,1.14,bevel=0); box('home.mull',trim,-7.49,4.55,z,.03,1.26,.05); box('home.mull',trim,-7.49,4.60,z,.03,.05,1.14)
    # the neighbours to the south, so the yard isn't an island
    box('nb.house',stucco,-1.5,2.0,-19.5,13,4.3,7.5,bevel=0); gable('nb.roof',-8,5,-23.25,-15.75,4.12,1.9,.5)
    for x,lit in ((-5.6,True),(-2.2,False),(1.6,True),(3.9,False)): box('nb.case',trim,x,1.75,-15.73,1.55,1.35,.06); box('nb.win',gold if lit else ink,x,1.75,-15.69,1.38,1.18,.05,bevel=0); box('nb.mull',trim,x,1.75,-15.66,.05,1.18,.03)
    box('land.s',lawn,-2,-.17,-19,34,.1,18,bevel=0); box('land.n',lawn,2,-.16,13,30,.1,14,bevel=0)
    for i,(x,z,w,h,d) in enumerate(((-3.6,-11.4,3.4,2.3,1.2),(-.2,-11.7,3.6,2.6,1.3),(3.4,-11.5,3.6,2.4,1.2),(7.0,-11.6,3.4,2.2,1.2),(-3.0,6.6,2.6,2.1,1.2),(2.4,8.6,3.2,2.4,1.4))): bush('hedge',(leaf3,leaf)[i%2],x,z,w,h,d,2600,60+i,y=-.12,leaf=.15)
    H=house(['Houses_across_the_lake'],paints,mats)      # its cardboard palms and spiky plants stay behind
    for q in H: cut(q,lambda x,y,z:x<-3 or z<-30 or (-.6<x<3.2 and 4.4<z<5.3 and y<1.2) or (3.6<x<7.6 and 3.0<z<5.6 and y<2))
    PALMS=((12.4,4.2,8.6),(11.8,-4.2,7.7),(4.3,9.76,7.0),(7.9,-9.76,7.0),(-2.2,-9.9,6.4))
    for q in H:
        if 'palms' in q.name.lower(): cut(q,lambda x,y,z:y>1.7 or any(math.hypot(x-a,z-b)<.75 for a,b,c in PALMS))
    for i,(a,b,c) in enumerate(PALMS): palm('palm%d'%i,bark,leaf2 if i%2 else leaf,a,b,-.2,c,31+i,lean=.05+.03*(i%3))
    box('lake',water,31,-.40,-8,40,.02,70,bevel=0); box('shore',lawn,10.9,-.22,0,1.4,.22,22,bevel=.05); box('beyond',lawn,4,-.18,8.6,30,.1,6,bevel=0)
    # --- playset
    px,pz=7.55,-3.15; g=ground(px,pz)
    for a in (-1,1):
        for b in (-1,1): box('play.post',play2,px+a*.62,g+1.42,pz+b*.62,.095,2.90,.095,bevel=.01)
    for i in range(9): box('play.floor',play,px,g+1.40,pz-.57+i*.1425,1.24,.032,.132,bevel=.004)
    for b in (-1,1): box('play.beam',play,px,g+1.33,pz+b*.62,1.34,.11,.045); box('play.beam2',play2,px+b*.62,g+1.33,pz,.045,.11,1.34)
    for y in (1.72,2.06): box('play.rail',play,px,g+y,pz-.64,1.28,.075,.032); box('play.rail2',play2,px+.64,g+y,pz,.032,.075,1.28); box('play.railw',play2,px-.64,g+y,pz-.36,.032,.075,.56)
    for i in range(6): box('play.bar',play2,px+.64,g+1.73,pz-.5+i*.2,.022,.62,.05); box('play.bar',play2,px-.5+i*.2,g+1.73,pz-.64,.05,.62,.022)
    for sgn in (-1,1):
        for i in range(8):
            q=box('play.roof',canvas if i%2 else canvas2,px-.70+i*.2,g+2.98,pz+sgn*.38,.2,.012,.96,bevel=0); q.rotation_euler=Euler((math.radians(36*sgn),0,0))
    box('play.ridge',play,px,g+3.25,pz,1.62,.07,.07)
    # ladder on the west side, slide to the north
    for b in (-1,1): tube('play.stile',play2,[(px-1.02,g,pz+.32+b*.21),(px-.64,g+1.95,pz+.32+b*.21)],.030)
    for i in range(5): t=(i+.7)/6.4; tube('play.rung',play2,[(px-1.02+.38*t,g+1.95*t,pz+.11),(px-1.02+.38*t,g+1.95*t,pz+.53)],.021)
    pts=[(0,1.41),(.18,1.40),(.45,1.22),(1.0,.78),(1.55,.36),(1.95,.17),(2.25,.15)]; me=bpy.data.meshes.new('slide'); v=[];w=.26
    ring=[(-w-.03,.16),(-w,.165),(-w,.0),(w,.0),(w,.165),(w+.03,.16),(w+.03,-.03),(-w-.03,-.03)]
    fine=[(np.interp(t,np.linspace(0,1,len(pts)),[p[0] for p in pts]),np.interp(t,np.linspace(0,1,len(pts)),[p[1] for p in pts])) for t in np.linspace(0,1,28)]
    for a,b in fine: v+=[P(px+q,g+b+h,pz+.62+a) for q,h in ring]
    k=len(ring); f=[(i*k+j,i*k+(j+1)%k,(i+1)*k+(j+1)%k,(i+1)*k+j) for i in range(len(fine)-1) for j in range(k)]; me.from_pydata(v,[],f); me.update(); 
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth=True
    me.set_sharp_from_angle(angle=math.radians(35)); obj('slide',me,slide)
    # swings
    x0,x1,zz=4.55,px-.62,pz-.45; box('swing.beam',play,(x0+x1)/2,g+2.28,zz,x1-x0+.2,.12,.09,bevel=.01)
    for b in (-1,1): tube('swing.leg',play2,[(x0+.05,g+2.28,zz),(x0-.12,g-.02,zz+b*.85)],.045)
    for cx in (5.15,6.05):
        for b in (-1,1): tube('swing.rope',rope,[(cx+b*.19,g+2.22,zz),(cx+b*.20,g+.46,zz+.02)],.009,8)
        box('swing.seat',seat,cx,g+.45,zz+.02,.46,.028,.17,bevel=.01)
    # --- planting
    k=0
    for x,z,w,h,d in ((.55,4.72,1.5,.95,.75),(2.0,4.78,1.5,1.12,.7),(3.35,4.74,1.35,.9,.72),(8.35,4.70,1.2,.85,.7),(9.55,4.55,1.0,1.15,.9),(9.55,2.2,.85,.7,1.3),(9.6,.2,.8,.6,1.3),(9.55,-2.0,.85,.75,1.3),(9.5,-4.4,1.1,1.0,1.1),(3.9,-4.95,1.5,.6,.6),(5.8,-4.98,1.5,.55,.55)):
        k+=1; bush('bush',(leaf,leaf2,leaf3)[k%3],x,z,w,h,d,int(1500*w*max(h,.7)),k,leaf=.075)
    for x,z,s_ in ((2.95,4.05,.55),(8.95,3.65,.6),(9.1,-.95,.5),(8.9,-4.55,.7)): bush('mound',leaf2,x,z,s_,.42,s_,700,k+int(x*7),leaf=.055); k+=1
    # string lights: porch post to fence posts
    def string(a,b,sag,n):
        pts=[tuple(np.array(a)*(1-t)+np.array(b)*t-np.array([0,sag*4*t*(1-t),0])) for t in np.linspace(0,1,24)]; tube('wire',black,pts,.005,6)
        for i in range(n):
            t=(i+.5)/n; q=np.array(a)*(1-t)+np.array(b)*t-np.array([0,sag*4*t*(1-t)+.055,0]); lathe('socket',black,q[0],q[1]+.012,q[2],[(0,.045),(.012,.045),(.014,0)],8); lathe('festoon',mat('festoon','#fff0d8',.4,emit='#ffb968',power=30) if 'festoon' not in bpy.data.materials else bpy.data.materials['festoon'],q[0],q[1]-.045,q[2],[(0,0),(.018,.006),(.026,.026),(.020,.050),(.012,.062)],10)
    string((1.9,2.55,3.65),(2.05,1.80,5.10),.10,4); string((2.05,1.74,5.10),(4.47,1.72,5.10),.16,6); string((6.65,1.72,5.10),(10.0,1.72,5.10),.18,8); string((1.9,2.55,3.65),(1.9,2.55,-2.5),.22,11)
    return s
def lights():
    sky(PH+'hdris/qwantani_moonrise_puresky.hdr',.07,rot=169,tint=(.42,.62,1))
    m=sun(-.78,-.50,.36,(.60,.76,1),.42,1.2,'moon')
    point(-.18,2.13,1.31,(1,.68,.38),22,.05,'porch'); area(.75,2.42,.55,.75,0,.55,1.6,2.6,(1,.72,.45),13,'fan')
    area(-.62,1.35,0,3,.6,0,1.9,2.3,(1,.70,.42),32,'door',150)
    for z in (-1.97,1.97): area(-.60,1.2,z,3,.4,z,1.35,.9,(1,.70,.42),7,'windowlight',150)
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]; build(); lights(); bpy.ops.wm.save_as_mainfile(filepath=W+'yard.blend')
    print('TRIS',sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH')); q=int(a[0])
    for v in open(a[1]).read().split('\n'):
        k=v.split()
        if len(k)>=8: shoot(W+f'{k[0]}.jpg',tuple(map(float,k[1:4])),tuple(map(float,k[4:7])),float(k[7]),640,360,q,exposure=float(k[8]) if len(k)>8 else 1.5)
