import type { Phase } from './state.ts';
import type { WalkLeg } from './contact-walk.ts';
import { HOME_FLOOR } from './traversal/home-block.ts';

const deskX = -3.22, podX = .93;
const clamp01 = (t: number) => Math.max(0, Math.min(1, t));
const ease = (t: number) => { const u = clamp01(t); return u * u * (3 - 2 * u); };
const wrap = (a: number) => Math.atan2(Math.sin(a), Math.cos(a));
const damp = (dt: number, rate: number) => 1 - Math.exp(-dt * rate);

/** A clear strip past the sofa, through the open jamb and onto the patio.
 * Follow progress along the strip, never chase a child into walls on a detour. */
function lane(x: number) {
  return -.91 - .63 * ease((x + 3) / .96) + .95 * ease((x + 2.04) / 1.05) - .51 * ease((x + .05) / .98);
}

export function createCompanionMotion() {
  let x = deskX, z = lane(x), yaw = 0, gait = 0, stride = 0, glance = 0, pitch = 0;
  let previous: Phase | null = null;
  function update(phase: Phase, walk: WalkLeg | null, hero: { x: number; z: number }, dt: number) {
    const home = phase === 'living-room' || phase === 'map' || phase === 'signal';
    // The outgoing camera is on the same side as the adult. Let it pass
    // while he stands clear of the jamb, then follow behind the camera.
    const outbound = Math.min(hero.x - .51, Math.max(-1.99, hero.x - 3.1));
    const destination = walk === 'signal' ? outbound : walk === 'archive' ? hero.x + .51 : home ? deskX : podX;
    const target = Math.max(deskX, Math.min(podX, destination));
    // Only warp at a camera cut (including the accessible go-together shortcut).
    const cut = !previous || (phase !== previous && !walk && Math.abs(target - x) > .45);
    previous = phase;
    const oldX = x, oldZ = z;
    x += (target - x) * (cut ? 1 : damp(dt, 12));
    z = lane(x);
    const distance = cut ? 0 : Math.hypot(x - oldX, z - oldZ);
    const speed = dt > 0 ? distance / dt : 0;
    const blend = cut ? 1 : damp(dt, 11);
    gait += (ease(speed / 1.25) - gait) * blend;
    stride = (stride + distance / 1.5) % 1;
    // Wait at the first landmark until the child has had a step to lead.
    const lookingOut = phase === 'signal';
    const focusX = lookingOut || !home ? 3.5 : -4;
    const focusZ = lookingOut || !home ? 0 : 1.24;
    const facingChild = walk === 'signal' ? hero.x > x : walk === 'archive' && hero.x < x;
    const interest = facingChild ? Math.atan2(hero.x - x, hero.z - z) : Math.atan2(focusX - x, focusZ - z);
    const heading = speed > .14 ? Math.atan2(x - oldX, z - oldZ) : interest;
    yaw = wrap(yaw + wrap(heading - yaw) * (cut ? 1 : damp(dt, 9)));
    glance += (Math.max(-.55, Math.min(.55, wrap(interest - yaw))) - glance) * blend;
    pitch += ((walk ? .12 : home && !lookingOut ? -.045 : .085) - pitch) * blend;
    const y = HOME_FLOOR + (.06 - HOME_FLOOR) * ease((x + .38) / .27);
    return { x, y, z, yaw, gait, stride, glance, pitch };
  }
  return { update, reset() { previous = null; } };
}
