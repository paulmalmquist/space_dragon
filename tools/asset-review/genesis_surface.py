"""A matched skin-only comparison on a static, clothed Ty portrait."""
import bpy
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from tutorial_skin import Graph


def adjust(mat):
    t = mat.node_tree
    b = t.nodes['Skin']
    g = Graph(t)
    # Preserve the R and SO map encodings from the tutorial. Restrict their
    # influence rather than washing out the portrait with a larger fill light.
    r = b.inputs['Roughness'].links[0].from_socket
    tex = g.make('TexCoord','Local skin coordinates', -1240,-1130)
    pos = tex.outputs['Object']
    def math_op(kind, a, v, title, x, y):
        n = g.make('Math',title,x,y)
        n.operation = kind
        g.put(n,0,a)
        g.put(n,1,v)
        return n.outputs[0]
    limit = math_op('MULTIPLY',r,.39,'Preserve skin variation',-730,-810)
    sat = math_op('ADD',limit,.389,'Soften highlights',-469,-825)
    small = g.noise(pos,'Dry and oily patches',-966,-1111,428.,2.2)
    micro = math_op('SUBTRACT',small,.5,'Centre',-691,-1130)
    micro = math_op('MULTIPLY',micro,.154,'Break up reflection',-451,-1120)
    g.put(b,'Roughness',math_op('ADD',sat,micro,'Local roughness',-158,-874))
    g.put(b,'IOR',1.367)
    ramp = t.nodes['Pore reflection'].color_ramp
    ramp.interpolation = 'LINEAR'
    for e,uv in zip(ramp.elements,[(.008,.252),(.45,.065)]):
        e.position=uv[0]
        e.color=(uv[1],uv[1],uv[1],1.)
    g.put(b,'Subsurface Scale',.00113)
    for e,v in zip(t.nodes['Scattering mask'].color_ramp.elements,(.76,.204)):
        e.color=(v,v,v,1.)
    # We keep the real 4K pore normal. Add only low-amplitude variation to
    # pigmentation and make the original pigmentation map slightly stronger.
    t.nodes['Tangent space'].inputs['Strength'].default_value=1.07
    t.nodes['Diffuse adjustment'].inputs[2].default_value=.052
    patch = g.noise(pos,'Fine colour variation',-949,-1500,198.,3.)
    dye = g.ramp(patch,'Soft pigment',-633,-1469,(.238,.78),(.751,1.))
    color = b.inputs['Base Color'].links[0].from_socket
    g.put(b,'Base Color',g.multiply(color,dye,'Pigment strength',124,799,.21))
    mat['surface'] = 'R times 0.39 plus 0.389, regional breakup, SO specular 0.065 to 0.252'


def main():
    root, src, target = sys.argv[sys.argv.index('--')+1:]
    assert src in ('Neutral','Smile','Portrait') and target.isalnum()
    p = Path(root).resolve()
    assert not (p/(target+'.png')).exists() and not (p/(target+'.blend')).exists()
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    bpy.ops.wm.open_mainfile(filepath=str(p/(src+'.blend')),load_ui=False,use_scripts=False)
    scene=bpy.context.scene
    assert scene.get('review','').startswith('Genesis 9 stock')
    for key in ('G9 Base Shirt Mesh','G9 Base Shorts Mesh'):
        assert not scene.objects[key].hide_render
    ob=scene.objects['Ty for Genesis 9 Mesh']
    for region in ('Head','Body'):
        adjust(ob.material_slots[f'Ty | {region} | four maps'].material)
    scene.render.filepath=str(p/(target+'.png'))
    bpy.ops.wm.save_as_mainfile(filepath=str(p/(target+'.blend')),compress=True)
    bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    main()
