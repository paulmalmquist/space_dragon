# The living room on the first night: half packed, lamps on, rocket on the screen.
import sys, os; sys.path.insert(0,'/home/claude/story/tools')
from setlib import *
W='/home/claude/story/work/'; os.makedirs(W,exist_ok=True)
F=.08                                                       # floor
def label(png,x,y,z,yaw,w=.24,tip=0):
    m=bpy.data.materials.new('label'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; t=nt.nodes.new('ShaderNodeTexImage'); t.image=image(png); nt.links.new(t.outputs['Color'],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.8
    me=bpy.data.meshes.new('label'); h=w/2; c,s=math.cos(math.radians(yaw)),math.sin(math.radians(yaw)); ct,st=math.cos(math.radians(tip)),math.sin(math.radians(tip))
    pts=[]                                                    # faces along the yaw, seen from the front
    for u,v in ((-1,-1),(1,-1),(1,1),(-1,1)):
        a,b2=u*w/2*ct-v*h/2*st,u*w/2*st+v*h/2*ct; pts.append(P(x+a*c,y+b2,z-a*s))
    me.from_pydata(pts,[],[(0,1,2,3)]); uv=me.uv_layers.new(name='UVMap'); 
    for i,q in enumerate(((0,0),(1,0),(1,1),(0,1))): uv.data[i].uv=q
    me.update(); return obj('label',me,m)

def rename(objs,prefix):
    for o in objs: o.name=prefix+o.name
    return objs
def fit(name,x,y,z,yaw,h=None,prefix=''):
    """A scanned thing scaled to a height in metres, whatever size it came in."""
    k=prop(name,x,y,z,yaw,1.0); bpy.context.view_layer.update()
    if h and k:
        lo=min((o.matrix_world@Vector(c)).z for o in k for c in o.bound_box); hi=max((o.matrix_world@Vector(c)).z for o in k for c in o.bound_box)
        q=h/max(hi-lo,1e-3); piv=P(x,y,z)
        for o in k: o.matrix_world=Matrix.Translation(piv)@Matrix.Scale(q,4)@Matrix.Translation(-piv)@o.matrix_world
        bpy.context.view_layer.update()
    return rename(k,prefix)
def hang(name,x,z,top,h,prefix=''):
    """A light fitting hung so its top touches the ceiling."""
    k=fit(name,x,0,z,0,h=h)
    if k:
        hi=max((o.matrix_world@Vector(c)).z for o in k for c in o.bound_box)
        for o in k: o.location.z+=top-hi
    return rename(k,prefix)
def slab(name,m,profile,z0,z1):
    """A solid from an outline in the x-y plane (game metres), pushed from z0 to z1."""
    n=len(profile); vs=[P(x,y,z0) for x,y in profile]+[P(x,y,z1) for x,y in profile]
    fs=[tuple(range(n)),tuple(range(2*n-1,n-1,-1))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    me=bpy.data.meshes.new(name); me.from_pydata(vs,[],fs); me.update()
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free()
    return obj(name,me,m)
def toys(cx_list,walnut,brass):
    """Bins and toys in the cube shelves: the playroom's colors."""
    tones=['#d9534f','#f0ad4e','#5bc0de','#5cb85c','#8e6fc1','#f7f2e6']
    bins=[mat('bin%d'%i,c,.85,sheen=.3) for i,c in enumerate(tones)]
    r=random.Random(11)
    for cx in cx_list:
        for col in (-1,0,1):
            for row in range(3):
                x=cx+col*.36; y=F+.03+row*.33; z=2.66
                if row==0: box('bin',r.choice(bins),x,y+.135,z-.02,.30,.27,.30,bevel=.02,seg=2)
                elif r.random()<.45: box('bin',r.choice(bins),x,y+.12,z-.02,.30,.24,.30,bevel=.02,seg=2)
                elif r.random()<.5:
                    for j in range(3): box('toyblock',r.choice(bins),x-.07+j*.07,y+.03+(j%2)*.0,z-.05,.06,.06,.06,yaw=r.uniform(-20,20),bevel=.006)
    prop('rubber_duck_toy',cx_list[0]+.36,F+1.33,2.70,170,.6); prop('baseball_01',cx_list[1]-.36,F+1.33,2.70,0,.9); prop('american_football',cx_list[1]+.3,F+1.33,2.70,80,.7)
    lathe('ball',mat('ball','#e2473f',.45,coat=.4),-7.05,F,1.0,[(0,0),(.07,.01),(.11,.04),(.13,.11),(.11,.18),(.07,.21),(0,.22)])
def playtable(x,z,white):
    """A kids' craft table and two little chairs, about knee high."""
    top=mat('playtop','#f4efe4',.45); leg=mat('playleg','#4e8fb7',.5); seat=[mat('playseat0','#e0a23a',.5),mat('playseat1','#5aa86b',.5)]
    box('play.top',top,x,F+.50,z,.92,.03,.62,bevel=.012,seg=3)
    for a in (-1,1):
        for b in (-1,1): box('play.leg',leg,x+a*.41,F+.245,z+b*.26,.045,.49,.045,bevel=.01)
    for i,(cxx,czz,yaw) in enumerate(((x-.62,z,-90),(x+.05,z-.55,180))):
        m=seat[i]; box('play.seat',m,cxx,F+.29,czz,.30,.03,.30,bevel=.01)
        for a in (-1,1):
            for b in (-1,1): box('play.leg',leg,cxx+a*.12,F+.14,czz+b*.12,.03,.28,.03,bevel=.006)
        bx,bz=(cxx-.14,czz) if yaw==-90 else (cxx,czz-.14)
        box('play.back',m,bx,F+.48,bz,.03 if yaw==-90 else .30,.18,.30 if yaw==-90 else .03,bevel=.01)
    # crayons and paper left mid-drawing
    box('play.paper',mat('paper','#fbfaf6',.9),x+.1,F+.517,z+.05,.30,.002,.21,yaw=8,bevel=0)
    for j,c in enumerate(('#d9534f','#3b7dd8','#f0ad4e','#5cb85c')): box('play.crayon',mat('crayon%d'%j,c,.6),x-.14+j*.035,F+.522,z-.12,.008,.008,.09,yaw=20+j*9,bevel=.002)
def kitchen_and_beyond(wall,linen,ceil,tile,walnut,walnut2,oak,brass,steel,black,screen,navy,ivory,gran,mist,white,cocoa):
    """The kitchen past the playroom, then the dining room open to the theater room, and the stairs."""
    copper=mat('copper','#b66a3c',.3,1); granite=mat('kit.granite',rough=.22,tex='granite_tile',scale=.9,tint='#8a8682',bump=.05,sat=.6,val=.9)
    navyc=mat('kit.navy','#24344d',.42); whitec=mat('kit.white','#f1efe9',.35); splash=mat('kit.splash',rough=.18,tex='interior_tiles',scale=.9,tint='#ffffff',bump=.15,sat=.1,val=1.25)
    sofa=mat('far.fabric',rough=.92,tex='rough_linen',scale=.5,tint='#9a9da0',bump=.3,sat=0,val=1.1,sheen=.5); rail=mat('far.rail','#3a2618',.4); iron=mat('far.iron','#141414',.45,.6)
    tread=mat('far.tread',rough=.38,tex='oak_veneer_01',scale=1.2,tint='#8a5a36',bump=.1,rot=90); glass=mat('far.night','#05080f',.05,coat=1); drape=mat('far.drape','#d8d0c2',.95,sheen=.4)
    # walls along the long sides, the front wall, and the two partitions with their wide openings
    for name,x0,x1 in (('kit',-12.4,-7.6),('far',-17.6,-12.4)):
        box(name+'.wall.s',wall,(x0+x1)/2,1.33,-3,x1-x0,2.62,.2,bevel=0)
        box(name+'.baseboard.s',linen,(x0+x1)/2,F+.062,-2.885,x1-x0,.124,.03)
    box('kit.wall.n',wall,-10.0,1.33,3,4.8,2.62,.2,bevel=0)
    box('far.wall.n',wall,-14.45,1.33,3,4.1,2.62,.2,bevel=0); box('far.wall.n2',wall,-17.45,1.33,3,.3,2.62,.2,bevel=0)
    box('far.wall.n3',wall,-16.9,2.47,3,.8,.34,.2,bevel=0)                        # over the garage door
    for nm,x in (('kit.part',-7.5),('far.part',-12.3)):
        s0,s1=(-1.3,2.2) if nm=='kit.part' else (-1.6,1.5)
        box(nm+'.s',wall,x,1.33,(-2.9+s0)/2,.2,2.62,s0+2.9,bevel=0); box(nm+'.n',wall,x,1.33,(s1+2.9)/2,.2,2.62,2.9-s1,bevel=0)
        box(nm+'.head',wall,x,2.495,(s0+s1)/2,.2,.29,s1-s0,bevel=0)
        for e,zz in ((-1,s0),(1,s1)): box(nm+'.case',linen,x,1.18,zz-e*.035,.24,2.2,.07)
        box(nm+'.case.top',linen,x,2.315,(s0+s1)/2,.24,.07,s1-s0+.14)
    # the front wall: tall curtained glass in the theater room, the powder room door at the foot of the stairs
    box('far.wall.w1',wall,-17.5,1.33,-2.6,.2,2.62,.6,bevel=0); box('far.wall.w2',wall,-17.5,1.33,.85,.2,2.62,2.1,bevel=0)
    box('far.wall.w3',wall,-17.5,1.33,2.88,.2,2.62,.24,bevel=0); box('far.wall.w4',wall,-17.5,2.47,2.38,.2,.34,.76,bevel=0)
    box('far.wall.w5',wall,-17.5,.13,-1.3,.2,.1,1.8,bevel=0); box('far.wall.w6',wall,-17.5,2.47,-1.3,.2,.34,1.8,bevel=0)
    box('far.glass',glass,-17.48,1.25,-1.3,.02,2.1,1.8,bevel=0)
    for e in (-1,1): box('far.glass.case',linen,-17.39,1.25,-1.3+e*.92,.06,2.2,.06); box('far.glass.rail',linen,-17.39,1.25+e*1.07,-1.3,.06,.06,1.9)
    box('far.glass.mull',linen,-17.39,1.25,-1.3,.05,2.1,.04)
    box('far.drape.rod',brass,-17.33,2.40,-1.3,.025,.025,2.6,bevel=.008)
    for e in (-1,1):
        for k in range(7): box('far.drape',drape,-17.31+.018*(k%2),1.25,-1.3+e*(1.02+k*.045),.04,2.28,.06,bevel=.015)
    box('far.door.pw',whitec,-17.39,F+1.015,2.38,.045,2.03,.80,bevel=.006); lathe('far.knob',brass,-17.355,F+.95,2.06,[(0,0),(.012,0),(.012,.05),(.03,.06),(.03,.075),(0,.08)]).rotation_euler=(0,math.radians(-90),0)
    box('far.door.gar',whitec,-16.9,F+1.015,2.885,.80,2.03,.045,bevel=.006)
    for e in (-1,1): box('far.case',linen,-16.9+e*.43,1.15,2.875,.07,2.18,.04); box('far.case',linen,-17.39,1.15,2.38+e*.43,.04,2.18,.07)
    for j in range(3): tube('far.hook',brass,[(-16.32+j*.1,1.62,2.89),(-16.32+j*.1,1.62,2.84),(-16.32+j*.1,1.67,2.82)],.006)
    # ceilings, with the stairwell left open
    box('kit.ceiling',ceil,-10.0,2.64,0,4.9,.1,6.1,bevel=0)
    box('far.ceiling',ceil,-14.95,2.64,-.6,5.3,.1,4.9,bevel=0); box('far.ceiling.foot',ceil,-17.0,2.64,2.4,1.2,.1,1.2,bevel=0)
    for nm,args in (('s',(-14.35,2.92,1.80,4.1,.5,.04)),('n',(-14.35,2.92,2.92,4.1,.5,.04)),('w',(-16.42,2.92,2.36,.04,.5,1.16)),('top',(-14.35,3.18,2.36,4.1,.04,1.16))):
        x,y,z,w,h,d=args; box('far.well.'+nm,mat('far.dark','#1a1714',.9),x,y,z,w,h,d,bevel=0)
    # ---- the kitchen: navy lowers, white uppers, granite, a range under the microwave, a steel fridge, a tall pantry
    box('kit.base',navyc,-9.8,F+.43,2.605,3.0,.82,.59,bevel=.004); box('kit.toe',black,-9.8,F+.05,2.32,3.0,.10,.02,bevel=0)
    for i,cx in enumerate((-11.0,-10.62,-9.48,-9.1,-8.72)):
        box('kit.door',navyc,cx,F+.47,2.302,.36,.70,.02,bevel=.004); box('kit.pull',brass,cx+(.13 if i%2 else -.13),F+.62,2.288,.012,.14,.016,bevel=.004)
    box('kit.counter',granite,-9.8,F+.88,2.59,3.05,.04,.64,bevel=.006)
    box('kit.splash',splash,-9.8,1.2,2.893,3.0,.52,.01,bevel=0)
    box('kit.range',steel,-10.05,F+.45,2.6,.76,.90,.62,bevel=.006); box('kit.oven',screen,-10.05,F+.43,2.285,.62,.46,.01,bevel=.004)
    box('kit.cooktop',screen,-10.05,F+.905,2.58,.74,.012,.58,bevel=.003)
    for j in range(4): lathe('kit.knob',black,-10.33+j*.19,F+.80,2.282,[(0,0),(.018,0),(.018,.02),(0,.022)]).rotation_euler=(math.radians(-90),0,0)
    box('kit.micro',steel,-10.05,1.72,2.72,.76,.42,.38,bevel=.008); box('kit.micro.win',screen,-10.12,1.72,2.528,.5,.30,.006,bevel=0)
    for cx,w in ((-10.92,.86),(-9.0,1.4)):
        box('kit.upper',whitec,cx,1.86,2.72,w,.86,.36,bevel=.004)
        for k in range(int(round(w/.43))): box('kit.udoor',whitec,cx-w/2+.215+k*.43,1.86,2.535,.41,.82,.02,bevel=.004); box('kit.pull',brass,cx-w/2+.215+k*.43+(.17 if k%2==0 else -.17),1.52,2.522,.012,.12,.016,bevel=.004)
    box('kit.upper.top',whitec,-10.05,2.15,2.72,.76,.28,.36,bevel=.004)
    box('kit.fridge',steel,-11.85,F+.92,2.52,.88,1.84,.74,bevel=.012); box('kit.fridge.gap',black,-11.85,F+1.18,2.148,.004,1.30,.004,bevel=0)
    box('kit.fridge.gap2',black,-11.85,F+.52,2.148,.86,.004,.004,bevel=0)
    for e in (-1,1): box('kit.fridge.bar',steel,-11.85+e*.05,F+1.25,2.11,.02,.62,.02,bevel=.006)
    box('kit.fridge.top',whitec,-11.85,2.2,2.72,.9,.36,.36,bevel=.004)
    box('kit.pantry',whitec,-8.0,F+1.1,2.6,.58,2.2,.6,bevel=.004); box('kit.pull',brass,-8.24,F+1.1,2.288,.012,.3,.016,bevel=.004)
    # the island: navy base, granite top with an overhang to sit at, a sink, three stools, two copper pendants
    box('kit.island',navyc,-9.7,F+.43,.82,2.0,.82,.88,bevel=.006); box('kit.island.top',granite,-9.7,F+.88,.72,2.12,.04,1.16,bevel=.006)
    box('kit.sink',screen,-9.25,F+.903,1.0,.56,.006,.38,bevel=0); tube('kit.faucet',steel,[(-9.25,F+.9,1.24),(-9.25,F+1.22,1.24),(-9.25,F+1.28,1.17),(-9.25,F+1.2,1.06)],.014)
    stool=mat('kit.seat','#2b3442',.55,sheen=.2)
    for sx in (-10.35,-9.7,-9.05):
        lathe('kit.stool',steel,sx,F,-.08,[(0,0),(.2,0),(.2,.012),(.03,.02),(.022,.6),(0,.6)]); lathe('kit.stool.seat',stool,sx,F+.6,-.08,[(0,0),(.19,0),(.2,.03),(.19,.07),(0,.075)])
        tube('kit.stool.ring',steel,[(sx+.15*math.cos(a),F+.25,-.08+.15*math.sin(a)) for a in np.linspace(0,2*math.pi,17)],.008)
    for px in (-10.15,-9.25):
        tube('kit.cord',black,[(px,2.62,.72),(px,1.95,.72)],.004)
        lathe('kit.pendant',copper,px,1.78,.72,[(0,.2),(.03,.2),(.05,.17),(.12,.09),(.165,.01),(.17,0),(.163,0),(.158,.01),(.115,.085),(.045,.16),(0,.17)])
        lathe('kit.bulb',mat('kit.glow','#ffffff',.5,emit='#ffcf94',power=25),px,1.80,.72,[(0,0),(.035,.01),(.04,.04),(.02,.07),(0,.075)])
    prop('wooden_bowl_01',-10.2,F+.9,.7,0,1.0); prop('bananas',-10.2,F+.93,.7,30,.9); prop('food_apple_01',-10.12,F+.95,.62,0,1.0)
    box('kit.window',glass,-10.0,1.55,-2.885,1.4,1.1,.01,bevel=0)
    for e in (-1,1): box('kit.wcase',linen,-10.0+e*.73,1.55,-2.86,.06,1.22,.04); box('kit.wcase',linen,-10.0,1.55+e*.58,-2.86,1.52,.06,.04)
    # ---- the dining room: a table for six under a chandelier, open to the theater room
    box('far.table',walnut2,-13.4,F+.74,-.7,1.0,.04,1.9,bevel=.01)
    for a in (-1,1):
        for b in (-1,1): box('far.leg',walnut2,-13.4+a*.42,F+.36,-.7+b*.85,.07,.72,.07,bevel=.008)
    for cx,cz,yw in ((-14.0,-1.15,-90),(-14.0,-.25,-90),(-12.8,-1.15,90),(-12.8,-.25,90),(-13.4,-1.85,180),(-13.4,.45,0)):
        rename(prop('dining_chair_02',cx,F,cz,yw,1.0),'far.')
    hang('Chandelier_02',-13.4,-.7,2.6,.8,prefix='far.')
    # ---- the theater room: the big TV on its console, the grey sectional facing it, the stairs behind the sofa
    box('far.tv',black,-15.9,1.38,-2.868,1.70,.98,.05,bevel=.01); box('far.tv.glass',screen,-15.9,1.38,-2.842,1.64,.92,.004,bevel=0)
    box('far.console',walnut,-15.9,F+.26,-2.68,2.0,.52,.42,bevel=.01)
    for e in (-1,1): box('far.speaker',black,-15.9+e*1.18,F+.55,-2.78,.22,1.1,.22,bevel=.01)
    box('far.rug',mat('far.rug','#8e8378',.95,sheen=.4),-15.85,F+.008,-.6,2.8,.016,2.0,bevel=.005)
    def cushion(n,x,y,z,w,h,d): box('far.sofa.'+n,sofa,x,y,z,w,h,d,bevel=.05,seg=3)
    cushion('base',-16.05,F+.21,.9,2.5,.34,.95); cushion('back',-16.05,F+.62,1.27,2.5,.48,.22)
    for k in range(3): cushion('seat',-17.0+k*.8,F+.45,.86,.78,.14,.78)
    cushion('arm',-14.72,F+.36,.9,.18,.58,.95)
    cushion('cbase',-16.88,F+.21,-.22,.95,.34,1.3); cushion('cback',-17.25,F+.62,-.22,.22,.48,1.3); cushion('cseat',-16.83,F+.45,-.24,.78,.14,1.24)
    cushion('carm',-16.88,F+.36,-.95,.95,.58,.18)
    fit('throw_pillows_01',-15.6,F+.52,1.08,180,h=.42,prefix='far.')
    fit('modern_coffee_table_01',-15.85,F,-.55,0,h=.40,prefix='far.')
    fit('potted_plant_02',-14.75,F,-2.55,40,h=.95,prefix='far.')
    # the stairs: fifteen oak treads up toward the kitchen end, the space under them closed in, an iron rail on the open side
    n=16; rise=(2.89-F)/n; run=.2667; x0=-16.4; zs,ze=1.86,2.9
    saw=[(x0,F)]
    for i in range(n-1): saw+=[(x0+i*run,F+(i+1)*rise),(x0+(i+1)*run,F+(i+1)*rise)]
    saw+=[(-12.4,2.89),(-12.4,F)]
    slab('far.stair',white,saw,zs,ze)
    for i in range(n-1):
        box('far.tread',tread,x0+(i+.5)*run-.015,F+(i+1)*rise+.016,(zs+ze)/2,run+.03,.032,ze-zs+.02,bevel=.006)
    rail_y=.92; pts=[(x0+.1,F+rise+rail_y,zs-.03),(-12.6,2.89-rise+rail_y,zs-.03)]
    tube('far.rail',rail,pts,.03); box('far.newel',rail,x0+.05,F+.6,zs-.03,.1,1.1,.1,bevel=.012)
    for i in range(1,n-1):
        for k in (0,1):
            bx=x0+(i+.25+.5*k)*run; ty=F+(i+1)*rise+.032; ry=ty+rail_y-rise*(.25+.5*k)+(-.02)
            box('far.baluster',iron,bx,(ty+ry)/2,zs-.03,.014,ry-ty,.014,bevel=0)
    box('far.stair.base',linen,(x0-12.4)/2,F+.062,zs-.015,4.0,.124,.03)
def build():
    s=clean()
    wall=mat('wall','#d6d8d7',.85,tex='painted_plaster_wall',scale=2.4,tint='#e9ebea',bump=.25,sat=.08,val=1.35)   # the house's light grey walls (walkthrough)
    linen=mat('trim','#f1ebdf',.45); ceil=mat('ceiling','#f3ede1',.9,tex='white_stucco_02',scale=2.6,tint='#fff6e8',bump=.1,sat=.15,val=1.5)
    walnut=mat('walnut',rough=.42,tex='oak_veneer_01',scale=1.4,tint='#b98a63',bump=.15,rot=90); walnut2=mat('walnut2',rough=.42,tex='oak_veneer_01',scale=1.4,tint='#a5744e',bump=.15)
    oak=mat('oak',rough=.4,tex='oak_veneer_01',scale=1.2,tint='#c99a6d',bump=.12,rot=90)
    brass=mat('brass','#c79a55',.28,1); steel=mat('steel','#23262c',.38,.6); black=mat('black','#101215',.35); screen=mat('tvglass','#07080a',.08,coat=.5)
    navy=mat('navy','#48687e',.42); ivory=mat('ivory','#efe8da',.5); cocoa=mat('cocoa',rough=.45,tex='wood_table_001',scale=1.2,tint='#ffd8b8',bump=.1,val=1.6)
    tile=mat('tile',rough=.32,tex='interior_tiles',scale=2.1,tint='#fff2e0',bump=.35,val=1.05); fern=mat('fern','#274938',.6); leaf=mat('leaf','#537348',.6); white=mat('white','#f4f1ea',.35)
    gran=mat('granite','#6b6966',.3); mist=mat('mist','#c9c2b7',.35); terra=mat('terra','#b8623f',.6); turq=mat('turq','#4a8583',.5); rose=mat('rose','#8f4a5b',.6); sand=mat('sand','#cbb393',.7); sk=mat('sky','#9fc0c7',.5); ink=mat('ink','#152b40',.5); plum=mat('plum','#5a2a45',.8); orange=mat('orange','#d9773f',.75); red=mat('red','#b8372f',.45); bark=mat('bark','#746453',.7)
    paints=dict(default=wall,Plaster=wall,Linen=linen,Walnut=walnut,Steel=steel,Gold=brass,Blue=navy,Terracotta=terra,Fern=fern,Leaf=leaf,Turquoise=turq,Rose=rose,Ink=ink,Sand=sand,Sky=sk,Pool=turq,Bark=bark,Orange=orange,Plum=plum,Granite=gran,Mist=mist,Scarlet=red,Onyx=black,Ivory=ivory,Cocoa=cocoa)
    mats={'Lime_plaster':wall,'Cut_oak':walnut,'Ceramic':tile}
    # --- the rooms, from the yard in (SD-190, docs/plans/HOUSE_LAYOUT.md): the kids playroom by the yard door,
    # then the kitchen, then the dining room open to the theater room, with the stairs behind the sofa.
    box('floor',tile,-4,F-.05,0,7.0,.1,6.0,bevel=0)
    box('floor.west',tile,-12.5,F-.05,0,10,.1,6.0,bevel=0)
    check=mat('accent',rough=.9,texpath=W+'check/',scale=.8,tint='#f2f2f0',bump=0,normal=False)
    box('wall',wall,-4,1.33,-3,7.2,2.62,.2,bevel=0); box('wall.accent',check,-4,1.33,3,7.2,2.62,.2,bevel=0)
    for sgn in (-1,1):
        box('east.low',wall,-.5,.325,2*sgn,.2,.65,2,bevel=0); box('east.high',wall,-.5,2.331,2*sgn,.2,.54,2,bevel=0)
        box('east.a',wall,-.5,1.355,1.137*sgn,.2,1.41,.21,bevel=0); box('east.b',wall,-.5,1.355,2.865*sgn,.2,1.41,.27,bevel=0)
        box('sill',linen,-.5,.70,1.971*sgn,.30,.05,1.62); box('mull',linen,-.5,1.377,1.971*sgn,.05,1.35,.045)
        for e in (-1,1): box('case',linen,-.5,1.377,(1.971+e*.73)*sgn,.23,1.36,.04)
        for i in range(9): box('slat',ivory,-.455,2.02-i*.055,1.971*sgn,.052,.004,1.42,tilt=24,bevel=0)
        box('blind.top',ivory,-.455,2.05,1.971*sgn,.06,.045,1.44); box('blind.foot',ivory,-.455,1.555,1.971*sgn,.05,.018,1.42)
        box('jamb',linen,-.5,1.30,1.02*sgn,.24,2.5,.07); box('baseboard.e',linen,-.615,F+.062,1.985*sgn,.03,.124,1.88)
    box('header',linen,-.5,2.58,0,.24,.10,2.1); box('sill.door',mist,-.5,F+.005,0,.30,.02,1.94)
    box('ceiling',ceil,-4,2.64,0,7.1,.1,6.1,bevel=0)
    for sgn in (-1,1): box('crown',linen,-4,2.55,2.86*sgn,6.9,.085,.08,bevel=.025,seg=3)
    box('baseboard.s',linen,-4,F+.062,-2.885,6.9,.124,.03); box('baseboard.n',linen,-4,F+.062,2.885,6.9,.124,.03)
    kitchen_and_beyond(wall,linen,ceil,tile,walnut,walnut2,oak,brass,steel,black,screen,navy,ivory,gran,mist,white,cocoa)
    # --- the playroom's wall: the smaller TV (the stream, the signal and the map play on it), toy shelves either side
    box('tv.back',black,-4,1.44,2.872,1.27,.75,.045,bevel=.008,seg=2); box('tv.glass',screen,-4,1.44,2.848,1.22,.70,.004,bevel=0)
    box('tv.mount',steel,-4,1.44,2.893,.40,.30,.012,bevel=0)
    # Under the TV, as in Paul's clip of the room, sent December 29 (kept below the TV's bottom edge, 1.065 m, so the long-lens shots see all of it): no console, the girls' pink play kitchen, toy cars along the
    # baseboard and a red toy rocket. The TV's cables hang loose below it.
    for k,dx in enumerate((-.22,.02,.24)):
        tube('tv.cable',black,[(-4+dx,1.07,2.85),(-4+dx*1.04,.92,2.852),(-4+dx*1.1+.02*(k-1),.76,2.85)],.0045)
    pink=mat('pink','#efc3cf',.55); blush=mat('blush','#e6a9b9',.55); chalk=mat('chalk','#202224',.9)
    kx,kz=-4.05,2.70
    box('kitchen.toy.body',pink,kx,F+.30,kz,.92,.60,.34,bevel=.012,seg=2)
    box('kitchen.toy.tower',pink,kx-.36,F+.46,kz+.01,.22,.92,.32,bevel=.01,seg=2)
    box('kitchen.toy.board',chalk,kx-.36,F+.74,kz-.165,.17,.26,.008,bevel=.003)
    box('kitchen.toy.top',white,kx+.10,F+.61,kz,.70,.025,.34,bevel=.006)
    for i,(bx,bz) in enumerate(((-.05,-.06),(.20,-.06),(-.05,.08),(.20,.08))): lathe('kitchen.toy.burner',chalk,kx+bx,F+.623,kz+bz,[(0,0),(.05,0),(.05,.006),(0,.007)])
    box('kitchen.toy.back',pink,kx+.10,F+.785,kz+.15,.70,.33,.03,bevel=.008)
    box('kitchen.toy.shelf',white,kx+.10,F+.90,kz+.08,.66,.02,.14,bevel=.004)
    box('kitchen.toy.micro',black,kx+.25,F+.71,kz+.07,.26,.14,.16,bevel=.01)
    box('kitchen.toy.oven',blush,kx+.10,F+.30,kz-.172,.40,.42,.012,bevel=.006); box('kitchen.toy.window',screen,kx+.10,F+.33,kz-.179,.26,.18,.003,bevel=0)
    box('kitchen.toy.door',blush,kx-.36,F+.25,kz-.162,.18,.36,.012,bevel=.006)
    for x in (kx-.30,kx+.10): box('pull',steel,x,F+.52,kz-.18,.10,.012,.016,bevel=.004)
    prop('wooden_bowl_01',kx-.08,F+.623,kz+.02,0,.55); prop('food_apple_01',kx+.22,F+.623,kz-.02,30,1.0)
    rc=random.Random(21); cars=[mat('car%d'%i,c,.4,coat=.3) for i,c in enumerate(('#d23a32','#2f6bc4','#f0c419','#2e9a57','#e06a1f','#7d4bb3'))]; tyre=mat('tyre','#151515',.7)
    for side,(x0,x1) in enumerate(((-5.55,-4.62),(-3.48,-2.75))):
        x=x0
        while x<x1:
            L=rc.uniform(.14,.22); cm=rc.choice(cars); box('toycar',cm,x+L/2,F+.05,2.82,L,.055,.085,bevel=.012,seg=2); box('toycar.top',cm,x+L*.45,F+.095,2.82,L*.5,.04,.075,bevel=.01)
            for e in (-1,1):
                for f2 in (-1,1): box('toycar.wheel',tyre,x+L/2+e*L*.32,F+.022,2.82+f2*.045,.04,.044,.014,bevel=.006)
            x+=L+rc.uniform(.02,.06)
    red=mat('rocket.red','#d8342b',.35,coat=.4); fin=mat('rocket.fin','#2b5fb0',.4)
    lathe('rocket.toy',red,-3.42,F,2.40,[(0,0),(.075,0),(.085,.06),(.09,.20),(.075,.30),(.04,.37),(0,.40)])
    for a in range(3):
        ang=math.radians(a*120); box('rocket.toy.fin',fin,-3.42+math.cos(ang)*.09,F+.06,2.40+math.sin(ang)*.09,.012,.12,.08,yaw=-a*120,bevel=.004)
    lathe('rocket.toy.window',mat('rocket.glass','#cfe8f5',.1,coat=1),-3.42,F+.20,2.31,[(0,0),(.032,0),(.032,.004),(0,.005)])
    # Dad's laptop, open on the play table and plugged into the TV: the stream comes from the computer
    box('laptop.base',steel,-6.05,F+.523,1.34,.34,.016,.23,yaw=-18,bevel=.004); box('laptop.keys',black,-6.05,F+.532,1.33,.29,.002,.13,yaw=-18,bevel=0)
    box('laptop.lid',steel,-6.09,F+.639,1.45,.34,.23,.012,yaw=-18,tilt=0,pitch=-14,bevel=.004); box('laptop.glass',screen,-6.088,F+.640,1.442,.31,.20,.002,yaw=-18,pitch=-14,bevel=0)
    tube('laptop.cable',black,[(-5.93,F+.52,1.50),(-5.80,F+.30,1.62),(-5.4,F+.006,1.95),(-4.6,F+.006,2.82),(-4.35,F+.40,2.875),(-4.25,1.05,2.875)],.004)
    prop('gamepad',-5.52,F+.515,1.02,40,1.0)
    shelves=[]
    for cx in (-6.15,-1.85):
        shelves+=fit('wooden_display_shelves_01',cx,F,2.70,180,h=1.32)
    toys(cx_list=(-6.15,-1.85),walnut=walnut,brass=brass)
    box('frame.l',linen,-5.6,1.96,2.875,.36,.46,.025,bevel=.004); box('art.l',mat('art.l',rough=.8,texpath=W+'rug/',scale=.4,box=True),-5.6,1.96,2.861,.30,.40,.004,bevel=0)
    box('frame.r',linen,-2.4,1.96,2.875,.36,.46,.025,bevel=.004); box('art.r',mat('art.r','#e8b44c',.8),-2.4,1.96,2.861,.30,.40,.004,bevel=0)
    # the play table and its two little chairs, where a desk used to be
    playtable(-5.85,1.25,white=white)
    prop('dining_chair_02',-4.42,F,.26,180-8,1.0)                 # pulled over from the kitchen
    # --- sofa side
    prop('/home/claude/together/assets/game/night-shift/v1/sofa/lod0.gltf',-4.62,F,-1.98,0,.72)
    rug=box('rug',mat('rug',rough=.95,texpath=W+'rug/',scale=1,box=False,bump=.9,sheen=.4),-4,F+.008,-.42,3.6,.018,1.80,bevel=.006); 
    me=rug.data; uv=me.uv_layers.new(name='UVMap')
    for l in me.loops:
        c=me.vertices[l.vertex_index].co; uv.data[l.index].uv=(.5-c.x/3.6,.5-c.y/1.8)
    # floor lamp and table lamp
    shade=mat('shade','#f3dfc0',.9,emit='#ffb469',power=5.2); bulb=mat('bulb','#ffffff',.5,emit='#ffcf94',power=60)
    def lamp(x,z,y0,h,r0,r1,hs,power):
        lathe('lamp.base',brass,x,y0,z,[(0,0),(r1*.62,0),(r1*.62,.010),(r1*.55,.018),(.016,.026),(.011,.05),(.011,h),(0,h)]); 
        lathe('lamp.shade',shade,x,y0+h-hs*.35,z,[(r1,0),(r0,hs),(r0-.004,hs),(r1-.004,0)])
        point(x,y0+h+hs*.12,z,(1,.66,.36),power*3.0,.045,'lamp')
    lamp(-2.80,-2.02,F,1.42,.17,.235,.30,46)
    prop('side_table_01',-6.42,F,-2.02,0,.92); lamp(-6.46,-2.06,F+.505,.40,.10,.155,.20,20); lamp(-6.15,2.66,F+1.32,.40,.095,.15,.19,17)   # on the toy shelf, now the console is gone
    # moving day: the boxes
    rnd=random.Random(3); random.seed(8); L={k:W+f'label-{k}.png' for k in ('kitchen','books','luke','girls','photos','misc')}
    def carton(x,y,z,yaw,k=1.25,lab=None,side=0,squash=1):
        o=prop('cardboard_box_01',x,y,z,yaw,k); return .34*k
    spots=[(-1.18,F,2.13,4,1.42,'books'),(-1.80,F,2.08,-3,1.36,'kitchen'),(-2.42,F,2.11,7,1.30,'misc'),(-1.22,None,2.12,-8,1.30,'photos'),(-1.86,None,2.10,6,1.22,'luke'),(-1.25,None,2.15,12,1.12,'girls'),(-6.95,F,2.06,3,1.40,'books'),(-6.92,None,2.08,-9,1.28,'girls'),(-6.35,F,2.02,-6,1.25,'kitchen'),(-6.98,F,1.40,92,1.25,'misc'),(-1.05,F,1.50,85,1.22,'luke')]   # in front of the toy shelves
    stack=[]
    for x,y,z,yaw,k,lab in spots:
        if y is None: y=max([t for a,b,t in stack if abs(a-x)<.35 and abs(b-z)<.35] or [F])
        carton(x,y,z,yaw,k); top=y+.342*k; stack.append((x,z,top)); a=math.radians(yaw); depth=.262*k if abs(yaw)<45 else .197*k
        if abs(yaw)<45: label(L[lab],x-math.sin(a)*(depth+.004)+rnd.uniform(-.03,.03),y+.17*k,z-math.cos(a)*(depth+.004),yaw,.27,rnd.uniform(-5,5))
    prop('hanging_picture_frame_02',-2.95,F+.0,2.36,180,1.0,drop=('glass',),pitch=-12)
    prop('potted_plant_01',-1.10,F,-2.28,40,.92)
    prop('wicker_basket_01',-6.75,F,-.95,70,1.35); prop('football',-6.72,F+.10,-.97,20,.75,pick=['football_inflated']) 
    prop('rubber_duck_toy',-5.95,F,.12,110,.42)
    prop('wall_clock',-1.62,1.80,-2.885,0,1.0,drop=('glass',))
    return s
def lights(night=False):
    sky(PH+'hdris/qwantani_moonrise_puresky.hdr',.05 if not night else .10,rot=60,tint=(.55,.72,1))
    if night: sun(-.55,-.62,-.30,(.62,.76,1),.26,2)
    else: area(-.75,1.35,0,-3,.75,.1,1.8,2.2,(.86,.88,1),15,'doorfill',160)
    if not night:
        area(-10.0,2.5,.2,-10.0,0,.2,1.6,1.4,(1,.80,.58),55,'kitchen'); area(-15.4,2.5,-.4,-15.4,0,-.4,1.0,1.0,(1,.74,.5),14,'theater')
        for px in (-10.15,-9.25): point(px,1.83,.72,(1,.74,.46),9,.04,'pendant')
        point(-13.4,2.05,-.7,(1,.72,.45),22,.12,'chandelier')
        area(-4,1.44,2.83,-4,1.2,-3,1.18,.66,(.52,.74,1),7,'screen',150)
        point(.75,2.45,.55,(1,.70,.42),16,.10,'porch'); area(-3.9,2.5,-.2,-3.9,0,-.2,4.5,3.2,(1,.74,.48),34,'bounce')
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]
    build(); lights()
    bpy.ops.wm.save_as_mainfile(filepath=W+'room.blend')
    q=int(a[0]) if a else 24
    print('TRIS',sum(len(o.data.polygons) for o in bpy.data.objects if o.type=='MESH'))
    if len(a)>1:
        for i,v in enumerate(open(a[1]).read().split('\n')):
            k=v.split()
            if len(k)>=8: shoot(W+f'{k[0]}.jpg',tuple(map(float,k[1:4])),tuple(map(float,k[4:7])),float(k[7]),640,360,q)
