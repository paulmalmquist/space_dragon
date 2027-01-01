"""Luke's animated head attachment. Dimensions in the fitted scalp's local mm."""
import bpy
import numpy as np
from portrait_fit import groom, smooth
from junior_groom import unit, spline


def cut(p, rng, under=False):
    x,y,z=p.T
    n=unit((p-[0.,-4.,1553.])/[108.**2,130.**2,142.**2])
    az=np.degrees(np.arctan2(abs(x),-y))
    edge=np.interp(az,[0,40,50,60,65,70,80,100,110,120,135,180],
                   [1609,1610,1586,1566,1516,1527,1565,1565,1525,1483,1464,1451])
    fade=smooth((z-edge+3.)/43.)
    top=smooth((z-1587.)/72.)
    front=smooth((-y-33.)/56.)*smooth((z-1583.)/35.)
    lock=np.sin(.18*x+.098*y+np.cos(.16*y))*np.cos(.118*y+.06*z)
    wave=np.cos(.22*x-.13*y+.08*z+np.sin(.2*x))
    # Direction change at the crown whorl.
    swirl=np.exp(-((x-22.)**2/24.**2+(y-71.)**2/17.**2))*top
    down=np.stack([-.0011*x+.09*wave,.12-.33*front+.15*lock,-np.ones_like(x)],axis=1)
    over=np.stack([-.32+.37*wave+.33*lock,-1.+.4*lock+2.4*swirl,-.28+.27*wave],axis=1)
    t=(top+(1.-top)*.58*front)[:,None]
    d=down*(1-t)+t*over+rng.normal(0.,.089,p.shape)
    d=unit(d-n*np.sum(d*n,axis=1,keepdims=True))
    v=np.cross(n,d)
    length=(10.+14.*fade+top*(21.+9.*wave)+7.*front)*rng.uniform(.73,1.19,len(x))
    loose=(rng.random(len(x))<.024)
    depth=(2.+5.3*fade+top*(14.+5.*lock+3.*wave)+front*5.5)*rng.uniform(.55,1.18,len(x))
    depth+=loose*rng.uniform(1.,8.,len(x))
    if under:
        length=length*.49+3.
        depth=depth*.38+1.
        swirl*=0.
        d=unit(d*.27+.73*(down-n*np.sum(down*n,axis=1,keepdims=True)))
    u=np.linspace(0.,1.,6 if under else 10)[None,:]
    along=length[:,None]*u
    h=depth[:,None]*np.sin(2.33*u)-along**2/219.-.62
    h+=swirl[:,None]**1.5*(26.+8.*wave[:,None])*u**2*rng.uniform(.65,1.12,(len(x),1))
    h+=rng.normal(0.,.74,(len(x),1))*np.sin(6*u)
    s=(wave*2.5+lock*2.8)[:,None]*np.sin(4.*u)*u+rng.normal(0.,1.1,(len(x),1))*u**2
    q=p[:,None]+d[:,None]*along[...,None]+v[:,None]*s[...,None]+n[:,None]*h[...,None]
    q[:,:,2]-=(1.2+4.*front[:,None])*u**2.5
    r=rng.uniform(.054,.077,(len(p),1))*(1.-.948*u**3.1)*(.79+.21*fade[:,None])
    return q,r


def fringe(p, rng):
    x,y,z=p.T
    count=len(x)
    # Independent fringe groups with staggered lengths and asymmetric bends.
    anchors=np.array([-74,-57,-43,-31,-16,-3,10,26,40,53,67,79])
    i=np.abs(x[:,None]+rng.normal(0.,1.75,(count,1))-anchors).argmin(axis=1)
    tips=np.array([-83,-69,-53,-38,-31,-9,0,15,34,47,66,75])[i]
    bottom=np.array([1577,1601,1589,1583,1603,1578,1587,1596,1586,1604,1594,1578])[i]
    tips=tips+(x-anchors[i])*.42+rng.normal(0.,1.25,count)
    bottom=bottom+.65*abs(x-anchors[i])+rng.normal(2.,3.75,count)
    def forehead(a):
        return -135.*np.sqrt(1.-(a/113.)**2)
    lift=rng.uniform(3.,16.,count)+2.35*np.sin(anchors[i]*.21)
    bend=5.1*np.sin(anchors[i]*.14)+rng.normal(0.,1.75,count)
    middle=.56*x+.44*tips+bend
    p1=np.stack([x+.3*bend,.61*y+.39*forehead(x)-.73*lift,z+1.8+.35*lift],1)
    p2=np.stack([middle,.19*y+.81*forehead(middle)-lift,(z+bottom)*.5+5.6],1)
    p3=np.stack([tips,forehead(tips)-lift*.57,bottom],1)
    q=spline([p,p1,p2,p3],13).transpose(1,0,2)
    u=np.linspace(0.,1.,13)[None,:]
    q[:,:,0]+=rng.normal(0.,.74,(count,1))*np.sin(u*7.)
    r=rng.uniform(.042,.065,(count,1))*(1.-.965*u**2.44)
    return q,r


