/**
 * Renders a screen's interface at the size a child actually sees it, so the
 * layout in docs/UI.md can be judged rather than imagined.
 *
 *   node preview-ui.mjs              the garden screen at the 1080-unit
 *                                    reference width
 *   node preview-ui.mjs 0.703        ...at the pixel scale of an 800x1280
 *                                    tablet, which is the spec's floor device
 *   node preview-ui.mjs 0.703 grey   ...in greyscale, for the colour-blind check
 *   node preview-ui.mjs menu         the main menu, same options
 *   node preview-ui.mjs menu 0.703
 *
 * Arguments are order-free: a number is the scale, "grey" is greyscale, and
 * "menu" picks the main menu instead of the garden.
 *
 * This is preview-plot.mjs's sibling and exists for the same reason: the
 * contact sheet shows every sprite at ~240px and flatters all of them. The HUD
 * score icons are 64 units, the plot's water meter is 48, and the seed packet
 * labels are 32 - none of which the sheet can tell you anything about.
 *
 * Geometry is copied from docs/UI.md. If the spec changes there, change it
 * here too or this stops telling the truth. Two things it does NOT model, both
 * in the spec's favour: 9-slicing (panels and buttons are stretched whole here,
 * so their corners are slightly rounder in Unity), and TextMeshPro's font
 * (this uses a system sans, so text widths are close but not exact).
 */

import { Resvg } from '@resvg/resvg-js';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { doc } from './lib/svg.mjs';
import { C, INK } from './lib/palette.mjs';
import { uiSprites } from './sprites/ui.mjs';
import { iconSprites } from './sprites/icons.mjs';
import { plotSprites } from './sprites/plots.mjs';
import { plantSprites } from './sprites/plants.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const OUT_DIR = join(HERE, '..', '..', 'docs', 'art');

const all = [...uiSprites(), ...iconSprites(), ...plotSprites(), ...plantSprites()];

function get(name) {
  const sprite = all.find((s) => s.name === name);
  if (!sprite) throw new Error(`No sprite named "${name}".`);
  return sprite;
}

/** What a stretched or sliced Image does, minus the preserved corners. */
function stretch(name, x, y, w, h) {
  const s = get(name);
  return `<g transform="translate(${x} ${y}) scale(${w / s.w} ${h / s.h})">${s.body}</g>`;
}

/** What Image.Type.Simple with preserveAspect does. */
function fit(name, x, y, w, h) {
  const s = get(name);
  const k = Math.min(w / s.w, h / s.h);
  return `<g transform="translate(${x + (w - s.w * k) / 2} ${y + (h - s.h * k) / 2}) scale(${k})">${s.body}</g>`;
}

const text = (t, x, y, size, anchor = 'start', fill = INK) =>
  `<text x="${x}" y="${y}" font-family="Segoe UI, Arial, sans-serif" font-size="${size}"`
  + ` font-weight="700" fill="${fill}" text-anchor="${anchor}">${t}</text>`;

// The canvas, in reference units. Drawn top-down here; docs/UI.md measures the
// same layout from the centre, so canvas y = 960 - specY.
const W = 1080;
const H = 1920;
const y = (specY) => 960 - specY;

// ---------------------------------------------------------------------------
// The garden screen - docs/UI.md sections 2 to 6
// ---------------------------------------------------------------------------

function plot(px, py, plant, hint, water, weeds) {
  const g = [`<g transform="translate(${px} ${py})">`];
  g.push(fit('soil', 0, 0, 320, 320));
  if (plant) g.push(fit(plant, 40, 320 - 12 - 240, 240, 240));
  if (weeds) g.push(fit('weed', 75, 320 - 10 - 170, 170, 170));
  g.push(fit('plot_frame', 0, 0, 320, 320));

  // Water meter: 192 x 48, top centre, 14 down. Hidden on an empty plot.
  if (plant) {
    const id = `fill${px}${py}`;
    g.push(stretch('meter_frame', 64, 14, 192, 48));
    g.push(`<clipPath id="${id}"><rect x="64" y="14" width="${192 * water}" height="48"/></clipPath>`);
    g.push(`<g clip-path="url(#${id})">${stretch('meter_fill_water', 64, 14, 192, 48)}</g>`);
  }

  // Hint: 96, bottom right, on soil - so it never covers the crop.
  if (hint) g.push(fit(hint, 210, 210, 96, 96));

  // Weed count: a cream chip, because a green number on brown soil is 1.3:1.
  if (weeds) {
    g.push(stretch('panel_cream', 14, 76, 76, 64));
    g.push(text(String(weeds), 52, 122, 40, 'middle'));
  }

  g.push('</g>');
  return g.join('\n');
}

