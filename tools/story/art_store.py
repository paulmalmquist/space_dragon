# Pictures for the grocery: made-up labels and hand-painted signs. Nothing here is a real brand.
import cairocffi as C, math, random, os, sys
from PIL import Image
A='/home/claude/story/work/store/art/'; os.makedirs(A,exist_ok=True)
import cairocffi
# fonts through fontconfig: Baloo 2 for labels, Caveat for the hand-painted signs
def hx(s): s=s.lstrip('#'); return tuple(int(s[i:i+2],16)/255 for i in (0,2,4))
def new(w,h,bg):
    s=C.ImageSurface(C.FORMAT_ARGB32,w,h); c=C.Context(s); c.set_source_rgb(*hx(bg)); c.paint(); return s,c
def rgb(c,s,a=1): c.set_source_rgba(*hx(s),a)
def circ(c,x,y,r,col,a=1): rgb(c,col,a); c.arc(x,y,r,0,2*math.pi); c.fill()
def oval(c,x,y,rx,ry,col,turn=0,a=1): c.save(); c.translate(x,y); c.rotate(turn); c.scale(rx,ry); c.arc(0,0,1,0,2*math.pi); c.restore(); rgb(c,col,a); c.fill()
def rr(c,x,y,w,h,r):
    c.new_sub_path(); c.arc(x+w-r,y+r,r,-math.pi/2,0); c.arc(x+w-r,y+h-r,r,0,math.pi/2); c.arc(x+r,y+h-r,r,math.pi/2,math.pi); c.arc(x+r,y+r,r,math.pi,1.5*math.pi); c.close_path()
def words(c,t,x,y,size,col,font='Baloo 2',bold=True,line=None,turn=0,wide=None):
    c.select_font_face(font,C.FONT_SLANT_NORMAL,C.FONT_WEIGHT_BOLD if bold else C.FONT_WEIGHT_NORMAL); c.set_font_size(size); e=c.text_extents(t)
    if wide and e[2]>wide: size*=wide/e[2]; c.set_font_size(size); e=c.text_extents(t)
    c.save(); c.translate(x,y); c.rotate(turn); c.move_to(-e[2]/2-e[0],-e[3]/2-e[1])
    if line: c.text_path(t); rgb(c,line); c.set_line_width(size*.16); c.set_line_join(C.LINE_JOIN_ROUND); c.stroke_preserve(); rgb(c,col); c.fill()
    else: rgb(c,col); c.show_text(t)
    c.restore()
def star(c,x,y,r,col,n=5,inner=.45,turn=-math.pi/2):
    for i in range(2*n):
        q=r if i%2==0 else r*inner; a=turn+i*math.pi/n; (c.move_to if i==0 else c.line_to)(x+q*math.cos(a),y+q*math.sin(a))
    c.close_path(); rgb(c,col); c.fill()
def bowl(c,x,y,r,col,milk='#fff8ec'):
    oval(c,x,y,r,r*.30,milk); rgb(c,col); c.move_to(x-r,y); c.curve_to(x-r*.9,y+r*.95,x+r*.9,y+r*.95,x+r,y); c.curve_to(x+r*.7,y+r*.34,x-r*.7,y+r*.34,x-r,y); c.fill()
def face(c,x,y,r,smile=1):
    for s in (-1,1): circ(c,x+s*r*.36,y-r*.12,r*.13,'#1f1a17'); circ(c,x+s*r*.36+r*.04,y-r*.17,r*.045,'#ffffff')
    rgb(c,'#1f1a17'); c.set_line_width(r*.09); c.set_line_cap(C.LINE_CAP_ROUND); c.arc(x,y+r*.08,r*.34,.25*math.pi,.75*math.pi); c.stroke()
def grain(im,k=5):
    import numpy as np; a=np.asarray(im).astype(float); r=np.random.default_rng(1); a+=r.normal(0,k,a.shape[:2])[...,None]; return Image.fromarray(np.clip(a,0,255).astype('uint8'))
