# Streets, houses and water near home, for the little town made of light.
import sys, struct, math, numpy as np, cv2
sys.path.insert(0,'/home/claude/story/tools'); import osm
CX,CZ,R=70,-118,275; ways=osm.load(); seg=[]; homes=[]; wet=[]
near=lambda x,z:math.hypot(x-CX,z-CZ)
for i,p,t in ways:
    k=t.get('highway'); w={'service':3,'residential':6,'tertiary':8,'secondary':14,'primary':14}.get(k)
    if w:
        for (a,b),(c,d) in zip(p[:-1],p[1:]):
            L=math.hypot(c-a,d-b); n=max(1,int(L/14))
            for j in range(n):
                q=[a+(c-a)*j/n,b+(d-b)*j/n,a+(c-a)*(j+1)/n,b+(d-b)*(j+1)/n]
                if near(q[0],q[1])<R and near(q[2],q[3])<R: seg.append(q+[w])
    if 'building' in t and len(p)>3:
        (cx,cz),(a,b),ang=cv2.minAreaRect(np.array(p,np.float32))
        if a>4 and b>4 and near(cx,cz)<R: homes.append((cx,cz,a,b,math.radians(ang)))
    if (t.get('natural')=='water' and len(p)>3) or t.get('waterway')=='canal':
        q=list(p); 
        for (a,b),(c,d) in zip(q[:-1],q[1:]):
            L=math.hypot(c-a,d-b); n=max(1,int(L/8))
            for j in range(n):
                s=[a+(c-a)*j/n,b+(d-b)*j/n,a+(c-a)*(j+1)/n,b+(d-b)*(j+1)/n]
                if near(s[0],s[1])<R and near(s[2],s[3])<R: wet.append(s+[5])
f=lambda a,n:struct.pack('<i',len(a))+np.array(a,'<f4').reshape(-1,n).tobytes()
open('/home/claude/story/out/map.dat','wb').write(b'SMP1'+f(seg,5)+f(homes,5)+f(wet,5)); print('streets',len(seg),'homes',len(homes),'shore',len(wet))
