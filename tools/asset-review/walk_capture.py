"""Convert the 120 Hz CMU walk to world joint positions in metres, Z up."""
from pathlib import Path
import sys
import hashlib
import json

import numpy as np
from scipy.spatial.transform import Rotation
from scipy.ndimage import gaussian_filter1d

SOURCE = '341df8c3b8d99976e8fe320ddc3e1cd764f55ecac3165e69df07ef0e439b5ca5'


def read(path):
    raw = path.read_bytes()
    assert hashlib.sha256(raw).hexdigest() == SOURCE
    header, data = raw.decode('ascii').split('MOTION')
    frames = np.loadtxt(data.strip().splitlines()[2:])[1:]  # discard bind pose
    # A proper basis change. +X left, -Y forward, +Z up.
    basis = np.array([[1,0,0],[0,0,-1],[0,1,0]])
    stack, points, rotations = [], {}, {}
    i = 3
    for row in header.splitlines():
        t = row.split()
        if not t:
            continue
        if t[0] in ('ROOT','JOINT','End'):
            key = t[1] if t[0]!='End' else stack[-1]+'Tip'
        elif t[0]=='{':
            stack.append(key)
        elif t[0]=='}':
            stack.pop()
        elif t[0]=='OFFSET':
            if len(stack)==1:
                points[key] = frames[:,:3] @ basis.T
            else:
                p = stack[-2]
                points[key] = points[p] + rotations[p] @ np.array(t[1:],float)
        elif t[0]=='CHANNELS':
            assert t[-3:]==['Zrotation','Yrotation','Xrotation']
            parent = rotations[stack[-2]] if len(stack)>1 else basis
            rotations[key] = parent @ Rotation.from_euler('ZYX',frames[:,i:i+3],degrees=True).as_matrix()
            i += 3
    assert frames.shape==(353,i)
    return {k:v*.05644444 for k,v in points.items()}


