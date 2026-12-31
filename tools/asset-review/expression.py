"""A relaxed, static smile in the local fitted head coordinate system."""
import numpy as np
from scipy.interpolate import PchipInterpolator
import groom as g

ramp = g.smooth
# Remaining central opening, corner pull, height of the lower lip's share of
# the closure, and the offset of each corner. Units are interocular distance.
POSE = {
    'paul':  (.269, .106, .585, .041, .013),
    'maria': (.575, .079, .492, -.024, -.001),
    'luke':  (.553, .071, .513, .024, .005),
    'luna':  (.526, .075, .494, .011, .019),
}


def line(a, idx, x):
    p = a[idx,:2]
    p = p[np.argsort(p[:,0])]
    return PchipInterpolator(*p.T)(np.clip(x,p[0,0],p[-1,0]))


def rest(coords, a, role, rgb, skin, blend, ratio):
    """Repose the mouth in 3D. Keep the skin above the nose and the jaw
    boundary stationary. The lower lip rises more than the upper lip falls.
    A positive vertical derivative prevents inverting the aperture."""
    x,y = coords.T
    fraction, pull, share, left, right = POSE[role]
    upper = line(a,[78,191,80,81,82,13,312,311,310,415,308],x)
    lower = line(a,[78,95,88,178,87,14,317,402,318,324,308],x)
    opening = np.maximum(0.,upper-lower)
    center = .5*(upper+lower)
    inner_x = a[[78,308],0].mean()
    half = (a[308,0]-a[78,0])*.5
    u = (x-inner_x)/half
    corner = ramp((np.abs(u)-.42)/.61)
    lateral = ramp((1.88-abs(u))/.93)
    distance = y-center
    # A smoothed clamp moves the lips as units while softening transitions
    # through the vermilion border. Carry part of the lift into the chin.
    def positive(t):
        return .5*(t+np.sqrt(t*t+.00044))
    t = positive(upper-y) - positive(lower-y)
    close = (1-fraction)*(t-opening*(1-share))
    lean = (.5-.5*np.tanh(u*2.0))*left+(.5+.5*np.tanh(u*2.0))*right
    fall = ramp((.37-distance)/.244)*ramp((.79+distance)/.555)
    # Move the mouth corners with the cheeks rather than pushing a crease
    # up through the lip. Preserve a little natural difference on each side.
    corners = corner*lean*np.exp(-(distance/.241)**2)
    progress = np.clip((upper-y)/np.maximum(.038,opening),0.,1.)
    # As the lips approach, leave the middle of the enamel at fuller height.
    # d(close)/dy is bounded by the remaining opening on either side.
    keep = .054 if role in ('luke','luna') else .029
    if role=='paul':
        keep=.013
    close += keep * opening * np.sin(2*np.pi*progress)
    if role=='luke':
        # Transfer some of the lip closure from the upper row of teeth to
        # the lower shadow. The incisal edges remain visible.
        close -= .068*opening*np.sin(np.pi*progress)**2
    close -= .0135*(1-corner)*np.exp(-(distance/.171)**2)
    weight = lateral*blend
    # Release the jaw, transfer a little volume from the lower lip to the
    # chin pad and leave the top of the collar alone.
    jaw = .034*ramp((-distance-.075)/.24)*ramp((y+1.81)/.27)
    sy = (close*fall+corners+jaw)*weight/ratio
    # Decrease side tension at the modiolus. Keep the columns of the philtrum
    # stable and preserve the original small left-right difference.
    sx = -pull*(x-inner_x)*weight*np.exp(-(distance/.303)**2)
    # Relaxed lips project a little further at the centre. Ease the high
    # cheek mound and arch of each laugh line at the same time.
    pout = (.015-.005*corner)*np.exp(-(distance/.156)**2)
    fold = np.exp(-((abs(u)-1.03)/.262)**2-((distance-.148)/.194)**2)
    cheek = np.exp(-((abs(u)-1.23)/.386)**2-((distance-.292)/.215)**2)
    sz = (pout+.008*fold-.011*cheek)*weight
    # A small lift toward the lateral canthus follows each side independently.
    malar = np.exp(-((abs(x)-.536)/.278)**2-((y+.252)/.156)**2)
    sz += blend*malar*(.013+.004*np.tanh(3*x))
    sy += blend*malar*(.012+.004*np.tanh(-3*x))
    # Definition under the nose and along the two philtrum columns.
    base_y = a[2,1]
    dx = x-a[2,0]
    pad = np.exp(-((abs(dx)-.066)/.047)**2-((y-base_y+.121)/.085)**2)
    sz += .008*pad*blend
    # A large smile leaves hard shadow at both corners. Remove that shadow
    # from the albedo as the cheeks relax, keeping a deeper line inside.
    outer = ramp((np.abs(u)-.815)/.235)
    ease = np.minimum(.38,.36*fold+.132*cheek)*outer
    rgb += (skin*.962-rgb)*ease[:,None]
    rim = np.exp(-(distance/.137)**2)*ramp((1.225-abs(u))/.25)
    inside = ramp((upper-y+.008)/.031)*ramp((y-lower+.009)/.027)
    edge = rim*(1-inside)
    rgb += edge[:,None]*([.656,.315,.276]-rgb)*.158
    # Warm reflected light within the narrower opening replaces black corners.
    rgb += (rim*inside)[:,None]*([.53,.262,.205]-rgb)*.13
    return np.column_stack((sx,sy,sz))


