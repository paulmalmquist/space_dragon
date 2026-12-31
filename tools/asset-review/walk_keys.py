"""Interactive courtyard review. Launch Blender --disable-autoexec Walk.blend -P walk_keys.py.

Only the route and camera are detached while steering. The rig continues to
sample the original poses. Nothing is installed, baked, saved or rendered.
"""
from contextlib import ExitStack
from math import cos, hypot, pi, radians, sin
from time import monotonic

import bpy
from mathutils import Quaternion, Vector


FPS, PERIOD, STRIDE = 24, 26, 1.16
LIMIT_X, LIMIT_Y = 3.65, 5.65
VIEWS = ("Behind", "Front", "Side")
WALK = {"W", "UP_ARROW"}
LEFT = {"A", "LEFT_ARROW"}
RIGHT = {"D", "RIGHT_ARROW"}
KEYS = WALK | LEFT | RIGHT
HELP = "W / Up  Walk     A D / Left Right  Turn     C  Camera     R  Reset     Esc  Exit"


def clamp(value, limit):
    return min(limit, max(-limit, value))


class Walk:
    def __init__(self, x, y, yaw, fps=FPS, period=PERIOD, stride=STRIDE):
        self.x, self.y = clamp(x, LIMIT_X), clamp(y, LIMIT_Y)
        self.yaw = yaw
        self.phase = self.view = 0
        self.weight = 0.
        self.fps, self.period, self.stride = fps, period, stride
        self.held = set()

    def step(self, seconds):
        # Skip lost time on window switches and long viewport stalls.
        dt = min(.125, max(0., seconds))
        turn = bool(self.held & LEFT) - bool(self.held & RIGHT)
        delta = turn * radians(105) * dt
        heading = self.yaw + delta * .5
        self.yaw += delta
        distance = dt * self.fps * self.stride / self.period if self.held & WALK else 0.
        x = clamp(self.x + sin(heading) * distance, LIMIT_X)
        y = clamp(self.y - cos(heading) * distance, LIMIT_Y)
        moved = hypot(x - self.x, y - self.y)
        self.x, self.y = x, y
        # A blocked walker cannot keep stepping through the flagstones.
        self.phase = (self.phase + moved * self.period / self.stride) % self.period
        before = self.weight
        self.weight = min(1.,max(0.,before + (6. if moved else -5.)*dt))
        return bool(moved or delta or self.weight != before)

    def eye(self, distance):
        a = self.yaw + (0., pi, pi / 2)[self.view]
        return Vector((self.x - distance * sin(a), self.y + distance * cos(a), 1.36))


def temporary(stack, obj, attr, value):
    old = getattr(obj, attr)
    if isinstance(value, tuple):
        old = tuple(old)
    stack.callback(setattr, obj, attr, old)
    setattr(obj, attr, value)


def detach(stack, obj):
    anim = obj.animation_data
    if anim and anim.action:
        # Blender 5 actions may have multiple slots. Restore the exact binding
        # after reassigning the action, including when setup fails partway.
        stack.callback(setattr, anim, "action_slot", anim.action_slot)
        stack.callback(setattr, anim, "action", anim.action)
        anim.action = None