function gardenScreen() {
  const parts = [`<rect width="${W}" height="${H}" fill="${C.sky}"/>`];

  // --- HUD, +800..+940 ------------------------------------------------------
  parts.push(`<g transform="translate(20 ${y(940)})">`);
  parts.push(stretch('panel_cream', 0, 0, 1040, 140));
  parts.push(text('My Garden', 28, 88, 48));
  parts.push(fit('btn_sound_on', 392, 22, 96, 96));       // untouched: the reference
  // Right-anchored, measured back from the HUD's right edge at 1040:
  // 24 margin | coins 92 | 8 | coin icon 64 | 16 | points 116 | 8 | star icon 64.
  parts.push(fit('reward_star', 648, 38, 64, 64));
  parts.push(text('1240', 836, 88, 48, 'end'));
  parts.push(fit('reward_coin', 852, 38, 64, 64));
  parts.push(text('45', 1016, 88, 48, 'end'));
  parts.push(`</g>`);

  // --- Seed picker, caption +714..+758, cells +474..+698 --------------------
  parts.push(text('Choose a seed', 540, y(736) + 13, 36, 'middle', '#293D2E'));
  const CROPS = [
    ['tomato_3_ripe', 'Tomato'],
    ['eggplant_3_ripe', 'Eggplant'],
    ['okra_3_ripe', 'Okra'],
    ['pechay_3_ripe', 'Pechay'],
  ];
  CROPS.forEach(([sprite, name], i) => {
    const chosen = i === 1;
    const k = chosen ? 1.12 : 1;
    const cx = 540 - (4 * 180 + 3 * 24) / 2 + i * 204 + 90;
    const cy = y(586);
    parts.push(`<g transform="translate(${cx} ${cy}) scale(${k}) translate(-90 -100)">`);
    parts.push(stretch(chosen ? 'button_green' : 'button_cream', 0, 0, 180, 200));
    parts.push(fit(sprite, 38, 8, 104, 104));
    // The button sprite's dark base plate takes the bottom ~31 units of a
    // 200-tall cell, so the name has to sit clear of it: band 120..168.
    parts.push(text(name, 90, 155, 32, 'middle'));
    if (chosen) parts.push(fit('mark_correct', 118, 4, 58, 58));
    parts.push(`</g>`);
  });

  // --- The four plots, content +380..-300 ----------------------------------
  const GRID_LEFT = 540 - 340;
  const GRID_TOP = y(380);
  parts.push(plot(GRID_LEFT, GRID_TOP, null, 'hint_plant', 1, 0));
  parts.push(plot(GRID_LEFT + 360, GRID_TOP, 'tomato_1_sprout', 'hint_water', 0.18, 0));
  parts.push(plot(GRID_LEFT, GRID_TOP + 360, 'tomato_2_leafy', 'hint_weed', 0.7, 2));
  parts.push(plot(GRID_LEFT + 360, GRID_TOP + 360, 'tomato_3_ripe', 'hint_harvest', 0.9, 0));

  // --- Learn, then the split Badges / My Work row, then the message --------
  parts.push(`<g transform="translate(260 ${y(-444)})">`);
  parts.push(stretch('button_green', 0, 0, 560, 140));
  parts.push(fit('icon_book', 44, 28, 84, 84));
  parts.push(text('Learn and Play', 348, 88, 48, 'middle'));
  parts.push(`</g>`);

  // 272 + 16 + 272 is the same 560 the Learn row occupies. Glyph 64 at x 44,
  // label well 88..256 at Reading 40 - docs/UI.md section 6.
  parts.push(`<g transform="translate(260 ${y(-616)})">`);
  parts.push(stretch('button_orange', 0, 0, 272, 132));
  parts.push(fit('reward_badge', 12, 34, 64, 64));
  parts.push(text('Badges', 172, 80, 40, 'middle'));
  parts.push(`</g>`);

  parts.push(`<g transform="translate(548 ${y(-616)})">`);
  parts.push(stretch('button_blue', 0, 0, 272, 132));
  parts.push(fit('tool_glove', 12, 34, 64, 64));
  parts.push(text('My Work', 172, 80, 40, 'middle'));
  parts.push(`</g>`);

  parts.push(`<g transform="translate(160 ${y(-780)})">`);
  parts.push(stretch('panel_cream', 0, 0, 760, 140));
  parts.push(text('You planted a seed!', 380, 88, 40, 'middle'));
  parts.push(`</g>`);

  return parts;
}

