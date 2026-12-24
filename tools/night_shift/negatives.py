"""Render two deliberately flawed visual tests, never export or install them.

From the repository root:
    blender -b -t 2 --python-exit-code 1 -P tools/night_shift/negatives.py

Ridges reconstructs the *reported defects* in the first trial. That sculpt was
not preserved. Both use the same two studio setups as the genuine candidates.
"""
import json
import os
import sys
from math import sin, cos, pi
from pathlib import Path

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from finish import ROOT, meshes, reset, align
from studio import render
import sofa


def ridges():
    # Give every cushion precisely the same repeat and crown. Sculpt the
    # defect into the surface to make it visible in both lighting conditions.
    parts = sofa.realistic(68, False)
    cloth = {k: sofa.flat(k, sofa.hexc(v)) for k, v in sofa.COL.items()}
    for obj in parts:
        obj.data.materials.append(cloth[obj['col']])
        if obj.name.startswith(('seat', 'back')):
            points = np.empty(len(obj.data.vertices) * 3, dtype='f')
            obj.data.vertices.foreach_get('co', points)
            x, y, z = points.reshape((-1, 3)).T
            u = x - (-4.6 + .79 * (int(obj.name[-1]) - 1))
            ribs = .017 * np.cos(2*pi*u/.063)
            if obj.name.startswith('seat'):
                z += (.093 * np.maximum(0, 1-(u/.39)**2) + ribs) * np.clip((z-.46)/.068, 0, 1)
                y -= ribs * np.clip((1.39-y)/.105, 0, 1)
            else:
                y -= ribs * np.clip((2.11-y)/.061, 0, 1)
            obj.data.vertices.foreach_set('co', points)
            obj.data.update()
    for sx in (-1, 1):
        for sy in (-1, 1):
            sofa.box('foot', (-4.6+sx*1.28, .045, -1.79+sy*.42), (.028,.056,.028), cloth['Cocoa'])
    for obj in meshes():
        obj.scale.z = 1.14


