/**
 * Builds the Little Garden Helpers sound pack.
 *
 *   node build-audio.mjs            build everything
 *   node build-audio.mjs music      build only clips whose name contains "music"
 *   node build-audio.mjs Ui         ...or a whole group
 *
 * Every clip is synthesised from code in clips/ and written as a 16-bit PCM
 * WAV under the Unity project. The WAVs are committed (through Git LFS) so a
 * teammate who only wants to open the project never has to install Node -
 * exactly like the sprite pack in tools/art.
 *
 * Nobody running this can hear the result, so the build measures every clip
 * instead: length, peak, RMS, clipped samples, and for a loop the size of the
 * discontinuity at the loop point. Those numbers are the review.
 */

import { mkdir, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { encodeWav, measure } from './lib/wav.mjs';
import { rng } from './lib/synth.mjs';
import { ambienceClips } from './clips/ambience.mjs';
import { gardenClips } from './clips/garden.mjs';
import { musicClips } from './clips/music.mjs';
import { uiClips } from './clips/ui.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const REPO = join(HERE, '..', '..');

const WAV_OUT = join(REPO, 'src', 'LittleGardenHelpers', 'Assets', '_Project', 'Audio');
const MANIFEST = join(REPO, 'audio', 'sound-pack.json');

/** Every clip in the pack, in the order they are listed in the manifest. */
function allClips() {
  return [
    ...musicClips(),
    ...uiClips(),
    ...ambienceClips(),
    ...gardenClips(),
  ];
}

// ---------------------------------------------------------------------------

async function write(file, data) {
  await mkdir(dirname(file), { recursive: true });
  await writeFile(file, data);
}

/**
 * Renders one clip.
 *
 * The generator is seeded from the clip's own name, and it is created here
 * rather than inside the clip module so no clip can reach for Math.random by
 * accident. Same name, same noise, same melody, forever.
 */
async function buildClip(clip) {
  const samples = clip.render(rng(clip.name));
  const stats = measure(samples, clip.sampleRate, { loop: clip.loop });
  const bytes = encodeWav(samples, clip.sampleRate);
  const path = `Assets/_Project/Audio/${clip.group}/${clip.name}.wav`;

  await write(join(WAV_OUT, clip.group, `${clip.name}.wav`), bytes);

  return {
    name: clip.name,
    group: clip.group,
    note: clip.note,
    loop: clip.loop,
    wav: path,
    fileBytes: bytes.length,
    /**
     * What this clip costs in RAM if Unity imports it Decompress On Load:
     * one 16-bit sample per frame, mono. A Streaming clip costs a fixed
     * buffer instead, whatever its length - see AudioImportSettings.cs.
     */
    pcmBytes: stats.samples * 2,
    ...stats,
  };
}

// ---------------------------------------------------------------------------

const pad = (s, n) => String(s).padEnd(n);
const padStart = (s, n) => String(s).padStart(n);
const kb = (bytes) => `${(bytes / 1024).toFixed(0)} KB`;

function report(entries) {
  for (const e of entries) {
    const seam = e.seam
      ? `  seam ${e.seam.jump.toFixed(5)} vs ${e.seam.typicalJump.toFixed(5)} ${e.seam.seamless ? 'ok' : 'CHECK'}`
      : '';
    console.log(
      `  ${pad(e.name, 20)}${pad(e.group, 10)}` +
      `${padStart(e.seconds.toFixed(2), 6)}s ${padStart(e.sampleRate, 6)}Hz ` +
      `${padStart(kb(e.fileBytes), 9)}  peak ${padStart(e.peakDb.toFixed(1), 6)} dB  ` +
      `rms ${padStart(e.rmsDb.toFixed(1), 6)} dB${seam}`);
  }

  const groups = new Map();
  for (const e of entries) {
    const g = groups.get(e.group) ?? { count: 0, fileBytes: 0, pcmBytes: 0, streamed: 0 };
    g.count++;
    g.fileBytes += e.fileBytes;
    if (e.loop) g.streamed++;
    else g.pcmBytes += e.pcmBytes;
    groups.set(e.group, g);
  }

  console.log('');
  console.log(`  ${pad('group', 12)}${padStart('clips', 6)}${padStart('on disk', 12)}${padStart('resident PCM', 15)}`);
  let totalFile = 0;
  let totalPcm = 0;
  for (const [name, g] of groups) {
    totalFile += g.fileBytes;
    totalPcm += g.pcmBytes;
    const resident = g.streamed === g.count ? 'streamed' : kb(g.pcmBytes);
    console.log(`  ${pad(name, 12)}${padStart(g.count, 6)}${padStart(kb(g.fileBytes), 12)}${padStart(resident, 15)}`);
  }
  console.log(`  ${pad('TOTAL', 12)}${padStart(entries.length, 6)}${padStart(kb(totalFile), 12)}${padStart(kb(totalPcm), 15)}`);

  const clipped = entries.filter((e) => e.clipped > 0);
  if (clipped.length) {
    throw new Error(`Clipped samples in: ${clipped.map((e) => e.name).join(', ')}. Lower the group's PEAK.`);
  }

  const seams = entries.filter((e) => e.seam && !e.seam.seamless);
  if (seams.length) {
    console.warn(`\n  WARNING: loop point stands out in: ${seams.map((e) => e.name).join(', ')}`);
  }

  console.log(`\n${entries.length} clips -> ${WAV_OUT}`);
}

// ---------------------------------------------------------------------------

async function main() {
  const filters = process.argv.slice(2).filter((a) => !a.startsWith('--'));

  let clips = allClips();
  if (filters.length) {
    clips = clips.filter((c) =>
      filters.some((f) => c.name.includes(f) || c.group.toLowerCase() === f.toLowerCase()));
  }

  const duplicate = clips.map((c) => c.name).find((n, i, a) => a.indexOf(n) !== i);
  if (duplicate) throw new Error(`Two clips are both named "${duplicate}" - they would overwrite each other.`);

  const entries = [];
  for (const clip of clips) entries.push(await buildClip(clip));

  await write(MANIFEST, JSON.stringify({
    pack: 'Little Garden Helpers sound pack',
    generatedBy: 'tools/audio/build-audio.mjs',
    clipCount: entries.length,
    clips: entries,
  }, null, 2) + '\n');

  report(entries);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
