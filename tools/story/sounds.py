# Every sound that isn't a voice, made from arithmetic. Nothing sampled, nothing borrowed.
import numpy as np, os, sys, soundfile as sf
from scipy.signal import butter, sosfilt, fftconvolve, sosfiltfilt
SR=32000; O='/home/claude/story/work/snd/'; os.makedirs(O,exist_ok=True); rng=np.random.default_rng(2026)
def T(s): return np.arange(int(s*SR))/SR
def lp(x,f,o=2): return sosfilt(butter(o,min(f,SR*.49),'low',fs=SR,output='sos'),x,axis=0)
def hp(x,f,o=2): return sosfilt(butter(o,f,'high',fs=SR,output='sos'),x,axis=0)
def bp(x,a,b,o=2): return sosfilt(butter(o,(a,min(b,SR*.49)),'band',fs=SR,output='sos'),x,axis=0)
def noise(s): return rng.normal(size=int(s*SR))
def env(n,a,r,p=1.0): t=np.arange(n)/SR; d=n/SR; e=np.minimum(1,t/max(a,1e-4)); return e*np.clip((d-t)/max(r,1e-4),0,1)**p
def put(buf,x,at,g=1.0,pan=0.0):
    i=int(at*SR); 
    if buf.ndim==1: n=min(len(x),len(buf)-i); buf[i:i+n]+=x[:n]*g if n>0 else 0; return
    if x.ndim==1: x=np.stack([x*np.cos((pan+1)*np.pi/4),x*np.sin((pan+1)*np.pi/4)],1)*1.2
    n=min(len(x),len(buf)-i)
    if n>0: buf[i:i+n]+=x[:n]*g
def hall(x,rt=2.0,wet=.25,pre=.018,dark=5200,seed=5):
    r=np.random.default_rng(seed); n=int(rt*1.2*SR); t=np.arange(n)/SR; ir=r.normal(size=(n,2))*np.exp(-6.9*t/rt)[:,None]; ir=lp(hp(ir,180),dark); ir=np.concatenate([np.zeros((int(pre*SR),2)),ir]); ir/=np.sqrt((ir**2).sum(0)).max()
    st=np.stack([x,x],1) if x.ndim==1 else x; w=np.stack([fftconvolve(st[:,k],ir[:,k]) for k in (0,1)],1); out=np.zeros_like(w); out[:len(st)]+=st; return out+w*wet
def save(name,x,peak=.8,fade=.004,tail=.02):
    x=np.asarray(x,float); f=int(fade*SR); e=int(tail*SR); r=np.linspace(0,1,f); q=np.linspace(1,0,e)
    if x.ndim==2: r=r[:,None]; q=q[:,None]
    if f: x[:f]*=r
    if e: x[-e:]*=q
    x=x/max(1e-9,np.abs(x).max())*peak; sf.write(O+name+'.wav',x,SR,subtype='PCM_16'); print(f'{name:16s}{len(x)/SR:6.2f}s {"stereo" if x.ndim==2 else "mono"}',flush=True)
def loop(x,cross=.5):
    n=int(cross*SR); a=x[:n]; b=x[-n:]; w=np.linspace(0,1,n); w=w[:,None] if x.ndim==2 else w; y=x[:-n].copy(); y[:n]=a*np.sqrt(w)+b*np.sqrt(1-w); return y
hz=lambda m:440*2**((m-69)/12)
N=dict(zip('C C# D D# E F F# G G# A A# B'.split(),range(12)))
def M(n): return N[n[:-1]]+12*(int(n[-1])+1)
# --- instruments
def pluck(m,s,vel=1.0,bright=.5):
    f=hz(m); n=int(s*SR); p=SR/f-.5; L=int(p); fr=p-L; ex=rng.uniform(-1,1,L+2); ex=np.convolve(ex,[.25,.5,.25],'same') if bright<.7 else ex; pos=int(L*.17)+1; ex=ex-np.roll(ex,pos)*.8; buf=np.zeros(n+L+4); buf[:L+2]=ex*(.6+.4*bright); dec=.9965-.0025*(f/800)
    # string loop, a block at a time
    y=buf; k=L+2
    while k<n:
        e=min(k+L-1,n); i=np.arange(k,e); a=y[i-L]*(1-fr)+y[i-L-1]*fr; b=y[i-L-1]*(1-fr)+y[i-L-2]*fr if k-L-2>=0 else a; y[i]=dec*(.5+.5*bright*.9)*a+dec*(.5-.5*bright*.9)*b; k=e
    y=y[:n]; y=y+.35*bp(y,90,220)+.18*bp(y,350,520); return y*vel*env(n,.001,.08)
