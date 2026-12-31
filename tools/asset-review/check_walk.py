"""Verify the local rig and controller without sending input to the desktop."""
from pathlib import Path
import hashlib
import json
from time import perf_counter,monotonic
from types import SimpleNamespace as NS
import sys

import bpy
import numpy as np

sys.path.insert(0,str(Path(__file__).resolve().parent))
from walk_studio import soles, COUNT, PERIOD
from walk_keys import VIEW3D_OT_courtyard_walk as Op


class SimulatedWindow:
    def event_timer_add(self,t,window):
        self.timer = object()
        return self.timer

    def event_timer_remove(self,t):
        assert t is self.timer
        self.timer = None

    def modal_handler_add(self,op):
        self.op = op


class Controller:
    execute, present, viewport = Op.execute, Op.present, Op.viewport
    modal, reset, header, cancel = Op.modal, Op.reset, Op.header, Op.cancel


def controls(scene):
    wm = SimulatedWindow()
    area = next(a for a in bpy.context.screen.areas if a.type=='VIEW_3D')
    ctx = NS(scene=scene,screen=bpy.context.screen,window_manager=wm,window=None,
             space_data=area.spaces.active,area=area,
             region=next(r for r in area.regions if r.type=='WINDOW'))
    walker = scene.objects['Walker']
    scene.frame_set(50)
    def state():
        return [(ob.animation_data.action.name,ob.animation_data.action_slot.identifier,
                 tuple(ob.location),tuple(ob.rotation_euler)) for ob in (scene.camera,walker)]
    old = state()
    op = Controller()
    def event(key,value='PRESS'):
        return op.modal(ctx,NS(type=key,value=value,is_repeat=False))
    def advance(n):
        for _ in range(n):
            op.last_tick = monotonic()-1./24
            event('TIMER')
            bpy.context.view_layer.update()
    assert op.execute(ctx)=={'RUNNING_MODAL'}
    assert ctx.space_data.shading.color_type=='VERTEX'
    assert not walker.animation_data.action and not scene.camera.animation_data.action
    orig = walker.location.copy()
    event('W')
    start = perf_counter()
    advance(PERIOD)
    elapsed = perf_counter()-start
    travel = orig.y-walker.location.y
    assert abs(travel - 1.16*op.rig.matrix_world.to_scale().x)<.012 and not op.walk.view
    event('A')
    advance(9)
    assert walker.location.x>orig.x+.06 and walker.rotation_euler.z>0
    event('WINDOW_DEACTIVATE')
    advance(7)
    assert op.walk.weight==0 and not op.walk.held
    for i in (1,2,0):
        event('C')
        assert op.walk.view==i
    event('R')
    assert (walker.location-orig).length<.0001
    assert event('ESC')=={'CANCELLED'} and wm.timer is None
    assert scene.frame_current==50 and old==state()
    return dict(simulated_stride_m=travel,tick_eval_time_s=elapsed,restored=True)


def main():
    path,report = map(Path,sys.argv[sys.argv.index('--')+1:])
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()),load_ui=False,use_scripts=False)
    scene = bpy.context.scene
    assert scene.frame_end==COUNT and scene.render.fps==24
    assert scene.objects['Short chestnut crop'].parent_bone=='head'
    for im in bpy.data.images:
        if im.source=='FILE' and not im.packed_file:
            assert Path(bpy.path.abspath(im.filepath)).exists(), im.name
    body = scene.objects['Ty for Genesis 9 Mesh']
    for part in ('Head','Arms','Legs','Body'):
        m = body.material_slots[f'Ty | {part} | four maps'].material
        maps = [n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE']
        assert len(maps)==4 and all(im.packed_file and part in im.name for im in maps)
    heights, drift,root = [],[],[]
    outsole = []
    for name in ('Sneaker.L','Sneaker.R'):
        shoe = scene.objects[name]
        group = shoe.vertex_groups['Outsole'].index
        outsole.append([v.index for v in shoe.data.vertices if any(g.group==group for g in v.groups)])
    assert all(len(ids)==54 for ids in outsole)
    start = perf_counter()
    for j in range(COUNT):
        scene.frame_set(j+1)
        p = soles(scene)
        root.append(list(scene.objects['Walker'].location))
        heights.append(p[:,:,2].min(axis=1))
        if j:
            for k in range(2):
                q = ((j-k*13+6)%PERIOD)-6
                if -3<=q<=2:
                    drift.append(np.linalg.norm(p[k,outsole[k],:2]-last[k,outsole[k],:2],axis=1).max())
        last=p
    elapsed = perf_counter()-start
    contact = np.min(heights,axis=1)*1000.
    assert max(drift)<.002
    metrics = dict(path=path.name,sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                   frames=COUNT,seconds=COUNT/24.,pose_eval_time_s=elapsed,
                   metres=np.linalg.norm(np.diff(root,axis=0),axis=1).sum(),
                   lowest_mm=[float(contact.min()),float(contact.max())],flat_contact_pairs=len(drift),
                   max_flat_drift_mm=float(max(drift))*1000,peak_swing_mm=np.max(heights,axis=0).tolist())
    metrics['peak_swing_mm']=[v*1000 for v in metrics['peak_swing_mm']]
    print(metrics,flush=True)
    metrics.update(controls(scene))
    # The hip control is in rig units. Its correction is scaled by 0.966833.
    # Reconstruct the expected world clearance and separately check no penetration.
    scale = scene.objects['Ty for Genesis 9'].matrix_world.to_scale().z
    raw = np.loadtxt(path.parent/'ground.csv',delimiter=',')[:COUNT]
    expected = 1000.*(raw[:,1:3].min(axis=1)+raw[:,3]*scale)
    assert np.max(np.abs(contact-expected))<.005 and min(contact)>=0 and max(contact)<.2
    print('PASS',metrics,flush=True)
    report.write_text(json.dumps(metrics,indent=2))


if __name__=='__main__':
    main()