def victorian():
    """Carved camelback with a garnet diamond-tufted panel and scroll arms."""
    mahogany = sofa.flat('Lacquer', sofa.hexc('602915'), .26)
    brass = sofa.flat('Gilt trim', sofa.hexc('d7a346'), .31)
    brass.node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value = .62
    velvet = sofa.flat('Velvet', sofa.hexc('871c35'), .76)
    velvet.node_tree.nodes['Principled BSDF'].inputs['Sheen Weight'].default_value = .21
    piping = sofa.flat('Welt', sofa.hexc('570e1d'), .54)

    def oval(at, scale, mat):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, location=at)
        obj = bpy.context.object
        obj.scale = scale
        obj.data.materials.append(mat)
        for face in obj.data.polygons:
            face.use_smooth = True
        return obj

    def carving(points, radius, mat):
        curve = bpy.data.curves.new('Carving', 'CURVE')
        curve.dimensions = '3D'
        curve.bevel_depth = radius
        curve.bevel_resolution = 3
        curve.use_fill_caps = True
        spline = curve.splines.new('POLY')
        spline.points.add(len(points)-1)
        for p, xyz in zip(spline.points, points):
            p.co = (*xyz, 1)
        obj = bpy.data.objects.new('Carving', curve)
        bpy.context.collection.objects.link(obj)
        curve.materials.append(mat)

    def scroll(at, radius, side):
        x, y, z = at
        spiral = [(x+side*radius*(1-t)*cos(3*pi*t), y, z+radius*(1-t)*sin(3*pi*t))
                  for t in np.linspace(0, 1, 60)]
        carving(spiral, .013, mahogany)
        carving([(a,b-.013,c) for a,b,c in spiral], .004, brass)

    def crest(x):
        return .855 + .214*np.exp(-(x/.48)**2) + .071*np.exp(-((abs(x)-.94)/.21)**2)

    # Compress the upholstery on a diagonal grid. Buttons sink into the
    # intersections of the folds, with shadows cast by real raised facets.
    x, t = np.meshgrid(np.linspace(-1.24, 1.24, 213), np.linspace(0., 1., 73))
    z = .375 + t*(crest(x)-.375)
    a = np.abs(np.sin(pi*(x/.246+(z-.53)/.208)))
    b = np.abs(np.sin(pi*(x/.246-(z-.53)/.208)))
    y = .325 + .12*(z-.5) - .102*(a*b)**.35
    vertices = np.stack((x, y, z), axis=-1).reshape(-1, 3)
    ix = np.arange(x.size).reshape(x.shape)
    faces = np.stack((ix[:-1,:-1], ix[:-1,1:], ix[1:,1:], ix[1:,:-1]), -1)
    back = sofa.obj('Tufted panel', vertices, faces.reshape(-1,4).tolist())
    back.data.materials.append(velvet)
    for row in range(6):
        for col in range(-5, 5):
            bx, bz = .246*(col+.5*(row%2)), .53+.104*row
            if bz < crest(bx)-.018:
                oval((bx,.273+.12*(bz-.5),bz),(.016,.02,.016),brass)

    line = [(u,.328,crest(u)) for u in np.linspace(-1.24, 1.24, 113)]
    carving(line, .064, mahogany)
    for dz in (-.036, .025):
        carving([(u,v-.054,w+dz) for u,v,w in line], .009, brass)
    for i in range(-3,4):
        angle = i*.30
        x, z = .107*sin(angle), 1.044+.080*cos(angle)
        oval((x,.257,z),(.023,.037,.055),brass).rotation_euler.y = angle
    oval((0,.219,1.064),(.046,.026,.044),mahogany)
    for s in (-1,1):
        scroll((s*.204,.252,1.062),.067,s)
        scroll((s*.939,.267,.931),.052,s)

    def cushion(center, extent, mat):
        v, f = sofa.cushion(15, extent, (.017,.024,.13), 0, 0, False)
        obj = sofa.obj('Seat', v+np.array(center), f.tolist())
        obj.data.materials.append(mat)

    cushion((0,-.037,.389),(1.248,.469,.087),velvet)
    cushion((0,-.027,.275),(1.284,.468,.054),mahogany)
    edge = [(u,-.510,.243+.037*cos(2*pi*u/1.17)) for u in np.linspace(-1.204,1.204,78)]
    carving(edge,.059,mahogany)
    carving([(u,v-.056,w-.012) for u,v,w in edge],.009,brass)
    carving([(-1.24,-.512,.368),(1.24,-.512,.368)],.007,piping)
    for s in (-1,1):
        for y in (-.414,.369):
            leg = [(s*(1.19+.039*cos(2*pi*t)),y+.028*sin(2*pi*t),.046+.251*t)
                   for t in np.linspace(0,1,25)]
            carving(leg,.041,mahogany)
            oval(leg[0],(.059,.062,.046),mahogany)
            oval(leg[-1],(.079,.082,.063),mahogany)
        cushion((s*1.241,-.042,.473),(.112,.424,.198),velvet)
        arm = [(s*(1.288-.095*t),-.451+.852*t,.626-.055*sin(t*pi)+.247*t**3)
               for t in np.linspace(0,1,43)]
        carving(arm,.134,velvet)
        carving([(u+s*.129,v,w-.035) for u,v,w in arm],.012,brass)
        arm_front = [(s*(1.18+.077*t+.058*sin(t*pi)), -.49, .239+.368*t)
                     for t in np.linspace(0,1,36)]
        carving(arm_front,.065,mahogany)
        carving([(u,v-.063,w) for u,v,w in arm_front],.008,brass)
        oval((s*1.288,-.471,.626),(.133,.051,.133),mahogany)
        scroll((s*1.288,-.523,.626),.105,s)
        scroll((s*.141,-.566,.255),.061,s)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.convert(target='MESH')


if __name__ == '__main__':
    os.environ['PROOF_QUICK'] = '1'
    size = json.loads((HERE/'briefs.json').read_text())['home.sofa']['size']
    for fixture in (ridges, victorian):
        if "--" in sys.argv and fixture.__name__ not in sys.argv[sys.argv.index("--")+1:]:
            continue
        folder = ROOT/'artifacts/negatives'/fixture.__name__
        folder.mkdir(parents=True, exist_ok=True)
        for neutral in (False, True):
            reset()
            fixture()
            bpy.context.view_layer.update()
            align(meshes(), size, .22)
            render(folder/('after-neutral.jpg' if neutral else 'after.jpg'), 'sofa', neutral)