def piano(m,s,vel=.7):
    f=hz(m); t=T(s); y=np.zeros_like(t); B=.0004
    for k in range(1,13):
        fk=f*k*np.sqrt(1+B*k*k)
        if fk>SR*.45: break
        a=(1/k**1.25)*np.exp(-(k-1)*(1.15-vel*.75)*.55); d=(2.6/(1+.018*(m-40)))/(1+.35*(k-1)); y+=a*np.sin(2*np.pi*fk*t+k)*(.72*np.exp(-t/d*1.6)+.28*np.exp(-t/d*.45))
    th=lp(noise(.03),900)*np.exp(-T(.03)*160); y[:len(th)]+=th*.10; return y*vel*env(len(t),.004,.12)
def bell(m,s,vel=.6,kind='celesta'):
    f=hz(m); t=T(s); P={'celesta':((1,1,1.0),(4.0,.28,.42),(10.2,.07,.10)),'box':((1,1,1.1),(2.76,.32,.5),(5.4,.18,.24),(8.9,.08,.12)),'glock':((1,1,1.5),(2.76,.5,.9),(5.4,.28,.45),(8.93,.12,.2))}[kind]; y=sum(a*np.sin(2*np.pi*f*r*t)*np.exp(-t/(d*1.1)) for r,a,d in P if f*r<SR*.47); return y*vel*env(len(t),.0015,.05)
def marimba(m,s=.9,vel=.7):
    f=hz(m); t=T(s); y=np.sin(2*np.pi*f*t)*np.exp(-t/.28)+.35*np.sin(2*np.pi*f*3.93*t)*np.exp(-t/.06)+.10*np.sin(2*np.pi*f*9.2*t)*np.exp(-t/.02); k=lp(noise(.02),1800)*np.exp(-T(.02)*260); y[:len(k)]+=k*.25; return y*vel*env(len(t),.001,.05)
def strings(m,s,vel=.5,att=.5,rel=.8,cut=2600,voices=5):
    f=hz(m); n=int((s+rel)*SR); t=np.arange(n)/SR; out=np.zeros((n,2))
    for v in range(voices):
        det=2**((v-(voices-1)/2)*.055/12+rng.uniform(-.01,.01)); vib=1+.0028*np.sin(2*np.pi*(4.9+.3*v)*t+v)*np.clip(t*1.4-.3,0,1); ph=2*np.pi*np.cumsum(f*det*vib)/SR+rng.uniform(0,6.28); y=np.zeros(n)
        for k in range(1,int(min(18,SR*.42/f))): y+=np.sin(ph*k)/k*np.exp(-f*k/cut)
        pan=(v/(voices-1)-.5)*1.3; out+=np.stack([y*np.cos((pan+1)*np.pi/4),y*np.sin((pan+1)*np.pi/4)],1)
    e=np.minimum(1,t/att)**1.3*np.clip((s+rel-t)/rel,0,1)**1.4; return out*e[:,None]*vel/voices*1.7
def brass(m,s,vel=.6,att=.09):
    f=hz(m); n=int((s+.25)*SR); t=np.arange(n)/SR; e=np.minimum(1,t/att)*np.clip((s+.25-t)/.25,0,1); y=np.zeros(n); ph=2*np.pi*f*(t+.0008*np.sin(2*np.pi*5*t)*np.clip(t-.3,0,1)/5)
    for k in range(1,14): 
        if f*k<SR*.45: y+=np.sin(ph*k)/k**.8*np.clip(e*2.4*vel-.10*k+.25,0,1)
    return y*e*vel*.5
