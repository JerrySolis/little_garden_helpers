/**
 * Checks a candidate Loading-scene wallpaper against docs/UI.md §6.7's contract.
 *
 *   node check-wallpaper.mjs <file.png>
 *   node check-wallpaper.mjs <file.png> --helper     ...with the helper shown
 *   node check-wallpaper.mjs                          ...checks the pack default
 *
 * Exit code 0 means the wallpaper is safe to ship; 1 means it is not, and every
 * failure prints the worst offending block and where it is, so it can be fixed
 * rather than just be red.
 *
 * WHY THIS EXISTS. Every other contrast number in docs/UI.md was *measured*
 * against a sprite this repo draws. A wallpaper is arbitrary art dropped in
 * later, plausibly a Canva export made by somebody who has never read the UI
 * doc. So the guarantee has to stop being "we measured it" and start being
 * "the build refuses it", and this is that refusal.
 *
 * It reads any PNG, not only ones this pack generated: the file is wrapped in
 * an SVG <image> as a data URI and rasterised, which is how a tool with no PNG
 * decoder of its own gets pixels.
 */

import { Resvg } from '@resvg/resvg-js';
import { readFileSync, existsSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

import { INK } from './lib/palette.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const DEFAULT = join(HERE, '..', '..', 'src', 'LittleGardenHelpers', 'Assets',
  '_Project', 'Art', 'Pack', 'Wallpaper', 'wallpaper_default.png');

// ---------------------------------------------------------------------------
// The contract, as numbers. docs/UI.md §6.7 is the prose for all of these.
// ---------------------------------------------------------------------------

/** Where the bands fall, as a fraction of image height. */
const BAND_B_TOP = 660 / 1920;      // 0.34375
const BAND_B_BOTTOM = 1240 / 1920;  // 0.645833

/** Reference aspect, and how far a candidate may stray from it. */
const ASPECT = 1080 / 1920;
const ASPECT_TOLERANCE = 0.05;

/** Smallest wallpaper worth shipping: the floor device is 800x1280. */
const MIN_W = 720;
const MIN_H = 1280;

/** Blocks are averaged before being judged, so one stray dark pixel is not a failure. */
const BLOCK = 32;

/** Band B may not vary this much inside one block... */
const BAND_B_BLOCK_RANGE = 0.18;
/** ...nor this much across a 3x3 neighbourhood of block means. */
const BAND_B_NEIGHBOURHOOD_RANGE = 0.15;

// ---------------------------------------------------------------------------

const channel = (v) => {
  const c = v / 255;
  return c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
};

/** WCAG 2.1 relative luminance. */
const luminance = (r, g, b) =>
  0.2126 * channel(r) + 0.7152 * channel(g) + 0.0722 * channel(b);

const contrast = (a, b) => (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);

const INK_L = (() => {
  const n = parseInt(INK.slice(1), 16);
  return luminance((n >> 16) & 255, (n >> 8) & 255, n & 255);
})();

/** The luminance a background needs for ink at `ratio` to sit on it. */
const floorFor = (ratio) => ratio * (INK_L + 0.05) - 0.05;

/** Ink OUTLINE on the wallpaper: 3:1, the WCAG bar for a graphical object. */
const FLOOR_GRAPHIC = floorFor(3);
/** Ink TEXT on the wallpaper: 4.5:1. Band B's meter label has no card under it. */
const FLOOR_TEXT = floorFor(4.5);

// ---------------------------------------------------------------------------

/**
 * Decodes any PNG to RGBA at its own size. resvg has no decode API of its own,
 * but it will happily rasterise an <image> element, so the file goes in as a
 * data URI and comes back out as pixels.
 */
function decode(file) {
  const png = readFileSync(file);
  const head = png.subarray(0, 8).toString('hex');
  if (head !== '89504e470d0a1a0a') {
    throw new Error(`${file} is not a PNG. The contract is PNG only - a JPEG cannot hold the alpha check.`);
  }

  // Width and height live at bytes 16-24 of the IHDR chunk.
  const w = png.readUInt32BE(16);
  const h = png.readUInt32BE(20);

  const uri = `data:image/png;base64,${png.toString('base64')}`;
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">`
    + `<image href="${uri}" x="0" y="0" width="${w}" height="${h}"/></svg>`;

  const rendered = new Resvg(svg, { fitTo: { mode: 'width', value: w } }).render();
  return { w: rendered.width, h: rendered.height, px: rendered.pixels };
}

