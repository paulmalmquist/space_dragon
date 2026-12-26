# Where the pod came down: how much of the lawn it tore up, in one place for every tool.
import numpy as np
AT=(5.55,3.75)
def torn(x,z):
    """0 is untouched lawn, 1 is bare soil. Ragged on purpose, with streaks thrown outward."""
    x=np.asarray(x,float); z=np.asarray(z,float); dx,dz=x-AT[0],z-AT[1]; d=np.hypot(dx,dz); a=np.arctan2(dz,dx)
    edge=1.02+.10*np.sin(3*a+.6)+.07*np.sin(5*a+2.1)+.05*np.sin(9*a+.4)+.035*np.sin(17*a+1.3)
    core=np.clip((edge-d)/.22+.5,0,1); core=core*core*(3-2*core)
    ray=np.clip(.5+.5*np.sin(11*a+1.7+.8*np.sin(4*a)),0,1)**5*.8+np.clip(.5+.5*np.sin(23*a+.3),0,1)**8*.45
    thrown=ray*np.clip(1-(d-edge)/.62,0,1)*(d>edge*.9)
    return np.clip(np.maximum(core,thrown),0,1)
