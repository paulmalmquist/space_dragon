import { Vector3 } from '@babylonjs/core/Maths/math';

type Point = [number, number, number];
function sightline(title: string, eye: Point, lookAt: Point, fov: number) {
  const target = new Vector3(...lookAt);
  const offset = new Vector3(...eye).subtract(target);
  return {
    title, target, fov,
    alpha: Math.atan2(offset.z, offset.x), beta: Math.acos(offset.y / offset.length()),
    radius: offset.length(),
  };
}

/** The camera moves around one live model. Artwork and room scale remain estimates. */
export const HOUSE_VIEWS = {
  lounge: sightline('Living room', [-1.09,1.57,.54], [-5.32,1.29,-.99], 1.01),
  dining: sightline('Dining room', [-8.42,1.57,.93], [-10.65,1.04,-1.71], 1.02),
  kitchen: sightline('Kitchen', [-10.1,1.63,-.54], [-10.51,1.32,2.35], 1.12),
  hall: sightline('Entry hall', [-15.3,1.67,2.46], [-15.53,1.38,-.58], 1.04),
  garage: sightline('Through the garage', [-15.25,1.6,1.42], [-15.27,1.28,5.87], .98),
  workshop: sightline('Bikes and workshop', [-16.68,1.64,4.11], [-12.06,1.07,7.33], 1.01),
  porch: sightline('Front porch', [-21.45,1.43,1.17], [-16.73,1.57,.58], 1.02),
  front: sightline('Front of the house', [-28.3,2.14,7.4], [-17.6,2.03,2.48], .82),
  street: sightline('Neighborhood', [-25.45,1.79,-18.9], [-22.67,1.45,-27.7], .90),
  workstation: sightline('Computer nook', [-5.54,1.53,-1.07], [-3.8,1.42,1.55], .99),
  threshold: sightline('Sliding doors', [-2.17,1.50,-.59], [1.63,1.25,.62], 1.04),
  lanai: sightline('Covered patio', [-.07,1.51,-1.92], [2.33,1.14,2.63], 1.03),
  pool: sightline('Pool deck', [.55,2.05,-4.28], [5.25,.32,-7.4], .88),
  lakeside: sightline('Across the lake', [16.76,2.13,-1.53], [32.5,1.78,-11.63], .57),
  lawn: sightline('Looking home', [5.71,1.61,-1.49], [-.07,1.32,.63], .87),
} as const;
export type HouseView = keyof typeof HOUSE_VIEWS;
export const isHouseView = (value: string | null): value is HouseView =>
  value !== null && Object.hasOwn(HOUSE_VIEWS, value);
