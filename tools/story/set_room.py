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

def build():
    s=clean()
    wall=mat('wall','#d9cdb8',.85,tex='painted_plaster_wall',scale=2.4,tint='#efe0c8',bump=.25,sat=.3,val=1.35)
    linen=mat('trim','#f1ebdf',.45); ceil=mat('ceiling','#f3ede1',.9,tex='white_stucco_02',scale=2.6,tint='#fff6e8',bump=.1,sat=.15,val=1.5)
    walnut=mat('walnut',rough=.42,tex='oak_veneer_01',scale=1.4,tint='#b98a63',bump=.15,rot=90); walnut2=mat('walnut2',rough=.42,tex='oak_veneer_01',scale=1.4,tint='#a5744e',bump=.15)
    oak=mat('oak',rough=.4,tex='oak_veneer_01',scale=1.2,tint='#c99a6d',bump=.12,rot=90)
    brass=mat('brass','#c79a55',.28,1); steel=mat('steel','#23262c',.38,.6); black=mat('black','#101215',.35); screen=mat('tvglass','#07080a',.08,coat=.5)
    navy=mat('navy','#48687e',.42); ivory=mat('ivory','#efe8da',.5); cocoa=mat('cocoa',rough=.45,tex='wood_table_001',scale=1.2,tint='#ffd8b8',bump=.1,val=1.6)
    tile=mat('tile',rough=.32,tex='interior_tiles',scale=2.1,tint='#fff2e0',bump=.35,val=1.05); fern=mat('fern','#274938',.6); leaf=mat('leaf','#537348',.6); white=mat('white','#f4f1ea',.35)
    gran=mat('granite','#6b6966',.3); mist=mat('mist','#c9c2b7',.35); terra=mat('terra','#b8623f',.6); turq=mat('turq','#4a8583',.5); rose=mat('rose','#8f4a5b',.6); sand=mat('sand','#cbb393',.7); sk=mat('sky','#9fc0c7',.5); ink=mat('ink','#152b40',.5); plum=mat('plum','#5a2a45',.8); orange=mat('orange','#d9773f',.75); red=mat('red','#b8372f',.45); bark=mat('bark','#746453',.7)
    paints=dict(default=wall,Plaster=wall,Linen=linen,Walnut=walnut,Steel=steel,Gold=brass,Blue=navy,Terracotta=terra,Fern=fern,Leaf=leaf,Turquoise=turq,Rose=rose,Ink=ink,Sand=sand,Sky=sk,Pool=turq,Bark=bark,Orange=orange,Plum=plum,Granite=gran,Mist=mist,Scarlet=red,Onyx=black,Ivory=ivory,Cocoa=cocoa)
    mats={'Lime_plaster':wall,'Cut_oak':walnut,'Ceramic':tile}
    # --- the rooms, exactly where the game has them
    box('floor',tile,-4,F-.05,0,7.0,.1,6.0,bevel=0)
    box('floor.west',tile,-12.5,F-.05,0,10,.1,6.0,bevel=0)
    for z in (-3,3): box('wall',wall,-4,1.33,z,7.2,2.62,.2,bevel=0)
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
    for sgn in (-1,1): box('crown',linen,-4,2.55,2.86*sgn,6.9,.085,.08,bevel=.025,seg=3); 
    box('baseboard.s',linen,-4,F+.062,-2.885,6.9,.124,.03)
    house(['Front_rooms_and_doorways','Kitchen_and_dining'],paints,mats)
    for o in list(bpy.data.objects):
        if o.name.startswith(('Front_rooms','Kitchen')): cut(o,lambda x,y,z:x<-13.7)
    house(['Stair_and_rails'],paints,mats); 
    for o in [o for o in bpy.data.objects if o.name.startswith('Stair_and_rails') and 'plaster' in o.name.lower()]: bpy.data.objects.remove(o)
    tv=house(['TV_and_console'],paints,mats)
    # --- bookcases and the window over the desk
    for cx in (-6.05,-1.95):
        box('case.back',navy,cx,1.36,2.885,1.40,2.36,.03,bevel=0); box('cab',linen,cx,.49,2.74,1.40,.82,.24)
        for e in (-1,1):
            box('door',linen,cx+e*.34,.49,2.612,.64,.72,.02,bevel=.004); box('pull',brass,cx+e*.08,.60,2.598,.012,.12,.016)
            box('side',linen,cx+e*.685,1.74,2.76,.035,1.62,.23)
        box('top',linen,cx,2.535,2.75,1.44,.05,.26)
        for i in range(3): box('shelf',linen,cx,.915+i*.51 if i else .915,2.755,1.36,.032,.23)
        box('shelf4',linen,cx,2.44,2.755,1.36,.032,.23)
    # what's left on the shelves: some books, two frames, one vase
    rnd=random.Random(3); tones=['#7b3b32','#2f5661','#c29a52','#3c4a66','#ddd3bf','#5b6d4b','#8a5a75','#23333f','#b4643f']
    cloth=[mat('book%d'%i,c,.62) for i,c in enumerate(tones)]; page=mat('page','#efe6d2',.8)
    def books(x0,x1,y,lean=0):
        x=x0
        while x<x1:
            t=rnd.uniform(.022,.048); h=rnd.uniform(.20,.31); d=rnd.uniform(.14,.18); m=rnd.choice(cloth); q=2.86-d/2-.02
            box('book',m,x+t/2,y+h/2,q-.0,t,h,d,bevel=.003,seg=1); box('pages',page,x+t/2,y+h/2,q+.006,t*.74,h*.965,d*.99,bevel=0); x+=t+.002
    books(-6.68,-6.05,.931); books(-5.75,-5.42,1.441); books(-6.68,-6.30,1.951); books(-2.58,-2.22,1.441); books(-1.9,-1.32,1.951); books(-2.58,-2.40,.931)
    prop('standing_picture_frame_01',-5.95,1.441,2.74,186,1.0,drop=('glass',)); prop('standing_picture_frame_02',-1.75,1.441,2.74,172,1.0,drop=('glass',)); prop('ceramic_vase_01',-5.6,1.951,2.75,0,.62); prop('rubber_duck_toy',-2.05,.931,2.72,150,.55)
    # window with wooden blinds
    box('win.dark',mat('night','#05080f',.05,coat=1),-4,1.54,2.895,2.16,1.70,.01,bevel=0)
    for e in (-1,1): box('win.case',linen,-4+e*1.11,1.54,2.84,.09,1.86,.07); box('win.rail',linen,-4,1.54+e*.89,2.84,2.31,.09,.07)
    for i in range(31): box('blind',ivory,-4,.80+i*.051,2.80,2.08,.0035,.05,pitch=38,bevel=0)
    # --- desk
    box('desk',walnut,-4,.92,1,2.6,.05,1.06,bevel=.008,seg=3)
    for e in (-1,1):
        x=-4+e*1.0; box('ped',navy,x,.485,1.02,.52,.80,.94,bevel=.006)
        for i in range(3): box('drawer',navy,x,.23+i*.245,.545,.48,.225,.022,bevel=.005); box('pull',brass,x,.30+i*.245,.527,.16,.012,.02,bevel=.004)
    box('modesty',navy,-4,.60,1.45,1.5,.55,.02)
    box('mon.back',black,-4,1.44,1.292,1.23,.715,.028,bevel=.010,seg=3); box('mon.lip',black,-4,1.072,1.276,1.245,.018,.012,bevel=.003)
    box('stand',steel,-4,1.05,1.33,.07,.24,.03); lathe('foot',steel,-4,.945,1.30,[(0,0),(.15,0),(.152,.006),(.146,.012),(0,.013)])
    box('keys.base',black,-4,.955,.66,.44,.016,.135,bevel=.005)
    key=mat('key','#d9dbdc',.55)
    for r in range(5):
        for c in range(14): box('key',key,-4.198+c*.0305,.967,.607+r*.0262,.026,.010,.022,bevel=.003,seg=1)
    box('mouse',key,-3.63,.96,.665,.058,.028,.10,bevel=.013,seg=4)
    lathe('mug',terra,-4.95,.945,.78,[(0,.004),(.034,.004),(.040,.0),(.043,.006),(.043,.094),(.040,.096),(.037,.092),(.037,.012),(0,.010)])
    tube('mug.handle',terra,[(-4.993-.028*math.sin(t),.993+.030*math.cos(t),.78) for t in np.linspace(0,math.pi,12)],.006)
    prop('potted_plant_04',-3.05,.945,1.08,20,1.25)
    prop('dining_chair_02',-4.42,F,.26,180-8,1.0)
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
    prop('side_table_01',-6.42,F,-2.02,0,.92); lamp(-6.46,-2.06,F+.505,.40,.10,.155,.20,20); lamp(-5.02,1.24,.945,.40,.095,.15,.19,17)
    # moving day: the boxes
    random.seed(8); L={k:W+f'label-{k}.png' for k in ('kitchen','books','luke','girls','photos','misc')}
    def carton(x,y,z,yaw,k=1.25,lab=None,side=0,squash=1):
        o=prop('cardboard_box_01',x,y,z,yaw,k); return .34*k
    spots=[(-1.18,F,2.28,4,1.42,'books'),(-1.80,F,2.22,-3,1.36,'kitchen'),(-2.42,F,2.25,7,1.30,'misc'),(-1.22,None,2.27,-8,1.30,'photos'),(-1.86,None,2.24,6,1.22,'luke'),(-1.25,None,2.30,12,1.12,'girls'),(-6.95,F,2.20,3,1.40,'books'),(-6.92,None,2.22,-9,1.28,'girls'),(-6.35,F,2.16,-6,1.25,'kitchen'),(-6.98,F,1.52,92,1.25,'misc'),(-1.05,F,1.62,85,1.22,'luke')]
    stack=[]
    for x,y,z,yaw,k,lab in spots:
        if y is None: y=max([t for a,b,t in stack if abs(a-x)<.35 and abs(b-z)<.35] or [F])
        carton(x,y,z,yaw,k); top=y+.342*k; stack.append((x,z,top)); a=math.radians(yaw); depth=.262*k if abs(yaw)<45 else .197*k
        if abs(yaw)<45: label(L[lab],x-math.sin(a)*(depth+.004)+rnd.uniform(-.03,.03),y+.17*k,z-math.cos(a)*(depth+.004),yaw,.27,rnd.uniform(-5,5))
    prop('hanging_picture_frame_02',-2.95,F+.0,2.50,180,1.0,drop=('glass',),pitch=-12)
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
        area(-10.6,2.42,.2,-10.6,0,.2,1.4,1.4,(1,.80,.58),70,'kitchen'); area(-15.4,2.4,.2,-15.4,0,.2,.8,.8,(1,.74,.5),18,'entry')
        area(-4,1.44,1.255,-4,1.3,-3,1.18,.66,(.52,.74,1),7,'screen',150)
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