def cello(m,s,vel=.6): return strings(m,s,vel,.22,.5,1500,3).mean(1)*1.3
def pad(ms,s,vel=.3,att=1.4,rel=1.8,cut=1300):
    return sum(np.pad(q:=strings(m,s,vel,att,rel,cut,5),((0,0),(0,0))) for m in ms)
def bassnote(m,s,vel=.6): t=T(s); f=hz(m); return (np.sin(2*np.pi*f*t)+.35*np.sin(4*np.pi*f*t)*np.exp(-t*3)+.12*np.sin(6*np.pi*f*t)*np.exp(-t*6))*env(len(t),.012,.12)*vel
def thud(f0=95,f1=38,s=.5,vel=1): t=T(s); f=f1+(f0-f1)*np.exp(-t*18); return np.sin(2*np.pi*np.cumsum(f)/SR)*np.exp(-t*7)*vel
want=sys.argv[1:]
def on(n): return not want or any(n.startswith(w) for w in want)
# --- places
if on('amb'):
    s=12.5; x=lp(noise(s),140)*.8+bp(noise(s),200,600)*.05; t=T(s); x+=.02*np.sin(2*np.pi*119.8*t)*(1+.2*np.sin(2*np.pi*.3*t)); save('amb_room',loop(x),.10,0,0)
    s=18.5; t=T(s); L=np.zeros((len(t),2)); w=lp(noise(s),420)*(1+.5*np.sin(2*np.pi*.11*t)); put(L,w,0,.05)
    for c in range(9):                                        # crickets, each with its own habit
        f=rng.uniform(3900,5100); rate=rng.uniform(.8,1.7); pan=rng.uniform(-.95,.95); g=rng.uniform(.10,.55)**1.6; k=rng.uniform(0,1)
        while k<s-1:
            for p in range(int(rng.integers(3,6))): q=T(.036); put(L,np.sin(2*np.pi*f*q)*np.sin(np.pi*q/.036)**2,k+p*.055,g*.35,pan)
            k+=1/rate*rng.uniform(.9,1.15)
    tr=np.sin(2*np.pi*4320*t)*(.5+.5*np.sin(2*np.pi*47*t))*(.6+.4*np.sin(2*np.pi*.17*t+1)); put(L,tr,0,.035,.5)
    for c in range(5):                                        # frogs across the water
        k=rng.uniform(0,3); f=rng.uniform(170,330); pan=rng.uniform(-.8,.8)
        while k<s-1: q=T(.16); y=np.sin(2*np.pi*f*q*(1+.25*q))*(.5+.5*np.sign(np.sin(2*np.pi*62*q)))*np.sin(np.pi*q/.16); put(L,lp(y,1400),k,.10,pan); k+=rng.uniform(1.6,4.5)
    save('amb_night',loop(hall(L,1.4,.18)[:len(L)]),.22,0,0)
    s=9; t=T(s); x=np.zeros((len(t),2))
    for ch in(0,1): n=noise(s); x[:,ch]=bp(n,160,900)*(.6+.4*np.sin(2*np.pi*.23*t+ch))+bp(noise(s),900,3800)*.22*(.5+.5*np.sin(2*np.pi*.37*t+ch*2))
    save('wind',loop(x),.5,0,0)
