from stage import q
import math,sys,json,csv,array
out=q/sys.argv[1]
frames=list(csv.DictReader((out/'frames.csv').read_text().splitlines()))
people={r['frame']:{p['id']:p for p in r['crew']['people']} for r in map(json.loads,(out/'actors.jsonl').read_text().splitlines()) if r['crew']}
def cross(a,b):return tuple(a[(i+1)%3]*b[(i+2)%3]-a[(i+2)%3]*b[(i+1)%3] for i in range(3))
def pixel(f,p):
    # Unity world to camera on the actual captured projection.
    a=tuple(-float(f['cq'+k]) for k in 'xyz')
    b=float(f['cqw'])
    v=tuple(p[k]-float(f['c'+k]) for k in 'xyz')
    s=cross(a,v)
    t=cross(a,s)
    x,y,z=[v[i]+2*(b*s[i]+t[i]) for i in range(3)]
    assert z>0
    k=.5/z/math.tan(math.radians(float(f['fov'])*.5))
    return (.5+k*x*9/16,.5-k*y)
results={}
for name,l,h in [('paul',194,256),('maria',366,474),('lyla',1252,1370),('luna',1460,1594),('luke',2315,2443)]:
    actor={i:people[i][name] for i in people if l<=i<=h}
    assert len(actor)>12 and all(p['visible'] for p in actor.values())
    vectors=[pixel(frames[i],p[key]) for i,p in actor.items() for key in ('head','left','right')]
    xs,ys=zip(*vectors)
    def motion(key):
        pts=[tuple(p[key][k] for k in 'xyz') for p in actor.values()]
        return round(100*max(math.dist(i,j) for i in pts for j in pts),2)
    results[name]=dict(range=[l,h],relativeBounds=[round(v,3) for v in (min(xs),min(ys),max(xs),max(ys))],handsTravelCM=[motion('left'),motion('right')],headsTravelCM=motion('head'),nearby=list(set(frames[i]['nearby'] for i in actor)))
    print(name,results[name])
scores={}
with open(out/'mix.f32le','rb') as s:
    for name,start,stop in [('hull',850,1100),('engine',1758,1970),('weapons',2600,2790),('drive',3155,3336),('spool',3426,3474),('wake',3474,3535),('flight',3535,4002)]:
        s.seek(start*6400);a=array.array('f');a.fromfile(s,1600*(stop-start))
        scores[name]=round(20*math.log10(math.sqrt(sum(x*x for x in a)/len(a))),2)
print('Stereo RMS dBFS',scores)
(out/'crew-review.json').write_text(json.dumps(dict(crew=results,mix=scores),indent=1))
