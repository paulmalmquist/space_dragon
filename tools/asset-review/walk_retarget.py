"""Fit the captured walk to the private, clothed Genesis 9 court study, in metres."""
from pathlib import Path
import sys
import json
from math import cos, sin, sqrt, exp, atan2, pi

import bpy
import numpy as np
from mathutils import Matrix, Vector as V

sys.path.insert(0,str(Path(__file__).resolve().parent))
from walk_studio import rx,ry,rz,ease,UNIT,Z,soles
from walk_clothes import refit_shorts

STRIDE = 1.335
PERIOD = 31
COUNT = 155
SIDES = (('Left','l_',1),('Right','r_',-1))


def sole_points(scene):
    # Vertices in both foot and toe spaces with the actual skin weights.
    info = {}
    for name,prefix,side in SIDES:
        shoe = scene.objects['Sneaker.'+name[0]]
        vertices = []
        for v in shoe.data.vertices:
            g = {shoe.vertex_groups[w.group].name:w.weight for w in v.groups}
            if 'Outsole' in g:
                vertices.append((*v.co,g.get(prefix+'toes',0.)))
        info[name] = np.array(vertices)
    return info


def support(rest,shoe,pre,side,foot,stride=STRIDE):
    phase,angle,bend,progress,lift,knee_x,ankle_x = foot
    # The sneaker is aligned to the ankle-to-toe axis of the rest skeleton.
    toe_out = side*.086
    heel = rz(toe_out) @ rx(angle) @ rz(-side*.2752)
    toes = rz(side*.2752) @ rx(-bend) @ rz(-side*.2752)
    ankle = rest(pre+'foot')
    toe = rest(pre+'toes')
    pts = shoe[:,:3]
    pts = pts + shoe[:,3:]*((pts-toe) @ np.array(toes).T+toe-pts)
    pts = (pts-ankle) @ np.array(heel).T
    # Keep the heel fixed while the toe lowers and pivot over the ball
    # during push-off. Apply the captured horizontal travel once per stride.
    pivot_y = -.136 if angle>=0 else .042
    rolling = pivot_y*(1.-cos(angle))-.086*sin(angle)
    spread = side*.055 + ankle_x*.6*ease((phase-17)/4)*(1.-ease((phase-24)/6))
    pos = V((spread,(phase/PERIOD-progress)*stride-.312*(stride/STRIDE),lift-float(pts[:,2].min())+.00015))
    pos += rz(toe_out) @ V((0,rolling,0))
    return pos,heel,toes,knee_x


def targets(scene,rest,take,stride=STRIDE):
    shoes = sole_points(scene)
    rows = []
    ceiling = []
    for frame in take:
        yaw,lean = frame['hips']
        pelvis = rz(.96*yaw) @ ry(.63*lean)
        dx,dy,dz = frame['shift']
        offset = V((1.55*dx,.59*dy,-.002+1.20*dz))
        legs = []
        high = 1.
        for name,pre,side in SIDES:
            foot,heel,toes,knee_x = support(rest,shoes[name],pre,side,frame[name+'foot'],stride)
            hip,knee,ankle = (rest(pre+k) for k in ('thigh','shin','foot'))
            joint = rest('pelvis')+pelvis@(hip-rest('pelvis'))
            a,b = knee-hip,ankle-knee
            delta = foot-joint-offset
            max_d = a.length+b.length-.002
            high = min(high,foot.z-joint.z+sqrt(max_d**2-delta.x**2-delta.y**2))
            legs.append((pre,side,a,b,joint,foot,heel,toes,knee_x))
        rows.append((pelvis,offset,legs))
        ceiling.append(high)
    # Lower the pelvis smoothly ahead of extension. A local hard clamp here
    # produces a visible bob and a sudden locked knee at heel strike.
    limits = np.array(ceiling)
    desired = np.array([r[1].z for r in rows])
    h = desired.copy()
    for j in range(100):
        # Minimize departure from captured height and second differences.
        grad = h-desired + 4.*(6*h-4*(np.roll(h,1)+np.roll(h,-1))+np.roll(h,2)+np.roll(h,-2))
        h = np.minimum(limits,h-.025*grad)
    h -= .0018
    for i,row in enumerate(rows):
        row[1].z = float(h[i])
    print('pelvis mm',np.round(h*1000).astype(int),'limits',np.round(limits*1000).astype(int))
    smooth_contacts(rows,take)
    return rows