# --- the call
if on('sig'):
    s=9; t=T(s); x=np.zeros(len(t)); wob=1+.006*np.sin(2*np.pi*.9*t)+.004*np.sin(2*np.pi*2.7*t); notes=[(0,'G3'),(1.5,'E3'),(3.0,'A3'),(5.2,'G3')]
    f=np.zeros(len(t))
    for a,n in notes: f[t>=a]=hz(M(n))
    f=lp(np.concatenate([np.full(SR,f[0]),f]),2.2,1)[SR:]; ph=2*np.pi*np.cumsum(f*wob)/SR
    v=sum(a*np.sin(ph*k) for k,a in ((1,1),(2,.5),(3,.28),(4,.12),(6,.05))); v=bp(v,180,1500)*(.7+.3*np.sin(2*np.pi*3.1*t)); st=bp(noise(s),900,6500)*(.35+.65*(lp(rng.random(len(t)),9)>.5))*.35; crack=(rng.random(len(t))>.9993)*rng.normal(size=len(t))*6; x=v*.9+st+hp(crack,1200); save('signal',hall(x*env(len(t),.05,.5),2.4,.35),.62)
    s=14; t=T(s); f=hz(M('G2'))*.994; x=sum(a*np.sin(2*np.pi*f*k*t+k) for k,a in ((1,1),(2,.42),(3,.20),(5,.05))); x=np.stack([x,sum(a*np.sin(2*np.pi*f*k*1.0006*t+k*1.3) for k,a in ((1,1),(2,.42),(3,.20),(5,.05)))],1); save('longnote',x*env(len(t),2.2,3.0)[:,None],.55)
    t=T(.9); x=bp(noise(.9),700,7000)*np.exp(-t*2.2)*(.4+.6*(np.sin(2*np.pi*17*t)>0)); save('glitch',x+.3*np.sign(np.sin(2*np.pi*90*t))*np.exp(-t*4),.42)
    t=T(.5); save('screenoff',np.sin(2*np.pi*np.cumsum(900*np.exp(-t*14)+60)/SR)*np.exp(-t*9)+.2*thud(120,50,.5),.45)
# --- the arrival
if on('arr'):
    s=3.0; t=T(s); f=1500*np.exp(-((t-1.4)/.9)**2)+260; x=np.zeros((len(t),2)); y=noise(s); band=np.zeros(len(t)); 
    for k,(a,b) in enumerate(((200,700),(700,1800),(1800,5200))): band+=bp(y,a,b)*np.exp(-((t-1.55+.12*k)/(.55-.1*k))**2)*(1-.2*k)
    ton=np.sin(2*np.pi*np.cumsum(np.interp(t,(0,1.5,3),(980,620,210)))/SR)*np.exp(-((t-1.5)/.5)**2)*.35; pan=np.interp(t,(0,3),(-.9,.8)); z=band+ton; x=np.stack([z*np.cos((pan+1)*np.pi/4),z*np.sin((pan+1)*np.pi/4)],1); save('streak',hall(x,2.2,.3),.7)
    s=2.6; t=T(s); x=np.zeros(len(t)); put(x,thud(120,31,1.8,1.6),0); put(x,lp(noise(.5),420)*np.exp(-T(.5)*7),0,1.0); put(x,bp(noise(1.6),90,300)*np.exp(-T(1.6)*2.6)*(.5+.5*np.sin(2*np.pi*27*T(1.6))),.05,.6)
    for k in range(26): put(x,bp(noise(.05),1800,7000)*np.exp(-T(.05)*90),.06+abs(rng.normal(0,.42)),rng.uniform(.03,.16))
    save('whump',hall(x,1.5,.22),.95)
    t=T(1.5); save('hiss',bp(noise(1.5),1500,11000)*np.minimum(1,t*40)*np.exp(-t*2.6)+.4*thud(160,60,1.5)*np.exp(-t*6),.55)
    s=8.4; t=T(s); br=(.5-.5*np.cos(2*np.pi*t/4.2))**1.4; x=sum(np.sin(2*np.pi*hz(M(n))*t+i)*a for i,(n,a) in enumerate((('G2',.8),('D3',.55),('G3',.5),('E4',.16),('B3',.2)))); x=np.stack([x,sum(np.sin(2*np.pi*hz(M(n))*1.0011*t+i*2)*a for i,(n,a) in enumerate((('G2',.8),('D3',.55),('G3',.5),('E4',.16),('B3',.2))))],1)*(.25+.75*br)[:,None]; x+=np.stack([bp(noise(s),300,1100)]*2,1)*.10*br[:,None]; save('podbreath',x,.5,0,0)
    t=T(3.4); x=np.zeros((len(t),2)); [put(x,bell(M(n),2.2,.5,'celesta'),a,1,p) for n,a,p in (('G4',0,-.3),('E4',.45,.2),('A4',.9,0),('B4',1.35,.4),('D5',1.6,-.2))]; put(x,strings(M('G3'),2.2,.4,.6,1.0),0); save('podsing',hall(x,2.4,.4),.6)
    t=T(2.4); x=bp(noise(2.4),200,1600)*np.exp(-((t-.5)/.35)**2)*.35+sum(np.sin(2*np.pi*f*t*(1+.12*np.minimum(t,1)))*np.exp(-t*1.6)*.3 for f in(196,294,392)); [put(x,thud(300,120,.12,.5),a) for a in (.15,.34,.52,.70,.88)]; save('unfold',hall(x,2.0,.35),.6)
    t=T(1.3); save('fence',lp(noise(1.3),900)*np.exp(-t*8)*.8+thud(140,60,1.3)*.9+sum(bp(noise(1.3),300,2200)*np.exp(-np.maximum(0,t-a)*40)*(t>a)*.35 for a in (.05,.13,.22)),.7); t=T(1.6); cr=np.zeros(len(t)); [put(cr,bp(noise(.03),500,2600)*np.exp(-T(.03)*130),a,rng.uniform(.3,1)) for a in np.cumsum(rng.uniform(.02,.09,22))]; save('creak',cr+.25*np.sin(2*np.pi*np.cumsum(150+40*np.sin(2*np.pi*1.3*t))/SR)*np.sin(np.pi*t/1.6),.35)