/** Averages the image into BLOCK x BLOCK tiles, keeping each tile's spread. */
function blocks({ w, h, px }) {
  const cols = Math.ceil(w / BLOCK);
  const rows = Math.ceil(h / BLOCK);
  const out = [];

  for (let by = 0; by < rows; by++) {
    for (let bx = 0; bx < cols; bx++) {
      let sum = 0, n = 0, min = 1, max = 0, minAlpha = 255;

      for (let y = by * BLOCK; y < Math.min((by + 1) * BLOCK, h); y++) {
        for (let x = bx * BLOCK; x < Math.min((bx + 1) * BLOCK, w); x++) {
          const i = (y * w + x) * 4;
          const l = luminance(px[i], px[i + 1], px[i + 2]);
          sum += l; n++;
          if (l < min) min = l;
          if (l > max) max = l;
          if (px[i + 3] < minAlpha) minAlpha = px[i + 3];
        }
      }

      out.push({ bx, by, cols, rows, mean: sum / n, min, max, minAlpha,
        centreY: (by + 0.5) * BLOCK / h });
    }
  }
  return { list: out, cols, rows };
}

const bandOf = (fraction) =>
  fraction < BAND_B_TOP ? 'A' : fraction < BAND_B_BOTTOM ? 'B' : 'C';

// ---------------------------------------------------------------------------

const args = process.argv.slice(2);
const withHelper = args.includes('--helper');
const file = resolve(args.find((a) => !a.startsWith('--')) ?? DEFAULT);

if (!existsSync(file)) {
  console.error(`No such file: ${file}`);
  process.exit(1);
}

const image = decode(file);
const { list, cols, rows } = blocks(image);
const failures = [];
const notes = [];

const where = (b) => `block (${b.bx},${b.by}) of ${cols}x${rows}, y=${(b.centreY * 100).toFixed(0)}% down`;

// --- R1: size and aspect ----------------------------------------------------
{
  const aspect = image.w / image.h;
  const drift = Math.abs(aspect - ASPECT) / ASPECT;
  if (image.w > image.h) failures.push(`R1 aspect: ${image.w}x${image.h} is landscape. The game is portrait-locked.`);
  else if (drift > ASPECT_TOLERANCE) {
    failures.push(`R1 aspect: ${image.w}x${image.h} is ${aspect.toFixed(4)}, ` +
      `${(drift * 100).toFixed(1)}% off the 9:16 reference (${ASPECT.toFixed(4)}); the limit is ${ASPECT_TOLERANCE * 100}%.`);
  }
  if (image.w < MIN_W || image.h < MIN_H) {
    failures.push(`R1 size: ${image.w}x${image.h} is under the ${MIN_W}x${MIN_H} floor.`);
  }
  if (image.w > 1080) {
    notes.push(`R1 size: ${image.w}x${image.h} is larger than the 1080x1920 reference. ` +
      `It will work, but the contract forbids fine detail, so the extra pixels cost memory and buy nothing.`);
  }
}

// --- R2: fully opaque -------------------------------------------------------
{
  const worst = list.reduce((a, b) => (b.minAlpha < a.minAlpha ? b : a));
  if (worst.minAlpha < 255) {
    failures.push(`R2 opacity: alpha ${worst.minAlpha}/255 at ${where(worst)}. ` +
      `A wallpaper with any transparency shows the camera's clear colour through it.`);
  }
}

// --- R3: per-band luminance floor ------------------------------------------
{
  const floors = { A: FLOOR_GRAPHIC, B: FLOOR_TEXT, C: withHelper ? FLOOR_GRAPHIC : 0 };
  const worst = { A: null, B: null, C: null };

  for (const b of list) {
    const band = bandOf(b.centreY);
    if (!worst[band] || b.mean < worst[band].mean) worst[band] = b;
  }

  for (const band of ['A', 'B', 'C']) {
    const b = worst[band];
    if (!b) continue;
    const floor = floors[band];
    const ratio = contrast(INK_L, b.mean);
    if (b.mean < floor) {
      failures.push(`R3 band ${band}: darkest block is L=${b.mean.toFixed(3)} at ${where(b)}, ` +
        `floor is ${floor.toFixed(3)}. Ink there measures ${ratio.toFixed(2)}:1.`);
    } else {
      console.log(`  band ${band}: darkest block L=${b.mean.toFixed(3)} ` +
        `(floor ${floor.toFixed(3)}), ink on it ${ratio.toFixed(2)}:1`);
    }
  }

  if (!withHelper) {
    notes.push('R3 band C: not checked. Pass --helper if the Loading scene shows the garden helper; ' +
      'her ink outline needs L >= ' + FLOOR_GRAPHIC.toFixed(3) + ' down there.');
  }
}