def smooth_contacts(rows,take):
    """Fit the pelvis and free shoe arcs jointly over two full strides.

    A pointwise foot lock can still snap the knee as the leg nears full
    extension. Use a periodic, damped least-squares fit on joint angles.
    No horizontal or vertical freedom for a planted shoe.
    """
    n = len(rows)
    identity = np.eye(n)
    d2 = np.roll(identity,1,0)+np.roll(identity,-1,0)-2*identity
    d3 = np.roll(d2,-1,0)-d2
    # Per-frame freedoms are pelvis y,z, followed by swing shoe y,z for
    # each side. Corrections are in standard deviations of the fit.
    axis = np.eye(n*6).reshape(6,n,6*n)
    axes = axis.copy()
    axes[0] *= .012
    axes[1] *= .009
    for j,(name,_,_) in enumerate(SIDES):
        clearance = np.array([f[name+'foot'][4] for f in take])
        axes[2+2*j] *= np.clip(clearance/.016,0,1)[:,None]*.018
        axes[3+2*j] *= np.minimum(.009,clearance*.32)[:,None]
    kk = axes.reshape(-1,n*6)
    active = np.any(kk!=0,axis=0)
    axes = axes[:,:,active]
    m = int(active.sum())
    w = np.zeros(m)
    def solve(step):
        values = [w]
        design = [np.eye(m)]
        def residual(v,j,sigma):
            values.append(v/sigma)
            design.append(j/sigma)
        # Keep the hip trajectory flowing and the corrections smooth.
        for j,scale in enumerate((.0023,.003,.015,.007,.015,.007)):
            base = np.array([row[1][j+1] for row in rows]) if j<2 else 0.
            residual(d2@(axes[j]@w+base),d2@axes[j],scale)
        for j in range(2):
            off = np.array([r[2][j][5]-r[2][j][4]-r[1] for r in rows])
            ay,az = axes[2+2*j]-axes[0],axes[3+2*j]-axes[1]
            y = off[:,1]+ay@w
            z = off[:,2]+az@w
            a,b = (v.length for v in rows[0][2][j][2:4])
            c = (np.square(off[:,0])+y*y+z*z-a*a-b*b)/(2*a*b)
            knee = np.arccos(np.clip(c,-1,.996))
            dk = -(y[:,None]*ay+z[:,None]*az)/(a*b*np.sin(knee)[:,None])
            line = np.arctan2(-y,-z)
            dl = (z[:,None]*ay-y[:,None]*az)/(y*y+z*z)[:,None]
            # A soft extension limit keeps the pole vector well defined.
            tight = c>.985
            residual(c[tight]-.985,(y[:,None]*ay+z[:,None]*az)[tight]/(a*b),.002)
            phase = [f[SIDES[j][0]+'foot'][0] for f in take]
            # Bias stance toward an extended leg while preserving a small
            # amount of flexion through contact, loading and midstance.
            support = np.interp(phase,[0,1,3,5,8,11,13,15,17,20,23,25,27,29,30,31],
                       [12,15,20,19,13,9,13,23,34,55,62,53,35,19,13,12])
            residual(knee-np.radians(support),dk,.052)
            residual(d2@knee,d2@dk,.041)
            residual(d3@knee,d3@dk,.024)
            for sign in (.51,-.49):
                f,df = line+sign*knee,dl+sign*dk
                residual(d2@f,d2@df,.028)
                residual(d3@f,d3@df,.017)
        mat = np.vstack(design)
        update = np.linalg.solve(mat.T@mat+.05*np.eye(m),mat.T@np.concatenate(values))
        w[:] -= step*update
    for _ in range(9):
        solve(.58)
    yy,zz,ly,lz,ry,rz = axes@w
    for i,(_,offset,legs) in enumerate(rows):
        offset.y += yy[i]
        offset.z += zz[i]
        for leg,y,z in zip(legs,(ly,ry),(lz,rz)):
            foot = leg[5]
            foot.y += float(y[i])
            foot.z += float(z[i])
            assert (foot-leg[4]-offset).length < leg[2].length+leg[3].length-.0004
    print('Peak displacement mm',np.max(np.abs(axes@w),axis=1)*1000)