def motion(path):
    """Two measured strides, 62 poses at 30 fps. Blend only the overlap."""
    d = read(path)
    t = np.arange(62) * (247/62)
    frame = np.arange(len(d['Hips']))
    def sample(a):
        # Overlap in the middle of stance where tracking error is lowest.
        aa = gaussian_filter1d(a, 2.6, axis=0)
        w = np.clip((t-3.)/35.,0,1)
        w = w*w*(3-2*w)
        return np.array([(1-w)*np.interp(t+270,frame,x)+w*np.interp(t+23,frame,x)
                         for x in np.atleast_2d(aa.T)]).T.squeeze()
    hips = d['Hips']
    weight = sample(hips-gaussian_filter1d(hips,37,axis=0,mode='nearest'))
    # Use the mean of the two hip sockets as the lower-body pivot.
    center = .5*(d['LeftUpLeg']+d['RightUpLeg'])
    weight[:,1] = sample(hips[:,1] - np.polyval(np.polyfit(frame,hips[:,1],1),frame))
    weight -= weight.mean(axis=0)
    out = {'shift':weight}
    for name,pair in (('hips','UpLeg'),('chest','Arm')):
        v = sample(d['Left'+pair]-d['Right'+pair])
        orient = np.stack([np.arctan2(v[:,1],v[:,0]),-np.arctan2(v[:,2],v[:,0])],1)
        out[name] = orient-orient.mean(axis=0)
    for k,pair in (('spine','Neck1'),('look','HeadTip')):
        vec = sample(d[pair]-hips)
        slope = vec[:,:2]/vec[:,2:]
        out[k] = slope-slope.mean(axis=0)
    for side,tag in ((1,'Left'),(-1,'Right')):
        def vec(a,b):
            return sample(d[tag+b]-d[tag+a])
        upper,lower,hand = vec('Arm','ForeArm'),vec('ForeArm','Hand'),vec('Hand','HandIndex1')
        def pitch(v):
            return np.arctan2(v[:,1],-v[:,2])
        ua,fa,wa = map(pitch,(upper,lower,hand))
        # Retain the actor's delayed elbow and wrist arcs while adapting the
        # length ratio and relaxed bend to the longer Genesis forearms.
        a = .75*(ua-ua.mean())+.118
        b = .60*(fa-fa.mean())-.228
        fore = a - np.logaddexp((a-b)*18, .15*18)/18
        out[tag+'arm'] = np.stack([a,fore,np.clip(wa-fa,-.38,.38)*.33,
                       side*.155+.58*(upper[:,0]-upper[:,0].mean())/.275,
                       side*.024+.45*(lower[:,0]-lower[:,0].mean())/.18],1)
        ankle = sample(d[tag+'Foot']-center)
        pole = vec('UpLeg','Leg')
        foot = vec('Foot','ToeBase')
        theta = np.arctan2(-foot[:,2],-foot[:,1])-.214
        # Calibrate the shoe's flat interval using the measured stationary
        # portion of this take. Keep the two successive strides distinct.
        s = (np.arange(62) - (0 if side==1 else 15.5)) % 31
        roll = np.maximum(theta-.061,0.)*.79
        roll *= np.interp(s,[0,8,11,16,19,24,31],[0,0,1,1.21,1.,.94,0])
        heel = np.minimum(theta+.028,0.)*(.46 if side==1 else .58)
        angle = gaussian_filter1d(roll+heel,.48,mode='wrap')
        angle[np.abs(angle)<.007] = 0
        bend = np.maximum(angle,0)*np.interp(s,[0,16,18,20,22,26,31],[1,1,.79,.4,.1,0,0])
        # Progress of the swinging ankle relative to the world. Use the
        # captured trajectory with a smooth constraint on both ends.
        raw = ankle[:,1]+weight[:,1]
        progress = np.zeros(62)
        span = 3.1455/2
        s0 = (s>3)&(s<12)
        rest = np.median(raw[s0]-span*s[s0]/31)
        progress[s>16] = (s/31 + (rest-raw)/span)[s>16]
        # Remove the displacement due to rolling. The ankle transform adds
        # it back about the moving heel and forefoot fulcrums in the bake.
        progress += np.interp(s,[0,16,18,20,22,26,29,31],[0,0,-.062,-.069,-.054,.003,.010,0])
        progress *= np.interp(s,[0,16,17,19,31],[0,0,.20,1,1])
        progress += (1-progress)*np.interp(s,[0,27,28,29,30,31],[0,0,.05,.27,.81,1])
        progress = np.clip(progress,0,1)
        progress = gaussian_filter1d(progress-s/31,.87,mode='wrap')+s/31
        progress *= np.clip((s-16.5)/2.,0,1)**2*(3-2*np.clip((s-16.5)/2.,0,1))
        progress += (1-progress)*np.clip((s-29.3)/1.7,0,1)**1.6
        progress = np.clip(progress,0,1)
        lift = ankle[:,2]+weight[:,2]
        lift -= np.median(lift[(s>4)&(s<10)])
        # Clearance is measured from the lowest moving lug, not the ankle.
        clearance = np.interp(s,[0,16,17,18,19,20,21,23,24,25,26,27,28,29,30,31],
                              [0,0,0,.002,.013,.031,.042,.035,.025,.016,.014,.023,.035,.031,.012,0])
        clearance *= np.clip(.78+1.65*lift,.79,1.14)
        clearance = gaussian_filter1d(clearance,.58,mode='wrap')
        clearance[(s<=17)|(s>=30.9)] = 0
        out[tag+'foot'] = np.stack([s,angle,bend,progress,clearance,
            pole[:,0]-pole[:,0].mean(),ankle[:,0]+weight[:,0]-ankle[:,0].mean()-weight[:,0].mean()],1)
    return [{k:v[i].tolist() for k,v in out.items()} for i in range(len(t))]


if __name__=='__main__':
    source, dest = map(Path,sys.argv[1:])
    dest.write_text(json.dumps(motion(source),indent=1))