def out(s): return Image.frombuffer('RGBA',(s.get_width(),s.get_height()),bytes(s.get_data()),'raw','BGRA',0,1).convert('RGB')
# ---- boxes: 340 x 512, a front each
def cereal(i):
    names=['MOON LOOPS','OATY BOATS','BUMBLE FLAKES','PUDDLE PUFFS','WHEATY WHALES','RICE CLOUDS','JUNGLE CRISPS','CORNY ACORNS','HONEY HOOTS','BERRY BEARS']
    bg=['#2c3e8f','#1f8a8a','#f2b632','#5fb7e5','#2a6fb8','#eef3f7','#3f9b4a','#c96a2a','#e8a13a','#b5386d']; w,h=340,512; s,c=new(w,h,bg[i]); r=random.Random(i)
    g=C.LinearGradient(0,0,0,h); g.add_color_stop_rgba(0,1,1,1,.16); g.add_color_stop_rgba(1,0,0,0,.20); c.set_source(g); c.paint()
    dark=i!=5; ink='#ffffff' if dark else '#2b5f9a'
    if i==0:
        for k in range(26): star(c,r.uniform(0,w),r.uniform(0,h*.62),r.uniform(3,8),'#ffe9a8')
        circ(c,w*.5,h*.47,86,'#fff1c4'); circ(c,w*.5+34,h*.47-14,80,bg[i]); 
        for k in range(7): a=k*.9; c.set_line_width(13); rgb(c,['#ffd35c','#ff9a56','#ff6f7d'][k%3]); c.arc(w*.5+74*math.cos(a),h*.50+66*math.sin(a),17,0,7); c.stroke()
    if i==1:
        for k in range(5): oval(c,w*(.1+.2*k),h*.66+8*math.sin(k*2),70,26,'#58c4c0')
        for k,(x,y) in enumerate(((.30,.52),(.70,.50),(.5,.60))): rgb(c,'#e7b878'); c.move_to(w*x-46,h*y); c.line_to(w*x+46,h*y); c.line_to(w*x+30,h*y+26); c.line_to(w*x-30,h*y+26); c.close_path(); c.fill(); rgb(c,'#fff4dd'); c.move_to(w*x,h*y-58); c.line_to(w*x+34,h*y-6); c.line_to(w*x,h*y-6); c.fill()
    if i==2:
        for k in range(3): x,y=w*(.28+.24*k),h*(.44+.09*(k%2)); oval(c,x-10,y-22,20,13,'#ffffff',-.5,.85); oval(c,x+12,y-22,20,13,'#ffffff',.5,.85); oval(c,x,y,30,21,'#2a2320'); oval(c,x-6,y,6,20,'#ffd84a'); oval(c,x+8,y,6,19,'#ffd84a')
    if i==3:
        for k in range(9): oval(c,r.uniform(40,w-40),h*r.uniform(.38,.62),r.uniform(18,34),r.uniform(14,26),['#ffffff','#d9f0fb','#ffb3d0'][k%3])
    if i==4: oval(c,w*.46,h*.52,104,62,'#e9f4fb'); oval(c,w*.46,h*.56,98,46,'#ffffff'); rgb(c,'#e9f4fb'); c.move_to(w*.74,h*.52); c.curve_to(w*.86,h*.42,w*.95,h*.40,w*.92,h*.36); c.curve_to(w*.84,h*.36,w*.78,h*.42,w*.70,h*.47); c.fill(); face(c,w*.36,h*.53,52)
    if i==5:
        for x,y,q in ((.32,.52,44),(.48,.47,56),(.66,.52,46),(.5,.57,58)): circ(c,w*x,h*y,q,'#9fd0ee')
        face(c,w*.5,h*.53,56)
    if i==6:
        for k in range(8): c.save(); c.translate(w*r.uniform(.05,.95),h*r.uniform(.36,.66)); c.rotate(r.uniform(-1,1)); oval(c,0,0,60,16,['#2c7a38','#74c365','#a6d96b'][k%3]); c.restore()
        circ(c,w*.5,h*.52,58,'#e8873a'); 
        for a in (-.9,-.45,0,.45,.9): rgb(c,'#5a2c12'); c.set_line_width(9); c.move_to(w*.5+44*math.sin(a),h*.52-54*math.cos(a)); c.line_to(w*.5+26*math.sin(a),h*.52-34*math.cos(a)); c.stroke()
        face(c,w*.5,h*.53,54)
    if i==7:
        for k in range(6): x,y=w*(.2+.12*k),h*(.45+.07*(k%3)); oval(c,x,y,20,27,'#f0c27a'); oval(c,x,y-18,24,13,'#7a4320')
    if i==8: circ(c,w*.5,h*.51,80,'#8a5a30'); [ (circ(c,w*.5+s_*32,h*.48,32,'#fff3d8'),circ(c,w*.5+s_*32,h*.48,14,'#2a1b10')) for s_ in (-1,1)]; rgb(c,'#ffb02e'); c.move_to(w*.5-12,h*.52); c.line_to(w*.5+12,h*.52); c.line_to(w*.5,h*.56); c.fill()
    if i==9: circ(c,w*.5,h*.52,76,'#8a4a6a'); [circ(c,w*.5+s_*56,h*.41,26,'#8a4a6a') for s_ in (-1,1)]; oval(c,w*.5,h*.56,36,27,'#e8b9cd'); face(c,w*.5,h*.51,64); [circ(c,w*x,h*y,15,'#5b2a86') for x,y in ((.16,.62),(.86,.60),(.80,.40),(.18,.42))]
    a,b=names[i].split(); words(c,a,w/2,h*.13,86,ink,line='#17233f' if dark else '#ffffff',wide=w*.88); words(c,b,w/2,h*.27,78,'#ffe27a' if dark else '#e8573a',line='#17233f' if dark else '#ffffff',wide=w*.86)
    bowl(c,w*.5,h*.82,112,'#ffffff' if i!=5 else '#e8573a'); 
    for k in range(24): a=r.uniform(0,6.28); q=r.uniform(0,1)**.5; x,y=w*.5+96*q*math.cos(a),h*.82+26*q*math.sin(a); circ(c,x,y-3,9,['#e0a254','#c98238','#f2c27a'][k%3])
    return out(s)