def pose(rig,rest,frame,previous,src,row,clearance=.072):
    bones = rig.data.bones
    def rot(name,rel):
        r = bones[name].matrix_local.to_3x3()
        q = (r.transposed() @ rel @ r).to_quaternion()
        if name in previous and q.dot(previous[name])<0:
            q.negate()
        previous[name] = q.copy()
        b = rig.pose.bones[name]
        b.rotation_quaternion = q
        b.keyframe_insert('rotation_quaternion',frame=frame,group=name)

    pelvis,offset,legs = row
    ctrl = rig.pose.bones['hip']
    ctrl.location = bones['hip'].matrix_local.to_3x3().transposed() @ offset
    ctrl.keyframe_insert('location',frame=frame,group='hip')
    rot('pelvis',pelvis)
    for pre,side,a,b,joint,foot,heel,toes,kx in legs:
        line = foot-joint-offset
        along = (a.length_squared-b.length_squared+line.length_squared)/(2*line.length)
        axis = line.normalized()
        pole = V((.084*side+1.85*kx,-1.,0.))
        bow = (pole-axis*axis.dot(pole)).normalized()
        femur = axis*along+bow*sqrt(max(0.,a.length_squared-along**2))
        upper = a.rotation_difference(femur).to_matrix()
        lower = b.rotation_difference(line-femur).to_matrix()
        rot(pre+'thigh',pelvis.transposed() @ upper)
        rot(pre+'shin',upper.transposed() @ lower)
        rot(pre+'foot',lower.transposed() @ heel)
        rot(pre+'toes',toes)

    yaw,lean = src['chest']
    sx,sy = src['spine']
    # Distribute trunk flexion, then allow independent scapular motion.
    chest = rz(1.12*yaw-.17*src['hips'][0]) @ ry(lean*.48+sx*.31) @ rx(.043-.68*sy)
    def fraction(mat,w):
        return UNIT.to_quaternion().slerp(mat.to_quaternion(),w).to_matrix()
    for i,w in enumerate((.19,.25,.3,.26),1):
        rot('spine'+str(i),fraction(chest,w))
    hx,hy = src['look']
    head = rz(.29*yaw+.028*sin(frame*.04)) @ ry(.33*hx) @ rx(.003-.47*hy)
    for k,w in (('neck1',.42),('neck2',.35),('head',.23)):
        rot(k,fraction(chest.transposed()@head,w))

    for name,pre,side in SIDES:
        a,b,w,spread,fl = src[name+'arm']
        shoulder = rz(.18*side*(a-.11)) @ ry(.30*lean)
        rot(pre+'shoulder',shoulder)
        def direction(angle,lateral):
            return V((lateral,sin(angle),-cos(angle))).normalized()
        arm = direction(a,spread)
        fore = direction(b,fl)
        # Soft clearance around the fitted hip and the rib cage.
        reach = .245*arm.x*side+.26*fore.x*side
        d = clearance-reach
        more = .5*(d+sqrt(d*d+.00009))
        # Clear the outside seam on the backswing, and bring the palm
        # back in towards centre as it travels ahead of the hip.
        u = src[name+'foot'][0]
        distance = (u-23.6+15.5)%31.-15.5
        more += .022*exp(-.5*(distance/2.25)**2)
        fl -= side*.19*ease((-b-.37)/.38)
        arm = direction(a,spread+side*more*2.50)
        fore = direction(b,fl+side*more*1.31)
        hum = rest(pre+'forearm')-rest(pre+'upperarm')
        rad = rest(pre+'hand')-rest(pre+'forearm')
        upper = hum.rotation_difference(arm).to_matrix()
        lower = rad.rotation_difference(fore).to_matrix()
        rot(pre+'upperarm',(chest@shoulder).transposed()@upper)
        rot(pre+'forearm',upper.transposed()@lower)
        rot(pre+'hand',lower.transposed() @ rx(.06+.51*w) @ rz(.37*side) @ lower)
        for finger,flex in (('index',.44),('mid',.59),('ring',.67),('pinky',.72)):
            for j,f in enumerate((.74,1.,.54),1):
                k = pre+finger+str(j)
                u = bones[k].matrix_local.to_3x3()
                rot(k,u @ rx(flex*f*(1.+.08*b)) @ u.transposed())


def bake(scene,take):
    rig = scene.objects['Ty for Genesis 9']
    assert rig.parent.name=='Walker' and len(rig.pose.bones)==236
    root = rig.parent
    camera = scene.camera
    scale = rig.scale.x
    assert abs(scale-.96683)<.001
    for ob in [rig,root,camera]:
        ob.animation_data_clear()
    for b in rig.pose.bones:
        b.matrix_basis = Matrix.Identity(4)
    root.rotation_euler = (0.,0.,0.)
    def rest(name):
        return rig.data.bones[name].head_local.copy()
    data = targets(scene,rest,take)
    scene.frame_start,scene.frame_end = 1,COUNT
    scene.render.fps,scene.render.fps_base = 30,1.
    scene.render.resolution_x,scene.render.resolution_y=576,720
    prev = {}
    # One dolly from three-quarter front to an unobstructed side view.
    camera.data.lens = 56
    for i in range(COUNT+1):
        index = (i+6)%len(take)
        pos = V((-.42,3.3-scale*STRIDE*i/PERIOD,0.))
        root.location = pos
        root.keyframe_insert('location',frame=i+1)
        pose(rig,rest,i+1,prev,take[index],data[index])
        angle = -.17-.34*ease(i/72.)-1.04*ease((i-38.)/76.)
        focus = pos+V((0,-.035,.86))
        camera.location = pos + rz(angle) @ V((0.,-3.76,1.04))
        camera.rotation_euler = (focus-camera.location).to_track_quat('-Z','Y').to_euler()
        camera.keyframe_insert('location',frame=i+1)
        camera.keyframe_insert('rotation_euler',frame=i+1)
    scene.frame_set(1)
    scene['review'] = 'Generic Ty in courtyard | CMU Graphics Lab 08_03 | private review'
    scene.render.use_persistent_data = True
    scene.cycles.samples = 3
    scene.cycles.max_bounces = 3


def main():
    source,take,out = map(Path,sys.argv[sys.argv.index('--')+1:])
    assert not out.exists() and bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    bpy.ops.wm.open_mainfile(filepath=str(source.resolve()),load_ui=False,use_scripts=False)
    scene=bpy.context.scene
    assert scene.get('review','').startswith('Generic Ty, local courtyard')
    refit_shorts(scene,scene.objects['Ty for Genesis 9'])
    bake(scene,json.loads(take.read_text()))
    scene.render.filepath='//Frames/Stride-'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(out.resolve()),compress=True,relative_remap=True)


if __name__=='__main__':
    main()