def complexion(xy, rgb, skin, anchors, role):
    """Balance lingering key and shadow on the diffuse layer. Preserve local
    differences in cheek, lip, brow and lower eyelid colour."""
    x,y = xy.T
    ax = abs(x)
    def region(cx,cy,rx,ry):
        return np.exp(-((ax-cx)/rx)**2 - ((y-cy)/ry)**2)
    centre = anchors[[13,14],1].mean()
    mouth = np.exp(-((x-anchors[13,0])/.53)**6-((y-centre)/.242)**4)
    eye = np.clip(region(.489,.025,.34,.125)*1.7,0,1)
    brow = region(.48,.275,.34,.115)
    nose = region(.132,anchors[2,1]+.03,.235,.081)
    protect = np.maximum.reduce([eye,mouth,brow,nose])
    face = ramp((.985-ax)/.255)*ramp((y+1.81)/.30)*ramp((.78-y)/.33)
    plain = (1-protect)*face
    light = rgb @ [.22,.68,.10]
    intensity = (skin @ [.22,.68,.10])
    tint = rgb - light[:,None]
    target = skin-intensity
    shadow = np.clip((intensity-light)/.33,0,1)
    rgb += (plain*(.28+.22*shadow))[:,None]*(target-tint)
    rgb += (plain*(.185+.086*shadow)*(intensity-light))[:,None]
    rgb += (plain*region(.545,-.365,.221,.183))[:,None]*[.014,-.005,-.003]
    if role=='paul':
        rgb += (plain*ramp((-y-.90)/.412))[:,None]*[-.013,.002,.008]
    if role=='luke':
        rgb += (plain*region(.73,.065,.115,.344))[:,None]*(skin*.955-rgb)*.60
    if role=='maria':
        forehead = ramp((y-.325)/.095)*ramp((.805-y)/.202)*ramp((.749-ax)/.231)
        rgb += forehead[:,None]*(skin*.993-rgb)*.67
    if role=='luna':
        rgb += (region(.487,-.881,.135,.182)*ramp((ax-.291)/.213))[:,None]*(skin*.954-rgb)*.432
    # Ease the dark blotches in the shadow under the nose, retaining the
    # individual nostril contour supplied by the additional relief.
    shadow = ramp((intensity-light-.116)/.263)
    rgb += (nose*shadow)[:,None]*(skin*.77-rgb)*.204
    if role=='luke':
        # Open shade under a child's short nose without filling the nares.
        tip = np.exp(-((x-anchors[2,0])/.274)**4-((y-anchors[2,1]+.008)/.081)**2)
        rgb += (tip*shadow)[:,None]*(skin*.855-rgb)*.39
    orbital = region(.54,.158,.329,.153)
    underbrow = ramp((y-.055)/.064)*ramp((.253-y)/.060)
    rgb += (orbital*underbrow)[:,None]*(skin*.913-rgb)*.23
    # Keep reflected cheek colour in the lower half of the jaw and remove
    # the pale cast carried over from side-lit references.
    jaw = ramp((-y-1.064)/.333)*ramp((1.025-ax)/.18)
    rgb += (jaw*(1-mouth))[:,None]*(skin*.947-rgb)*.36
    return rgb


def lip_contact(coords, anchors, role, rgb, dz):
    """For the quietest smile let the lips meet. The old opening becomes
    the inner vermilion line. Avoid drawing a white slit of compressed teeth."""
    if role != 'paul':
        return
    x,y = coords.T
    top = line(anchors,[78,191,80,81,82,13,312,311,310,415,308],x)
    low = line(anchors,[78,95,88,178,87,14,317,402,318,324,308],x)
    mid = .536*top+.464*low + .006*np.sin(17*x+.6)
    w = (anchors[308,0]-anchors[78,0])*.5
    u = abs((x-anchors[[308,78],0].mean())/w)
    boundary = ramp((1.086-u)/.179)
    inside = ramp((top-y+.052)/.050)*ramp((y-low+.061)/.065)*boundary
    d = (y-mid)/(.017+.297*np.maximum(top-low,0))
    lip = np.array([.624,.341,.303]) - .004*np.tanh(3*d[:,None])
    seam = np.exp(-(d/.426)**2)
    line_color = np.array([.289,.131,.109])
    lip += seam[:,None]*(line_color-lip)
    lip *= (1-.13*np.minimum(1,u**3))[:,None]
    # Keep a little of the striated texture on the natural lip edge.
    lip += (.062*np.clip(abs(d),0,1))[:,None]*(rgb-lip)
    rgb += inside[:,None]*(lip-rgb)
    dz += inside*(.009-.016*seam-dz)


def neck_and_ear(pos,col,skin):
    """Blend the material at the transition to the Tripo neck and ears.
    Respect hair, ear shadows and the separate garment topology."""
    x,y,z=pos.T
    warm=ramp((col[:,0]-.15)/.21)*ramp((col[:,0]-col[:,2]-.05)/.135)
    neck=ramp((-y-1.272)/.563)*ramp((z+1.881)/.652)*ramp((.908-abs(x))/.32)*warm
    ear=ramp((abs(x)-.964)/.189)*ramp((y+.841)/.25)*ramp((.136-y)/.184)*warm
    target=g.color_linear(skin)
    col += neck[:,None]*(.38*target-.392*col)
    col += ear[:,None]*.284*(target*[1.,.931,.945]-col)
    # Bring some red back to the silhouette without a red rim on hair.
    col += ear[:,None]*[.017,-.002,.004]