def flat(i):   # 512 x 340: crackers, cookies, tea
    names=['CRACKLE SQUARES','GINGER SHOES','TEA & CO','SEA SALT SNAPS','LEMON MOONS','FIG LETTERS','TOAST THINS','COCOA BRICKS']; bg=['#d9482f','#8c5a34','#2f5d50','#2f7fb5','#f4d23c','#7a4a78','#e9dcc0','#5a3422']; w,h=512,340; s,c=new(w,h,bg[i]); r=random.Random(50+i); light=i in (4,6)
    g=C.LinearGradient(0,0,0,h); g.add_color_stop_rgba(0,1,1,1,.14); g.add_color_stop_rgba(1,0,0,0,.16); c.set_source(g); c.paint(); rgb(c,'#fff6e2' if not light else '#ffffff'); rr(c,26,34,w*.54,h-68,26); c.fill()
    words(c,names[i].split(' ')[0],26+w*.27,h*.36,62,bg[i] if not light else '#7a4a1c',wide=w*.46); words(c,' '.join(names[i].split(' ')[1:]),26+w*.27,h*.62,54,'#3a2a20',wide=w*.46)
    for k in range(9):
        x,y=w*.80+r.uniform(-62,62),h*.5+r.uniform(-100,100); c.save(); c.translate(x,y); c.rotate(r.uniform(-.6,.6)); q=['#e7b15e','#d1974a','#f3cd87'][k%3]
        if i in (1,4): circ(c,0,0,38,q); circ(c,8,-6,30,'#f6dfae' if i==4 else '#b9783c')
        else: rgb(c,q); rr(c,-34,-34,68,68,9); c.fill(); [circ(c,a,b,3.4,'#8f5f28') for a in (-16,0,16) for b in (-16,0,16)]
        c.restore()
    return out(s)
