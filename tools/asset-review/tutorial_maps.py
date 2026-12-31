"""Prepare the separate Daz material without distributing or guessing a figure.
Run on an empty, isolated Blender process. Optional files after the output are
the single head tile of D, NM, R and SO in that order.
"""
import bpy
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from tutorial_skin import Graph


def four_maps(paths):
    mat = bpy.data.materials.new('Head | four maps')
    mat.use_fake_user = True
    mat['tutorial'] = 'https://www.youtube.com/watch?v=Z0ea1XBzIx0&t=404s'
    mat['map_order'] = 'D sRGB, NM Non-Color, R sRGB, SO sRGB'
    mat['loaded_maps'] = len(paths)
    t = mat.node_tree
    t.nodes.clear()
    g = Graph(t)
    b = g.make('BsdfPrincipled', 'Skin', 420, 520)
    b.width = 250
    g.put(g.make('OutputMaterial', 'Surface', 775, 520), 0, b.outputs[0])
    g.put(b, 'IOR', 1.405)
    g.put(b, 'Subsurface Weight', 1.)
    g.put(b, 'Subsurface Radius', (1.,.42,.25))
    g.put(b, 'Subsurface Scale', .0014)
    inputs = []
    for i,(title,space) in enumerate((('D | diffuse','sRGB'),('NM | normal','Non-Color'),
                                       ('R | roughness','sRGB'),('SO | specular occlusion','sRGB'))):
        n = g.make('TexImage', title+' | '+space, -1100, 520-347*i)
        n.width = 292
        if paths:
            n.image = bpy.data.images.load(str(paths[i]),check_existing=False)
            n.image.source = 'FILE'
            n.image.colorspace_settings.name = space
            n.image.pack()
        inputs.append(n.outputs[0])
    bc = g.make('BrightContrast', 'Diffuse adjustment', -730, 520)
    g.put(bc, 0, inputs[0])
    g.put(bc, 1, -.006)
    g.put(bc, 2, .028)
    tint = g.multiply(bc.outputs[0], (.96, .948, .935, 1.), 'Complexion', -117, 520)
    g.put(b, 'Base Color',tint)
    split = g.make('SeparateColor','Blue channel',-457,245)
    g.put(split,0,bc.outputs[0])
    g.put(b, 'Subsurface Weight',g.ramp(split.outputs['Blue'],'Scattering mask',
                                        -122,201,(.05,1.),(.37,.215)))
    n = g.make('NormalMap','Tangent space',-521,-52)
    g.put(n, 'Color', inputs[1])
    g.put(b, 'Normal', n.outputs[0])
    g.put(b, 'Roughness', inputs[2])
    g.put(b, 'Specular IOR Level', g.ramp(inputs[3], 'Pore reflection',
                                          -140,-473,(.04,.525),(.8,.04)))
    return mat


if __name__ == '__main__':
    output, *maps = [Path(arg).resolve() for arg in sys.argv[sys.argv.index('--')+1:]]
    assert output.suffix=='.blend' and not output.exists()
    assert len(maps) in (0,4) and all(p.is_file() for p in maps)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.engine = 'CYCLES'
    four_maps(maps)
    output.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(output), compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(output), load_ui=False)
    tree = bpy.data.materials['Head | four maps'].node_tree
    b = tree.nodes['Skin']
    assert all(b.inputs[k].is_linked for k in ('Base Color','Normal','Roughness',
                                              'Subsurface Weight','Specular IOR Level'))
    assert sum(n.type=='TEX_IMAGE' for n in tree.nodes)==4
    assert sum(n.type=='TEX_IMAGE' and n.image is not None for n in tree.nodes)==len(maps)
    print('Four-map wiring OK. Loaded map count',len(maps))
