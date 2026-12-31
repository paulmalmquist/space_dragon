"""Static viewport colours for an offline Cycles rig. No scene lighting changes."""
from pathlib import Path
import sys
import bpy
import numpy as np


def style(shading):
    shading.light = 'STUDIO'
    shading.studio_light = 'outdoor.sl'
    shading.color_type = 'VERTEX'
    shading.show_specular_highlight = False
    shading.show_cavity = True
    shading.cavity_type = 'WORLD'
    shading.curvature_ridge_factor = 0.
    shading.cavity_ridge_factor = 0.
    shading.cavity_valley_factor = .68
    shading.show_object_outline = False
    shading.background_type = 'WORLD'


def tint(ob):
    me = ob.data
    if not me.materials or not len(me.loops):
        return
    ids = np.repeat([p.material_index for p in me.polygons],[p.loop_total for p in me.polygons])
    rgba = np.array([m.diffuse_color[:] for m in me.materials],dtype='f')[ids]
    if ob.name=='Ty for Genesis 9 Mesh':
        uv = np.zeros(len(me.loops)*2,dtype='f')
        me.uv_layers.active.data.foreach_get('uv',uv)
        uv = uv.reshape(-1,2) % 1.
        for k,mat in enumerate(me.materials):
            if 'four maps' not in mat.name:
                continue
            # Sample only the supplied skin albedo at the original UVs.
            im = mat.node_tree.nodes.active.image
            w,h = im.size
            buf = np.empty(w*h*4,dtype='f')
            im.pixels.foreach_get(buf)
            x,y = ((uv[ids==k]*[w,h]).astype(int)%[w,h]).T
            color = buf.reshape(-1,4)[x+y*w,:3]
            del buf
            print('Preview pigment',mat.name,np.median(color,axis=0),flush=True)
            rgba[ids==k,:3] = color**1.38*[1.41,.935,.806]
    if ob.name=='Genesis 9 Eyes Mesh':
        p = np.array([v.co[:] for v in me.vertices])
        p *= np.array(ob.matrix_world.to_scale())*1000.
        centre, height, width, stretch = ob.get('iris_preview', (31.25,1547.475,1.,1.))
        x = (np.abs(p[:,0])-centre)/width
        z = (p[:,2]-height)/stretch
        radius = np.hypot(x,z)
        iris = np.clip((6.0-radius)/.65,0.,1.)[:,None]
        pupil = np.clip((2.47-radius)/.6,0.,1.)[:,None]
        c = np.array([.55,.524,.49])*(1.-iris) + np.array(ob.get('iris_color', (.052,.081,.102)))*iris
        c *= 1.-.97*pupil
        c[np.hypot(p[:,0]-np.sign(p[:,0])*centre+1.52,z-1.55)<.69] = 1.
        rgba[:,:3] = c[[a.vertex_index for a in me.loops]]
    rgba[:,3] = 1
    attr = me.color_attributes.new(name='Studio preview',type='FLOAT_COLOR',domain='CORNER')
    attr.data.foreach_set('color',rgba.ravel())
    me.color_attributes.active_color = attr


def configure(scene):
    # Workbench cannot render transparent lash cards or a refractive cornea.
    # Hide only the cards and clear tear film in the viewport, retain in Cycles.
    for key in ('Genesis 9 Eyelashes Mesh','Genesis 9 Tear Mesh'):
        scene.objects[key].hide_viewport = True
    for ob in scene.objects:
        if ob.type=='MESH' and not ob.hide_viewport:
            tint(ob)
    scene.world.color = (.47,.67,.89)
    style(scene.display.shading)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                area.spaces.active.shading.type = 'SOLID'
                style(area.spaces.active.shading)
    scene['viewport'] = 'Studio preview'


if __name__=='__main__':
    dst, png, folder = map(Path,sys.argv[sys.argv.index('--')+1:])
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    assert not dst.exists() and not png.exists()
    source = folder if folder.is_file() else folder/'Courtyard.blend'
    bpy.ops.wm.open_mainfile(filepath=str(source.resolve()),load_ui=False,use_scripts=False)
    scene = bpy.context.scene
    assert scene.get('review','').startswith('Generic Ty')
    configure(scene)
    bpy.ops.wm.save_as_mainfile(filepath=str(dst),compress=True,relative_remap=True)
    scene.frame_set(5)
    for key in ('Genesis 9 Eyelashes Mesh','Genesis 9 Tear Mesh'):
        scene.objects[key].hide_render = True
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.render.filepath = str(png)
    bpy.ops.render.render(write_still=True)
