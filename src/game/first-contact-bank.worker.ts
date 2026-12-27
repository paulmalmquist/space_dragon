import { lengths, renderContactSound } from './first-contact-score.ts';
import type { Sound } from './first-contact-score.ts';

// Opt-in only. Transfer the PCM once, avoiding synthesis on the movement path.
const sounds = Object.keys(lengths) as Sound[];
const bank = sounds.map(name => [name, renderContactSound(name)] as const);
postMessage(bank, { transfer: bank.map(([, pcm]) => pcm.buffer) });