// --- R4: Band B has to be calm ---------------------------------------------
{
  const byXY = new Map(list.map((b) => [`${b.bx},${b.by}`, b]));
  const bandB = list.filter((b) => bandOf(b.centreY) === 'B');

  const worstBlock = bandB.reduce((a, b) => ((b.max - b.min) > (a.max - a.min) ? b : a), bandB[0]);
  if (worstBlock && worstBlock.max - worstBlock.min > BAND_B_BLOCK_RANGE) {
    failures.push(`R4 detail: one 32px block in band B spans ${(worstBlock.max - worstBlock.min).toFixed(3)} ` +
      `of luminance at ${where(worstBlock)}; the limit is ${BAND_B_BLOCK_RANGE}. ` +
      `That is a hard edge under the tip card and the meter label.`);
  }

  let worstHood = null;
  for (const b of bandB) {
    let lo = 1, hi = 0;
    for (let dy = -1; dy <= 1; dy++) {
      for (let dx = -1; dx <= 1; dx++) {
        const n = byXY.get(`${b.bx + dx},${b.by + dy}`);
        if (!n) continue;
        lo = Math.min(lo, n.mean);
        hi = Math.max(hi, n.mean);
      }
    }
    if (!worstHood || hi - lo > worstHood.range) worstHood = { range: hi - lo, block: b };
  }
  if (worstHood && worstHood.range > BAND_B_NEIGHBOURHOOD_RANGE) {
    failures.push(`R4 gradient: band B changes by ${worstHood.range.toFixed(3)} across 3 blocks ` +
      `at ${where(worstHood.block)}; the limit is ${BAND_B_NEIGHBOURHOOD_RANGE}.`);
  }
  if (worstBlock) {
    console.log(`  band B calm: worst block spread ${(worstBlock.max - worstBlock.min).toFixed(3)} ` +
      `(limit ${BAND_B_BLOCK_RANGE}), worst 3x3 drift ${worstHood.range.toFixed(3)} (limit ${BAND_B_NEIGHBOURHOOD_RANGE})`);
  }
}

// --- R5: fill collisions with the helper (advisory) -------------------------
//
// The band floors guarantee the helper's INK OUTLINE separates, and that is
// what makes her legible. They cannot catch a different problem: a wallpaper
// whose tone happens to match one of her large FILLS, which leaves that part of
// her reading as an outline around nothing. It is what the first cool draft did
// to her watering can. This is a warning and not a failure, because "legible"
// and "looks good" are different bars and only the first one is a contract.
if (withHelper) {
  const HELPER_FILLS = [
    ['skin (arms, legs, face)', 0.314],
    ["the watering can's metal", 0.542],
    ["the straw hat's gold", 0.619],
    ['the cream shirt', 0.926],
  ];
  const bandC = list.filter((b) => bandOf(b.centreY) === 'C');
  const mean = bandC.reduce((a, b) => a + b.mean, 0) / bandC.length;
  // 0.08, and the number is calibrated rather than chosen. The garden version
  // of this screen stood the helper on grass (L 0.444) with her metal can
  // (L 0.542) in front of it - 0.098 apart - and that render was looked at and
  // reads fine. So a threshold of 0.10 would flag a case we have shipping proof
  // works. 0.08 is under that proven separation and still catches the 0.016 and
  // 0.061 clashes that the first two cool drafts of wallpaper_default had.
  const clashes = HELPER_FILLS.filter(([, l]) => Math.abs(l - mean) < 0.08);
  console.log(`  band C mean L=${mean.toFixed(3)}`);
  for (const [what, l] of clashes) {
    notes.push(`R5 fill clash: band C averages L=${mean.toFixed(3)} and ${what} is L=${l.toFixed(3)}. `
      + `That part of the helper will read as an outline around nothing. Advisory, not a failure.`);
  }
}

// ---------------------------------------------------------------------------

console.log('');
console.log(`${file}`);
console.log(`${image.w}x${image.h}, helper ${withHelper ? 'shown' : 'hidden'}`);
for (const n of notes) console.log(`  note: ${n}`);

if (failures.length === 0) {
  console.log('\nPASS - safe to ship as the Loading scene wallpaper.');
  process.exit(0);
}

console.log(`\nFAIL - ${failures.length} rule(s) broken:`);
for (const f of failures) console.log(`  - ${f}`);
console.log('\ndocs/UI.md §6.7 explains what each rule is protecting.');
process.exit(1);
