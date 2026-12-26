# Free scanned things from Poly Haven (CC0). fetch.py <kind> <size> name...
import sys, json, os, urllib.request, concurrent.futures as cf
kind,size=sys.argv[1:3]; names=sys.argv[3:]
R='/home/claude/ph/'
def get(url,to):
    if os.path.exists(to) and os.path.getsize(to)>0: return
    os.makedirs(os.path.dirname(to),exist_ok=True)
    rq=urllib.request.Request(url,headers={'User-Agent':'SpaceDragon family game'})
    for k in range(4):
        try:
            d=urllib.request.urlopen(rq,timeout=90).read(); open(to+'.part','wb').write(d); os.rename(to+'.part',to); return
        except Exception as e: err=e
    print('FAILED',url,err)
def job(n):
    f=json.load(urllib.request.urlopen(urllib.request.Request('https://api.polyhaven.com/files/'+n,headers={'User-Agent':'SpaceDragon family game'}),timeout=60)); todo=[]
    if kind=='models':
        g=f['gltf']; s=size if size in g else sorted(g)[0]; g=g[s]['gltf']; base=f'{R}models/{n}/'; todo.append((g['url'],base+n+'.gltf')); todo+=[(v['url'],base+k) for k,v in g['include'].items()]
    elif kind=='textures':
        for m,tag in (('Diffuse','color'),('nor_gl','normal'),('Rough','rough'),('AO','ao'),('Displacement','height')):
            if m in f and size in f[m] and 'jpg' in f[m][size]: todo.append((f[m][size]['jpg']['url'],f'{R}textures/{n}/{tag}.jpg'))
    else: todo.append((f['hdri'][size]['hdr']['url'],f'{R}hdris/{n}.hdr'))
    return n,todo
def safe(n):
    try: return job(n)
    except Exception as e: print('NOT THERE',n,repr(e)[:90]); return n,[]
with cf.ThreadPoolExecutor(8) as ex:
    jobs=[t for n,l in ex.map(safe,names) for t in l]; list(ex.map(lambda t:get(*t),jobs))
print(len(names),'things',len(jobs),'files')
