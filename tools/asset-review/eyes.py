"""Mesh-only eyebrow and eyelash detail for the ten fixed family studies."""
import numpy as np

def accessor(d,b,i):
    a=d['accessors'][i]; v=d['bufferViews'][a['bufferView']]
    t={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
    n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
    return np.ndarray((a['count'],n),dtype=t,buffer=b,offset=a.get('byteOffset',0)+v.get('byteOffset',0),strides=(v.get('byteStride',np.dtype(t).itemsize*n),np.dtype(t).itemsize)).copy()

class Surface:
    def __init__(self,d,b,eyes):
        head=d['meshes'][0]['primitives'][0]
        pts=accessor(d,b,head['attributes']['POSITION']).astype(float)*1000
        tri=accessor(d,b,head['indices']).reshape(-1,3)
        cs=pts[tri]
        ey=eyes[:,:,8,1].mean()
        self.ez=eyes[:,:,8,2].mean()
        use=(cs[:,:,1].min(1)<ey+32)&(cs[:,:,1].max(1)>ey-10)&(cs[:,:,2].min(1)>self.ez-37)&(abs(cs[:,:,0]).min(1)<66)
        ts=cs[use]
        P=ts[:,0]; A=ts[:,1]-P; B=ts[:,2]-P
        det=A[:,0]*B[:,1]-B[:,0]*A[:,1]
        good=det>1e-7
        self.P=P[good];self.A=A[good];self.B=B[good];self.det=det[good]
        self.tri=tri[use][good]
    def project(self,xy):
        P,A,B=self.P,self.A,self.B
        xx=xy[:,0,None]-P[None,:,0]
        yy=xy[:,1,None]-P[None,:,1]
        u=(xx*B[None,:,1]-yy*B[None,:,0])/self.det
        v=(yy*A[None,:,0]-xx*A[None,:,1])/self.det
        z=P[None,:,2]+u*A[None,:,2]+v*B[None,:,2]
        mask=(u>=-1e-6)&(v>=-1e-6)&(u+v<=1.000001)
        score=np.where(mask,abs(z-self.ez),np.inf)
        valid=np.any(mask,axis=1)
        ii=(np.arange(len(xx)),score.argmin(1))
        return z[ii],valid,self.tri[ii[1]],np.column_stack((1-u[ii]-v[ii],u[ii],v[ii]))

# Measured colour ridges, in mm relative to each mesh eye, medial to temporal.
RIDGE={
 'luke':([11,11.4,12.8,14.3,15.4,15.6,15,13.2],[12.4,14,15.2,16,16.6,17.3,17.2,15.5]),
 'luna':([11.7,12.4,13.1,13.8,13.7,13.3,13.1,11.7],[11.2,11.5,12.6,13.2,13.7,13.6,13.0,11.8]),
 'lyla':([11.2,12.1,12.4,12.9,13.5,13.1,12.5,11.1],[11.4,12.3,12.4,12.7,13.0,13.1,12.9,11.5]),
 'paul':([11.8,12.4,13.3,13.9,14.3,14.5,14.2,13.5],[10.5,11.2,12.1,13.2,14.1,14.8,14.8,13.9]),
 'maria':([10,10.9,11.8,13.1,14.2,14.8,14.7,13.4],[9.8,10.3,11.3,12.3,13.8,15.1,15.6,14.8])
}
TONES={'luke':[.133,.064,.031],'paul':[.034,.015,.009],'maria':[.038,.016,.009],'luna':[.185,.106,.058],'lyla':[.154,.089,.046]}

class Fibers:
    def __init__(self):
        self.xyz=[];self.idx=[];self.norm=[]
    def strand(self,c,w):
        # Taper along the curved centre line. Camera-facing open edges on both sides.
        n=len(c);i=len(self.xyz)
        tangent=np.gradient(c,axis=0)
        side=np.cross([0,0,1],tangent)
        side/=np.maximum(np.linalg.norm(side,axis=1,keepdims=True),.00001)
        norm=np.cross(tangent,side)
        norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),.00001)
        offset=side*np.linspace(.55,.025,n)[:,None]*w
        self.xyz.extend(np.stack((c-offset,c+offset),1).reshape(-1,3))
        self.norm.extend(np.repeat(norm,2,axis=0))
        for a in range(i,i+2*(n-1),2):self.idx.extend((a,a+2,a+1,a+1,a+2,a+3))
    def attach(self,d,b,name,rgb):
        if not self.xyz:return
        def store(a,ty,enum=5126):
            while len(b)%4:b.append(0)
            v=len(d['bufferViews']);n=len(d['accessors'])
            d['bufferViews'].append(dict(buffer=0,byteLength=a.nbytes,byteOffset=len(b),target=34963 if ty=='SCALAR' else 34962))
            d['accessors'].append(dict(bufferView=v,byteOffset=0,type=ty,componentType=enum,count=len(a),min=a.min(0).tolist(),max=a.max(0).tolist()))
            b.extend(a.tobytes())
            return n
        mat=len(d['materials']);idx=len(d['meshes']);node=len(d['nodes'])
        d['materials'].append(dict(name=name,doubleSided=True,pbrMetallicRoughness=dict(baseColorFactor=[*map(float,rgb),1],metallicFactor=0,roughnessFactor=.79)))
        xyz=np.asarray(self.xyz,dtype='<f4')*.001
        pos=store(xyz,'VEC3')
        norm=store(np.asarray(self.norm,dtype='<f4'),'VEC3')
        tri=store(np.asarray(self.idx,dtype='<u2').reshape(-1,1),'SCALAR',5123)
        d['meshes'].append(dict(name=name,primitives=[dict(attributes=dict(POSITION=pos,NORMAL=norm),indices=tri,material=mat,mode=4)]))
        d['nodes'].append(dict(name=name,mesh=idx))
        d['scenes'][d.get('scene',0)]['nodes'].append(node)
        while len(b)%4:b.append(0)
        d['buffers'][0]['byteLength']=len(b)

