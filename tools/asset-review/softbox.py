"""Isolated Blender review of a clothed HM08 variant. No shared scene or network."""
import bpy,sys,math
from mathutils import Vector
from pathlib import Path

src,dest,width,samples,angle=sys.argv[sys.argv.index('--')+1:]
width=int(width)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=int(samples)
scene.cycles.use_denoising=True
scene.cycles.max_bounces=4
scene.cycles.transparent_max_bounces=10
scene.cycles.diffuse_bounces=2
scene.cycles.glossy_bounces=2
scene.render.threads_mode='FIXED'
scene.render.threads=11
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
scene.render.resolution_x=width
scene.render.resolution_y=round(width*1.125)
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(Path(dest).resolve())
world=bpy.data.worlds.new('Gallery')
world.use_nodes=True
bg=world.node_tree.nodes.get('Background')
bg.inputs[0].default_value=(.489,.554,.606,1)
bg.inputs[1].default_value=.34
scene.world=world
src=Path(src).resolve()
assert src.name in ('photo-5-everyday.glb','photo-5-suit.glb')
bpy.ops.import_scene.gltf(filepath=str(src))
names=[o.name for o in scene.objects]
print(names,flush=True)
assert any(n in names for n in ('Soft knit','Technical weave'))
def point(obj,p):
    obj.rotation_euler=(Vector(p)-obj.location).to_track_quat('-Z','Y').to_euler()
target=(0,-.076,1.003)
def area(name,xyz,size,color,power,ratio=1):
    data=bpy.data.lights.new(name,'AREA')
    data.energy=power
    data.color=color
    data.shape='RECTANGLE'
    data.size=size
    data.size_y=size*ratio
    light=bpy.data.objects.new(name,data)
    scene.collection.objects.link(light)
    light.location=xyz
    point(light,target)
area('Window',(-.47,-.65,1.43),.43,(1,.906,.816),11.,1.43)
area('Catch',(-.186,-.65,1.247),.063,(1.,.973,.952),3.23,1.16)
area('Bounce',(.69,-.41,1.08),.65,(.773,.866,1),3.)
area('Top',(.23,.35,1.38),.36,(1,.831,.67),12.)
camera=bpy.data.cameras.new('Portrait lens')
cam=bpy.data.objects.new('Camera',camera)
scene.collection.objects.link(cam)
scene.camera=cam
a=math.radians(float(angle))
cam.location=(.76*math.sin(a),-.076-.76*math.cos(a),1.026)
camera.lens=92.
camera.clip_start=.015
point(cam,target)
for mat in bpy.data.materials:
    if not mat.use_nodes:continue
    tree=mat.node_tree
    nodes=tree.nodes
    links=tree.links
    b=next((n for n in nodes if n.type=='BSDF_PRINCIPLED'),None)
    if b is None:continue
    def value(name,v):
        socket=b.inputs[name]
        for old in list(socket.links):links.remove(old)
        socket.default_value=v
    if mat.name.startswith('Dermis'):
        value('Subsurface Weight',.31)
        value('Subsurface Radius',(1.,.496,.242))
        value('Subsurface Scale',.0013)
        value('IOR',1.4)
        value('Specular IOR Level',.37)
        coord=nodes.new('ShaderNodeTexCoord')
        noise=nodes.new('ShaderNodeTexNoise')
        links.new(coord.outputs['Object'],noise.inputs['Vector'])
        noise.inputs['Scale'].default_value=1810.
        noise.inputs['Detail'].default_value=3.
        bump=nodes.new('ShaderNodeBump')
        bump.inputs['Distance'].default_value=.000043
        bump.inputs['Strength'].default_value=.255
        links.new(noise.outputs['Fac'],bump.inputs['Height'])
        links.new(bump.outputs['Normal'],b.inputs['Normal'])
        ramp=nodes.new('ShaderNodeMapRange')
        ramp.inputs['To Min'].default_value=.361
        ramp.inputs['To Max'].default_value=.634
        links.new(noise.outputs['Fac'],ramp.inputs['Value'])
        links.new(ramp.outputs['Result'],b.inputs['Roughness'])
    elif mat.name=='Corneal lens':
        value('Transmission Weight',1.)
        value('Alpha',1.)
        value('Coat Weight',0.)
        value('Roughness',.033)
        value('IOR',1.376)
        out=next(n for n in nodes if n.type=='OUTPUT_MATERIAL')
        mix=nodes.new('ShaderNodeMixShader')
        light=nodes.new('ShaderNodeLightPath')
        clear=nodes.new('ShaderNodeBsdfTransparent')
        links.new(light.outputs['Is Shadow Ray'],mix.inputs[0])
        links.new(b.outputs[0],mix.inputs[1])
        links.new(clear.outputs[0],mix.inputs[2])
        links.new(mix.outputs[0],out.inputs['Surface'])
    elif mat.name in ('Iris fibers','Sclera and iris'):
        value('Specular IOR Level',.019)
        value('Roughness',.72)
    elif mat.name.startswith('Enamel'):
        value('Emission Color',(.68,.562,.414,1))
        value('Emission Strength',.031)
        value('Subsurface Weight',.185)
        value('Subsurface Scale',.00091)
    elif 'fibers' in mat.name:
        value('Roughness',.46)
        value('Specular IOR Level',.269)
if 'configure_review' in globals():
    configure_review(scene,src,Path(dest).resolve())
if int(samples)>=16:
    dst=Path(dest).resolve().with_suffix('.blend')
    if not dst.exists():
        bpy.ops.wm.save_as_mainfile(filepath=str(dst),compress=True)
bpy.ops.render.render(write_still=True)
