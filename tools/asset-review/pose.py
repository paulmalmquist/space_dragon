"""Neutral standing study, operating only on clothing and body geometry.
Run once after fitting skin and collar, before compacting the static GLB.
All pose dimensions are fractions of a fixed height, independent of hair.
"""
import numpy as np
import groom as g


# height, shoulder pivot, elbow, shoulder angle, forearm angle,
# waist ease, abdomen depth, ankle closure, weight side
FIT = {
    'paul':  (1.790, .116, .804, .228, .681, 31., 12., .153, .017, .014,  1),
    'maria': (1.690, .100, .807, .223, .691, 32., 11., .103, .007, .019, -1),
    'luke':  (1.120, .117, .780, .225, .674, 33., 10., .038, .004, .010, -1),
    'luna':  ( .900, .111, .714, .216, .617, 34., 12., .023, .004, .005,  1),
    'lyla':  ( .900, .111, .714, .216, .617, 33., 13., .023, .004, .005, -1),
}


def ramp(x, a, b):
    return g.smooth((x-a)/(b-a))


def turn(x, y, radians):
    c, s = np.cos(radians), np.sin(radians)
    return c*x - s*y, s*x + c*y


def warp(v, slot, look):
    height, sx, sy, ex, ey, drop, bend, ease, belly, narrow, lean = FIT[slot]
    daily = look == 'everyday'
    small = slot in ('lyla', 'luna')
    X, Y, Z = (v / height).T
    side = np.where(X < 0, -1., 1.)
    U = np.abs(X)
    foot = side*lean
    # Separate the sleeve from the rib cage in the original A-pose. The
    # same spatial mask drives every layer of the suit, including piping.
    boundary = .095 if small or slot in ('paul','luke') else .076
    boundary += .041*ramp(Y, sy-(.112 if small else .160), sy-.260)
    arm = ramp(U, boundary, boundary+.090)*ramp(Y,.24,.405)
    # Flex the elbow and turn the palm slightly inwards. Use distance
    # along the arm axis to keep the cuff and hand moving as a unit.
    reach = .72*(U-ex)-.694*(Y-ey)
    fore = ramp(reach, -.048, .045)*arm
    x, y = turn(U-ex, Y-ey, -np.radians(bend+foot*2.5)*fore)
    z = Z.copy()
    # Leave one hand a little further forward than the other.
    y, z = turn(y, z+(.037 if small or slot=='maria' else .010),
                np.radians(5.+3.5*foot)*fore)
    z -= .037 if small or slot=='maria' else .010
    x, y = turn(x+ex-sx, y+ey-sy, -np.radians(drop-.6*foot)*arm)
    x += sx
    y += sy
    # Drop the free shoulder a little. Ease the elbow away from the waist.
    y -= arm*(.007-.004*foot)
    pad = .014 if slot=='paul' else .007
    x += arm*(.004+.001*foot + pad*ramp(U,.275,.177))
    if not daily:
        # A closer fit between the fitted upper arm plates and the body.
        # Bring the leading edge in without disturbing the neckline.
        x -= arm*(.014 if small else .007)*ramp(reach,.19,.025)*ramp(U,.169,.227)
        if small:
            # Round a child's upper arm through the fitted sleeve, without
            # scaling the joint or shrinking the forearm plates.
            sleeve = arm*ramp(Y,.715,.652)*ramp(reach,.116,.035)
            x += sleeve*((x-.150)*.19 - .010)
            z += sleeve*(z+.036)*.14
            ease += .139
            belly += .007
        elif slot=='luke':
            ease += .049
            belly += .003
    hand = ramp(reach,.055,.152)*arm
    reach_in = .011 if slot in ('paul','maria') else .008
    x -= hand*reach_in*(1-foot)*.5
    if slot=='lyla':
        x += .004*hand*ramp(foot, -1, 1)
    # A very slight turn through the hand, with the fingers following the
    # palm. The wrist stays attached at the original cuff boundary.
    x0 = .14 if slot!='maria' else .13
    z0 = .032 if not small else .017
    rx, rz = turn(x-x0, z-z0, -np.radians(8.+foot*4.)*hand)
    x = rx+x0
    z = rz+z0
    # Gentle easing over the waist and upper hip, with the back held more
    # closely than the front. Avoid the collar, skin and the upper chest.
    waist = .575 if not small else .52
    torso = (1-arm)*ramp(Y, waist-.165, waist-.043)*ramp(Y, waist+.17, waist+.042)
    x += U*ease*torso
    z += torso*(belly*ramp(Z,-.04,.052) + .057*Z)
    # Shift weight into a supporting leg, modestly narrow the stance and
    # let the other foot step out. Keep all sole heights unchanged.
    hip = ramp(Y, .045, .475)*ramp(Y, .735, .50)
    legs = (1-arm)*ramp(Y, .43 if not small else .315, .10)
    leg = legs*ramp(U, .0001, .045)
    x -= narrow*leg
    y += foot*.0038*hip*(1-arm)*ramp(U, 0., .083)
    Xnew = side*x + lean*.008*hip*(1-arm)
    z += leg*(.004-.016*foot)
    toe = legs*ramp(Y, .175, .064)
    dx = Xnew*side - .061
    nx, nz = turn(dx, z+.015, -np.radians(3.-2.*foot)*toe)
    Xnew += side*(nx-dx)
    z = nz-.015
    if daily:
        # Cloth buckles diagonally above the hip. Two shallow ridges
        # taper out before the side seam; neither repeats around the back.
        front = ramp(Z,.00,.066)
        width = ramp(U,.112,.042)
        crease = Y-waist+.039 + lean*.105*X + .005*np.sin(27*X)
        ridge = np.exp(-(crease/.013)**2)-.67*np.exp(-((crease-.014)/.012)**2)
        fold = np.exp(-((Y-waist-.015-.21*X)/.012)**2)
        z += front*width*torso*(.0036*ridge + .0021*fold)
        if small:
            hem = ramp(Y,.43,.496)*ramp(Y,.585,.492)*(1-arm)
            y += hem*.006*np.sin(30*X + lean*.75)
            z += hem*front*.003*np.cos(56*X - lean*34*Y)
    # Keep the child's shoulders lighter than the adult armor profile.
    if slot=='luke':
        sleeve=ramp(abs(Xnew),.049,.121)*ramp(y,.27,.49)*ramp(y,.845,.736)
        Xnew *= 1.-.087*sleeve
    if slot=='maria' and not daily:
        cuff = arm*np.exp(-((y-.565)/.047)**2)
        Xnew += cuff*.135*(Xnew-.148*side)
    out = np.column_stack([Xnew,y,z])*height
    out[Y<=.045,1] = v[Y<=.045,1]
    return out


