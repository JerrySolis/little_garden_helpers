/**
 * The whole sound pack's musical vocabulary. Nothing else in this tool is
 * allowed to write a frequency, a tempo, an envelope time or a level - if a
 * clip needs a new sound it gets a *named* entry here first.
 *
 * That rule is the audio twin of lib/palette.mjs in tools/art, and it exists
 * for the same reason: it is the only thing that stops the fourth music track
 * sounding bolted on beside the first three.
 *
 * Chosen for grade-schoolers on classroom tablets: one warm key, a slow tempo,
 * soft-edged timbres with no harmonics high enough to be shrill, and levels
 * well below full scale so nothing ever startles a room.
 */

// ---------------------------------------------------------------------------
// Sample rates
// ---------------------------------------------------------------------------

/**
 * Two rates, for one reason: memory on the 4 GB floor.
 *
 * Music and the ambience bed are imported as Streaming, so their length costs
 * disk, not RAM - they can afford full rate. Every short one-shot is imported
 * Decompress On Load and therefore sits in RAM as PCM for the whole session,
 * so halving its rate halves its resident cost. 22.05 kHz reaches 11 kHz,
 * which is above everything these soft sounds contain.
 */
export const SR = {
  stream: 44100,
  oneShot: 22050,
};

// ---------------------------------------------------------------------------
// Key, scale and tempo - shared by every music track and every melodic effect
// ---------------------------------------------------------------------------

/** F major. Low enough to be warm, and the root of every pitch below. */
export const KEY = { name: 'F major', rootHz: 174.6141 }; // F3

export const TEMPO_BPM = 72;
export const BEATS_PER_BAR = 4;

export const SECONDS_PER_BEAT = 60 / TEMPO_BPM;
export const SECONDS_PER_BAR = SECONDS_PER_BEAT * BEATS_PER_BAR;

/**
 * Semitones above the root.
 *
 * Melodies only ever use PENTATONIC. That is the single strongest guarantee in
 * this file: a major pentatonic scale contains no semitone and no tritone, so
 * no two notes drawn from it - in any order, over any of the chords below -
 * can sound harsh. It is what lets a melody be generated from a seed and still
 * be safe to put in front of a class.
 */
export const SCALE = {
  pentatonic: [0, 2, 4, 7, 9],
  major: [0, 2, 4, 5, 7, 9, 11],
};

/**
 * The four chords the pack is built from, as semitones above the root.
 * All diatonic to F major, all warm: F, Dm, Bb, C.
 */
export const CHORD = {
  I: [0, 4, 7],    // F
  vi: [-3, 0, 4],  // Dm, voiced under the tonic so the bed never leaps
  IV: [-7, -3, 0], // Bb
  V: [-5, -1, 2],  // C
};

/** Bass roots, one octave below the chord voicing. */
export const CHORD_ROOT = { I: -12, vi: -15, IV: -19, V: -17 };

// ---------------------------------------------------------------------------
// Timbres
// ---------------------------------------------------------------------------

/**
 * Every instrument in the pack. A timbre is a set of harmonic partials plus an
 * ADSR envelope; there are no filters, no noise and no detuned stacks beyond
 * what is listed here.
 *
 * Partials are [ratio, gain]. Deliberately none above the 4th harmonic and
 * none of them loud: the 5th harmonic upward is where "bright" turns into
 * "piercing" on a tablet speaker.
 */
export const TIMBRE = {
  /** Slow, sustained chord bed. The floor every track stands on. */
  pad: {
    partials: [[1, 1], [2, 0.22], [3, 0.08]],
    detuneCents: 5,
    attack: 0.85, decay: 1.10, sustain: 0.62, release: 1.60,
  },

  /** Soft struck bell for melodies. Fast onset, long gentle tail. */
  bell: {
    partials: [[1, 1], [2, 0.30], [3, 0.10]],
    detuneCents: 0,
    attack: 0.006, decay: 1.30, sustain: 0, release: 1.10,
  },

  /** Wooden marimba tone. Shorter than the bell, rounder than a pluck. */
  marimba: {
    partials: [[1, 1], [2, 0.16], [4, 0.06]],
    detuneCents: 0,
    attack: 0.004, decay: 0.42, sustain: 0, release: 0.34,
  },

  /** Round, almost sine bass. Carries the chord root, never the tune. */
  bass: {
    partials: [[1, 1], [2, 0.10]],
    detuneCents: 0,
    attack: 0.03, decay: 0.55, sustain: 0.42, release: 0.70,
  },

  /** Very short blip for taps. Nothing lingers, nothing rings. */
  blip: {
    partials: [[1, 1], [2, 0.12]],
    detuneCents: 0,
    attack: 0.004, decay: 0.09, sustain: 0, release: 0.07,
  },

  /** A softer, longer blip for a confirm or a panel. */
  chime: {
    partials: [[1, 1], [2, 0.24], [3, 0.07]],
    detuneCents: 0,
    attack: 0.008, decay: 0.36, sustain: 0, release: 0.32,
  },

  /** Low, dull body for a seed going into soil. */
  thud: {
    partials: [[1, 1], [1.5, 0.14]],
    detuneCents: 0,
    attack: 0.005, decay: 0.16, sustain: 0, release: 0.12,
  },
};

