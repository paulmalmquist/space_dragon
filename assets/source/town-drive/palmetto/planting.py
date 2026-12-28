"""Blender 5.2, run with --background --factory-startup --python ... -- <output directory>.
Build the original live oak, gumbo limbo, ixora and coontie foliage sprays for Palm Beach.
Each metre-wide study projects to one quadrant. The player assembles 3D crowns on forked trunks.
"""
from pathlib import Path
from math import cos, sin, tau
from random import Random
import sys
import bpy
from mathutils import Vector

out = Path(sys.argv[-1]).resolve()
out.mkdir(parents=True, exist_ok=True)
if (out / "Botany.blend").exists():
    raise RuntimeError("Choose a fresh output directory")
scene = bpy.data.scenes.new("Palmetto nursery")
bpy.context.window.scene = scene
scene.unit_settings.system = "METRIC"
rng = Random(184)
u = rng.uniform
verts, faces, colors = [], [], []

def rgb(h, gain=1):
    return tuple(((int(h[i:i+2],16)/255)**2.2)*gain for i in (0,2,4)) + (1,)

def triangle(a,b,c,colour):
    k = len(verts)
    verts.extend((a,b,c))
    faces.append((k,k+1,k+2))
    colors.extend((colour,)*3)

def stem(a,b,width):
    v = (b-a).normalized()
    right = v.cross(Vector((0,1,0))).normalized()*width
    tone = rgb(rng.choice(["77614b","564433","54472f","685843"]),u(.68,1.1))
    triangle(a-right,a+right,b-right*.54,tone)
    triangle(b-right*.54,a+right,b+right*.54,tone)

def leaf(a,angle,length,width,hue,gain):
    direction = Vector((cos(angle),u(-.44,.44),sin(angle)))
    curl = Vector((0,u(-.23,.23),u(-.12,.1)))
    end = a + (direction+curl)*length
    tip = a + direction*length*.5 - Vector((0,width*.45,0))
    d = Vector((-sin(angle),u(-.85,.85),cos(angle)))*width
    for side in [-1,1]:
        c = rgb(hue,gain*u(.78,1.1))
        knee = a + direction*(length*.36) + side*d
        outer = a + direction*(length*.72) + side*d*.77
        triangle(a,knee,tip,c)
        triangle(knee,outer,tip,c)
        triangle(tip,outer,end,c)

def shoot(centre,kind):
    # Sunlit tips and a cooler shaded interior. Irregular clusters keep sky holes.
    tones = (("799340","627c3c","69844a","3f662d","455f28","829453"),
             ("487838","366536","5a8943","838e41","789840","899b57"),
             ("437137","6a8d36","407438","578835","4c7228","758834"))[kind]
    base = centre + Vector((0,0,-.41))
    for i in range(24 if kind != 2 else 19):
        angle = i*2.399963
        radius = .35*(u(.09,1)**.5)
        crown = centre + Vector((cos(angle)*radius,u(-.21,.21),sin(angle)*radius*.90+.022))
        mid = base.lerp(crown,.6) + Vector((u(-.045,.045),0,u(-.04,.04)))
        stem(base,mid,.007)
        stem(mid,crown,.004)
        for j in range(17 if kind != 2 else 11):
            ang = j*2.399963 + u(-.53,.53)
            sub = crown + Vector((cos(ang),u(-1,1),sin(ang))) * u(.045,.144)
            stem(crown,sub,.0027)
            brightness = u(.47,1.11)*(.68+(sub.z-centre.z)*.77-(sub.y-centre.y)*.8)
            for k in range(20 if kind != 2 else 13):
                place = crown.lerp(sub, u(.16,1))
                length = u(.013,.036) * (1.12 if kind == 1 else 1) if kind != 2 else u(.023,.06)
                if (place-centre).length > .48: continue
                leaf(place,ang+u(-1.6,1.6),length,length*u(.12,.34),rng.choice(tones),brightness*u(.62,1.52))
            if kind == 2 and j % 5 == 1 and sub.z-centre.z > -.24:
                for k in range(17):
                    petal = k * 2.399963
                    pos = sub + Vector((cos(petal),-1,sin(petal)))*u(.007,.035)
                    leaf(pos,petal,.018,.008,rng.choice(["f74517","ed3926","ff7331","ea2418"]),u(.58,1.5))

def coontie(centre):
    base = centre + Vector((0,0,-.445))
    for i in range(27):
        a = (i+.5)*2.399963
        reach = u(.22,.39)
        last = base
        hue = rng.choice(["52732b","879846","6c8f3b","466727","638837","769c39"])
        height = .85 - .42*abs(cos(a)) + u(-.11,.05)
        for j in range(1,21):
            t = j / 20
            pos = base + Vector((cos(a)*reach*t**1.42,sin(a)*reach*t,height*t*(1.72-.78*t)))
            stem(last,pos,.0055-.0038*t)
            last = pos
            if j < 4: continue
            for side in (-1,1):
                leaf(pos,1.46+side*1.19-cos(a)*t, (.108-.05*t)*u(.81,1.16),.011,hue,(.45+t)*u(.74,1.21))

def study(label,centre,index):
    verts.clear()
    faces.clear()
    colors.clear()
    if index < 3: shoot(centre,index)
    else: coontie(centre)
    # Stay inside the transparent gutter of each cell, even across mip levels.
    mesh = bpy.data.meshes.new(label)
    mesh.from_pydata([centre+(v-centre)*.89 for v in verts],[],faces)
    mesh.update()
    attributes = mesh.color_attributes.new(name="Foliage",type="FLOAT_COLOR",domain="POINT")
    attributes.data.foreach_set("color",[x for rgba in colors for x in rgba])
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(label,mesh)
    scene.collection.objects.link(obj)
    print(label,len(faces),"triangles",obj.dimensions[:])

mat = bpy.data.materials.new("Leaf reflectance")
mat.use_nodes = True
nodes = mat.node_tree.nodes
nodes.clear()
paint = nodes.new("ShaderNodeVertexColor")
paint.layer_name = "Foliage"
emission = nodes.new("ShaderNodeEmission")
output = nodes.new("ShaderNodeOutputMaterial")
mat.node_tree.links.new(paint.outputs[0],emission.inputs[0])
mat.node_tree.links.new(emission.outputs[0],output.inputs["Surface"])
for i,label in enumerate(["Quercus virginiana","Bursera simaruba","Ixora","Zamia"]):
    study(label,Vector(((i%2)-.5,0,(i//2)-.5)),i)
cam = bpy.data.cameras.new("Plant study orthographic")
cam.type = "ORTHO"
cam.ortho_scale = 2
scene.camera = bpy.data.objects.new("Atlas",cam)
scene.collection.objects.link(scene.camera)
scene.camera.location = (0,-4,0)
scene.camera.rotation_euler = (tau/4,0,0)
scene.render.engine = "CYCLES"
scene.cycles.samples = 4
scene.cycles.use_denoising = False
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x = scene.render.resolution_y = 2048
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.filepath = str(out/"PalmettoLeaves.png")
bpy.ops.wm.save_as_mainfile(filepath=str(out/"Botany.blend"),compress=True)
bpy.ops.render.render(write_still=True,scene=scene.name)
