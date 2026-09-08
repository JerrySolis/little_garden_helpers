/**
 * 16-bit PCM WAV, written by hand.
 *
 * Unity imports WAV natively, and a 44-byte header is not worth a dependency
 * on a 4 GB machine that has to run npm install. This file is the whole
 * encoder, and it is why tools/audio has no dependencies at all.
 *
 * Mono throughout. This is a phone game; stereo would double every byte on
 * disk and every byte in RAM for an effect nobody hears through a tablet
 * speaker, and Unity is told to force mono on import anyway.
 */

const HEADER_BYTES = 44;
const BITS_PER_SAMPLE = 16;
const CHANNELS = 1;
const PCM_FORMAT = 1;

/** Loudest and quietest a signed 16-bit sample may be. */
export const MAX_SAMPLE = 32767;
const MIN_SAMPLE = -32768;

/**
 * Float samples in [-1, 1] to a WAV file.
 *
 * Rounding is plain Math.round on a clamped value: same input, same bytes, on
 * any machine. Nothing here is allowed to be approximate - byte-identical
 * rebuilds are the reason this pipeline exists rather than a folder of
 * downloaded clips.
 */
export function encodeWav(samples, sampleRate) {
  const bytes = Buffer.alloc(HEADER_BYTES + samples.length * 2);

  bytes.write('RIFF', 0, 'ascii');
  bytes.writeUInt32LE(36 + samples.length * 2, 4);
  bytes.write('WAVE', 8, 'ascii');

  bytes.write('fmt ', 12, 'ascii');
  bytes.writeUInt32LE(16, 16);                                  // fmt chunk size
  bytes.writeUInt16LE(PCM_FORMAT, 20);
  bytes.writeUInt16LE(CHANNELS, 22);
  bytes.writeUInt32LE(sampleRate, 24);
  bytes.writeUInt32LE(sampleRate * CHANNELS * BITS_PER_SAMPLE / 8, 28); // byte rate
  bytes.writeUInt16LE(CHANNELS * BITS_PER_SAMPLE / 8, 32);      // block align
  bytes.writeUInt16LE(BITS_PER_SAMPLE, 34);

  bytes.write('data', 36, 'ascii');
  bytes.writeUInt32LE(samples.length * 2, 40);

  for (let i = 0; i < samples.length; i++) {
    let value = Math.round(samples[i] * MAX_SAMPLE);
    if (value > MAX_SAMPLE) value = MAX_SAMPLE;
    if (value < MIN_SAMPLE) value = MIN_SAMPLE;
    bytes.writeInt16LE(value, HEADER_BYTES + i * 2);
  }

  return bytes;
}

const dB = (linear) => (linear <= 0 ? -Infinity : 20 * Math.log10(linear));

/**
 * The numbers that stand in for listening to the clip.
 *
 * Nobody generating this pack can hear it from a terminal, so every clip is
 * measured instead:
 *
 * - `peakDb` / `rmsDb` say how loud it is. A one-shot whose peak and RMS are
 *   close together is a sustained tone; far apart is a transient. Children in
 *   a classroom get neither loud nor spiky.
 * - `clipped` counts samples that hit full scale. Must always be 0.
 * - `seam` is the discontinuity across a loop point: the jump from the last
 *   sample back to the first, compared against the biggest jump anywhere else
 *   in the clip. If `seam.jump` is no larger than `seam.typicalJump`, the loop
 *   point is indistinguishable from any other sample boundary - which is the
 *   only way to prove "no audible click at the loop" without ears.
 */
export function measure(samples, sampleRate, { loop = false } = {}) {
  let peak = 0;
  let sumSquares = 0;
  let clipped = 0;

  for (let i = 0; i < samples.length; i++) {
    const magnitude = Math.abs(samples[i]);
    if (magnitude > peak) peak = magnitude;
    sumSquares += samples[i] * samples[i];
    if (Math.round(samples[i] * MAX_SAMPLE) >= MAX_SAMPLE) clipped++;
  }

  const stats = {
    seconds: samples.length / sampleRate,
    sampleRate,
    samples: samples.length,
    peakDb: Number(dB(peak).toFixed(2)),
    rmsDb: Number(dB(Math.sqrt(sumSquares / samples.length)).toFixed(2)),
    clipped,
  };

  if (loop) {
    let typicalJump = 0;
    for (let i = 1; i < samples.length; i++) {
      const jump = Math.abs(samples[i] - samples[i - 1]);
      if (jump > typicalJump) typicalJump = jump;
    }
    const jump = Math.abs(samples[0] - samples[samples.length - 1]);
    stats.seam = {
      jump: Number(jump.toFixed(5)),
      typicalJump: Number(typicalJump.toFixed(5)),
      seamless: jump <= typicalJump,
    };
  }

  return stats;
}
