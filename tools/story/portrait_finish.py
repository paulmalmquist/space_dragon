"""Create local Story portrait maps from the fitted SCC1 crew.

Pass a TripoCrew folder and a private output directory. The three pages for
each actor are an optional unit. Keep the input meshes and baked maps local.
Optional third argument is the unmodified MakeHuman CC0 young_lightskinned_male_diffuse.png.
Requires Python, Pillow, NumPy and SciPy.
"""
from pathlib import Path
import io
import struct
import numpy as np
from PIL import Image
from scipy.spatial.transform import Rotation

def actor(path):
    f=io.BytesIO(path.read_bytes())
    def get(fmt):
        return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
    def count():
        return get('i')[0]
    assert f.read(4)==b'SCC1'
    # Shared suit textures, crown height and four contact points.
    f.seek(count()+52, io.SEEK_CUR)
    bones=[]
    eyes=[]
    for i in range(count()):
        name=f.read(get('B')[0]).decode()
        parent,*v=get('h7f')
        link=np.eye(4)
        link[:3,:3]=Rotation.from_quat(v[3:]).as_matrix()
        link[:3,3]=v[:3]
        bones.append(bones[parent]@link if parent>=0 else link)
        if name in ['Bip01 LEye','Bip01 REye']:eyes.append(bones[-1][:3,3])
    assert len(eyes)==2
    maps=[Image.open(io.BytesIO(f.read(count()))) for _ in range(3)]
    n,parts=get('ii')
    if not (0 < n <= 65535 and parts == 2):
        raise ValueError(f'Unexpected portrait topology in {path}')
    pos=np.frombuffer(f.read(n*12),'<f4').reshape(n,3)
    f.seek(n*8, io.SEEK_CUR)  # packed normals and tangents
    uv=np.frombuffer(f.read(n*8),'<f4').reshape(n,2)
    f.seek(n*8, io.SEEK_CUR)  # bone indices and influences
    faces=np.frombuffer(f.read(count()*2),'<u2').reshape(-1,3)
    masks=np.frombuffer(path.with_suffix('.light.bytes').read_bytes(),'u1',n*4).reshape(n,4)
    return maps,pos-np.mean(eyes,axis=0),uv,faces,masks

def cheek_detail(path, rows, cols, seed):
    # CC0 MakeHuman system texture. Extract only a patch of cheek, removing
    # the baked lighting before sampling it in two different directions.
    import hashlib
    from scipy.ndimage import gaussian_filter, map_coordinates
    if hashlib.sha256(path.read_bytes()).hexdigest() != '862a26e335e958b70534cb5f0d7c47ef30ab148a56c42b3e9da969cf76f12963':
        raise ValueError('Expected MakeHuman young_lightskinned_male_diffuse.png')
    patch=np.asarray(Image.open(path).convert('RGB').crop((1750,898,1840,992)),dtype='f')
    band=patch-gaussian_filter(patch,(7,7,0))
    # A padded border keeps finite differences continuous at UV mask edges.
    y,x=np.mgrid[-1:2,-1:2]
    u=rows[:,None,None]+y
    v=cols[:,None,None]+x
    def sample(channel):
        def read(a,b):
            return map_coordinates(channel,[a+31*seed,b+17*seed],order=1,mode='reflect')
        return .8*read(.73*u+.23*v,.73*v-.23*u)+.6*read(.57*v-.93*u,.57*u+.93*v)
    light=sample(band.mean(axis=2)).clip(-10,10)
    color=np.stack([sample(c)[:,1,1] for c in band.transpose(2,0,1)],axis=1)
    return color.clip(-10,10), (light[:,1,2]-light[:,1,0], light[:,0,1]-light[:,2,1])


