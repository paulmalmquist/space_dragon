import os, glob, xml.etree.ElementTree as ET, math
def load():
    N={};W={};R=[]
    for f in sorted(glob.glob('/home/claude/story/osm/m*.osm')):
        t=ET.parse(f).getroot()
        for n in t.findall('node'): N[n.get('id')]=(float(n.get('lat')),float(n.get('lon')))
        for w in t.findall('way'): W[w.get('id')]=([x.get('ref') for x in w.findall('nd')],{x.get('k'):x.get('v') for x in w.findall('tag')})
        for r in t.findall('relation'): R.append(([(m.get('type'),m.get('ref'),m.get('role')) for m in r.findall('member')],{x.get('k'):x.get('v') for x in r.findall('tag')}))
    la0,lo0=map(float,os.environ['STORY_HOME'].split(',')); kx=111320*math.cos(math.radians(la0)); kz=111132
    P=lambda r:((N[r][1]-lo0)*kx-36,(N[r][0]-la0)*kz+19)
    ways=[(i,[P(x) for x in r if x in N],t) for i,(r,t) in W.items()]
    # water outlines made of several ways
    for mem,t in R:
        if t.get('natural')=='water' or t.get('waterway')=='riverbank':
            segs=[[x for x in W[ref][0] if x in N] for ty,ref,role in mem if ty=='way' and ref in W and role!='inner']
            while segs:
                c=segs.pop(0); go=True
                while go and c[0]!=c[-1]:
                    go=False
                    for k,s in enumerate(segs):
                        if s[0]==c[-1]: c+=s[1:]; segs.pop(k); go=True; break
                        if s[-1]==c[-1]: c+=s[::-1][1:]; segs.pop(k); go=True; break
                if len(c)>3: ways.append(('r',[P(x) for x in c],dict(t,natural='water')))
    return ways
