/**
 * First Contact's provisional score. A detuned C hum under a broken sol–mi–la
 * transmission answers in the pod's glass overtones. No final cadence or reward.
 * ContactSound.cs uses the same notes and clock. Story footsteps follow distance traveled.
 */
export type ContactCue = 'signal' | 'impact' | 'near' | 'open' | 'scan';
export type Sound = ContactCue | 'room' | 'yard' | 'floor' | 'grass';
export const CONTACT_HZ = 22050;
export const lengths: Record<Sound, number> = {
  room: 5, yard: 8, signal: 3.3, impact: 2.1, near: 1.2, open: 3.7, scan: 1.45, floor: .22, grass: .22,
};
const frames = (seconds: number) => Math.round(seconds * CONTACT_HZ);

/** Seeded mono PCM. All delays are sample offsets, independent of the render frame rate. */
export function renderContactSound(name: Sound): Float32Array<ArrayBuffer> {
  const duration = lengths[name];
  const overlap = name === 'room' || name === 'yard' ? frames(.32) : 0;
  const pcm = new Float32Array(frames(duration) + overlap);
  let seed = 2201;
  // Subtract two filtered copies of the same noise to isolate a band of air.
  function air(start: number, span: number, gain: number, low: number, high: number, fade: number) {
    let bass = 0, treble = 0;
    const first = frames(start), count = frames(span);
    for (let i = 0; i < count && first + i < pcm.length; i++) {
      seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
      const noise = seed / 2147483648 - 1;
      const t = i / count;
      treble += high * (noise - treble);
      bass += low * (noise - bass);
      const envelope = fade === 0 ? 1 : Math.min(1, t / fade) * (1 - t) * (1 - t);
      pcm[first + i] += gain * envelope * (treble - bass);
    }
  }
  // A quartic glide with fast pitch settling. Pad voices use long attacks,
  // resonant bodies and transients use much shorter attacks.
  function note(start: number, span: number, gain: number, from: number, to: number, attack: number, decay: number) {
    const first = frames(start), count = frames(span), rate = Math.PI * 2 / CONTACT_HZ;
    const release = Math.exp(-decay / count);
    let phase = 0, volume = gain;
    for (let i = 0; i < count && first + i < pcm.length; i++) {
      const rest = 1 - i / count;
      const envelope = Math.min(1, i / (attack * CONTACT_HZ), rest * 12);
      pcm[first + i] += Math.sin(phase) * envelope * volume;
      phase += rate * (to + (from - to) * rest * rest * rest * rest);
      volume *= release;
    }
  }
  function glass(at: number, hz: number, gain: number) {
    note(at, 1.65, gain, hz * 1.004, hz, .006, 5);
    note(at, .64, gain * .42, hz * 2.013, hz * 2.008, .002, 5);
    note(at, .31, gain * .19, hz * 4.11, hz * 4.09, .001, 6);
    note(at + .16, 1.46, gain * .21, hz * .996, hz, .09, 3);
  }
  switch (name) {
    case 'room':
      // Soft air and the slow beating of two fan harmonics.
      air(0, 5.32, .145, .01, .092, 0);
      note(0, 5.32, .015, 119.7, 119.7, .4, .1);
      note(.02, 5.3, .008, 120.2, 120.2, .65, .1);
      break;
    case 'yard':
      air(0, 8.32, .086, .018, .16, 0);
      air(.45, 4.3, .071, .06, .52, .23);
      air(5, 2.9, .052, .03, .43, .37);
      // A near and a distant tree frog with irregular cricket trills.
      note(.95, .13, .027, 1330, 1760, .011, 2.9);
      note(1.12, .2, .019, 1410, 1640, .02, 3.7);
      note(4.85, .18, .016, 1100, 1420, .01, 3);
      for (const at of [2.28, 2.71, 6.5, 6.94, 7.35]) {
        for (let i = 0; i < 4; i++) note(at + .036 * i, .034, .014, 3780, 3850, .006, 2);
      }
      break;
    case 'signal':
      air(0, .23, .279, .16, .86, .025);
      air(.27, .19, .15, .045, .72, .02);
      air(.64, .57, .21, .07, .68, .07);
      note(.02, .12, .13, 428, 392, .009, 2);
      note(.29, .09, .1, 308, 329.63, .01, 1.4);
      note(.68, .22, .11, 485, 440, .022, 3);
      // Engine wash under the feed, then a falling whistle under the cut.
      air(.04, .76, .26, .008, .046, .29);
      note(.07, .74, .05, 48, 79, .35, 1.3);
      air(1.01, .48, .19, .03, .33, .21);
      note(1.05, .445, .062, 762, 122, .23, 1.05);
      // Morrow's Long Note, slightly flat of C3, outlasting the transmission.
      note(.08, 3.18, .119, 129.6, 129.6, .55, .86);
      note(.1, 2.9, .048, 259.2, 259.2, .36, 1.1);
      break;
    case 'impact':
      air(0, .4, .19, .06, .71, .12);
      note(.012, .68, .28, 174, 47, .004, 6);
      note(.026, .85, .21, 83, 43, .008, 4);
      air(.018, 1.6, .62, .005, .19, .02);
      air(.14, 1.91, .29, .004, .088, .065);
      for (const at of [.19, .27, .51, .58, .82]) {
        air(at, .067, .115, .16, .82, .04);
        note(at, .16, .057, 630 + at * 880, 560 + at * 860, .003, 7);
      }
      break;
    case 'near':
      air(0, .9, .14, .04, .42, .34);
      note(.03, .9, .112, 97, 196, .25, 2.25);
      note(.25, .91, .065, 580, 587.33, .08, 3);
      break;
    case 'open':
      // Pressure release, latch, then the call returned by the Core.
      air(0, 1.2, .16, .08, .54, .09);
      note(.04, 1.28, .132, 65, 98, .16, 3.4);
      air(.21, .08, .22, .08, .8, .017);
      note(.21, .17, .09, 540, 410, .003, 5);
      note(.24, 3.31, .098, 146.83, 146.83, .51, 1.82);
      note(.32, 3.06, .081, 220, 220, .58, 2.4);
      glass(.38, 392, .179);
      glass(.65, 329.63, .156);
      glass(1.04, 440, .193);
      glass(1.86, 587.33, .107);
      break;
    case 'floor':
      note(0, .12, .098, 190, 80, .002, 5);
      air(.003, .089, .15, .07, .56, .04);
      air(.064, .135, .092, .09, .38, .12);
      break;
    case 'grass':
      note(0, .12, .064, 135, 64, .004, 5);
      air(.002, .18, .145, .05, .36, .09);
      air(.074, .123, .081, .27, .78, .15);
      break;
    case 'scan':
      air(0, .38, .092, .15, .81, .26);
      note(.015, .3, .073, 294, 1174, .08, 2);
      glass(.105, 783.99, .104);
      glass(.24, 1174.66, .094);
      break;
  }
  // Crossfade the head into the tail before rotating the loop point.
  for (let i = 0; i < overlap; i++) {
    const mix = i / overlap;
    pcm[i] = mix * pcm[i] + (1 - mix) * pcm[pcm.length - overlap + i];
  }
  if (!overlap) {
    for (let i = 0; i < 256; i++) pcm[pcm.length - 1 - i] *= i / 256;
  }
  return pcm.subarray(0, frames(duration));
}
