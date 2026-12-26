# The score. One tune, G E A, carried from guitar to orchestra to music box.
import sys; sys.argv=[sys.argv[0],'none']+sys.argv[1:]
exec(open('/home/claude/story/tools/sounds.py').read().split('# --- places')[0]); want=sys.argv[2:]
O2=O
def score(beats,bpm): return np.zeros((int((beats*60/bpm+4)*SR),2)),60/bpm
def finish(name,x,rt=2.2,wet=.28,peak=.7,cut=None,wrap=None):
    y=hall(x,rt,wet)
    if wrap: n=int(wrap*SR); z=y[:n].copy(); r=y[n:n*2]; z[:len(r)]+=r; y=z; save(name,y,peak,0,0)
    else: save(name,y[:int(cut*SR)] if cut else y,peak,.004,1.2)
def chordpick(x,b,at,ch,vel=.6,pat=(0,1,2,3,2,1,2,1),step=.5,pan=0,bright=.45):
    for i,k in enumerate(pat): put(x,pluck(M(ch[k%len(ch)]),2.2,vel*(1 if i==0 else .72)*rng.uniform(.9,1.05),bright),(at+i*step)*b+rng.uniform(0,.012),1,pan+.12*np.sin(i))
if not want or 'home' in want:
    # lamplight: fingerpicked guitar, a felt piano, a held breath of strings
    x,b=score(32,76); C=[('G2','D3','G3','B3','D4'),('E2','B2','G3','B3','D4'),('C3','G3','C4','D4','E4'),('D3','A3','D4','F#4','A4')]
    seq=[0,1,2,3,0,1,2,3]
    for i,c in enumerate(seq): chordpick(x,b,i*4,C[c],.52,(0,2,3,4,3,2,4,3)); put(x,strings(M(C[c][2]),4*b,.10,1.2,1.4,1200),i*4*b,1)
    tune=[(0,'G4',1.5),(1.5,'E4',.5),(2,'A4',2),(4,'B4',1),(5,'A4',1),(6,'G4',2),(8,'E4',1.5),(9.5,'G4',.5),(10,'A4',2),(12,'F#4',1),(13,'A4',1),(14,'D4',2),(16,'G4',1.5),(17.5,'E4',.5),(18,'A4',2),(20,'B4',1),(21,'D5',1),(22,'B4',2),(24,'C5',1.5),(25.5,'B4',.5),(26,'A4',1),(27,'G4',1),(28,'A4',1.5),(29.5,'F#4',.5),(30,'G4',2)]
    for a,n,d in tune: put(x,piano(M(n),d*b+1.2,.5),a*b+rng.uniform(0,.015),.62,.15)
    finish('m_home',x,1.8,.22,.55,wrap=32*b)
if not want or 'yard' in want:
    # something breathing in the grass
    x,b=score(32,60)
    for i,(c) in enumerate((('G2','D3','A3'),('E2','B2','F#3'),('C3','G3','D4'),('D3','A3','E4'))): put(x,pad([M(n) for n in c],8*b,.22,2.4,2.8,900),i*8*b,1)
    for a,n,p in ((2,'G5',-.4),(4.5,'E5',.4),(7,'A5',0),(12,'B5',-.3),(14.5,'F#5',.3),(18,'G5',-.4),(20.5,'E5',.4),(23,'D6',.1),(27,'A5',-.2),(29.5,'E6',.3)): put(x,bell(M(n),3.0,.34,'celesta'),a*b,1,p)
    for a in (0,8,16,24): put(x,bassnote(M(('G1','E1','C2','D2')[int(a/8)]),6,.35),a*b,1)
    finish('m_yard',x,3.0,.45,.45,wrap=32*b)
if not want or 'wonder' in want:
    # the dragon in the air: five voices, a chord that doesn't settle
    x,b=score(20,66); put(x,pad([M('C3'),M('G3'),M('D4')],8*b,.28,1.6,2),0,1); put(x,pad([M('D3'),M('A3'),M('E4')],8*b,.30,1.4,2),8*b,1); put(x,pad([M('E3'),M('B3'),M('F#4'),M('A4')],5*b,.30,1.2,3),16*b,1)
    for i in range(32): n=('C4','G4','D5','E5','G5','E5','D5','G4')[i%8] if i<16 else ('D4','A4','E5','F#5','A5','F#5','E5','A4')[i%8]; put(x,pluck(M(n),1.6,.38,.6),i*.5*b,1,.5*np.sin(i))
    for a,n in ((1,'G5'),(2,'E5'),(3,'A5'),(9,'G5'),(10,'E5'),(11,'A5'),(12.5,'B5')): put(x,bell(M(n),2.8,.45,'celesta'),a*b,1,.2)
    put(x,np.stack([cello(M('G2'),6*b,.55)]*2,1),1*b,1); put(x,np.stack([cello(M('A2'),6*b,.55)]*2,1),9*b,1); [put(x,marimba(M(n),1,.5),a*b,1,-.4) for a,n in ((4,'D5'),(4.5,'G5'),(12,'E5'),(12.5,'A5'))]; put(x,brass(M('D3'),3.4*b,.55,.5),16*b,.8); put(x,brass(M('A3'),3.4*b,.5,.6),16*b,.7)
    finish('m_wonder',x,2.8,.36,.6,cut=22*b)
