"""Offline Studio-to-Cycles check for an unapproved, clothed Genesis 9 scene.
Use inside a fresh Blender process with the verified Diffeomorphic add-on staged
under an isolated BLENDER_USER_SCRIPTS. Pass library, DUF and new output folder.
"""
import sys
import json
import gzip
import hashlib
from pathlib import Path
import bpy
import addon_utils

sys.dont_write_bytecode = True
here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))


def start(content):
    assert bpy.app.background and not bpy.app.online_access
    assert not bpy.data.filepath and not bpy.context.preferences.filepaths.use_scripts_auto_execute
    assert bpy.app.version[:2] == (5, 2)
    bpy.context.preferences.use_preferences_save = False
    base = Path(bpy.utils.user_resource('SCRIPTS')).resolve() / 'addons'
    assert (base/'import_daz'/'__init__.py').is_file()
    sys.path.insert(0, str(base))
    mod = addon_utils.enable('import_daz', default_set=True, persistent=False)
    assert Path(mod.__file__).resolve() == base/'import_daz'/'__init__.py'
    assert mod.bl_info['version'] == (5, 2, 0)
    from import_daz.settings import GS, LS
    GS.contentDirs = [content.as_posix()]
    GS.cloudDirs, GS.mdlDirs = [], []
    GS.silentMode, GS.onlyDbz = True, True
    GS.setRootPaths()
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    bpy.context.scene.render.engine = 'CYCLES'
    return LS


def fitted(source, ls):
    pair = source.with_suffix('.dbz')
    raw = pair.read_bytes()
    dbz = json.loads(gzip.decompress(raw) if raw[:2] == b'\x1f\x8b' else raw)
    assert dbz['application'] == 'export_highdef_to_blender'
    names = [f.get('name','') for f in dbz['figures']]
    print('Export figures', names, flush=True)
    assert all(any(k in n.lower() for n in names) for k in ('shirt','shorts','mouth','eyes','eyelashes'))
    options = dict(materialMethod='BSDF', fitMeshes='DBZFILE',
                   useMergeMaterials=False, useExpressions=True, useBody=True)
    status = bpy.ops.daz.easy_import_daz('EXEC_DEFAULT', directory=str(source.parent),
            files=[{'name': source.name}], **options)
    print('Easy Import', status, 'error', ls.error, 'message', ls.message, flush=True)
    assert status == {'FINISHED'} and not ls.error
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    tris = {o.name: len(o.data.vertices) for o in meshes}
    print('Imported vertices', tris, flush=True)
    assert {25182,2120,5079,2028,280,8038,8256} <= set(tris.values())
    rigs = {o.name: len(o.data.bones) for o in bpy.context.scene.objects if o.type == 'ARMATURE'}
    assert rigs
    shapes = {o.name: len(o.data.shape_keys.key_blocks) for o in meshes if o.data.shape_keys}
    print('Rigs and shapes', rigs, shapes, flush=True)
    return dict(settings=options, figures=names, vertices=tris, bones=rigs, keys=shapes,
                message=ls.message, source_sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
                dbz_sha256=hashlib.sha256(raw).hexdigest())


def inspect():
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        if o.type != 'MESH':
            continue
        corners = list(zip(*o.bound_box))
        print('Mesh', o.name, 'bounds', [(round(min(x),3), round(max(x),3)) for x in corners],
              'materials', [s.name for s in o.material_slots], flush=True)
    for mat in bpy.data.materials:
        if mat.node_tree:
            print('Shader', mat.name, [(n.type,n.name) for n in mat.node_tree.nodes
                if n.type in ('BSDF_HAIR_PRINCIPLED','BSDF_PRINCIPLED','GROUP')])


def main():
    content, src, dest = [Path(x).resolve() for x in sys.argv[sys.argv.index('--')+1:]]
    assert (content/'People'/'Genesis 9').is_dir()
    assert src.suffix.lower() == '.duf' and src.is_file() and not src.is_relative_to(content)
    assert not dest.is_relative_to(content) and not dest.exists()
    dest.mkdir(parents=True)
    ls = start(content)
    info = fitted(src, ls)
    inspect()
    missing = [im.name for im in bpy.data.images if im.source == 'FILE' and
               not im.packed_file and not Path(bpy.path.abspath(im.filepath)).is_file()]
    print('Missing images', missing, flush=True)
    assert not missing
    (dest/'import.json').write_text(json.dumps(info, indent=2), encoding='utf8')
    bpy.context.scene['review'] = 'Genesis 9 stock material study only. No likeness approval.'
    bpy.context.preferences.filepaths.save_version = 0
    status = bpy.ops.wm.save_as_mainfile(filepath=str(dest/'Fitted.blend'), compress=True)
    assert status == {'FINISHED'}
    print('Saved fitted Studio import', flush=True)


if __name__ == '__main__':
    main()