def can(i):    # 512 x 256: wraps once around
    names=['TOMATO','BEANS','CORN','PEAS','PEACHES','SOUP','CHICKPEAS','PUMPKIN']; bg=['#c8342b','#7c3f22','#f0b429','#4e9a47','#f59b52','#d14b3a','#d9b880','#d9752a']; w,h=512,256; s,c=new(w,h,bg[i]); rgb(c,'#fbf3df'); c.rectangle(0,h*.22,w,h*.56); c.fill()
    for x in (0,w/2,w): words(c,names[i],x,h*.42,44,bg[i],wide=w*.34); [circ(c,x+(k-2)*24,h*.64,10,bg[i]) for k in range(5)]
    for y in (.18,.82): rgb(c,'#ffffff',.5); c.rectangle(0,h*y-2,w,4); c.fill()
    return out(s)
def carton(i): # 256 x 512
    bg=['#f7f7f2','#f3e3ef','#fbe9c9']; cc=['#2f7fc0','#c9528e','#d99a2b']; n=['MILK','OAT','JUICE']; w,h=256,512; s,c=new(w,h,bg[i]); rgb(c,cc[i]); c.move_to(0,h*.62); c.curve_to(w*.3,h*.54,w*.6,h*.70,w,h*.60); c.line_to(w,h); c.line_to(0,h); c.fill(); words(c,n[i],w/2,h*.36,70,cc[i],wide=w*.84)
    if i==0: oval(c,w*.5,h*.78,56,42,'#ffffff'); [oval(c,w*.5+a*44,h*.72,16,10,'#ffffff',a*.5) for a in (-1,1)]; face(c,w*.5,h*.76,50); oval(c,w*.5,h*.82,34,17,'#f2b6c4')
    if i==1: [oval(c,w*(.3+.1*k),h*(.78+.03*(k%2)),9,24,'#ffffff',.4*(k-2)) for k in range(5)]
    if i==2: circ(c,w*.5,h*.79,46,'#f9a13a'); circ(c,w*.5,h*.79,38,'#ffd08a'); [ (rgb(c,'#f9a13a'),c.set_line_width(4),c.move_to(w*.5,h*.79),c.line_to(w*.5+38*math.cos(a*.785),h*.79+38*math.sin(a*.785)),c.stroke()) for a in range(8)]
    return out(s)
