"""Bake the loose ends of Junior's groom from the animated violet tie."""
import bpy
import numpy as np
from mathutils import Vector

NAME = 'Junior | Ponytail swing'


def response(scene, tie):
    """Damped pendulum in the moving head frame, sampled at the review rate."""
    center = Vector(np.mean([tuple(v.co) for v in tie.data.vertices], axis=0))
    fps = scene.render.fps / scene.render.fps_base
    samples = []
    for frame in range(scene.frame_start, scene.frame_end+1):
        scene.frame_set(frame)
        samples.append(tie.matrix_world.copy())
    xyz = np.array([tuple(m @ center) for m in samples])
    axes = np.array([m.to_quaternion().to_matrix() for m in samples])
    # Inertial acceleration and gravity projected onto the two swing axes.
    # A little smoothing rejects single-frame noise in the mocap.
    acc = np.diff(xyz, n=2, axis=0)*fps**2
    acc = np.pad(acc, ((2, 2), (0, 0)), mode='edge')
    acc = (acc[:-2]+2*acc[1:-1]+acc[2:])*.25
    force = np.einsum('nij,ni->nj', axes, acc + [0., 0., 9.81])
    pitch = -force[:, 1] - .59*(force[:, 2]-9.81)
    target = np.stack([.17*pitch, .24*force[:, 0], .095*force[:, 0]], axis=1)
    # Warm up with the first two strides. The freer tips continue to move
    # after the bend below the elastic changes direction.
    omega = np.array([15., 10., 11.])
    angle, velocity = np.zeros(3), np.zeros(3)
    result = []
    dt = 1./(4*fps)
    for goal in np.concatenate((target[:62], target)):
        for _ in range(4):
            velocity += dt*(omega**2*(goal-angle)-.88*omega*velocity)
            angle += dt*velocity
        # Leave room for the collar even at the forward extreme.
        limit = np.array([.31, .52, .24])
        result.append(limit*np.tanh(angle/limit) + [.10, 0., 0.])
    angles = np.array(result[-len(target):])
    # The two glances left take the outer flyaways over the higher part
    # of the cardigan. Lift the arc softly over the shoulder as she turns.
    frames = np.arange(scene.frame_start, scene.frame_end+1)
    for start, full, release, end, amount in ((23, 28, 31, 36, .12),
                                               (114, 121, 142, 149, .24)):
        t = np.clip(np.minimum((frames-start)/(full-start), (end-frames)/(end-release)), 0., 1.)
        angles[:, 0] += amount*t*t*(3.-2.*t)
    return angles


def modifier(hair):
    """Rotate tangents and integrate per strand to preserve arc length."""
    mod = hair.modifiers.new(NAME, 'NODES')
    tree = bpy.data.node_groups.new(NAME, 'GeometryNodeTree')
    mod.node_group = tree
    for direction in ('INPUT', 'OUTPUT'):
        tree.interface.new_socket(name='Geometry', in_out=direction, socket_type='NodeSocketGeometry')

    def create(kind, x, y, label='', **settings):
        node = tree.nodes.new(kind)
        node.location = x, y
        node.label = label
        for key, value in settings.items():
            setattr(node, key, value)
        return node

    def link(src, output, dst, socket):
        tree.links.new(src.outputs[output], dst.inputs[socket])

    original = create('NodeGroupInput', -100, 480)
    final = create('NodeGroupOutput', 1300, 480)
    set_pos = create('GeometryNodeSetPosition', 1050, 480)
    link(original, 0, set_pos, 'Geometry')
    link(set_pos, 0, final, 0)
    # Only fall(False) in junior_groom has 22 control points.
    length = create('GeometryNodeSplineLength', 300, 340)
    tail = create('ShaderNodeMath', 530, 340, 'Below violet tie', operation='COMPARE')
    link(length, 'Point Count', tail, 0)
    tail.inputs[1].default_value = 22
    tail.inputs[2].default_value = .1
    link(tail, 0, set_pos, 'Selection')

    index = create('GeometryNodeInputIndex', -1300, 70)
    previous = create('ShaderNodeMath', -1080, 70, operation='SUBTRACT')
    link(index, 0, previous, 0)
    previous.inputs[1].default_value = 1
    point = create('GeometryNodeInputPosition', -1300, 200)
    sample = create('GeometryNodeFieldAtIndex', -860, 70, data_type='FLOAT_VECTOR')
    link(point, 0, sample, 'Value')
    link(previous, 0, sample, 'Index')
    curve = create('GeometryNodeCurveOfPoint', -1100, -240)
    link(index, 0, curve, 'Point Index')
    # The first vector is the original root position, all others are deltas.
    start = create('GeometryNodeSwitch', -620, 60, 'Anchor every root', input_type='VECTOR')
    link(curve, 'Index in Curve', start, 'Switch')
    start.inputs['False'].default_value = (0., 0., 0.)
    link(sample, 0, start, 'True')
    tangent = create('ShaderNodeVectorMath', -380, 180, operation='SUBTRACT')
    link(point, 0, tangent, 0)
    link(start, 0, tangent, 1)
    ramp = create('ShaderNodeMapRange', -760, -280, 'Free of the tie', interpolation_type='SMOOTHSTEP')
    link(curve, 'Index in Curve', ramp, 'Value')
    ramp.inputs['From Min'].default_value = 2.
    ramp.inputs['From Max'].default_value = 9.
    delay = create('ShaderNodeMapRange', -510, -490, 'Tip lag', interpolation_type='SMOOTHSTEP')
    link(curve, 'Index in Curve', delay, 'Value')
    delay.inputs['From Min'].default_value = 6.
    delay.inputs['From Max'].default_value = 21.
    blend = create('ShaderNodeVectorMath', -200, -400, 'Blend down the lock', operation='MULTIPLY_ADD')
    link(delay, 0, blend, 1)
    bend = create('ShaderNodeVectorMath', 50, -230, operation='SCALE')
    link(blend, 0, bend, 0)
    link(ramp, 0, bend, 'Scale')
    rotate = create('ShaderNodeVectorRotate', 315, 70, rotation_type='EULER_XYZ')
    link(tangent, 0, rotate, 'Vector')
    link(bend, 0, rotate, 'Rotation')
    integrate = create('GeometryNodeAccumulateField', 710, 60, 'Rebuild each lock', data_type='FLOAT_VECTOR')
    link(rotate, 0, integrate, 'Value')
    link(curve, 'Curve Index', integrate, 'Group ID')
    link(integrate, 'Leading', set_pos, 'Position')
    return blend.inputs[2], blend.inputs[0]


def swing(scene):
    assert bpy.app.background and not bpy.app.online_access
    hair = scene.objects['Junior | Honey blonde']
    tie = scene.objects['Junior | Violet tie']
    assert tie.parent_bone == hair.parent_bone == 'head'
    frame = scene.frame_current
    old = hair.modifiers.get(NAME)
    if old:
        tree = old.node_group
        hair.modifiers.remove(old)
        if tree.users == 0:
            bpy.data.node_groups.remove(tree)
    angles = response(scene, tie)
    near, difference = modifier(hair)
    for i, angle in enumerate(angles):
        tip = angles[max(0, i-2)]*1.12
        for socket, value in ((near, angle), (difference, tip-angle)):
            socket.default_value = value
            socket.keyframe_insert('default_value', frame=scene.frame_start+i)
    scene.frame_set(frame)
    print('Junior ponytail, degrees at mid-length', np.degrees(angles).min(0),
          np.degrees(angles).max(0), flush=True)