if not want or 'fly' in want:
    # first flight. 96 beats at 104: lift, soar, the moon on the water, and down again
    x,b=score(104,104); P={'G':('G2','D3','G3','B3','D4'),'Em':('E2','B2','E3','G3','B3'),'C':('C3','G3','C4','E4','G4'),'D':('D3','A3','D4','F#4','A4'),'Bm':('B2','F#3','B3','D4','F#4'),'Am':('A2','E3','A3','C4','E4')}
    prog=['G','D','Em','C', 'G','D','C','D', 'Em','C','G','D', 'Em','C','Am','D', 'G','D','Em','C', 'G','D','C','G', 'C','G']
    for i,c in enumerate(prog):
        at=i*4; g=min(1,.45+i*.09) if i<8 else 1 if i<22 else .6; ch=P[c]
        for k in range(8): n=ch[(1,2,3,4,3,2,4,3)[k]]; put(x,piano(M(n)+12,1.3,.42*g),(at+k*.5)*b,.42,.35*np.sin(k*1.3)); 
        for v,n in enumerate(ch[1:]): put(x,strings(M(n)+(12 if v>1 and i>=4 else 0),4*b,.26*g,.35,.7,2400+1400*(i>=8)),at*b,1)
        put(x,bassnote(M(ch[0])-(12 if M(ch[0])>43 else 0),3.6*b,.55*g),at*b,.9)
        if 4<=i<22:
            for k in (0,2): put(x,thud(98,42,.5,1),(at+k)*b,.42*g)
            for k in range(8): q=T(.09); put(x,hp(noise(.09),5200)*np.exp(-q*46),(at+k*.5)*b,.030*g*(1.5 if k%2 else 1),.3)
            for k in (1,3): q=T(.2); put(x,bp(noise(.2),900,5200)*np.exp(-q*24),(at+k)*b,.055*g,-.15)
    tune=[(0,'G4',3),(3,'E4',1),(4,'A4',4),(8,'B4',2),(10,'A4',1),(11,'G4',1),(12,'G4',4), (16,'G4',2),(18,'B4',1),(19,'D5',1),(20,'A4',4),(24,'C5',2),(26,'B4',1),(27,'A4',1),(28,'A4',2),(30,'D5',2),
          (32,'E5',3),(35,'D5',1),(36,'C5',2),(38,'E5',2),(40,'D5',3),(43,'B4',1),(44,'A4',4),(48,'G5',3),(51,'F#5',1),(52,'E5',4),(56,'E5',2),(58,'C5',2),(60,'D5',4),
          (64,'G5',3),(67,'E5',1),(68,'A5',4),(72,'B5',2),(74,'A5',1),(75,'G5',1),(76,'G5',4),(80,'G5',2),(82,'B5',2),(84,'A5',4),(88,'E5',2),(90,'D5',2),(92,'B4',4),(96,'G4',2),(98,'E4',2),(100,'A4',1.5),(101.5,'G4',4)]
    for a,n,d in tune:
        if a<16 or a>=96: put(x,piano(M(n)+12*(a<16),d*b+1.4,.6),a*b,.75)
        else:
            put(x,strings(M(n),d*b*.96,.50,.10,.40,3600),a*b,1)
            if 32<=a<92: put(x,brass(M(n)-12,d*b*.92,.62),a*b,.62,-.1)
            if a>=64: put(x,bell(M(n)+12,2,.30,'glock'),a*b,.55,.3)
    for a in (15.0,31.0,63.0): q=T(1.6); put(x,hp(noise(1.6),2600)*np.exp(-q*2.4),(a+1)*b,.10); put(x,hp(noise(1.2),3000)*(T(1.2)/1.2)**3,(a+1)*b-1.2,.08)
    finish('m_fly',x,2.4,.26,.8,cut=107*b)
if not want or 'night' in want:
    # goodnight: the same tune, wound up in a box
    x,b=score(24,66); C=[('G3','D4','B4'),('E3','B3','G4'),('C3','G3','E4'),('D3','A3','F#4'),('C3','G3','E4'),('G3','D4','B4')]
    tune=[(0,'G5',1.5),(1.5,'E5',.5),(2,'A5',2),(4,'B5',1),(5,'A5',1),(6,'G5',2),(8,'E5',1.5),(9.5,'G5',.5),(10,'A5',2),(12,'F#5',1),(13,'A5',1),(14,'D5',2),(16,'G5',1.5),(17.5,'E5',.5),(18,'A5',1),(19,'B5',1),(20,'G5',4)]
    for i,c in enumerate(C): [put(x,bell(M(n),2.4,.26,'box'),(i*4+k*1.0)*b,1,-.3+.3*k) for k,n in enumerate(c)]; put(x,strings(M(c[0]),4*b,.12,1.4,1.6,900),i*4*b,1)
    for a,n,d in tune: put(x,bell(M(n)+12,2.6,.48,'box'),a*b*(1+.0016*a),1,.1)
    finish('m_night',x,2.2,.34,.5,cut=27*b)
if not want or 'title' in want:
    x,b=score(12,62); put(x,pad([M('G2'),M('D3'),M('A3')],9*b,.30,2.2,3,1100),0,1); [put(x,bell(M(n),3.4,.5,'celesta'),a*b,1,p) for a,n,p in ((1,'G5',-.3),(2,'E5',.3),(3,'A5',0),(6,'G5',-.3),(7,'E5',.3),(8,'B5',.1))]; put(x,brass(M('G2'),5*b,.55,.9),3*b,.6); put(x,brass(M('D3'),5*b,.5,1.0),3*b,.5); finish('m_title',x,3.2,.42,.55,cut=14*b)
