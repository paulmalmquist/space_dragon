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
