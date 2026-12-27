import type { Phase } from '../state.ts';

/** Elapsed time belongs to the scene. Animation never triggers a cue, a transition or a save. */
export interface ContactBeat {
  phase: Phase;
  time: number;
  /** Seconds from the start of the signal phase, absent for a restored checkpoint. */
  impact?: number;
}

function smooth(t: number) {
  t = Math.max(0, Math.min(t, 1));
  return t * t * (3 - 2 * t);
}

function pulse(t: number, rise: number, hold: number, fall: number) {
  return smooth(t / rise) * (1 - smooth((t - rise - hold) / fall));
}

/** Pick up the leading shoe before the turn, then bring the other foot around. */
export function pivotSteps(age: number, rightFirst: boolean) {
  const first = pulse(age, .128, .01, .145);
  const second = pulse(age - .283, .134, .01, .14);
  return { stepRight: rightFirst ? first : second, stepLeft: rightFirst ? second : first };
}

/** The child startles first. Dad then puts out his near arm and looks to the door.
 * One return glance at each destination keeps long pauses calm. */
export function openingActing(beat: ContactBeat, reduced: boolean) {
  const { phase, time, impact } = beat;
  const sinceHit = phase === 'signal' && impact !== undefined ? time - impact : -1;
  const turn = smooth((sinceHit - .14) / .49);
  const launch = phase === 'signal' && impact !== undefined && impact > 0 ? smooth(time / impact) * (1 - turn) : 0;
  const sharedLook = phase === 'backyard' || phase === 'map' ? pulse(time - .32, .24, .42, .45) : 0;
  // The camera returns from the yard during the release. Keep the reaction
  // visible over the child's shoulder until the first step.
  const recovery = reduced ? 0 : pulse(sinceHit - .54, .14, .16, .37);
  return {
    launch,
    turn,
    ...pivotSteps(reduced ? -1 : sinceHit - .115, true),
    startle: reduced ? 0 : pulse(sinceHit - .035, .09, .025, .34),
    blink: reduced ? 0 : pulse(sinceHit - .025, .045, .022, .105),
    brace: reduced ? 0 : pulse(sinceHit - .085, .19, .075, .63),
    recovery,
    // Hold attention on the other actor very briefly, then on the destination.
    childLook: Math.max(sharedLook, recovery * .77),
    dadLook: Math.max(sharedLook, pulse(sinceHit - .08, .14, .08, .23)),
    checkMap: phase === 'map' ? pulse(time - 1.57, .41, .15, .59) : 0,
  };
}
