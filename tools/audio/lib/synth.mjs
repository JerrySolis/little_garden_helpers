/**
 * The primitives every clip is composed from - the audio twin of lib/svg.mjs.
 *
 * A clip module never writes a raw oscillator or a raw random number: it asks
 * for a `Canvas`, plays `note`s and `noise` onto it, and hands the buffer back.
 * All the pitch, envelope and level numbers come from lib/palette.mjs.
 *
 * DETERMINISM IS THE POINT. Every random choice in this pack comes from
 * `rng(name)`, seeded from the clip's own name. There is no Math.random
 * anywhere in tools/audio, because a rebuild that is not byte-identical churns
 * a multi-megabyte Git LFS object every time anyone runs it.
 */

import {
  EDGE_FADE_SECONDS,
  NOISE_CROSSFADE_SECONDS,
  TIMBRE,
} from './palette.mjs';

// ---------------------------------------------------------------------------
// Seeded randomness
// ---------------------------------------------------------------------------

/** FNV-1a. Turns a clip name into the seed for that clip's own generator. */
function hashName(name) {
  let hash = 0x811c9dc5;
  for (let i = 0; i < name.length; i++) {
    hash ^= name.charCodeAt(i);
    hash = Math.imul(hash, 0x01000193);
  }
  return hash >>> 0;
}

/**
 * A generator seeded from a name. Two clips with different names get
 * different material; the same clip gets the same material forever.
 *
 * mulberry32: 32-bit integer state, no floating point in the state, so it
 * steps identically on every machine.
 */
export function rng(name) {
  let state = hashName(name);

  const next = () => {
    state = (state + 0x6d2b79f5) >>> 0;
    let t = state;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };

  return {
    /** A float in [0, 1). */
    unit: next,
    /** A float in [min, max). */
    range: (min, max) => min + next() * (max - min),
    /** An integer in [0, count). */
    int: (count) => Math.floor(next() * count),
    /** One item from a list. */
    pick: (items) => items[Math.floor(next() * items.length)],
    /** True with the given probability. */
    chance: (probability) => next() < probability,
  };
}

// ---------------------------------------------------------------------------
// The canvas
// ---------------------------------------------------------------------------

/**
 * A block of silence to play notes onto.
 *
 * `seconds` is the clip's real length; `tailSeconds` is extra room past the
 * end so a note struck near the end can ring out. What happens to that tail
 * depends on the clip: a loop folds it back onto the start (wrapTail), a
 * one-shot just keeps it (finish).
 */
export function canvas(seconds, sampleRate, tailSeconds = 0) {
  return {
    sampleRate,
    length: Math.round(seconds * sampleRate),
    data: new Float32Array(Math.round((seconds + tailSeconds) * sampleRate)),
  };
}

// ---------------------------------------------------------------------------
// Envelope
// ---------------------------------------------------------------------------

/**
 * ADSR level at `t` seconds into a note that is held for `hold` seconds.
 *
 * Exponential decay rather than linear: a struck bell or a plucked marimba
 * loses most of its energy immediately and then trails away, and a linear
 * ramp instead sounds like somebody turning a knob.
 */
function envelope(t, hold, { attack, decay, sustain, release }) {
  if (t < 0) return 0;

  if (t < attack) return t / attack;

  if (t < hold) {
    const sinceAttack = t - attack;
    const decayed = sustain + (1 - sustain) * Math.exp(-sinceAttack / decay);
    return decayed;
  }

  const levelAtRelease = sustain + (1 - sustain) * Math.exp(-(hold - attack) / decay);
  const sinceRelease = t - hold;
  if (sinceRelease >= release) return 0;

  // Fades to exactly zero at the end of the release, so a note can never leave
  // a step behind it.
  return levelAtRelease * Math.exp(-sinceRelease * 4 / release) * (1 - sinceRelease / release);
}

// ---------------------------------------------------------------------------
// Voices
// ---------------------------------------------------------------------------

const CENTS = (cents) => Math.pow(2, cents / 1200);

/**
 * Plays one note onto the canvas.
 *
 *   c        canvas from canvas()
 *   at       start time in seconds
 *   hold     how long the note is held, before its release tail
 *   freq     hertz
 *   gain     linear, before the group's normalisation
 *   timbre   a key of TIMBRE
 *
 * Additive: every partial is a sine. There is no filter and no waveshaping in
 * this pack, which is the simplest possible guarantee that nothing shrill can
 * appear - a sine has no harmonics to be shrill with, and the partial list in
 * the palette stops at the 4th.
 */
