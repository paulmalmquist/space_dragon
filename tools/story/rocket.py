import sys; sys.path.insert(0,'/home/claude/story/tools')
from setlib import *
s=clean(); white=mat('w','#eceae6',.35); blk=mat('b','#17191d',.4); steel=mat('s','#6a7078',.5,.4); conc=mat('c','#7d7a74',.85); red=mat('r','#c8452f',.45); gnd=mat('g','#23281f',.95); lit=mat('L','#ffffff',.4,emit='#fff2d8',power=40); water=mat('wa','#0a1018',.12)
lathe('hull',white,0,6,0,[(0,0),(1.85,0),(1.85,44),(1.85,46),(2.15,47.5),(2.15,54),(1.9,57.5),(1.25,61),(.45,63.2),(0,63.8)],64,30)
for y,h in ((16,1.6),(33,.9),(45.4,.8)): lathe('band',blk,0,y,0,[(1.87,0),(1.87,h)],64)
for i in range(4): a=i*math.pi/2+.4; box('fin',blk,2.3*math.sin(a),8.2,2.3*math.cos(a),.22,4.6,2.0,yaw=math.degrees(a),bevel=.05)
for i in range(5): a=i*2*math.pi/5; lathe('bell',steel,1.0*math.sin(a),4.7,1.0*math.cos(a),[(.62,0),(.45,.7),(.25,1.3)],20)
box('stripe',red,0,40,1.87,.5,3.2,.05,bevel=0)
box('mount',steel,0,3.6,0,7,2.0,7,bevel=.1); box('pad',conc,0,1.0,0,46,2.4,34,bevel=.3); box('ground',gnd,0,-.6,0,1600,1,1600,bevel=0); box('lagoon',water,60,-.05,150,1600,.1,130,bevel=0)
# tower
tx=-9.5
for a in (-1,1):
    for b in (-1,1): box('leg',steel,tx+a*2.3,33,b*2.3,.42,66,.42,bevel=0)
for i in range(17):
    y=3+i*3.9
    for a in (-1,1): box('h',steel,tx,y,a*2.3,4.6,.22,.22,bevel=0); box('h',steel,tx+a*2.3,y,0,.22,.22,4.6,bevel=0); tube('x',steel,[(tx-2.3,y,a*2.3),(tx+2.3,y+3.9,a*2.3)],.10,6)
    if i%3==1: box('lamp',lit,tx+2.4,y,2.4,.35,.35,.35,bevel=0)
for y in (30,47): box('arm',steel,-5.2,y,0,6.4,1.1,1.6,bevel=.05); box('arm2',steel,-4.9,y+1.1,0,5.6,.2,.2,bevel=0)
box('rod',steel,tx,74,0,.25,18,.25,bevel=0)
for x,z in ((-34,26),(32,24),(38,-18)):
    box('mast',steel,x,16,z,.6,34,.6,bevel=0); box('heads',lit,x,33.5,z+.5,4.2,1.6,.4,bevel=0); area(x,33.5,z+.8,0,30,0,4,2,(1,.93,.80),52000,'flood',50)
sky(PH+'hdris/qwantani_moonrise_puresky.hdr',.12,rot=20,tint=(.35,.5,1)); area(0,2,30,0,30,0,20,3,(1,.80,.55),9000,'up',120)
shoot('/home/claude/story/work/rocket.png',(34,7.5,96),(-1.5,33,0),42,768,432,48,exposure=.3)
