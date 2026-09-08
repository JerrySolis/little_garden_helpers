/**
 * The garden's outdoor sound: one bed that never stops, and two occasional
 * one-shots the game fires at randomised intervals on top of it.
 *
 * The bed is noise, not music, and it is 12 dB below the music beds. It is
 * supposed to be the thing you only notice when it stops.
 *
 * The birds are pitched from the same pentatonic scale as everything else, one
 * more octave up. That sounds like an odd thing to bother with for a bird, and
 * it is the reason a chirp landing over a music bed sounds like part of the
 * garden instead of an accident.
 */

import {
  NOISE,
  NOISE_CROSSFADE_SECONDS,
  PEAK,
  SCALE,
  SR,
  degree,
  hz,
} from '../lib/palette.mjs';
import { canvas, crossfadeLoop, finish, noise, normalise, note } from '../lib/synth.mjs';

/** Twenty seconds. Long enough that the loop is not a pattern you can hold. */
const BED_SECONDS = 20;

/** Two octaves above the interface blips - bird territory, still in key. */
const BIRD_OCTAVE = 36;

const pitch = (d) => hz(degree(SCALE.pentatonic, d) + BIRD_OCTAVE);

/**
 * The bed's slow swell.
 *
 * `cycles` must be a whole number of cycles across BED_SECONDS, or the swell
 * would be at a different point at the loop point than at the start and the
 * cross-fade would blend two different amplitudes into an audible pulse.
 */
function swell(cycles, depth, spanSeconds) {
  return (t01) => 1 + depth * Math.sin((2 * Math.PI * cycles * t01 * spanSeconds) / BED_SECONDS);
}

function renderBed(random) {
  const span = BED_SECONDS + NOISE_CROSSFADE_SECONDS;
  const c = canvas(BED_SECONDS, SR.stream, NOISE_CROSSFADE_SECONDS);

  // Two layers moving at different rates. One alone is a flat hiss; two
  // breathing against each other is what reads as air rather than static.
  noise(c, { at: 0, seconds: span, band: NOISE.air, gain: 1, shape: swell(3, 0.30, span), random });
  noise(c, { at: 0, seconds: span, band: NOISE.breeze, gain: 0.22, shape: swell(2, 0.45, span), random });

  return normalise(crossfadeLoop(c), PEAK.AmbienceBed);
}

/**
 * Two bird calls rather than one.
 *
 * The ambience source plays its one-shots on top of a looping bed, and pitch
 * jitter on that source would shift the bed itself - so the variety that stops
 * a repeated chirp grating has to be baked in here instead. The game picks
 * between them.
 */
const BIRDS = [
  { name: 'amb_bird_a', notes: [4, 6, 4], note: 'A three-note call, the higher of the two birds.' },
  { name: 'amb_bird_b', notes: [2, 4], note: 'A two-note call, lower and shorter.' },
];

function renderBird(bird, random) {
  const c = canvas(1.0, SR.oneShot);
  let at = 0.02;

  for (const d of bird.notes) {
    note(c, { at, hold: 0.035, freq: pitch(d), timbre: 'blip' });
    at += random.range(0.09, 0.15);
  }

  return normalise(finish(c), PEAK.Ambience);
}

function renderBreeze(random) {
  const c = canvas(2.2, SR.oneShot);
  // A slow rise and a slower fall - a gust, not a burst.
  noise(c, {
    at: 0,
    seconds: 2.0,
    band: NOISE.breeze,
    gain: 1,
    shape: (t) => Math.sin(Math.PI * Math.pow(t, 0.8)),
    random,
  });
  return normalise(finish(c), PEAK.Ambience);
}

export function ambienceClips() {
  return [
    {
      name: 'amb_garden_loop',
      group: 'Ambience',
      note: 'The outdoor bed. Loops forever, 12 dB under the music.',
      sampleRate: SR.stream,
      loop: true,
      render: renderBed,
    },
    ...BIRDS.map((bird) => ({
      name: bird.name,
      group: 'Ambience',
      note: bird.note,
      sampleRate: SR.oneShot,
      loop: false,
      render: (random) => renderBird(bird, random),
    })),
    {
      name: 'amb_breeze',
      group: 'Ambience',
      note: 'A gust through leaves. The wide one-shot, two seconds long.',
      sampleRate: SR.oneShot,
      loop: false,
      render: renderBreeze,
    },
  ];
}