# ---- one sheet of labels: 8 x 8 cells of 512
def sheet():
    S=Image.new('RGB',(4096,4096),(200,200,200)); put=lambda im,cx,cy: S.paste(im,(cx*512,cy*512))
    for i in range(10): put(cereal(i),i%8,i//8)
    for i in range(8): put(flat(i),i,2)
    for i in range(8): put(can(i),i,3)
    for i in range(3): put(carton(i),i,4)
    grain(S,3).save(A+'goods.png'); return S
# ---- hanging signs, painted by hand
def sign(name):
    w=h=768; s,c=new(w,h,'#e8d3ac'); r=random.Random(len(name)*7)
    for k in range(60): rgb(c,'#c9a873',.12); c.set_line_width(r.uniform(1,5)); y=r.uniform(0,h); c.move_to(0,y); c.curve_to(w*.3,y+r.uniform(-20,20),w*.7,y+r.uniform(-20,20),w,y+r.uniform(-14,14)); c.stroke()
    circ(c,w/2,h/2,w*.44,'#2f6b58'); circ(c,w/2,h/2,w*.41,'#fdf4df'); X,Y=w/2,h/2
    if name=='bread':
        oval(c,X,Y+16,230,132,'#c67f38'); oval(c,X,Y,226,126,'#dd9c50'); 
        for k in (-1,0,1): rgb(c,'#f7dcae'); c.set_line_width(26); c.set_line_cap(C.LINE_CAP_ROUND); c.move_to(X+k*110-34,Y+52); c.curve_to(X+k*110-10,Y,X+k*110+10,Y-20,X+k*110+40,Y-66); c.stroke()
    if name=='carrot':
        c.save(); c.translate(X,Y+10); c.rotate(.55); rgb(c,'#ee7d2b'); c.move_to(-74,-120); c.curve_to(-40,-170,40,-170,74,-120); c.curve_to(64,40,20,170,0,214); c.curve_to(-20,170,-64,40,-74,-120); c.fill(); 
        for y,a,b in ((-70,-58,-10),(-10,4,48),(50,-34,2),(100,2,26)): rgb(c,'#c65f18'); c.set_line_width(9); c.move_to(a,y); c.line_to(b,y+5); c.stroke()
        for a in (-.55,-.15,.25,.6): oval(c,math.sin(a)*62,-196-20*math.cos(a),20,62,'#4f9a43',a)
        c.restore(); face(c,X+6,Y-34,74)
    if name=='fish':
        rgb(c,'#3f86b8'); c.move_to(X-220,Y); c.curve_to(X-120,Y-140,X+70,Y-130,X+130,Y-6); c.line_to(X+226,Y-96); c.curve_to(X+196,Y-20,X+196,Y+20,X+226,Y+96); c.line_to(X+130,Y+6); c.curve_to(X+70,Y+130,X-120,Y+140,X-220,Y); c.fill(); circ(c,X-134,Y-26,20,'#ffffff'); circ(c,X-138,Y-26,10,'#152536')
        for k in range(3): rgb(c,'#bfe0f2'); c.set_line_width(12); c.arc(X-40+k*58,Y,44,-1,1); c.stroke()
    if name=='milk': rgb(c,'#f7fbff'); c.move_to(X-86,Y-120); c.line_to(X+86,Y-120); c.line_to(X+110,Y+190); c.line_to(X-110,Y+190); c.close_path(); c.fill_preserve(); rgb(c,'#6fa8cf'); c.set_line_width(14); c.stroke(); rgb(c,'#d3e8f6'); c.rectangle(X-98,Y+10,196,170); c.fill(); rgb(c,'#6fa8cf'); c.rectangle(X-60,Y-196,120,70); c.fill()
    if name=='apple': circ(c,X-62,Y+20,118,'#cf3a34'); circ(c,X+62,Y+20,118,'#d8443c'); rgb(c,'#cf3a34'); c.rectangle(X-60,Y-60,120,196); c.fill(); rgb(c,'#5b3820'); c.set_line_width(18); c.move_to(X,Y-76); c.curve_to(X+4,Y-130,X+20,Y-150,X+36,Y-170); c.stroke(); oval(c,X+86,Y-140,64,28,'#5aa24d',-.5); oval(c,X-96,Y-30,20,40,'#f3a29b',.5)
    if name=='cereal': bowl(c,X,Y+20,210,'#2f7fb5'); r2=random.Random(4); [circ(c,X+180*(q:=r2.random()**.5)*math.cos(a:=r2.uniform(0,6.28)),Y+12+48*q*math.sin(a),19,['#e0a254','#c98238','#f2c27a'][k%3]) for k in range(34)]
    grain(out(s),4).save(A+f'sign_{name}.png')
if __name__=='__main__':
    sheet(); [sign(n) for n in ('bread','carrot','fish','milk','apple','cereal')]
    import glob; f=sorted(glob.glob(A+'sign_*.png')); S=Image.open(A+'goods.png').resize((1536,1536)); P=Image.new('RGB',(1536+512,1536)); P.paste(S,(0,0)); [P.paste(Image.open(q).resize((250,250)),(1536+(i%2)*256,(i//2)*256)) for i,q in enumerate(f)]; P.save('/tmp/art.jpg',quality=88)