def enrich(doc,blob,person):
    # The ten original exports share a Y-up metre frame, root transforms are identity.
    d=doc;b=blob
    person=person.lower()
    for node in d['nodes']:
        if node.get('mesh') in (0,1) or 'children' in node:
            assert not any(k in node for k in ('matrix','rotation','scale','translation')), 'Review transform changed'
    ep=d['meshes'][1]['primitives'][0]
    E=accessor(d,b,ep['attributes']['POSITION']).astype(float).reshape(2,17,33,3)*1000
    surf=Surface(d,b,E)
    rng=np.random.default_rng(sum(map(ord,person))+753)
    child=person in ('luna','lyla','luke')
    col=np.array(TONES[person])
    lash=Fibers(); light=Fibers(); dark=Fibers()
    for j,sign in enumerate((-1,1)):
        eye=E[j,:,::(-sign)]
        cx,cy,_=eye[8,16]
        scale=.89 if child else 1
        # Roots attach directly to the upper and lower edge loops of the exposed eyeball.
        for top,count in [(True,66),(False,24)]:
            loop=eye[-1 if top else 0]
            for k in range(count):
                u=(k+rng.uniform(.04,.96))/count
                a=(.076+.905*u)*32
                i=int(a); h=a-i
                root=loop[i]*(1-h)+loop[i+1]*h
                length=scale*(.6+2.2*np.sin(np.pi*(.03+.83*u))**1.3+.6*u)*rng.uniform(.73,1.29)
                if not top:length*=.53
                t=np.linspace(0,1,5)
                xx=length*sign*((u-.24)*.68+rng.uniform(-.13,.13))*t
                yy=length*((.21*t+.49*t*t) if top else (-.42*t-.25*t*t))
                zz=length*(.95*t-.35*t*t)+.035
                # Hair roots enter the rim rather than sitting on top of the white.
                curve=root[None,:]+np.stack((xx,yy,zz),1)
                lash.strand(curve,scale*rng.uniform(.084,.172)*(1 if top else .64))
        ridge=RIDGE[person][j]
        steps=5
        curves=[]
        for k in range(114 if child else 159):
            u=(k+rng.random())/(114 if child else 159)
            start=u*28-12.6
            cross=rng.uniform(-1,1)
            depth=(1.55 if child else 2.15)*(1-.56*u**2)
            length=rng.uniform(2.2,4.8)*scale
            t=np.linspace(0,1,steps)
            x=start+length*(.27+.73*min(u*5,1))*t
            lift=length*(max(.0,1-u*4)*.57+.09+rng.uniform(-.14,.12))
            y=np.interp(x,np.arange(-12,17,4),ridge)+cross*depth*(1-.37*t)+lift*t+.23*np.sin(t*np.pi)
            curves.append(np.column_stack((cx+sign*x,cy+y)))
        pts=np.concatenate(curves)
        z=[];valid=[]
        for q in np.array_split(pts,10):
            v,ok,_,_=surf.project(q);z.extend(v);valid.extend(ok)
        for xy,depths,ok in zip(curves,np.array(z).reshape(-1,steps),np.array(valid).reshape(-1,steps)):
            if not ok.all() or np.any(np.abs(np.diff(depths))>2.9):continue
            c=np.column_stack((xy,depths+[.04,.19,.23,.20,.15]))
            (light if rng.random()<.29 else dark).strand(c,rng.uniform(.119,.22)*scale)
    lash.attach(d,b,person+' lid hairs',col*(.36 if child else .55))
    light.attach(d,b,person+' light brow strands',col*1.43)
    dark.attach(d,b,person+' brow strands',col*.78)
    # Gloss is additive in supporting PBR viewers. Preserve the original map and sightline.
    material=d['materials'][ep['material']]
    material.setdefault('extensions',{})['KHR_materials_clearcoat']=dict(clearcoatFactor=.18,clearcoatRoughnessFactor=.13)
    if 'KHR_materials_clearcoat' not in d.setdefault('extensionsUsed',[]):d['extensionsUsed'].append('KHR_materials_clearcoat')
