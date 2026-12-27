import { createPedestrianPopulation, pedestrianPosesAt } from './pedestrians.ts';
import { pointAtDistance } from './route.ts';

export const sprinkler = { x: -21.25, z: -19.1, y: -.07, period: 4.6 };
export const flocks = [
  { x: -15.5, z: -22.45, y: -.07, trigger: 11.5, yaw: -1.37, gap: .32 },
  { x: -148.4, z: -187, y: -.07, trigger: 24, yaw: -2.19, gap: .47 },
] as const;
export const carts = [[9, 1], [10.1, 1], [65, -1]].map(([s, side], i) => {
  const p = pointAtDistance(s), offset = side * 5.5;
  return { x: p.x + Math.cos(p.yaw) * offset, z: p.z - Math.sin(p.yaw) * offset,
    yaw: p.yaw - side * Math.PI / 2 + [.13, -.04, .26][i], y: .025 };
});

const tau = 2 * Math.PI;
const smooth = (n: number) => {
  const u = Math.max(0, Math.min(1, n));
  return u * u * (3 - 2 * u);
};

/** Each ibis has a slightly different bob and reaction time. They head out
 * over the treetops, staying aloft through the fog cutoff. Never loop an
 * airborne bird straight back to its starting spot in the player's view. */
export function ibisPose(index: number, clock: number, sinceApproach: number) {
  const site = flocks[index >> 1], second = index % 2;
  const t = Math.max(0, sinceApproach - second * site.gap);
  const phase = clock * (1.34 + index * .27) + index * 2.1;
  const feed = smooth((Math.sin(phase) + .3 * Math.cos(phase * 1.41)) * .96 + .15);
  const ready = smooth(t / .28);
  const air = Math.max(0, t - .22);
  const extend = smooth(air / .45);
  const stride = air * (4 + index * .27) + 5.7 * (air + Math.expm1(-air));
  const launch = site.yaw + .09 * second;
  const rise = 16 * -Math.expm1(-air * .33);
  const flight = air * tau * (3.55 + index * .047);
  const lift = .073 * Math.sin(flight + .65) * extend;
  const glide = smooth((Math.sin(air * 1.64 + index) - .12) * 2) * smooth((air - 2.2) / 1.3);
  return {
    x: site.x - second * .9 + stride * Math.sin(launch),
    z: site.z - second * .95 + stride * Math.cos(launch),
    y: site.y + rise + lift,
    yaw: launch + (1 - ready) * (.15 * Math.sin(.74 * phase) - .52 * second),
    dip: (1 - ready) * feed, unfold: smooth(t / .38),
    extend, flap: .20 + .91 * (1 - glide) * Math.cos(flight),
  };
}

// The resident approaching the gate uses the same closed footpath as the
// other pedestrians. Sample a point further along their path so her dog
// rounds each corner without swinging a metre out into the road.
const resident = createPedestrianPopulation().find(person => person.id === 'walker.connector.1.right')!;
const pair = [resident, { ...resident, phaseDistance: resident.phaseDistance + 1.24 }];
export function dogWalk(time: number) {
  const [walker, dog] = pedestrianPosesAt(time, pair);
  // Express the tether in the dog's local coordinates, attached to a waist belt.
  const dx = walker.x - dog.x, dz = walker.z - dog.z;
  const c = Math.cos(dog.yaw), s = Math.sin(dog.yaw);
  return { walker, dog,
    waist: [c * dx - s * dz, .94 * walker.heightScale, s * dx + c * dz] as const,
    gait: dog.walkPhase * 2,
  };
}
