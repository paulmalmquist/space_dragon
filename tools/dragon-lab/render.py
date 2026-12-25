"""Space Dragon • matched Cycles proofs. All GLBs are read-only inputs."""
import sys, os, math, json, hashlib
from pathlib import Path
import bpy
from mathutils import Vector, Matrix
from math import pi, sin, cos, radians

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from rules import FILES, validate, verify
src, recipe, target = map(Path,sys.argv[sys.argv.index('--')+1:][:3])
style = validate(json.loads(recipe.read_text()))
verify(src)
target.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'
sc.cycles.samples = int(os.getenv('SAMPLES','12'))
sc.cycles.max_bounces = 4
sc.cycles.seed = 14
sc.cycles.use_denoising = True
sc.cycles.use_adaptive_sampling = False
sc.cycles.sample_clamp_indirect = 4
sc.render.image_settings.file_format='JPEG'
sc.render.image_settings.quality=95
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.world=bpy.data.worlds.new("Blue hour")
sc.world.color=(.065,.085,.133)
sc.world.use_nodes=True
wn=sc.world.node_tree
ray=wn.nodes.new('ShaderNodeLightPath')
blend=wn.nodes.new('ShaderNodeMixRGB')
blend.inputs[1].default_value=(.12,.15,.23,1)
blend.inputs[2].default_value=(.009,.017,.035,1)
wn.links.new(ray.outputs['Is Camera Ray'],blend.inputs[0])
wn.links.new(blend.outputs[0],wn.nodes.get('Background').inputs[0])

for name in FILES:
    bpy.ops.import_scene.gltf(filepath=str(src/name),import_pack_images=True)
rig,other=[o for o in sc.objects if o.type=='ARMATURE']
assert len(rig.data.bones)==len(other.data.bones)==165 and rig.animation_data
for track in rig.animation_data.nla_tracks:
    track.mute=True
rig.animation_data.action=next(a for a in bpy.data.actions if a.name.startswith('Glide'))
for obj in list(sc.objects):
    if obj.type=='MESH' and obj.name.startswith('OscarMechanical'):
        for mod in obj.modifiers:
            if mod.type=='ARMATURE':
                mod.object=rig
        world=obj.matrix_world.copy()
        obj.parent=rig
        obj.matrix_world=world
