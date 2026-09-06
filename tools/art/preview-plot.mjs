/**
 * Renders the garden plot at the exact size GardenPlotView shows it, so sprites
 * can be judged at the size a child actually sees rather than at contact-sheet
 * size.
 *
 *   node preview-plot.mjs        writes docs/art/plot-preview.png
 *   node preview-plot.mjs 2      ...at 2x, for looking at detail
 *
 * This exists because the contact sheet flatters small sprites. It shows every
 * icon at ~240px, while the plot's hint icon is 84px and its water meter is 26px
 * tall - a hint that reads perfectly on the sheet can be mush on the plot.
 *
 * Geometry is copied from SampleGardenBuilder.CreatePlotPrefab. If the prefab
 * layout changes there, change it here too or this stops telling the truth:
 *
 *   plot   320 x 320
 *   plant  240 x 240, anchored bottom-centre, 12 up
 *   hint    84 x  84, anchored top-right, offset (-14, -52)
 *   meter  220 x  26, anchored top-centre, offset (0, -18)
 */

import { Resvg } from '@resvg/resvg-js';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { doc } from './lib/svg.mjs';
import { plotSprites } from './sprites/plots.mjs';
import { plantSprites } from './sprites/plants.mjs';
import { iconSprites } from './sprites/icons.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const OUT = join(HERE, '..', '..', 'docs', 'art', 'plot-preview.png');

const PLOT = 320;
const GAP = 16;

const all = [...plotSprites(), ...plantSprites(), ...iconSprites()];

function get(name) {
  const sprite = all.find((s) => s.name === name);
  if (!sprite) throw new Error(`No sprite named "${name}".`);
  return sprite;
}

/** Fits a sprite's authoring box into a box on the plot, preserving aspect. */
function place(sprite, x, y, w, h) {
  const k = Math.min(w / sprite.w, h / sprite.h);
  return `<g transform="translate(${x + (w - sprite.w * k) / 2} ${y + (h - sprite.h * k) / 2})`
       + ` scale(${k})">${sprite.body}</g>`;
}

function plot(x, plantName, hintName, water01) {
  return `<g transform="translate(${x} 0)">` + [
    place(get('soil'), 0, 0, PLOT, PLOT),
    plantName ? place(get(plantName), 40, PLOT - 12 - 240, 240, 240) : '',
    `<rect x="50" y="18" width="220" height="26" rx="13" fill="#333D47" opacity="0.55"/>`,
    `<rect x="50" y="18" width="${220 * water01}" height="26" rx="13" fill="#59AEF2"/>`,
    hintName ? place(get(hintName), 222, 52, 84, 84) : '',
  ].filter(Boolean).join('\n') + '</g>';
}

const STATES = [
  [null, 'hint_plant', 1, 'empty / plant'],
  ['tomato_1_sprout', 'hint_water', 0.18, 'thirsty / water'],
  ['tomato_2_leafy', 'hint_weed', 0.7, 'weedy / weed'],
  ['tomato_3_ripe', 'hint_harvest', 0.9, 'ripe / harvest'],
];

const W = STATES.length * PLOT + (STATES.length + 1) * GAP;
const H = PLOT + GAP * 2 + 28;

const body = [
  `<rect width="${W}" height="${H}" fill="#A9DDF2"/>`,
  `<g transform="translate(${GAP} ${GAP})">`,
  ...STATES.map(([plant, hint, water], i) => plot(i * (PLOT + GAP), plant, hint, water)),
  `</g>`,
  ...STATES.map(([, , , label], i) =>
    `<text x="${GAP + i * (PLOT + GAP) + PLOT / 2}" y="${H - 10}"`
    + ` font-family="Segoe UI, Arial, sans-serif" font-size="18" fill="#2B4350"`
    + ` text-anchor="middle">${label}</text>`),
].join('\n');

const scale = Number(process.argv[2] ?? 1);
mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, new Resvg(doc(W, H, body), {
  fitTo: { mode: 'width', value: Math.round(W * scale) },
  font: { loadSystemFonts: true },
}).render().asPng());

console.log(`plot preview at ${scale}x -> ${OUT}`);
