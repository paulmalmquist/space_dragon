/** Presentation only. The checkpoint already belongs to the signal, so
 * interrupting this shot can't advance, replay or undo an interaction. */
export const BREAKUP = .83;
export const CUT_TO_YARD = 1.18;
export const TOUCHDOWN = 1.65;
export const HANDOFF = 2.35;
export function smooth(t: number) {
  const u = Math.min(1, Math.max(0, t));
  return (3 - 2*u)*u*u;
}

export function launchShot(t: number) {
  const age = t - TOUCHDOWN;
  // The velocity points down and toward the house. Keep the capsule clear
  // of the lanai. Its feet finish exactly at the existing collision box.
  const left = Math.max(0, -age);
  const height = 9.45*left + 3.7*left*left;
  const settle = age >= 0 ? .075 * Math.exp(-10*age) * Math.abs(Math.sin(19*age)) : 0;
  return {
    shot: t < BREAKUP ? 'launch' : t < CUT_TO_YARD ? 'distress' : age < 0 ? 'descent' : t < HANDOFF ? 'impact' : 'walk',
    x: 3.5 + 3.15*left,
    y: .01 + height + settle,
    z: -1.84*left,
    age,
    // A single broad pulse of scattered light. No strobe.
    glow: Math.exp(-Math.abs(age) * (age < 0 ? 11 : 5.7)),
  };
}
