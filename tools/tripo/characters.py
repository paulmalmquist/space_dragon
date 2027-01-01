"""SD-176. The family's Tripo figures, made game-ready: turned to face forward, sized to each person's height,
transforms applied, exported as glTF (for the cloud tools) and FBX (for Unity's Humanoid import), sharing one
textures folder.

    python3.11 tools/tripo/characters.py <decoded glb folder> assets/game/characters/tripo-v1

Needs bpy 4.3. Decode Tripo's meshopt first with gltf-transform copy + dequantize (see README.md).
"""
import bpy, sys, json, math, pathlib
src, dst = map(pathlib.Path, sys.argv[-2:])
dst.mkdir(parents=True, exist_ok=True)
facts = json.loads((pathlib.Path(__file__).parent / 'characters.json').read_text())
report = {}
for name, f in facts['figures'].items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(src / f'{name}.glb'))
    for o in [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith('Icosphere')]:
        bpy.data.objects.remove(o)
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    mesh = next(o for o in bpy.data.objects if o.type == 'MESH')
    zs = [(mesh.matrix_world @ v.co).z for v in mesh.data.vertices]
    s = f['height'] / (max(zs) - min(zs))
    # Tripo's figures face +X in Blender; turn them to face -Y, which is glTF's +Z forward.
    arm.rotation_mode = 'XYZ'; arm.rotation_euler = (0, 0, math.radians(-90)); arm.scale = (s, s, s)
    bpy.ops.object.select_all(action='DESELECT')
    for o in (arm, mesh): o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    arm.name = f'{name}.rig'; mesh.name = f'{name}.body'; mesh.data.name = f'{name}.body'
    for m in bpy.data.materials: m.name = f'{name}.skin-and-clothes'
    (dst / 'textures').mkdir(exist_ok=True)
    for img in list(bpy.data.images):
        if img.size[0] == 0: continue
        kind = img.name.split('_')[-1]
        img.name = f'{name}_{kind}'
        img.filepath_raw = str(dst / 'textures' / f'{name}_{kind}.jpg'); img.file_format = 'JPEG'; img.save()
        if img.packed_file: img.unpack(method='USE_ORIGINAL')
        img.filepath = str(dst / 'textures' / f'{name}_{kind}.jpg'); img.reload()
    ws = [mesh.matrix_world @ v.co for v in mesh.data.vertices]
    tris = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
    report[name] = {'height': round(max(w.z for w in ws) - min(w.z for w in ws), 3),
                    'width': round(max(w.x for w in ws) - min(w.x for w in ws), 3),
                    'frontIsMinusY': (sum(w.y for w in ws) / len(ws)) < 0.05,
                    'triangles': tris, 'bones': len(arm.data.bones), 'shapeKeys': 0 if not mesh.data.shape_keys else len(mesh.data.shape_keys.key_blocks)}
    bpy.ops.export_scene.gltf(filepath=str(dst / f'{name}.gltf'), export_format='GLTF_SEPARATE', export_texture_dir='textures',
                              export_image_format='JPEG', export_jpeg_quality=90, export_animations=False, export_yup=True)
    bpy.ops.export_scene.fbx(filepath=str(dst / f'{name}.fbx'), use_selection=False, object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, path_mode='RELATIVE', embed_textures=False, bake_anim=False,
                             axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS')
    print(name, report[name])
(dst / 'report.json').write_text(json.dumps(report, indent=1) + '\n')
