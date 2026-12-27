/** Small presentation-only corrections for the 1.43 m Rocketbox stand-in.
 * The coordinates are metres from the feet and radians in character space. */
const clamp = (value: number, low: number, high: number) => Math.max(low, Math.min(high, value));
const smooth = (value: number) => {
  const t = clamp(value, 0, 1);
  return t * t * (3 - 2 * t);
};

/** Fade attention outside peripheral vision. Crossing directly behind the hero
 * must never flip the head from its left limit to its right limit. */
export function attentionPose(yaw: number, dx: number, dy: number, dz: number, speed: number, interaction: number) {
  const forward = dx * Math.sin(yaw) + dz * Math.cos(yaw);
  const lateral = dx * Math.cos(yaw) - dz * Math.sin(yaw);
  const side = Math.atan2(lateral, forward);
  const distance = Math.hypot(dx, dz);
  const attention = (1 - smooth((Math.abs(side) - 1.05) / 1.2)) * smooth(distance / 0.28)
    * (1 - smooth((speed - 1.2) / 3.4));
  return {
    yaw: clamp(side, -0.85, 0.85) * attention,
    pitch: clamp(Math.atan2(1.32 - dy, distance), -0.52, 0.42) * attention,
    gesture: clamp(interaction, 0, 1) * attention * (1 - smooth((Math.abs(side) - 0.62) / 0.65)),
  };
}

/** Toe joints sit on the sole plane and ankle centres sit 8.03 cm above it.
 * Correct small clearances introduced by blending in-place clips. Preserve
 * the flight portion of a running stride and never move the physics capsule. */
export function soleLift(lowestSole: number, runningWeight: number) {
  const supported = 1 - clamp(runningWeight, 0, 1) * smooth((lowestSole - 0.025) / 0.055);
  return -clamp(lowestSole, -0.045, 0.035) * supported;
}

interface ToePoint { x: number; y: number; z: number; }

/** Pin one weight-bearing toe in world space for the short support interval.
 * Feed uncorrected joints into this filter. The result is a small visual offset
 * in metres, discarded on a cut or jump. A foot that rolls off its toe releases
 * gradually so the next stride never has to pull against its predecessor. */
export function createStanceAnchor() {
  let foot: 'left' | 'right' | null = null;
  let x = 0, z = 0;
  const offset = { x: 0, z: 0 };
  function reset() {
    foot = null;
    offset.x = offset.z = 0;
  }
  function update(left: ToePoint, right: ToePoint, floor: number, dt: number, stepping: boolean) {
    if (!stepping || (foot && (foot === 'left' ? left : right).y > floor + .022)) foot = null;
    if (!foot && stepping && Math.min(left.y, right.y) < floor + .009) {
      foot = left.y < right.y ? 'left' : 'right';
      const point = foot === 'left' ? left : right;
      x = point.x + offset.x; z = point.z + offset.z;
    }
    const toe = foot === 'left' ? left : right;
    const dx = x - toe.x, dz = z - toe.z;
    const distance = Math.hypot(dx, dz);
    // Release on sudden turns rather than stretching one leg across the other.
    if (foot && distance > .105) foot = null;
    if (foot) {
      const scale = Math.min(1, .055 / Math.max(.0001, distance));
      offset.x = dx * scale; offset.z = dz * scale;
    } else {
      const release = Math.exp(-dt * 19);
      offset.x *= release; offset.z *= release;
    }
    return offset;
  }
  return { reset, update };
}
