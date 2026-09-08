/**
 * The background music beds.
 *
 * Four tracks, all eight bars long, all in the same key and tempo, all built
 * from the same four chords and the same pentatonic scale. They differ only in
 * which order the chords come round, which instrument carries the tune, how
 * busy that tune is, and where it sits. That is deliberate: the game shuffles
 * them, so track 4 follows track 1 with no warning and they have to sound like
 * four pages of one book.
 *
 * Every track loops. The tune is generated from the track's own name as a
 * seed, so it is the same eight bars every rebuild, on every machine.
 */

import {
  BEATS_PER_BAR,
  CHORD,
  CHORD_ROOT,
  LOOP_TAIL_SECONDS,
  MIX,
  PEAK,
  SCALE,
  SECONDS_PER_BAR,
  SECONDS_PER_BEAT,
  SR,
  degree,
  hz,
} from '../lib/palette.mjs';
import { canvas, normalise, note, wrapTail } from '../lib/synth.mjs';

/** Eight bars at 72 BPM is 26.7 seconds - long enough not to feel like a jingle. */
const BARS = 8;

/** Melody slots per bar. Eighth notes; most of them are left empty. */
const SLOTS_PER_BAR = BEATS_PER_BAR * 2;

/**
 * How far the melody may wander, as pentatonic degrees above the melody's own
 * base. Five degrees is one octave of the scale - wide enough to be a tune,
 * narrow enough that it never climbs into the shrill end.
 */
const MELODY_RANGE = 5;

const TRACKS = [
  {
    name: 'music_morning',
    note: 'Bell over a warm pad. The track a fresh profile opens on.',
    progression: ['I', 'vi', 'IV', 'V'],
    melodyTimbre: 'bell',
    melodyOctave: 12,
    density: 0.34,
    bass: true,
  },
  {
    name: 'music_sunny',
    note: 'Marimba over a light pad. The busiest of the four, and still sparse.',
    progression: ['I', 'IV', 'I', 'V'],
    melodyTimbre: 'marimba',
    melodyOctave: 12,
    density: 0.44,
    bass: true,
  },
  {
    name: 'music_breeze',
    note: 'A high, sparse bell and no bass. The most open of the four.',
    progression: ['IV', 'I', 'vi', 'V'],
    melodyTimbre: 'bell',
    melodyOctave: 24,
    density: 0.22,
    bass: false,
  },
  {
    name: 'music_evening',
    note: 'Low pad and a slow marimba. The calmest of the four.',
    progression: ['vi', 'IV', 'I', 'V'],
    melodyTimbre: 'marimba',
    melodyOctave: 12,
    density: 0.26,
    bass: true,
  },
];

/**
 * The chord bed: three sustained tones per bar, held almost to the bar line so
 * one chord melts into the next rather than stopping and restarting.
 */
function layPad(c, chordName, at) {
  for (const semitone of CHORD[chordName]) {
    note(c, {
      at,
      hold: SECONDS_PER_BAR * 0.94,
      freq: hz(semitone),
      gain: MIX.pad,
      timbre: 'pad',
    });
  }
}

/** One round bass note on the downbeat of the bar. */
function layBass(c, chordName, at) {
  note(c, {
    at,
    hold: SECONDS_PER_BEAT * 2,
    freq: hz(CHORD_ROOT[chordName]),
    gain: MIX.bass,
    timbre: 'bass',
  });
}

/**
 * The tune, one bar at a time.
 *
 * It is a random walk over the pentatonic scale, which is why it can be
 * generated and still be safe: the scale contains no semitone and no tritone,
 * so no note it lands on can clash with the chord underneath, whichever chord
 * that happens to be.
 *
 * `step` returns the walk's next position. The weights lean heavily on staying
 * put or moving one degree, so the melody steps rather than leaps - a leaping
 * generated tune is the thing that sounds like a machine wrote it.
 */
function layMelody(c, track, at, walk, random) {
  for (let slot = 0; slot < SLOTS_PER_BAR; slot++) {
    // Off-beats are half as likely to carry a note, which is what gives the
    // tune a pulse instead of an even trickle.
    const onBeat = slot % 2 === 0;
    if (!random.chance(onBeat ? track.density : track.density * 0.5)) continue;

    const move = random.pick([-2, -1, -1, 0, 0, 1, 1, 2]);
    walk.position = Math.max(0, Math.min(MELODY_RANGE, walk.position + move));

    const semitone = degree(SCALE.pentatonic, walk.position) + track.melodyOctave;
    // A note reaches to the next slot or the one after; nothing is shorter
    // than an eighth, so nothing is hurried.
    const hold = SECONDS_PER_BEAT * (random.chance(0.35) ? 1 : 0.5);

    note(c, {
      at: at + slot * (SECONDS_PER_BAR / SLOTS_PER_BAR),
      hold,
      freq: hz(semitone),
      gain: MIX.melody,
      timbre: track.melodyTimbre,
    });
  }
}

function render(track, random) {
  const seconds = BARS * SECONDS_PER_BAR;
  const c = canvas(seconds, SR.stream, LOOP_TAIL_SECONDS);
  const walk = { position: 2 };

  for (let bar = 0; bar < BARS; bar++) {
    const at = bar * SECONDS_PER_BAR;
    const chordName = track.progression[bar % track.progression.length];

    layPad(c, chordName, at);
    if (track.bass) layBass(c, chordName, at);
    layMelody(c, track, at, walk, random);
  }

  return normalise(wrapTail(c), PEAK.Music);
}

export function musicClips() {
  return TRACKS.map((track) => ({
    name: track.name,
    group: 'Music',
    note: track.note,
    sampleRate: SR.stream,
    loop: true,
    render: (random) => render(track, random),
  }));
}

/** The ids the shuffle pool draws from, in the order they are declared. */
export const musicTrackNames = TRACKS.map((t) => t.name);