def cowlick(p, rng):
    # A small gathering of lifted hair with two curved points at the crown.
    x,y,z=p.T
    count=len(x)
    a=smooth((x-17.+rng.normal(0.,2.,count))/9.)
    start=p+np.array([0.,0.,-.3])
    end=np.stack([x*.4+7.+7.*a, 86.+.25*(y-55.)+6.*a,1705.+12.*a-.11*(y-55.)],1)
    end+=rng.normal(0.,1.,p.shape)*[1.9,2.,4.1]
    p1=np.stack([x-2.*a, y+12.,z+14.],1)
    p2=end-[0.,6.,14.]+rng.normal(0.,1.,p.shape)*[1.8,2.,2.]
    q=spline([start,p1,p2,end],9).transpose(1,0,2)
    u=np.linspace(0.,1.,9)[None,:]
    r=rng.uniform(.042,.063,(count,1))*(1.-.965*u**2.44)
    return q,r


def hair(scene):
    assert bpy.app.background and not bpy.app.online_access
    old=scene.objects['Junior | Honey blonde']
    ns=np.fromiter((len(c.points) for c in old.data.curves),dtype=int)
    pts=np.empty((len(old.data.points),3),'f')
    old.data.attributes['position'].data.foreach_get('vector',pts.ravel())
    # On the source only the 27-point curves are rooted on the fitted scalp.
    p=pts[(ns.cumsum()-ns)[ns==27]].astype(float)*1000.
    rng=np.random.default_rng(617)
    x,y,z=p.T
    extra=p[(rng.random(len(x))<.49)|(z<1635)]
    under=extra+rng.normal(0.,.66,extra.shape)
    bangs=p[(abs(x)<84)&(y<-68)&(z>1604)&(z<1651)]
    crown=p[((x-22.)**2+(y-59.)**2<18.**2)&(z>1620)]
    groups=[cut(p,rng),cut(under,rng,True),fringe(bangs,rng),cowlick(crown,rng)]
    obj=groom(scene,'Luke | Short hair',[q*.001 for q,r in groups],
              [r*.001 for q,r in groups],(.027,.012,.005),.418)
    mat=obj.data.materials[0]
    mat.diffuse_color=(.027,.012,.005,1.)
    tree=mat.node_tree
    shader=next(n for n in tree.nodes if n.type=='BSDF_HAIR_PRINCIPLED')
    info=tree.nodes.new('ShaderNodeHairInfo')
    ramp=tree.nodes.new('ShaderNodeValToRGB')
    info.location,ramp.location=(-970,140),(-715,145)
    ramp.color_ramp.elements[0].color=(.005,.0018,.0009,1)
    ramp.color_ramp.elements[1].color=(.131,.063,.036,1)
    ramp.color_ramp.elements.new(.79).color=(.026,.011,.005,1)
    tree.links.new(info.outputs['Random'],ramp.inputs['Fac'])
    tree.links.new(ramp.outputs[0],shader.inputs['Color'])
    obj.parent,obj.parent_type,obj.parent_bone=old.parent,old.parent_type,old.parent_bone
    obj.matrix_parent_inverse=old.matrix_parent_inverse.copy()
    obj.matrix_basis=old.matrix_basis.copy()
    for suffix in ['Violet tie','Blue tie','Star studs','Honey blonde']:
        bpy.data.objects.remove(scene.objects['Junior | '+suffix],do_unlink=True)
    bpy.context.view_layer.update()
    print('Luke hair',len(obj.data.curves),'strands',flush=True)
    return obj