export function note(c, { at, hold, freq, gain = 1, timbre = 'bell' }) {
  const voice = TIMBRE[timbre];
  if (!voice) throw new Error(`Unknown timbre "${timbre}". Add it to lib/palette.mjs.`);

  const total = hold + voice.release;
  const start = Math.round(at * c.sampleRate);
  const end = Math.min(c.data.length, start + Math.ceil(total * c.sampleRate));
  if (start >= c.data.length) return;

  const twoPi = Math.PI * 2;
  const detune = voice.detuneCents ? CENTS(voice.detuneCents) : 0;

  for (const [ratio, partialGain] of voice.partials) {
    const partialHz = freq * ratio;

    // Anything this high is either inaudible on a tablet speaker or is the
    // part that would make a sound harsh. Drop it rather than render it.
    if (partialHz > c.sampleRate * 0.4) continue;

    const w = (twoPi * partialHz) / c.sampleRate;
    const wDetuned = detune ? (twoPi * partialHz * detune) / c.sampleRate : 0;

    for (let i = start; i < end; i++) {
      const t = (i - start) / c.sampleRate;
      const level = envelope(t, hold, voice) * gain * partialGain;
      if (level === 0) continue;

      let sample = Math.sin(w * (i - start));
      // The pad's two slightly detuned copies are what make it breathe instead
      // of sitting still for twenty minutes.
      if (detune) sample = (sample + Math.sin(wDetuned * (i - start))) * 0.5;

      c.data[i] += level * sample;
    }
  }
}

/**
 * Plays band-limited noise onto the canvas.
 *
 * One-pole high-pass then one-pole low-pass, both from a NOISE entry in the
 * palette. `shape(t01)` returns the amplitude at a point through the burst, so
 * a splash, a gust and a bed are the same generator with different curves.
 */
export function noise(c, { at, seconds, band, gain = 1, shape, random }) {
  const start = Math.round(at * c.sampleRate);
  const end = Math.min(c.data.length, start + Math.round(seconds * c.sampleRate));
  if (start >= c.data.length) return;

  const lowCoefficient = Math.exp((-2 * Math.PI * band.lowHz) / c.sampleRate);
  const highCoefficient = 1 - Math.exp((-2 * Math.PI * band.highHz) / c.sampleRate);

  let previousInput = 0;
  let highPassed = 0;
  let lowPassed = 0;

  for (let i = start; i < end; i++) {
    const white = random.range(-1, 1);

    // One-pole high-pass: removes the rumble a raw noise generator carries.
    highPassed = lowCoefficient * (highPassed + white - previousInput);
    previousInput = white;

    // One-pole low-pass: removes the hiss. This is the "nothing shrill" step.
    lowPassed += highCoefficient * (highPassed - lowPassed);

    const t01 = (i - start) / (end - start);
    c.data[i] += lowPassed * gain * (shape ? shape(t01) : 1);
  }
}

// ---------------------------------------------------------------------------
// Finishing
// ---------------------------------------------------------------------------

/**
 * Folds everything rendered past the loop point back onto the start.
 *
 * This is the fix for the one flaw every generated loop has: the bell struck
 * in the last bar is still ringing when the loop restarts, and chopping it off
 * is exactly the click you hear. Adding the tail onto the head means the
 * ringing that would have continued is there when the loop comes round, so the
 * join sounds like any other bar line.
 */
export function wrapTail(c) {
  for (let i = c.length; i < c.data.length; i++) {
    c.data[i - c.length] += c.data[i];
  }
  return c.data.subarray(0, c.length);
}

/**
 * Loops noise, which has no tail to fold: cross-fades the end of the buffer
 * over its own beginning.
 *
 * Equal-power (sqrt) curves rather than linear, because two uncorrelated noise
 * signals add in power, not amplitude - a linear cross-fade of noise dips
 * audibly in the middle.
 */
export function crossfadeLoop(c) {
  const fade = Math.round(NOISE_CROSSFADE_SECONDS * c.sampleRate);
  if (c.data.length < c.length + fade) {
    throw new Error('crossfadeLoop needs the canvas to carry a tail at least NOISE_CROSSFADE_SECONDS long.');
  }

  for (let i = 0; i < fade; i++) {
    const t = i / fade;
    c.data[i] = c.data[i] * Math.sqrt(t) + c.data[c.length + i] * Math.sqrt(1 - t);
  }

  return c.data.subarray(0, c.length);
}

/** A one-shot: keep the ring-out, and guard both ends against a click. */
export function finish(c) {
  const samples = c.data;
  const fade = Math.round(EDGE_FADE_SECONDS * c.sampleRate);

  for (let i = 0; i < fade && i < samples.length; i++) {
    const ramp = i / fade;
    samples[i] *= ramp;
    samples[samples.length - 1 - i] *= ramp;
  }

  return samples;
}

/**
 * Scales the clip so its loudest sample sits exactly at `peak`.
 *
 * Every clip in a group is normalised to the same peak, so no sound can be
 * accidentally louder than its neighbours - which on a classroom tablet is the
 * difference between "gentle" and "the one that makes children jump".
 */
export function normalise(samples, peak) {
  let loudest = 0;
  for (let i = 0; i < samples.length; i++) {
    const magnitude = Math.abs(samples[i]);
    if (magnitude > loudest) loudest = magnitude;
  }
  if (loudest === 0) return samples;

  const scale = peak / loudest;
  for (let i = 0; i < samples.length; i++) samples[i] *= scale;
  return samples;
}
