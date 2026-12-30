"""SD-190. Furnish the yard end of the downstairs playroom in game metres."""
from setlib import box, mat, lathe, tube

def furnish():
    colors = {}
    def paint(rgb):
        if rgb not in colors:
            colors[rgb] = mat('play.'+rgb, '#'+rgb, .68)
        return colors[rgb]
    def block(name, color, x,y,z, w,h,d, edge=.004):
        return box('play.'+name, paint(color), x,y,z, w,h,d, bevel=edge,seg=3 if edge>.02 else 1)
    white, cream, pink, black, silver = 'fffaf2','e8dfce','efb6c8','242332','a9adb2'
    # Large checks across the corner. Keep the working TV and its projected image clear.
    for i in range(5):
        for j in range(7):
            c = ['eeebe2','d9d8d2','c7c7c5'][i%2+j%2]
            block('check',c,-.746,.26+.36*j,1.24+.36*i,.047,.36,.36,0)
    for i in range(11):
        for j in range(7):
            c = ['eeebe2','d9d8d2','c7c7c5'][i%2+j%2]
            block('check',c,-.94-.36*i,.26+.36*j,2.838,.36,.36,.034,0)
    block('skirt',white,-.783,.146,1.95,.035,.13,1.8)
    block('skirt',white,-2.72,.146,2.807,3.88,.13,.032)
    # Child-size kitchen. Z increases to the viewer's left.
    def unit(name,c,y,z,h,d,x=-1.125,w=.025):
        return block(name,c,x,y,z,w,h,d)
    unit('cabinet',pink,.342,1.96,.505,1.04,-.95,.33)
    unit('toe',black,.106,1.96,.048,.99,-.947,.30)
    unit('fridge',pink,.556,2.315,.91,.323,-.964,.34)
    unit('fridge inset',black,.752,2.316,.438,.282,-1.14)
    unit('freezer',pink,.311,2.316,.407,.29,-1.14)
    unit('ice',black,.325,2.32,.17,.134,-1.155)
    unit('handle',silver,.74,2.195,.16,.016,-1.17,.03)
    unit('counter',white,.59,1.80,.037,.75,-.975,.40)
    unit('splash',cream,.78,1.80,.36,.70,-.814,.035)
    for i in range(7):
        for j in range(2):
            unit('tile',[white,'93a6a1','ccaf97'][(i+j)%3],.655+j*.087,1.5+i*.098,.078,.089,-.838,.008)
    unit('shelf',pink,.813,1.8,.028,.7,-.95,.27)
    unit('top',pink,.988,1.96,.033,1.045,-.959,.36)
    unit('microwave',black,.898,1.615,.15,.36,-.966,.313)
    unit('window','555566',.899,1.589,.107,.251,-1.126,.01)
    for j in range(3):
        for i in range(2):
            unit('key',white,.866+j*.029,1.74+i*.02,.012,.012,-1.131,.009)
    for z in [1.62,1.983]:
        unit('door',pink,.321,z,.393,.323,-1.14)
        unit('inset',black,.30,z,.235,.26,-1.159,.012)
        unit('pull',silver,.467,z,.023,.206,-1.182,.044)
        lathe('play.hob',paint(black),-1.006,.607,z,[(0,0),(.098,0),(.095,.011),(0,.011)],24)
    unit('controls',black,.55,1.8,.063,.69,-1.155)
    for z in [1.53,1.61,1.69,1.95,2.03]:
        unit('dial',silver,.553,z,.038,.04,-1.177,.027)
    tube('play.tap',paint(silver),[(-.904,.61,1.98),(-.904,.731,1.98),(-.976,.731,1.98),(-.98,.697,1.98)],.011,8)
    # Laptop moves to the adjacent narrow writing stand.
    block('stand',cream,-1.41,.573,2.635,.46,.034,.353)
    for x in [-1.59,-1.235]:
        block('leg',cream,x,.32,2.635,.035,.48,.32)
    tube('play.wire',paint(black),[(-1.34,.598,2.62),(-1.24,.549,2.55),
        (-.856,.49,2.522),(-.841,.84,2.532),(-.802,1.13,2.38)],.005,6)
    # Shaded side window and chaise.
    block('case',white,-3.28,1.54,2.775,2.62,1.59,.09)
    for j in range(7):
        block('roman', 'f5f3e9',-3.28,.908+j*.207,2.714,2.49,.212,.055,.014)
        block('hem','dedacf',-3.28,.809+j*.207,2.678,2.49,.018,.024)
    block('sill',white,-3.28,.765,2.71,2.66,.05,.24)
    navy='303d57'
    block('base',navy,-3.39,.266,2.163,2.18,.318,1.005,.07)
    for x in [-3.91,-2.87]:
        block('seat','394760',x,.48,2.098,1.03,.205,.93,.081)
        block('pillow',navy,x,.769,2.474,1.02,.62,.245,.096).rotation_euler.x=-.12
    block('chaise','394760',-2.87,.332,1.38,1.03,.5,.54,.07)
    block('arm',navy,-4.48,.474,2.153,.212,.628,1.046,.068)
    # Fabric shade on the fixed window beyond the open leaf.
    for j in range(6):
        block('blind','f7f4e8',-.56,.839+j*.219,-1.968,.033,.221,1.391,.009)
    # Kitchen return along the right edge of the sitting area.
    block('return','1e324e',-4.49,.61,-2.72,3.76,1.06,.274)
    block('foot',white,-4.49,.15,-2.56,3.76,.141,.065)
    block('stone','d7cbbc',-4.49,1.158,-2.69,3.92,.067,.446,.015)
    for x in [-3.27,-4.68,-5.6]:
        block('outlet',white,x,.817,-2.572,.124,.077,.024)
    # A few bright plastic toys on the rug and near the breakfast bar.
    for x,z,k in [(-1.52,1.36,1),(-2.08,1.04,.72)]:
        lathe('play.rocket',paint('cf3840'),x,.104,z,[(r*k,y*k) for r,y in
            [(0,0),(.13,0),(.095,.08),(.139,.24),(.112,.35),(.06,.424),(0,.436)]],24)
        lathe('play.cap',paint('f0b445'),x,.104+.413*k,z,[(0,0),(.072*k,0),(.04*k,.045*k),(0,.045*k)],16)
        for sign in [-1,1]:
            block('fin','bd3541',x,.09+.1*k,z+sign*.124*k,.05*k,.19*k,.061*k,.009).rotation_euler.x=sign*.31
        lathe('play.belt',paint('f0b445'),x,.103+.176*k,z,[(.139*k,0),(.141*k,.019*k)],24)
        # Raised rim and a deep blue observation window.
        for radius,offset,color in [(.055,.139,'ede7cf'),(.043,.144,'344b64')]:
            port=lathe('play.port',paint(color),x-offset*k,.104+.277*k,z,
                       [(0,0),(radius*k,0),(radius*k,.006*k),(0,.006*k)],20)
            port.rotation_euler.y=1.570796
    for i in range(6):
        block('brick',['368e94','efb245','cc4640'][i%3],-2.41+.151*i,.137,.79+(i%3)*.037,.086,.065,.077,.01).rotation_euler.z=i
    for i in range(3):
        block('bin',['4aa4a1','efb245','d37881'][i],-3.09,.2+i*.231,-2.296,.412,.209,.32,.017)
        block('slot',black,-3.09,.23+i*.231,-2.132,.116,.035,.012)
    # Leave one taped carton against the breakfast bar, away from the path outside.
    block('carton','b48961',-2.56,.281,-2.525,.426,.40,.45)
    block('tape','cea77c',-2.56,.482,-2.525,.058,.003,.445)
    block('tape','cea77c',-2.56,.423,-2.298,.058,.115,.003)
    block('label','eee3c7',-2.56,.305,-2.296,.18,.083,.002)
    # Small seat piping and a pair of loose throw cushions.
    for x in [-3.91,-2.87]:
        tube('play.piping',paint('546077'),[(x-.465,.509,1.632),(x+.465,.509,1.632)],.004,6)
    for x,tint,lean in [(-4.22,'a84c44',.24),(-2.56,'556778',-.21)]:
        cushion=block('throw',tint,x,.796,2.215,.432,.434,.166,.073)
        cushion.rotation_euler.x=-.27
        cushion.rotation_euler.y=lean
    block('rug','60606a',-3.48,.088,.124,3.94,.018,2.64,0)