class VIEW3D_OT_courtyard_walk(bpy.types.Operator):
    """Walk in the courtyard until Escape"""
    bl_idname = "view3d.courtyard_walk"
    bl_label = "Walk in Courtyard"
    bl_options = {'BLOCKING'}
    _cleanup = None

    def execute(self, context):
        scene = context.scene
        walker, camera = scene.objects.get("Walker"), scene.camera
        if not walker or not camera or not context.area or context.area.type != 'VIEW_3D':
            self.report({'WARNING'}, "Open Walk.blend in a 3D view first")
            return {'CANCELLED'}
        if context.screen.is_animation_playing:
            self.report({'WARNING'}, "Stop timeline playback before walking")
            return {'CANCELLED'}
        self.scene, self.walker, self.camera = scene, walker, camera
        self.area = context.area
        self._cleanup = stack = ExitStack()
        try:
            # ExitStack unwinds in reverse, so the original frame is evaluated
            # only once both transforms, actions and slots have been restored.
            stack.callback(scene.frame_set, scene.frame_current, subframe=scene.frame_subframe)
            for obj in (walker, camera):
                stack.callback(setattr, obj, "location", obj.location.copy())
                rotation = "rotation_quaternion" if obj.rotation_mode == 'QUATERNION' else "rotation_euler"
                stack.callback(setattr, obj, rotation, getattr(obj, rotation).copy())
            scene.frame_set(1)
            self.spawn = walker.location.x, walker.location.y, walker.rotation_euler.z
            self.mocap = scene.get('review', '').startswith('Generic Ty in courtyard | CMU')
            self.view_scale = scene.get('walk_camera_scale', 1.)
            if 'walk_cycle' in scene:
                self.mocap = True
                self.profile = tuple(scene['walk_cycle'])
            else:
                self.profile = (30, 62, 2*1.335) if self.mocap else (FPS, PERIOD, STRIDE)
            self.floor = walker.location.z
            detach(stack, walker)
            detach(stack, camera)
            self.rig = scene.objects.get('Ty for Genesis 9')
            if self.rig:
                # Ease to a grounded stance when the user releases walk.
                # Blend opposite arm swings and leave both feet at rest.
                bones = self.rig.pose.bones
                arms = [b for b in bones if b.name.endswith(('_upperarm','_forearm','_hand'))]
                first = [b.rotation_quaternion.copy() for b in arms]
                if self.mocap:
                    scene.frame_set(16, subframe=.5)
                else:
                    scene.frame_set(1 + PERIOD//2)
                self.stance = {b.name:q.slerp(b.rotation_quaternion,.5) for b,q in zip(arms,first)}
                for name in ('l_thigh','r_thigh','l_shin','r_shin','l_foot','r_foot',
                             'l_toes','r_toes','pelvis','spine1','spine2','spine3','spine4',
                             'neck1','neck2','head','l_shoulder','r_shoulder'):
                    self.stance[name] = Quaternion()
            stack.callback(setattr, camera.data, "clip_start", camera.data.clip_start)
            self.viewport(context, stack)
            stack.callback(self.area.header_text_set, None)
            self.reset()
            wm = context.window_manager
            timer = wm.event_timer_add(1 / self.walk.fps, window=context.window)
            stack.callback(wm.event_timer_remove, timer)
            self.last_tick = monotonic()
            wm.modal_handler_add(self)
            print(HELP, flush=True)
            return {'RUNNING_MODAL'}
        except Exception:
            self.cancel(context)
            raise

    def viewport(self, context, stack):
        space = context.space_data
        view = space.region_3d
        temporary(stack, space, "lock_camera", False)
        temporary(stack, space, "camera", self.camera)
        temporary(stack, space.overlay, "show_overlays", False)
        temporary(stack, space, "show_gizmo", False)
        temporary(stack, space.shading, "type", 'SOLID')
        temporary(stack, space.shading, "light", 'STUDIO')
        temporary(stack, space.shading, "color_type", 'VERTEX' if self.scene.get('viewport') else 'TEXTURE')
        temporary(stack, view, "view_perspective", 'CAMERA')
        temporary(stack, view, "view_camera_offset", (0., 0.))
        temporary(stack, view, "view_camera_zoom", 0.)
        if not bpy.app.background and bpy.ops.view3d.view_center_camera.poll():
            bpy.ops.view3d.view_center_camera()

    def reset(self):
        self.walk = Walk(*self.spawn, *self.profile)
        if self.rig:
            self.walk.stride *= self.rig.matrix_world.to_scale().x
        self.present()
        self.header()

    def header(self):
        self.area.header_text_set(HELP + "      |   " + VIEWS[self.walk.view])

    def present(self):
        w, cam = self.walk, self.camera
        frame = 1 + int(w.phase)
        subframe = w.phase % 1.
        if self.rig or self.scene.frame_current != frame or self.scene.frame_subframe != subframe:
            self.scene.frame_set(frame, subframe=subframe)
        self.walker.location.z = self.floor
        if self.rig and w.weight < 1.:
            t = w.weight*w.weight*(3.-2.*w.weight)
            bones = self.rig.pose.bones
            for name,idle in self.stance.items():
                bone = bones[name]
                bone.rotation_quaternion = idle.slerp(bone.rotation_quaternion,t)
            bones['hip'].location *= t
            if self.mocap:
                self.walker.location.z += (1.-t)*.01815*self.rig.scale.x
        self.walker.location.xy = w.x, w.y
        self.walker.rotation_euler.z = w.yaw
        # Use the authored lens and a full-body vertical field of view. Clip
        # foreground plants and walls when backing the camera out of bounds.
        frame = cam.data.view_frame(scene=self.scene)
        distance = max(2.6, 1.19 * abs(frame[0].z / frame[0].y)) * self.view_scale
        cam.location = w.eye(distance)
        cam.location.z *= self.view_scale
        cam.data.clip_start = distance - .83 * self.view_scale
        target = Vector((w.x, w.y, .90 * self.view_scale))
        rotation = (target - cam.location).to_track_quat('-Z', 'Y')
        if cam.rotation_mode == 'QUATERNION':
            cam.rotation_quaternion = rotation
        else:
            cam.rotation_euler = rotation.to_euler(cam.rotation_mode)
        self.area.tag_redraw()

    def modal(self, context, event):
        try:
            if event.type == 'ESC' or context.scene != self.scene or self.area.type != 'VIEW_3D':
                self.cancel(context)
                return {'CANCELLED'}
            if event.type == 'WINDOW_DEACTIVATE':
                self.walk.held.clear()
            elif event.type in KEYS:
                if event.value == 'PRESS':
                    self.walk.held.add(event.type)
                elif event.value == 'RELEASE':
                    self.walk.held.discard(event.type)
            elif event.type == 'TIMER':
                now = monotonic()
                elapsed = now - self.last_tick
                if elapsed >= .5 / self.walk.fps:
                    self.last_tick = now
                    if self.walk.step(elapsed):
                        self.present()
            elif event.value == 'PRESS' and not event.is_repeat:
                if event.type == 'R':
                    self.reset()
                elif event.type == 'C':
                    self.walk.view = (self.walk.view + 1) % len(VIEWS)
                    self.present()
                    self.header()
            # Consume editor shortcuts during review, including save and play.
            return {'RUNNING_MODAL'}
        except Exception:
            self.cancel(context)
            raise

    def cancel(self, context):
        if self._cleanup:
            stack, self._cleanup = self._cleanup, None
            stack.close()


def start():
    # The CLI can execute Python before a window context becomes available.
    ctx = bpy.context
    for window in ctx.window_manager.windows:
        areas = [a for a in window.screen.areas if a.type == 'VIEW_3D']
        if not areas:
            continue
        area = max(areas, key=lambda a: a.width * a.height)
        region = next(r for r in area.regions if r.type == 'WINDOW')
        with ctx.temp_override(window=window, area=area, region=region):
            bpy.ops.view3d.courtyard_walk('EXEC_DEFAULT')
        return
    print("Courtyard walk needs a 3D Viewport", flush=True)


if __name__ == "__main__":
    bpy.utils.register_class(VIEW3D_OT_courtyard_walk)
    if not bpy.app.background:
        bpy.app.timers.register(start, first_interval=.2)