// ---------------------------------------------------------------------------
// Noise colours - the only non-pitched material in the pack
// ---------------------------------------------------------------------------

/**
 * Noise is always band-limited. `lowHz` is a one-pole high-pass that removes
 * rumble; `highHz` is a one-pole low-pass that removes hiss. Nothing in this
 * pack is allowed to run unfiltered white noise at a child's ear.
 */
export const NOISE = {
  /** Watering can: a wide, soft splash. */
  water: { lowHz: 220, highHz: 2600 },
  /** Pulling a weed: drier and lower, like leaves against soil. */
  soil: { lowHz: 120, highHz: 1500 },
  /** The ambience bed: distant air, almost no top end at all. */
  air: { lowHz: 90, highHz: 900 },
  /** A breeze through leaves: a touch brighter than the bed. */
  breeze: { lowHz: 160, highHz: 2200 },
};

// ---------------------------------------------------------------------------
// Levels
// ---------------------------------------------------------------------------

/**
 * Peak level each group is normalised to, as a linear amplitude.
 *
 * Every clip is normalised to its group's peak, so no clip can be louder than
 * another by accident, and nothing anywhere reaches full scale. The ambience
 * bed sits 12 dB under the music because it is meant to be noticed only when
 * it stops.
 *
 * Ambience one-shots sit below the interface, because a bird that is as loud
 * as a button is a bird that gets noticed - and a sound noticed twice is a
 * sound a teacher turns off.
 *
 * GardenSoft is for the one sound that must never feel like a telling-off:
 * a wrong quiz answer. It is the quietest melodic clip in the pack.
 *
 *   0.355 = -9 dBFS      0.281 = -11 dBFS     0.178 = -15 dBFS
 *   0.316 = -10 dBFS     0.221 = -13 dBFS     0.100 = -20 dBFS
 */
export const PEAK = {
  Music: 0.355,
  Ui: 0.281,
  Garden: 0.316,
  GardenSoft: 0.221,
  Ambience: 0.178,
  AmbienceBed: 0.100,
};

/** Relative gains inside a music mix, so the tune sits above the bed. */
export const MIX = { pad: 0.55, bass: 0.45, melody: 0.85 };

// ---------------------------------------------------------------------------
// Loop construction
// ---------------------------------------------------------------------------

/**
 * How much extra is rendered past the end of a loop and folded back onto its
 * start. A bell struck in the last bar rings for over a second; without this
 * that tail is chopped off at the loop point and you hear the join. See
 * wrapTail in lib/synth.mjs.
 */
export const LOOP_TAIL_SECONDS = 3.0;

/**
 * Noise cannot be tail-folded - it has no notes to ring on - so the ambience
 * bed loops by cross-fading its last seconds with its first. Long enough that
 * the fade is inaudible in noise, short enough to leave most of the bed alone.
 */
export const NOISE_CROSSFADE_SECONDS = 2.5;

/** Click guard on the ends of a one-shot, in seconds. */
export const EDGE_FADE_SECONDS = 0.004;

// ---------------------------------------------------------------------------

/** Frequency of a note, given as semitones above the key's root. */
export const hz = (semitones) => KEY.rootHz * Math.pow(2, semitones / 12);

/** The nth degree of a scale, wrapping into higher octaves as n grows. */
export function degree(scale, n) {
  const size = scale.length;
  const octave = Math.floor(n / size);
  const step = n - octave * size;
  return scale[step] + octave * 12;
}
