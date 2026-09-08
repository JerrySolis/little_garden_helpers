/**
 * Interface sounds: the noises a button makes.
 *
 * Every one of these is heard hundreds of times in a lesson, so all five are
 * short, quiet and made of one or two notes. They are pitched from the same
 * pentatonic scale as the music, which means a tap landing in the middle of a
 * music bed is in key with it rather than across it.
 *
 * The pair that matter most are `ui_back` and `ui_confirm`: one falls, one
 * rises. A child who cannot yet read the button knows which way they just
 * went.
 */

import { PEAK, SCALE, SECONDS_PER_BEAT, SR, TIMBRE, degree, hz } from '../lib/palette.mjs';
import { canvas, finish, normalise, note } from '../lib/synth.mjs';

/** One octave above the melody register, where a short blip carries. */
const UI_OCTAVE = 24;

/** Degrees of the pentatonic scale, so nothing here can clash with the music. */
const pitch = (d) => hz(degree(SCALE.pentatonic, d) + UI_OCTAVE);

/** Notes are spaced a sixth of a beat apart - fast enough to read as one sound. */
const GAP = SECONDS_PER_BEAT * 0.16;
const HOLD = GAP * 0.9;

const CLIPS = [
  {
    name: 'ui_tap',
    note: 'A button press. One blip - the shortest sound in the pack.',
    notes: [3],
    timbre: 'blip',
  },
  {
    name: 'ui_back',
    note: 'Close or go back. Two notes falling.',
    notes: [3, 1],
    timbre: 'chime',
  },
  {
    name: 'ui_confirm',
    note: 'Next, or a choice accepted. Two notes rising - the answer to ui_back.',
    notes: [2, 4],
    timbre: 'chime',
  },
  {
    name: 'ui_seed',
    note: 'A seed packet chosen. Wooden, so it belongs to the garden not the menu.',
    notes: [4],
    timbre: 'marimba',
  },
  {
    name: 'ui_panel',
    note: 'A panel opening. Three notes rising, softer and slower than a confirm.',
    notes: [0, 2, 4],
    timbre: 'chime',
  },
];

/**
 * Long enough to contain the last note's whole release.
 *
 * Derived rather than typed per clip: a hand-written duration that is a tenth
 * of a second short cuts the tail off mid-decay, and a cut tail is the click
 * these edge fades exist to prevent.
 */
function lengthOf(clip) {
  return (clip.notes.length - 1) * GAP + HOLD + TIMBRE[clip.timbre].release;
}

function render(clip) {
  const c = canvas(lengthOf(clip), SR.oneShot);
  clip.notes.forEach((d, i) => {
    note(c, { at: i * GAP, hold: HOLD, freq: pitch(d), timbre: clip.timbre });
  });
  return normalise(finish(c), PEAK.Ui);
}

export function uiClips() {
  return CLIPS.map((clip) => ({
    name: clip.name,
    group: 'Ui',
    note: clip.note,
    sampleRate: SR.oneShot,
    loop: false,
    render: () => render(clip),
  }));
}