// ---------------------------------------------------------------------------
// The main menu - docs/UI.md section 6, MainMenuPanel
//
// The garden behind it is drawn dimmed, because that is what a child sees: the
// menu is a panel over the running garden, not a separate scene.
// ---------------------------------------------------------------------------

function mainMenu() {
  const parts = gardenScreen();

  // The shared panel backdrop: white at (0.10, 0.16, 0.12, 0.55).
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Card 960 x 832, centred on the canvas: left 60, top 544.
  const L = 60;
  const T = 544;
  parts.push(stretch('panel_cream', L, T, 960, 832));

  // Title plate: panel_wood 800 x 260, 40 below the card's top edge.
  parts.push(stretch('panel_wood', L + 80, T + 40, 800, 260));
  parts.push(text('Little Garden', 540, T + 156, 56, 'middle'));
  parts.push(text('Helpers', 540, T + 223, 56, 'middle'));

  // The chips a returning child would see. Override from the command line with
  // e.g. `node preview-ui.mjs menu 0.703 chips=harvest:2,water:1,weed:1`, and
  // `chips=` for the all-growing state, which is the empty row.
  const GLYPH = {
    harvest: 'hint_harvest', water: 'hint_water', weed: 'hint_weed', plant: 'hint_plant',
  };
  // The caption names the first, most important chip - the same priority the
  // chips are ordered by, so the sentence and the row never disagree.
  const CAPTION = {
    harvest: (n) => `${n} ${n === 1 ? 'plant is' : 'plants are'} ready to pick!`,
    water: (n) => `${n} ${n === 1 ? 'plant is' : 'plants are'} thirsty.`,
    weed: (n) => `${n} ${n === 1 ? 'plant has' : 'plants have'} weeds.`,
    plant: () => 'Let us plant a seed!',
  };
  const spec = (process.argv.find((a) => a.startsWith('chips=')) ?? 'chips=harvest:2,water:1,weed:1')
    .slice(6);
  const chips = spec === '' ? [] : spec.split(',').map((pair) => {
    const [kind, n] = pair.split(':');
    return [kind, Number(n)];
  });

  // Caption: 800 x 56 at Reading 40, band 340..396 down from the card top -
  // and 340..552, i.e. centred over the whole band, when there are no chips.
  const caption = chips.length > 0
    ? CAPTION[chips[0][0]](chips[0][1])
    : 'Everything is growing well.';
  parts.push(text(caption, 540, T + (chips.length > 0 ? 382 : 460), 40, 'middle'));

  // Chip row: up to four 208 x 132 cells, 16 apart, centred inside 880.
  // Non-zero counts only, in the order ready / thirsty / weeds / empty.
  const rowW = chips.length * 208 + (chips.length - 1) * 16;
  chips.forEach(([kind, count], i) => {
    const cx = 540 - rowW / 2 + i * 224;
    const cy = T + 420;
    parts.push(fit(GLYPH[kind], cx + 40, cy + 24, 84, 84));
    parts.push(text(String(count), cx + 158, cy + 82, 48, 'middle'));
  });

  // Play: the hero button, 560 x 200, with the 120 play disc at x 40..160.
  parts.push(`<g transform="translate(260 ${T + 592})">`);
  parts.push(stretch('button_green', 0, 0, 560, 200));
  parts.push(fit('btn_play', 40, 40, 120, 120));
  parts.push(text('Play', 360, 118, 48, 'middle'));
  parts.push(`</g>`);

  return parts;
}

// ---------------------------------------------------------------------------

const args = process.argv.slice(2);
const grey = args.includes('grey');
const menu = args.includes('menu');
const scaleArg = args.find((a) => a !== 'grey' && a !== 'menu' && !Number.isNaN(Number(a)));
const scale = Number(scaleArg ?? 1) || 1;

const parts = menu ? mainMenu() : gardenScreen();
const OUT = join(OUT_DIR, menu ? 'menu-preview.png' : 'ui-preview.png');

let svg = doc(W, H, parts.join('\n'));
if (grey) svg = svg.replace('<svg ', '<svg style="filter:grayscale(1)" ');

mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, new Resvg(svg, {
  fitTo: { mode: 'width', value: Math.round(W * scale) },
  font: { loadSystemFonts: true },
}).render().asPng());

console.log(`${menu ? 'menu' : 'ui'} preview at ${scale}x${grey ? ' (greyscale)' : ''} -> ${OUT}`);
