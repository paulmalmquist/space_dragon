import bpy, sys, pathlib
work, fam, dest, prefix = pathlib.Path(sys.argv[1]), sys.argv[2], pathlib.Path(sys.argv[3]), sys.argv[4]
bpy.ops.wm.read_factory_settings(use_empty=True)
key = 'house' if fam == 'houses' else 'car'
for blend in sorted((work / fam).glob('*/*.blend')):
    n = blend.stem
    with bpy.data.libraries.load(str(blend)) as (src, dst):
        dst.objects = [o for o in src.objects]
    for o in dst.objects:
        bpy.context.scene.collection.objects.link(o)
        o.name = o.name.replace(f'{key}.{n}', f'{key}.{prefix}{n}')
        if o.type == 'MESH':
            o.data.name = o.name
            for m in o.data.materials: m.name = f'tripo.{prefix}{n}'
for img in bpy.data.images:
    img.name = img.name.replace(' ', '_')
dest.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.gltf(filepath=str(dest / f'{fam}.gltf'), export_format='GLTF_SEPARATE', export_texture_dir='textures',
    export_image_format='JPEG', export_jpeg_quality=85, export_yup=True, export_apply=True, use_selection=False,
    export_cameras=False, export_lights=False, export_animations=False)
