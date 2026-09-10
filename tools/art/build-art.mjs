/**
 * Builds the Little Garden Helpers 2D asset pack.
 *
 *   node build-art.mjs            build everything
 *   node build-art.mjs --sheet    build, and also write the contact sheet
 *   node build-art.mjs plant      build only sprites whose name contains "plant"
 *
 * Two artefacts come out of every sprite: an .svg under art/svg/ that is the
 * editable source, and a .png under the Unity project that is what the game
 * actually loads. The PNGs are committed (via Git LFS) so a teammate who only
 * wants to open the project never has to install Node.
 */

import { Resvg } from '@resvg/resvg-js';
import { mkdir, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { doc, rect, stack } from './lib/svg.mjs';
import { plantSprites } from './sprites/plants.mjs';
import { plotSprites } from './sprites/plots.mjs';
import { iconSprites } from './sprites/icons.mjs';
import { uiSprites } from './sprites/ui.mjs';
import { worldSprites } from './sprites/world.mjs';
import { wallpaperSprites } from './sprites/wallpaper.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const REPO = join(HERE, '..', '..');

const SVG_OUT = join(REPO, 'art', 'svg');
const PNG_OUT = join(REPO, 'src', 'LittleGardenHelpers', 'Assets', '_Project', 'Art', 'Pack');
const MANIFEST = join(REPO, 'art', 'asset-pack.json');
const SHEET = join(REPO, 'docs', 'art', 'contact-sheet.png');

/** Every sprite in the pack, in the order they appear on the contact sheet. */
function allSprites() {
  return [
    ...plotSprites(),
    ...plantSprites(),
    ...iconSprites(),
    ...uiSprites(),
    ...worldSprites(),
    ...wallpaperSprites(),
  ];
}

// ---------------------------------------------------------------------------

const slug = (s) => s.toLowerCase().replace(/[^a-z0-9]+/g, '-');

async function write(file, data) {
  await mkdir(dirname(file), { recursive: true });
  await writeFile(file, data);
}

/**
 * Renders at the sprite's declared output size. Sprites are authored in a
 * 512-unit space regardless of that size, so this is a straight scale - which
 * is exactly why a 256px icon carries the same outline weight as a 512px plant.
 */
function rasterise(svg, sprite) {
  const scale = sprite.out / sprite.w;
  const resvg = new Resvg(svg, {
    fitTo: { mode: 'width', value: Math.round(sprite.w * scale) },
    background: 'rgba(0,0,0,0)',
    font: { loadSystemFonts: true },
  });
  return resvg.render().asPng();
}

async function buildSprite(sprite) {
  const svg = doc(sprite.w, sprite.h, sprite.body);
  const group = slug(sprite.group);

  await write(join(SVG_OUT, group, `${sprite.name}.svg`), svg);
  await write(join(PNG_OUT, sprite.group, `${sprite.name}.png`), rasterise(svg, sprite));

  return {
    name: sprite.name,
    group: sprite.group,
    note: sprite.note,
    pixels: [Math.round(sprite.out), Math.round(sprite.out * (sprite.h / sprite.w))],
    png: `Assets/_Project/Art/Pack/${sprite.group}/${sprite.name}.png`,
    svg: `art/svg/${group}/${sprite.name}.svg`,
  };
}

// ---------------------------------------------------------------------------
// Contact sheet - the only way to review sixty sprites without opening Unity
// ---------------------------------------------------------------------------

const CELL = 240;
const PAD = 22;
const LABEL = 34;
const COLS = 8;

function contactSheet(sprites) {
  const rows = Math.ceil(sprites.length / COLS);
  const cw = CELL + PAD;
  const ch = CELL + PAD + LABEL;
  const W = COLS * cw + PAD;
  const H = rows * ch + PAD + 70;

  const cells = sprites.map((s, i) => {
    const col = i % COLS;
    const row = Math.floor(i / COLS);
    const x = PAD + col * cw;
    const y = 70 + row * ch;

    // Fit the sprite's own authoring box into the cell, centred.
    const k = Math.min(CELL / s.w, CELL / s.h);
    const ox = x + (CELL - s.w * k) / 2;
    const oy = y + (CELL - s.h * k) / 2;

    // Each cell clips its own sprite. The seamless tiles deliberately draw
    // their decoration past their edges so it wraps, and without a clip that
    // overspill lands in the neighbouring cell and misreports the sprite.
    return [
      `<clipPath id="cell${i}"><rect x="${x}" y="${y}" width="${CELL}" height="${CELL}" rx="14"/></clipPath>`,
      `<rect x="${x}" y="${y}" width="${CELL}" height="${CELL}" rx="14" fill="#ffffff" opacity="0.14"/>`,
      `<g clip-path="url(#cell${i})"><g transform="translate(${ox} ${oy}) scale(${k})">${s.body}</g></g>`,
      `<text x="${x + CELL / 2}" y="${y + CELL + 24}" font-family="Segoe UI, Arial, sans-serif"` +
      ` font-size="17" fill="#ffffff" text-anchor="middle">${s.name}</text>`,
    ].join('\n');
  });

  const body = stack(
    `<rect width="${W}" height="${H}" fill="#6E7B84"/>`,
    `<text x="${PAD}" y="46" font-family="Segoe UI, Arial, sans-serif" font-size="30"` +
    ` font-weight="bold" fill="#ffffff">Little Garden Helpers - 2D asset pack (${sprites.length} sprites)</text>`,
    ...cells,
  );

  const svg = doc(W, H, body);
  return new Resvg(svg, { font: { loadSystemFonts: true } }).render().asPng();
}

// ---------------------------------------------------------------------------

async function main() {
  const args = process.argv.slice(2);
  const wantSheet = args.includes('--sheet');
  const filters = args.filter((a) => !a.startsWith('--'));

  let sprites = allSprites();
  if (filters.length) {
    sprites = sprites.filter((s) => filters.some((f) => s.name.includes(f) || s.group.toLowerCase() === f.toLowerCase()));
  }

  const duplicate = sprites.map((s) => s.name).find((n, i, a) => a.indexOf(n) !== i);
  if (duplicate) throw new Error(`Two sprites are both named "${duplicate}" - they would overwrite each other.`);

  const entries = [];
  for (const sprite of sprites) entries.push(await buildSprite(sprite));

  await write(MANIFEST, JSON.stringify({
    pack: 'Little Garden Helpers 2D asset pack',
    generatedBy: 'tools/art/build-art.mjs',
    spriteCount: entries.length,
    sprites: entries,
  }, null, 2) + '\n');

  if (wantSheet) {
    await write(SHEET, contactSheet(sprites));
    console.log(`contact sheet -> ${SHEET}`);
  }

  const byGroup = entries.reduce((m, e) => ({ ...m, [e.group]: (m[e.group] ?? 0) + 1 }), {});
  for (const [g, n] of Object.entries(byGroup)) console.log(`  ${g.padEnd(12)} ${n}`);
  console.log(`${entries.length} sprites -> ${PNG_OUT}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
