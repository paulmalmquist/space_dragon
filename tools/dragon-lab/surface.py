"""Recoverable flight hardware and matched PBR surface. No changes to the source rig."""
from math import pi
def put(t,node,values):
    for k,value in values.items():
        if hasattr(value,'is_output'):
            t.links.new(value,node.inputs[k])
        else:
            node.inputs[k].default_value=value
    return node

def alloy(t,shader,s):
    # World projection in the fixed glide pose. Mirror the sweep on opposite wings.
    def n(typ,**values):
        return put(t,t.nodes.new('ShaderNode'+typ),values)
    def op(mode,x,y=0.):
        a=t.nodes.new('ShaderNodeMath')
        a.operation=mode
        return put(t,a,{0:x,1:y}).outputs[0]
    def mix(mask,a,b):
        return put(t,t.nodes.new('ShaderNodeMixRGB'),{0:mask,1:a,2:b}).outputs[0]
    geo=n('NewGeometry')
    xyz=n('SeparateXYZ',Vector=geo.outputs['Position'])
    x=op('ABSOLUTE',xyz.outputs[0])
    y=op('ADD',xyz.outputs[1],op('MULTIPLY',xyz.outputs[2],.32))
    u=op('ADD',x,op('MULTIPLY',y,-s['sweep']))
    v=op('ADD',y,op('MULTIPLY',x,.19))
    coords=n('CombineXYZ',X=u,Y=v)
    tile=n('TexBrick',Vector=coords.outputs[0],Scale=s['pitch'],**{
        'Color1':(.027,.038,.053,1),'Color2':(.085,.119,.148,1),'Mortar':(.009,.012,.021,1),
        'Mortar Size':s['gap'],'Mortar Smooth':.52,'Brick Width':.61,'Row Height':.235})
    tile.offset=.27
    grain=n('TexNoise',Vector=geo.outputs['Position'],Scale=32,Detail=4.,Roughness=.55)
    # Rows of dark joints and small, physically raised panel lips.
    rough=op('ADD',s['rough'],op('MULTIPLY',grain.outputs['Fac'],s['grain']))
    h=op('SUBTRACT',op('MULTIPLY',grain.outputs[0],.11),tile.outputs[1])
    normal=shader.inputs['Normal'].links[0].from_socket
    bump=n('Bump',Strength=.51,Distance=.006,Height=h,Normal=normal)
    band=op('ABSOLUTE',op('SUBTRACT',u,s['stripe']))
    trim=op('LESS_THAN',band,s['trim'])
    panel=mix(trim,tile.outputs[0],(.22,.018,.009,1))
    edge=op('LESS_THAN',op('ABSOLUTE',op('SUBTRACT',u,s['stripe']+.095)),.009)
    panel=mix(edge,panel,(.48,.27,.105,1))
    put(t,shader,{'Base Color':panel,'Roughness':rough,'Metallic':s['metal'],'Normal':bump.outputs[0]})

def nacelle(loc,lathe,mat,casing,aperture,s,side):
    def metal(name,rgb,m=.84,r=.32):
        return mat(name,rgb,m,r)
    alloy=metal('Cold forged lip',(.31,.35,.38),.89,.26)
    dark=metal('Heat shield',(.013,.018,.026),.68,.51)
    red=metal('Fired enamel',(.155,.011,.009),.54,.3)
    bronze=metal('Heat bloom',(.25,.114,.043),.77,.34)
    # Segments are open at hidden contacts on the shell. Keep high and low rims concentric.
    def ring(label,shape,surface,n=40,smooth=True):
        lathe(label,loc,shape,surface,n,smooth)
    ring('Recessed core',[(-.56,.102),(-.60,.113),(-.64,.155),(-.63,.186),(-.49,.205),(-.32,.219),
                           (.17,.201),(.29,.174),(.53,.102),(.638,.079),(.65,.04),(.642,.006)],dark)
    ring('Burnished intake',[(.48,.12),(.50,.122),(.59,.096),(.644,.085),(.65,.075)],alloy)
    ring('Intake liner',[(.644,.073),(.66,.062),(.66,.042),(.651,.03)],dark)
    ring('Hot inner lip',[(-.62,.122),(-.648,.138),(-.651,.147),(-.641,.151)],bronze)
    ring('Outer rim',[(-.625,.163),(-.641,.171),(-.64,.179),(-.629,.184)],alloy)
    ring('Collector lock',[(-.303,.212),(-.295,.24),(-.26,.24),(-.25,.222)],alloy)
    ring('Mid shell',[(-.25,.224),(-.239,.236),(-.16,.239),(.185,.215),(.254,.197),(.265,.176)],casing)
    ring('Forward lock',[(.22,.20),(.235,.211),(.265,.204),(.272,.19)],red)
    ring('Airfoil',[(.269,.182),(.28,.191),(.421,.148),(.494,.116)],casing)
    count=s['vanes']
    for i in range(count):
        a=2*pi*i/count
        b=2*pi*(i+1)/count
        lathe('Exhaust petal',loc,[(-.629,.179),(-.613,.192),(-.495,.228),(-.327,.236),(-.31,.219)],
              (alloy if i%4==0 else casing),3,False,(a+.012,b-.012))
        lathe('Cooling slot',loc,[(-.585,.203),(-.52,.224),(-.449,.232)],dark,2,False,(a+.06,b-.06))
        lathe('Heat trace',loc,[(-.46,.231),(-.438,.234),(-.386,.237)],aperture if i%2==0 else bronze,2,False,
              (a+.093,b-.093))
    for i in range(8):
        a=2*pi*i/8
        lathe('Cowl',loc,[(-.23,.237),(-.193,.242),(.15,.22),(.208,.211)],red if i in (1,5) else casing,5,False,
              (a+.01,a+pi/4-.01))
    # Narrow strips along panel boundaries and a fluted, recessed throat.
    ring('Inner turbine',[(-.636,.126),(-.606,.112),(-.59,.076),(-.575,.024)],dark)
    ring('Copper inner rim',[(-.618,.107),(-.622,.103),(-.619,.098)],bronze)
    for i in range(count):
        a=2*pi*i/count
        b=2*pi*(i+1)/count
        lathe('Iris',loc,[(-.642,.153),(-.636,.138),(-.619,.112),(-.603,.086)],
              dark if i%2 else bronze,3,False,(a+.012,b-.012))
    ring('Glowing annulus',[(-.628,.112),(-.629,.107),(-.625,.103)],aperture)
    ring('Iris gasket',[(-.609,.088),(-.601,.071),(-.603,.060)],alloy)
    ring('Center cone',[(-.61,.032),(-.634,.022),(-.64,.004)],dark)
    for j in range(3):
        z=-.145+j*.031
        ring('Band',[(z-.009,.243),(z,.245),(z+.012,.24)],dark,n=32)
    ring('Lock collar',[(.31,.178),(.32,.182),(.33,.177)],alloy)