# --- suits: each one arrives in its owner's instrument
def ticks(x,times,f=240,g=.5):
    for a in times: put(x,thud(f*rng.uniform(.8,1.25),f*.45,.09,1)+np.pad(bp(noise(.02),900,5200)*np.exp(-T(.02)*220)*.5,(0,int(.07*SR)+1))[:int(.09*SR)],a,g*rng.uniform(.6,1))
if on('suit'):
    def rise(s): t=T(s); return bp(noise(s),300,5200)*(t/s)**2*np.exp(-((t-s)/.35)**2*0)*.18
    L=int(4.6*SR); x=np.zeros((L,2)); [put(x,brass(M(n),d,.8),a,.8,p) for n,d,a,p in (('G2',1.6,.2,-.2),('D3',1.5,.35,.2),('G3',1.3,.9,-.1),('A#3',.0001,.9,0),('B3',2.0,1.55,.15),('D4',1.9,1.6,-.2))]; k=np.zeros(L); ticks(k,np.cumsum(np.linspace(.17,.055,26)),150,1.0); put(x,k,.15,.9); put(x,thud(90,34,1.2,1.2),2.75,.9); put(x,rise(2.6),0); save('suit_paul',hall(x,1.9,.28),.85)
    x=np.zeros((L,2)); [put(x,np.stack([cello(M(n),d,.8)]*2,1),a,1) for n,d,a in (('G2',2.8,0),('D3',2.7,.2),('B3',2.4,.7),('F#4',2.0,1.2))]; [put(x,bell(M(n),1.8,.35,'celesta'),a,1,p) for n,a,p in (('B4',.9,-.5),('D5',1.15,.5),('F#5',1.4,-.2),('A5',1.65,.3),('D6',1.9,0))]; put(x,rise(1.8),0); save('suit_maria',hall(x,2.6,.42),.75)
    x=np.zeros((L,2)); [put(x,pluck(M(n),1.4,.9,.75),a,1,p) for a,(n,p) in zip(np.cumsum([.05]+[.115]*13),(('E3',-.5),('B3',.5),('E4',-.3),('F#4',.3),('G4',-.4),('B4',.4),('E5',0),('D5',.3),('B4',-.3),('G4',.2),('A4',0),('B4',-.2),('E5',.2),('G5',0)))]; k=np.zeros(L); ticks(k,.1+np.cumsum(np.linspace(.10,.05,28)),900,.35); put(x,k,.0,1); save('suit_luke',hall(x,1.5,.25),.75)
    x=np.zeros((L,2)); [put(x,marimba(M(n),.9,.8),a,1,p) for a,(n,p) in zip((.0,.16,.32,.48,.72,.88,1.04,1.28,1.44,1.6,1.9),(('G4',-.4),('B4',.4),('D5',-.2),('G5',.2),('E5',-.3),('G5',.3),('B5',0),('D6',-.2),('B5',.2),('D6',0),('G6',0)))]
    for a in np.cumsum(rng.uniform(.05,.16,20)): q=T(.09); put(x,np.sin(2*np.pi*np.cumsum(np.linspace(rng.uniform(300,600),rng.uniform(800,1500),len(q)))/SR)*np.sin(np.pi*q/.09),a,.16,rng.uniform(-.7,.7))
    save('suit_luna',hall(x,1.3,.22),.75)
    x=np.zeros((L,2)); [put(x,bell(M(n),2.0,.55,'celesta'),a,1,p) for a,(n,p) in zip((0,.2,.4,.6,.9,1.1,1.3,1.7),(('A4',-.4),('E5',.4),('B5',-.2),('C#6',.2),('E6',-.4),('A5',.3),('B5',0),('E6',0)))]; put(x,pad([M('A3'),M('E4')],2.2,.25,.8,1.2),0); save('suit_lyla',hall(x,2.2,.38),.7)
    t=T(.35); save('visor',thud(900,300,.35,.6)*np.exp(-t*20)+bp(noise(.35),2500,9000)*np.exp(-t*60)*.6+.3*np.sin(2*np.pi*np.cumsum(np.linspace(700,1500,len(t)))/SR)*np.exp(-t*10),.55)
    save('ding',hall(bell(M('E6'),2.2,.8,'glock')+np.pad(bell(M('B6'),2.0,.35,'glock'),(int(.07*SR),int(.2*SR)))[:int(2.2*SR)],1.6,.25),.55)
    t=T(2.2); x=sum(np.sin(2*np.pi*hz(M(n))*t+i)*a for i,(n,a) in enumerate((('D4',.6),('A4',.5),('F#5',.25),('D5',.4))))*np.minimum(1,t*5)*np.exp(-t*1.3)+bp(noise(2.2),600,2500)*np.minimum(1,t*6)*np.exp(-t*3)*.12; save('shield',hall(x,2.0,.4),.6)
    t=T(.32); save('thwip',bp(noise(.32),1200,9000)*np.exp(-((t-.05)/.045)**2)+.4*np.sin(2*np.pi*np.cumsum(np.interp(t,(0,.08,.32),(400,2600,900)))/SR)*np.exp(-t*12),.5)
    s=1.1; t=T(s); x=np.sign(np.sin(2*np.pi*np.cumsum(np.interp(t,(0,.2,.8,1.1),(90,260,240,110)))/SR))*.15*np.sin(np.pi*t/s)+0; x=bp(x,250,3800); k=np.zeros(len(t)); ticks(k,(0,.12,.25,.33,.62,.74,.9),1300,.6); save('limbs',x+k*.8,.45)
