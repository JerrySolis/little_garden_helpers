/**
 * The seven gameplay sounds the game already asks for: planting, watering,
 * weeding, harvesting, the two quiz answers, and a badge.
 *
 * Two rules run through all of them.
 *
 * The first is that a wrong answer must not punish. `sfx_answer_wrong` is two
 * soft notes falling, not a buzzer - this is a classroom, the child is nine,
 * and twenty-four others can hear it. It is deliberately the quietest melodic
 * sound in the pack.
 *
 * The second is that the physical actions - planting, watering, weeding - are
 * noise, not notes, so they read as things happening in soil rather than as
 * more interface. Every one of them is band-limited by an entry in the
 * palette's NOISE table; none of them is raw white noise.
 */

import {
  NOISE,
  PEAK,
  SCALE,
  SECONDS_PER_BEAT,
  SR,
  degree,
  hz,
} from '../lib/palette.mjs';
import { canvas, finish, noise, normalise, note } from '../lib/synth.mjs';

const pitch = (d, octave) => hz(degree(SCALE.pentatonic, d) + octave);

/** Rises to a peak a fifth of the way in, then falls away. A splash. */
const splash = (t) => Math.min(1, t * 5) * Math.pow(1 - t, 1.4);

/** Straight decay from the moment of contact. A thud, a pull. */
const strike = (t) => Math.pow(1 - t, 2.2);

const CLIPS = [
  {
    name: 'sfx_plant',
    note: 'A seed pressed into soil: a low thud with a little earth around it.',
    seconds: 0.55,
    render(c, random) {
      note(c, { at: 0, hold: 0.06, freq: pitch(0, -12), timbre: 'thud' });
      noise(c, { at: 0.01, seconds: 0.26, band: NOISE.soil, gain: 0.5, shape: strike, random });
    },
  },
  {
    name: 'sfx_water',
    note: 'The watering can: a soft wide splash, wobbling as the can pours.',
    seconds: 0.95,
    render(c, random) {
      // Three overlapping bursts rather than one, so the pour has a shape
      // instead of a single flat hiss.
      noise(c, { at: 0.00, seconds: 0.70, band: NOISE.water, gain: 1.00, shape: splash, random });
      noise(c, { at: 0.12, seconds: 0.52, band: NOISE.water, gain: 0.55, shape: splash, random });
      noise(c, { at: 0.30, seconds: 0.42, band: NOISE.water, gain: 0.35, shape: splash, random });
    },
  },
  {
    name: 'sfx_weed',
    note: 'A weed pulled: a short dry rustle with a low note under it.',
    seconds: 0.45,
    render(c, random) {
      noise(c, { at: 0, seconds: 0.24, band: NOISE.soil, gain: 1, shape: strike, random });
      note(c, { at: 0.02, hold: 0.05, freq: pitch(1, -12), timbre: 'thud' });
    },
  },
  {
    name: 'sfx_harvest',
    note: 'Something picked: three wooden notes rising, plus the rustle of leaves.',
    seconds: 0.95,
    render(c, random) {
      noise(c, { at: 0, seconds: 0.2, band: NOISE.soil, gain: 0.35, shape: strike, random });
      [0, 2, 4].forEach((d, i) => {
        note(c, {
          at: 0.04 + i * SECONDS_PER_BEAT * 0.18,
          hold: SECONDS_PER_BEAT * 0.16,
          freq: pitch(d, 12),
          timbre: 'marimba',
        });
      });
    },
  },
  {
    name: 'sfx_answer_correct',
    note: 'A right answer: three bell notes rising through the scale.',
    seconds: 1.30,
    render(c) {
      [2, 4, 6].forEach((d, i) => {
        note(c, {
          at: i * SECONDS_PER_BEAT * 0.17,
          hold: SECONDS_PER_BEAT * 0.15,
          freq: pitch(d, 12),
          timbre: 'bell',
        });
      });
    },
  },
  {
    name: 'sfx_answer_wrong',
    note: 'A wrong answer: two soft notes falling. Not a buzzer - see the header.',
    seconds: 0.80,
    peak: PEAK.GardenSoft,
    render(c) {
      [3, 1].forEach((d, i) => {
        note(c, {
          at: i * SECONDS_PER_BEAT * 0.22,
          hold: SECONDS_PER_BEAT * 0.2,
          freq: pitch(d, 0),
          timbre: 'chime',
        });
      });
    },
  },
  {
    name: 'sfx_badge',
    note: 'A badge earned: five bell notes up the pentatonic scale. The only fanfare.',
    seconds: 1.90,
    render(c) {
      [0, 2, 4, 5, 7].forEach((d, i) => {
        note(c, {
          at: i * SECONDS_PER_BEAT * 0.15,
          hold: SECONDS_PER_BEAT * 0.14,
          freq: pitch(d, 12),
          timbre: 'bell',
        });
      });
      // One long low note under the run, so the badge feels like an arrival
      // rather than five separate dings.
      note(c, { at: 0, hold: SECONDS_PER_BEAT * 0.8, freq: pitch(0, -12), timbre: 'bass' });
    },
  },
];

export function gardenClips() {
  return CLIPS.map((clip) => ({
    name: clip.name,
    group: 'Garden',
    note: clip.note,
    sampleRate: SR.oneShot,
    loop: false,
    render: (random) => {
      const c = canvas(clip.seconds, SR.oneShot);
      clip.render(c, random);
      return normalise(finish(c), clip.peak ?? PEAK.Garden);
    },
  }));
}