sc.frame_set(0)
bpy.context.view_layer.update()
sockets=[sc.objects['socket_wing_'+side] for side in ('l','r')]
anchors=[o.matrix_world.translation.copy() for o in sockets]
print("MOUNTS",[(tuple(v),list(o.matrix_world.to_scale())) for v,o in zip(anchors,sockets)],flush=True)
def point(ob,pos,aim):
    ob.location=pos
    ob.rotation_euler=(Vector(aim)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
def light(name,pos,energy,w,h,col):
    ld=bpy.data.lights.new(name,'AREA')
    ld.shape='RECTANGLE'
    ld.size,ld.size_y,ld.energy,ld.color=w,h,energy,col
    obj=bpy.data.objects.new(name,ld)
    sc.collection.objects.link(obj)
    point(obj,pos,(0,0,0))
light('Sun',(-4.2,-4,7.3),1050,4,3,(1,.844,.70))
light('Rim',(1.5,5,4.5),1260,6,1.4,(.55,.77,1))
light('Reflector',(5,-4,2.3),780,2.1,6,(.8,.9,1))
light('Warm bounce',(-1,0,-4),410,3,2,(1,.52,.25))
light('Face card',(0,-4,1.35),170,1.5,1,(1,.85,.73))
camera=bpy.data.cameras.new('Matched lens')
sc.camera=bpy.data.objects.new('Matched lens',camera)
sc.collection.objects.link(sc.camera)
def relight(mat,col,metal,rough,normal):
    tree=mat.node_tree
    b=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    for name,value in [('Base Color',col),('Metallic',metal),('Roughness',rough)]:
        for link in list(b.inputs[name].links):
            tree.links.remove(link)
        b.inputs[name].default_value=value
    for node in tree.nodes:
        if node.type=='NORMAL_MAP':
            node.inputs['Strength'].default_value=normal
    b.inputs['Emission Strength'].default_value=.15
    return tree,b
for m in list(bpy.data.materials):
    if m.name.startswith(('OscarGame_CUERPO_1031_', 'OscarGame_CUERPO_1032_')):
        t,b=relight(m,(.086,.109,.138,1),.72,.49,.22)
        src_color=next(n for n in t.nodes if n.type=='TEX_IMAGE' and 'BaseColor' in n.image.name)
        lift=t.nodes.new('ShaderNodeMixRGB')
        lift.blend_type='MULTIPLY'
        lift.inputs[0].default_value=.5
        lift.inputs[1].default_value=(.102,.135,.16,1)
        t.links.new(src_color.outputs['Color'],lift.inputs[2])
        t.links.new(lift.outputs[0],b.inputs['Base Color'])
        if style['plates']:
            from surface import alloy
            alloy(t,b,style)

def mat(name,base,metal=.7,rough=.36,emission=None):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    b.inputs[0].default_value=(*base,1)
    b.inputs['Metallic'].default_value=metal
    b.inputs['Roughness'].default_value=rough
    if emission:
        b.inputs['Emission Color'].default_value=(*emission,1)
        b.inputs['Emission Strength'].default_value=1
    return m
casing=mat("Ceramic titanium",(.047,.068,.095),.86)
aperture=mat("Aperture",(.03,.08,.12),.2,.25,(.13,2.8,8))
parts=[]
def lathe(name,loc,levels,material,n=32,smooth=True,span=(0,2*pi)):
    verts=[]; faces=[]
    for i,(z,r) in enumerate(levels):
        for j in range(n+1):
            a=span[0]+j/n*(span[1]-span[0])
            verts.append((r*cos(a),-z,r*sin(a)))
            if i*j:
                k=len(verts)-1
                faces.append((k-n-2,k-n-1,k,k-1))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    ob=bpy.data.objects.new(name,mesh)
    ob.location=loc
    sc.collection.objects.link(ob)
    mesh.materials.append(material)
    for p in mesh.polygons:
        p.use_smooth=smooth
    parts.append(ob)
    return ob

mounts=[a+Vector((0,0,.18)) for a in anchors]
for k,loc in enumerate(mounts):
    if style['vanes']:
        from surface import nacelle
        nacelle(loc,lathe,mat,casing,aperture,style,k)
    else:
        lathe("Wing casing",loc,list(zip((-.43,-.58,-.64,-.48,.22,.5,.65),(.105,.13,.19,.24,.23,.12,.085))),casing,20)
    lathe("Energy ring",loc,[(-.54,.112),(-.6,.112),(-.594,.04),(-.591,.001)],aperture,20)

TRIS=sum(len(p.vertices)-2 for o in parts for p in o.data.polygons)
print('Pod triangles',TRIS,flush=True)
assert 0<TRIS<=12500
if style['vanes']:
    bpy.ops.object.select_all(action='DESELECT')
    for ob in parts: ob.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.export_scene.gltf(filepath=str(target/'pods.glb'),export_format='GLB',use_selection=True,
        export_animations=False,export_yup=True,export_cameras=False,export_lights=False)
views={
    'flight':((8,-10.7,8.1),(0,.12,.32),46,1.6),
    'aft':((-4.2,11,6.9),(-.40,.42,.43),33,1.6),
    'detail':(tuple(mounts[0]+Vector((1.36,3.45,1.1))),tuple(mounts[0]+Vector((.09,0,-.02))),61,1.45),
    'orbit':((9.5,5.1,9.6),(-.28,.45,.46),47,1.42),
    'head':((1.92,-4.15,1.23),(0,-.84,.5),54,1.5),
}
for key in os.getenv('ANGLES','flight,aft,detail').split(','):
    loc,aim,lens,aspect=views[key]
    point(sc.camera,loc,aim)
    camera.lens=lens
    sc.render.resolution_x=int(os.getenv('WIDTH','1260'))
    sc.render.resolution_y=round(sc.render.resolution_x/aspect)
    sc.render.filepath=str(target/(key+'.jpg'))
    bpy.ops.render.render(write_still=True)
    sys.path.insert(0,str(HERE.parent/'night_shift'))
    from exam import strip_comments
    strip_comments(Path(sc.render.filepath))
if os.getenv('SAVE_SOURCE')=='yes':
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(target/'study.blend'),compress=True)
(target/'proof.json').write_text(json.dumps(dict(podTriangles=TRIS,mounts=[list(l) for l in mounts],recipe=style,
    version=bpy.app.version_string, samples=sc.cycles.samples,width=sc.render.resolution_x)))
