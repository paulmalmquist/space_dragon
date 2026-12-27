import type { Phase } from './state.ts';
import type { WalkLeg } from './contact-walk.ts';
import { HOME_FLOOR, PATIO } from './traversal/home-block.ts';
import { openingActing, pivotSteps, type ContactBeat } from './hero/opening-acting.ts';

const deskX = -3.22, podX = .93;
const clamp = (value: number, limit: number) => Math.max(-limit, Math.min(limit, value));
const ease = (t: number) => { const u = Math.max(0, Math.min(1, t)); return u * u * (3 - 2 * u); };
const wrap = (a: number) => Math.atan2(Math.sin(a), Math.cos(a));
const damp = (dt: number, rate: number) => 1 - Math.exp(-dt * rate);

// The neutral adult walk's planted toe travels 0.05 m backwards per 1/24 cycle.
const strideLength = 1.21, walkSpeed = 1.72, turnRate = 4.8;

/** Step aside for the outbound camera and take the straighter path on return.
 * Endpoints agree so switching direction at a landmark leaves both feet in place. */
function lane(x: number, outbound: boolean) {
  return -.91 - (outbound ? .63 * ease((x + 3) / .96) : 0)
    + (outbound ? .95 : .32) * ease((x + 2.04) / 1.05) - .51 * ease((x + .05) / .98);
}

export function createCompanionMotion() {
  let x = deskX, z = lane(x, true), yaw = 0, gait = 0, stride = 0, glance = 0, pitch = 0, pace = 0;
  let previous: Phase | null = null;
  let wasWalking = false, pivotAge = -1;
  function update(phase: Phase, walk: WalkLeg | null, hero: { x: number; z: number }, dt: number,
      beat?: ContactBeat, reduced = false) {
    const cues = beat && openingActing(beat, reduced);
    const home = phase === 'living-room' || phase === 'map' || phase === 'signal';
    const outbound = phase === 'signal';
    // Follow distance, never unrestricted world coordinates. If the child
    // explores other rooms, wait in this clear strip beside the workstation.
    const waiting = Math.min(hero.x - .51, Math.max(-1.99, hero.x - 3.1));
    const destination = walk === 'signal' ? waiting : walk === 'archive' ? hero.x + .51 : home ? deskX : podX;
    const target = Math.max(deskX, Math.min(podX, destination));
    const cut = !previous || (phase !== previous && !walk && Math.abs(target - x) > .45);
    previous = phase;

    const oldX = x, oldZ = z;
    if (cut) {
      x = target; pace = stride = 0;
    } else {
      // Brake before the stop. Cap by arc distance on the two bends so a
      // fast child cannot drag the adult sideways at a sprint.
      const gap = target - x;
      const desired = clamp(gap * 9, walkSpeed);
      pace += clamp(desired - pace, dt * 7.8);
      const dx = clamp(gap, Math.max(0, Math.sign(gap) * pace * dt));
      const dz = lane(x + dx, outbound) - z;
      x += dx * Math.min(1, walkSpeed * dt / Math.max(.00001, Math.hypot(dx, dz)));
    }
    z = lane(x, outbound);
    const distance = cut ? 0 : Math.hypot(x - oldX, z - oldZ);
    const speed = dt > 0 ? distance / dt : 0;
    const blend = cut ? 1 : damp(dt, 13);
    gait += (ease(speed / 1.13) - gait) * blend;
    stride = (stride + distance / strideLength) % 1;

    // The screen holds Dad's attention until the sound comes from the yard.
    const outside = outbound ? (walk ? 1 : cues?.turn ?? 1) : home ? 0 : 1;
    const focus = Math.atan2(-4 - x, 1.24 - z);
    const door = Math.atan2(3.5 - x, -z);
    const child = Math.atan2(hero.x - x, hero.z - z);
    const subject = focus + wrap(door - focus) * outside;
    const check = walk ? 1 : cues?.dadLook ?? 0;
    const interest = subject + wrap(child - subject) * check;

    // Anticipate the turn with the eyes. Keep the feet quiet as the child
    // passes in front of the adult, then orient along the arc of the step.
    const waitingToMove = walk && (outbound ? hero.x < x + .51 : hero.x > x - .51);
    const footHeading = waitingToMove ? (outbound ? 1.63 : -1.04) : walk ? interest : subject;
    const ahead = x + .12 * Math.sign(x - oldX);
    const tangent = Math.atan2(ahead - oldX, lane(ahead, outbound) - oldZ);
    const heading = speed > .1 ? tangent : footHeading;
    const delta = wrap(heading - yaw);
    // When the player starts back (or cuts the launch short), Dad may
    // still face the other landmark. Step through that turn before striding.
    if (!walk || cut || reduced || gait > .4) pivotAge = -1;
    else if (!wasWalking && Math.abs(delta) > .95) pivotAge = 0;
    if (pivotAge >= 0) pivotAge += dt;
    wasWalking = !!walk;
    const steps = walk ? pivotSteps(pivotAge, outbound) : cues;
    yaw = wrap(cut ? heading : yaw + clamp(delta * damp(dt, 11), turnRate * dt));
    glance += (clamp(wrap(interest - yaw), .68) - glance) * blend;
    const lookDown = Math.atan2(.34, Math.max(.25, Math.hypot(hero.x - x, hero.z - z)));
    const gaze = home && !outbound ? -.035 : walk ? .085 : .035 - .092 * (cues?.launch ?? 0);
    pitch += (gaze + (lookDown - gaze) * check - pitch) * blend;
    const y = HOME_FLOOR + (PATIO.top - HOME_FLOOR) * ease((x + .58) / .25);
    return { cut, x, y, z, yaw, gait, stride, glance, pitch,
      brace: Math.max(walk ? 0 : cues?.brace ?? 0, (cues?.recovery ?? 0) * .54 * (1 - gait)),
      stepRight: steps?.stepRight ?? 0,
      stepLeft: steps?.stepLeft ?? 0,
    };
  }
  return { update, reset() { previous = null; } };
}