def apply(d,b,slot,look):
    """Pose all layers in a common coordinate frame without touching the face."""
    if look not in ('everyday','suit'):
        raise ValueError('Unknown outfit')
    targets = []
    for i,mesh in enumerate(d['meshes']):
        name = mesh.get('name','')
        if ((look=='everyday' and name.endswith('.Everyday')) or
                (look=='suit' and name in ('Weave','Panels','Seams'))):
            targets.append(i)
    if len(targets)!=(1 if look=='everyday' else 3):
        raise ValueError('Expected a single garment or three matching suit layers')
    for i in targets:
        p,a,_=g.mesh(d,b,i)
        v=a['POSITION']
        dest=warp(v,slot,look)
        # Transport the authored shading frame through the deformation. This
        # preserves UV splits, hard edges and tangent-space garment details.
        eps=FIT[slot][0]*.00001
        jac=np.stack([(warp(v+step,slot,look)-dest)/eps for step in np.eye(3)*eps],axis=2)
        if not np.all(np.linalg.det(jac)>.05):
            raise ValueError('Folded garment deformation')
        n=g.unit(np.linalg.solve(jac.transpose(0,2,1),a['NORMAL'][...,None])[...,0])
        attrs=p['attributes']
        attrs['POSITION']=g.put(d,b,'VEC3',dest)
        attrs['NORMAL']=g.put(d,b,'VEC3',n)
        if 'TANGENT' in a:
            tangent=a['TANGENT']
            tangent[:,:3]=g.unit((jac@tangent[:,:3,None])[...,0])
            attrs['TANGENT']=g.put(d,b,'VEC4',tangent)