# --- small things
if on('small'):
    for i in range(4): t=T(.16); f=rng.uniform(620,980); save(f'block{i}',(np.sin(2*np.pi*f*t)*np.exp(-t*55)+.6*np.sin(2*np.pi*f*2.63*t)*np.exp(-t*80)+bp(noise(.16),900,5000)*np.exp(-t*120)*.5),.5)
    x=np.zeros(int(1.5*SR))
    for a in np.concatenate([[0,.05,.09],np.sort(np.abs(rng.normal(.22,.2,22)))]): t=T(.12); f=rng.uniform(480,1050); put(x,(np.sin(2*np.pi*f*t)*np.exp(-t*60)+bp(noise(.12),900,5000)*np.exp(-t*120)*.5),a,rng.uniform(.3,1))
    save('tower',hall(x,.6,.12),.75)
    for i in range(4): t=T(.17); save(f'tile{i}',lp(noise(.17),rng.uniform(700,1100))*np.exp(-t*55)+thud(170,80,.17,.8)*np.exp(-t*20),.20)
    for i in range(4): t=T(.24); save(f'grass{i}',bp(noise(.24),500,rng.uniform(3200,5200))*np.exp(-((t-.05)/.045)**2)*.8+bp(noise(.24),200,900)*np.exp(-t*24)*.5,.20)
    for i in range(3):
        s=.75; t=T(s); x=bp(noise(s),500,7000)*np.exp(-t*8)*.8+lp(noise(s),400)*np.exp(-t*18)*.9
        for a in np.abs(rng.normal(.12,.12,14)): q=T(.05); put(x,np.sin(2*np.pi*np.cumsum(np.linspace(rng.uniform(500,900),rng.uniform(1200,2200),len(q)))/SR)*np.sin(np.pi*q/.05),a,.25)
        save(f'splash{i}',hall(x,.8,.12),.6)
        s=.6; t=T(s); f=np.interp(t,(0,.12,.3,.6),(120,420,180,90))*rng.uniform(.85,1.2); y=np.sin(2*np.pi*np.cumsum(f)/SR+3*np.sin(2*np.pi*34*t))*np.exp(-t*6)+bp(noise(s),300,2200)*np.exp(-t*9)*.5*(.5+.5*np.sin(2*np.pi*29*t)); save(f'goo{i}',y,.6)
    s=2.4; t=T(s); y=bp(noise(s),400,3000)*np.sin(np.pi*np.clip(t/s,0,1))**.7*.6+np.sin(2*np.pi*np.cumsum(np.interp(t,(0,1.6,2.4),(260,700,520))*(1+.02*np.sin(2*np.pi*11*t)))/SR)*np.sin(np.pi*t/s)*.22; save('slide',y,.5)
    t=T(.3); save('pop',np.sin(2*np.pi*np.cumsum(np.interp(t,(0,.04,.3),(260,1100,500)))/SR)*np.exp(-t*22),.6)
    s=1.6; t=T(s); save('thruston',lp(noise(s),700)*np.minimum(1,t*30)*np.exp(-t*2.2)+thud(130,42,1.6,1.1),.75)
    s=6.4; t=T(s); save('thrust',loop(lp(noise(s),520)*.9+bp(noise(s),700,2600)*.16+.12*np.sin(2*np.pi*62*t),.4),.4,0,0)
    t=T(.14); save('lampclick',bp(noise(.14),1200,8000)*np.exp(-t*190)+np.pad(bp(noise(.05),900,6000)*np.exp(-T(.05)*160)*.7,(int(.055*SR),len(t)-int(.055*SR)-int(.05*SR))),.45)
    t=T(.5); save('tick',bell(M('A5'),.5,.4,'celesta')*np.exp(-t*5),.30); save('soft',hall(bell(M('D5'),.9,.4,'celesta'),1.0,.2),.30)
    for i,n in enumerate(('G4','E4','A4','B4','D5','E5','G5')): x=bell(M(n)+12,2.6,.6,'celesta')+.6*bell(M(n),2.6,.6,'glock'); save(f'note{i}',hall(x,2.6,.4),.6)
    s=3.6; t=T(s); x=np.zeros((len(t),2)); put(x,bp(noise(s),200,1500)*np.sin(np.pi*t/s)**2,0,.25); [put(x,bell(M(n),2.2,.3,'celesta'),a,1,p) for a,n,p in ((.1,'G5',-.5),(.25,'B5',.5),(.4,'D6',-.3),(.6,'E6',.3),(.85,'G6',0))]; save('mapopen',hall(x,2.4,.4),.55)
    s=5; t=T(s); x=np.zeros(len(t)); 
    for a in np.arange(0,s,.5): put(x,np.sin(2*np.pi*(1000 if a%1==0 else 800)*T(.05))*np.sin(np.pi*T(.05)/.05),a,.0)
    crowd=bp(noise(s),300,2400)*(.5+.5*lp(rng.random(len(t)),3)); save('stream',loop(bp(crowd+lp(noise(s),200)*2,200,3200),.4),.10,0,0)