def finish(folder,out,person,scale,seed,detail=None):
    from PIL import ImageDraw, ImageFilter
    maps,p,uv,faces,m=actor(folder/(person+'.bytes'))
    p*=1000/scale
    x,y,z=np.abs(p[:,0]),p[:,1],p[:,2]
    def spot(cx,cy,w,h):
        return np.exp(-((x-cx)/w)**2-((y-cy)/h)**2)
    # Transfer the head chart to the authored UV islands. Leave the hair,
    # mouth interior and the wardrobe sharing this sheet untouched.
    mask=np.clip((m[:,2].astype(float)-60)/180,0,1)*np.clip((z+55)/44,0,1)
    mask*=np.clip((y+104)/19,0,1)*np.clip((85-y)/20,0,1)*(1-.94*spot(31,2,16,8))
    blush=spot(43,-25,23,16)+.42*spot(6,-34,13,9)+.5*spot(18,-64,19,5)
    oil=spot(0,-18,13,28)+.6*spot(17,32,34,19)+.25*spot(38,-15,20,12)
    vals=np.stack([mask,mask*blush,mask*oil],axis=1).clip(0,1)
    field=Image.new('RGB',(1024,1024))
    draw=ImageDraw.Draw(field)
    ij=np.rint(uv*[1024,-1024]+[0,1024]).astype(int)
    for face,v in zip(faces,(vals[faces].mean(1)*255).astype(int)):
        if v[0]>0:
            draw.polygon(ij[face].flatten().tolist(),tuple(v.tolist()))
    field=field.filter(ImageFilter.GaussianBlur(2.0))
    gloss=np.array(maps[2])
    a,_,b=np.asarray(field.resize(maps[2].size),dtype=np.float32).transpose(2,0,1)/255
    gloss[:,:,3]=np.clip(gloss[:,:,3]*(1-.45*a)+a*17+b*58,0,255)
    Image.fromarray(gloss).save(out/(person+'_finish.png'),compress_level=1)
    img=np.array(maps[0])
    normal=np.array(maps[1])
    assert maps[0].size == maps[1].size
    coverage=np.asarray(field.resize(maps[0].size))
    i,j=np.nonzero(coverage[:,:,0]>0)
    assert 0 < len(i) < img.shape[0]*img.shape[1]//2
    a,b,_=coverage[i,j].astype(np.float32).T/255
    rng=np.random.default_rng(seed)
    def noise(n):
        v=rng.normal(0,1,(n,n)).astype('f')
        return np.asarray(Image.fromarray(v).resize(maps[0].size,Image.Resampling.BICUBIC))[i,j]
    fine=noise(900)
    warm=noise(69)
    if not detail:
        medium=noise(254)
    age=1 if scale==1 else .54
    rgb=img[i,j].astype('f')
    # Retain hue variation and lift baked shadow in dark midtones. Vary oil
    # separately from pigmentation and preserve existing pore direction.
    lift=rgb*(1-rgb/255)
    rgb+=lift*a[:,None]*[.045,.115,.165]
    rgb+=b[:,None]*[5,-3,-2]+a[:,None]*warm[:,None]*[1.9,.7,.35]
    if detail:
        color,slopes=cheek_detail(detail,i,j,seed)
        # Roll off baked redness and grain while retaining the beard and brows.
        strength=a[:,None]
        rgb+=strength*(age*color*.93+lift*[.016,.145,.18])
    else:
        rgb+=(a*age*(2.6*medium+2.1*fine))[:,None]
    img[i,j]=rgb.clip(0,255)
    for axis in range(2):
        offset=-slopes[axis]*1.65 if detail else noise(800)*5.5+noise(240)*2.8
        relief=normal[i,j,axis].astype('f')+a*age*offset
        normal[i,j,axis]=np.rint(relief).clip(0,255)
    for label,data in [('tone',img),('relief',normal)]:
        Image.fromarray(data).save(out/(person+'_'+label+'.png'),compress_level=1)
    print(person,len(i),flush=True)


if __name__=='__main__':
    import sys
    if len(sys.argv) not in (3,4):
        raise SystemExit('Usage: portrait_finish.py CREW OUTPUT [MAKEHUMAN_DIFFUSE]')
    src,dst=map(Path,sys.argv[1:3])
    detail=Path(sys.argv[3]) if len(sys.argv)>3 else None
    dst.mkdir(exist_ok=True,parents=True)
    for seed,(name,scale) in enumerate(zip(['paul','maria','luke','luna','lyla'],[1,1,.78,.67,.67])):
        finish(src,dst,name,scale,seed,detail)
