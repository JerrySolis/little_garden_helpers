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
 *   node preview-ui.mjs credits      the Developers panel over the garden
 *   node preview-ui.mjs loading         the Loading scene, which has no
 *                                    garden behind it
 *   node preview-ui.mjs beta         ...the same scene with the girl helper,
 *                                    which is the beta build's version
 *   node preview-ui.mjs beta-boy     ...and with the boy, which is what the
 *                                    next launch shows
 *   node preview-ui.mjs splash       the Unity splash screen, publisher logo
 *   node preview-ui.mjs splash mark=app_mark   ...the title logo that follows it
 *   node preview-ui.mjs splash size=324        ...at half size, the shrink test
 *   node preview-ui.mjs quiz step=pick   the learning panel, choosing a lesson
 *   node preview-ui.mjs quiz step=lesson ...a lesson page with the narrator
 *                                    (also last / wrong / results)
 *   node preview-ui.mjs badges       the badge cabinet (scroll=450 for the
 *                                  bottom of the list)
 *   node preview-ui.mjs settings     the Settings panel (step=confirm etc.)
 *   node preview-ui.mjs shop tab=buy the Market panel (tab=sell|buy,
 *                                    state=bonus|empty|poor|t2|owned,
 *                                    step=confirm|menu) - UI.md section 6.10
 *   node preview-ui.mjs level xp=58  the Progress panel's level row (xp=0|58|1250)
 *   node preview-ui.mjs level-toast n=4   the level-up toast (n=1..10)
 *                                    - LEVELS.md section 6; grey adds -grey
 *
 * Arguments are order-free: a number is the scale, "grey" is greyscale, and
 * "menu", "credits", "loading", "beta", "beta-boy", "splash", "quiz", "settings"
 * or "picker" picks a screen other than the garden.
 *
 * `tip=N` picks which starter tip the loading screen and the menu's tip board
 * show, 0-based; the default is 0. `progress=0.55` sets the loading meter's fill.
 *
 * This is preview-plot.mjs's sibling and exists for the same reason: the
 * contact sheet shows every sprite at ~240px and flatters all of them. The HUD
 * score icons are 64 units, the plot's water meter is 48, and the seed packet
 * labels are 32 - none of which the sheet can tell you anything about.
 *
 * Geometry is copied from docs/UI.md. If the spec changes there, change it
 * here too or this stops telling the truth. Two things it does NOT model, both
 * in the spec's favour: 9-slicing where stretch() is used (panels and buttons
 * are scaled whole, so their corners are slightly rounder in Unity), and
 * TextMeshPro's font (this uses a system sans, so text widths are close but
 * not exact).
 *
 * The quiz screens use slice() instead, which does model 9-slicing properly,
 * because speech_bubble's tail lives inside its bottom border and stretch()
 * would have drawn a tail Unity never draws. New screens should prefer slice();
 * the older ones are left on stretch() so their committed PNGs stay byte-stable.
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
import { worldSprites } from './sprites/world.mjs';
import { wallpaperSprites } from './sprites/wallpaper.mjs';

const HERE = dirname(fileURLToPath(import.meta.url));
const OUT_DIR = join(HERE, '..', '..', 'docs', 'art');

const all = [...uiSprites(), ...iconSprites(), ...plotSprites(), ...plantSprites(), ...worldSprites(),
  ...wallpaperSprites()];

/**
 * The starter tip set - docs/UI.md section 6.2, "Loading scene". Kept here so the
 * preview shows a real string rather than lorem: the longest of these is what
 * decides whether the tip board wraps to two lines.
 */
const TIPS = [
  ['Plants drink water every day.', 'hint_water'],
  ['Water the soil, not the leaves.', 'icon_water_drop'],
  ['Water early in the morning.', 'icon_sun'],
  ['Too much water hurts the roots.', 'icon_water_drop'],
  ['Weeds steal food from your plants.', 'hint_weed'],
  ['Pull a weed out with its root.', 'weed'],
  ['Plants make food from sunlight.', 'icon_sun'],
  ['Most vegetables need lots of sun.', 'icon_sun'],
  ['A plant needs soil, water and sun.', 'tool_seed_packet'],
  ['Do not plant a seed too deep.', 'hint_plant'],
  ['Good soil is soft and dark.', 'soil'],
  ['Dry soil turns pale and hard.', 'soil_dry'],
  ['Tomatoes turn from green to red.', 'tomato_3_ripe'],
  ['Eggplant grows shiny and purple.', 'eggplant_3_ripe'],
  ['Okra tastes best when it is small.', 'okra_3_ripe'],
  ['Pechay leaves are ready in one month.', 'pechay_3_ripe'],
  ['Pick ripe food so more can grow.', 'hint_harvest'],
  ['Butterflies help flowers make seeds.', 'butterfly'],
  ['Wash your hands after gardening.', 'tool_glove'],
  ['Carry picked food in a basket.', 'tool_basket'],
];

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

/**
 * What Image.Type.Sliced actually does - nine regions, four corners held at
 * their drawn size, edges stretched along one axis only, centre stretched on
 * both.
 *
 * stretch() above scales the whole sprite and is a lie for anything whose
 * border carries a shape: speech_bubble's tail lives inside its 150-unit
 * bottom border, so stretch() grows the tail with the panel and preview-ui
 * would have shown a tail that Unity never draws. Borders are left / bottom /
 * right / top in sprite pixels, exactly as
 * `Scripts/Editor/ArtImportSettings.SliceBorders` holds them, and the pack
 * exports these sprites at their authoring width so a pixel is a unit.
 *
 * `ppuM` is Unity's pixelsPerUnitMultiplier: a higher number makes the borders
 * smaller in canvas units, which is how the build shrinks panel_cream's 80 to
 * 32 on the message bar.
 */
let sliceId = 0;
function slice(name, x, y, w, h, borders, ppuM = 1) {
  const s = get(name);
  const [bl, bb, br, bt] = borders;

  // ppuM scales how big a border is DRAWN, never which pixels belong to it.
  // Dividing the source edges too - which this did first - re-slices the sprite
  // somewhere else entirely and quietly draws a different button.
  const [dl, db, dr, dt] = borders.map((b) => b / ppuM);

  // Source and destination column and row edges. The centre column and row
  // absorb whatever is left, and go negative only if the rect is smaller than
  // its own borders - which Unity clamps and this does not, because a spec
  // that does it is wrong and should look wrong.
  const sx = [0, bl, s.w - br, s.w];
  const sy = [0, bt, s.h - bb, s.h];
  const dx = [x, x + dl, x + w - dr, x + w];
  const dy = [y, y + dt, y + h - db, y + h];

  const out = [];
  for (let r = 0; r < 3; r++) {
    for (let c = 0; c < 3; c++) {
      const sw = sx[c + 1] - sx[c];
      const sh = sy[r + 1] - sy[r];
      const dw = dx[c + 1] - dx[c];
      const dh = dy[r + 1] - dy[r];
      if (sw <= 0 || sh <= 0 || dw <= 0 || dh <= 0) continue;

      const kx = dw / sw;
      const ky = dh / sh;
      // Half a unit of overlap on each clip, or resvg leaves a hairline of
      // background between two neighbouring regions and the preview grows
      // seams the build does not have.
      const id = `sl${sliceId++}`;
      out.push(`<clipPath id="${id}"><rect x="${dx[c] - 0.5}" y="${dy[r] - 0.5}"`
        + ` width="${dw + 1}" height="${dh + 1}"/></clipPath>`);
      out.push(`<g clip-path="url(#${id})"><g transform="translate(${dx[c] - sx[c] * kx} ${dy[r] - sy[r] * ky})`
        + ` scale(${kx} ${ky})">${s.body}</g></g>`);
    }
  }
  return out.join('\n');
}

/** The borders the Unity importer applies, so the two cannot drift silently. */
const SLICE = {
  panel_cream: [80, 80, 80, 80],
  panel_wood: [80, 80, 80, 80],
  button_cream: [64, 64, 64, 64],
  button_green: [64, 64, 64, 64],
  button_orange: [64, 64, 64, 64],
  button_blue: [64, 64, 64, 64],
  speech_bubble: [80, 150, 80, 80],
};

/** What Image.Type.Simple with preserveAspect does. */
function fit(name, x, y, w, h) {
  const s = get(name);
  const k = Math.min(w / s.w, h / s.h);
  return `<g transform="translate(${x + (w - s.w * k) / 2} ${y + (h - s.h * k) / 2}) scale(${k})">${s.body}</g>`;
}

/**
 * Greedy word wrap at roughly TextMeshPro's width for this weight - 0.48 em a
 * character, which is what "Welcome! Let's plant a seed." at 40 measures.
 * Close enough to answer "does this tip need two lines", which is the only
 * question the preview is asked.
 */
function wrap(t, size, wellWidth) {
  const perChar = size * 0.48;
  const lines = [];
  let line = '';
  for (const word of t.split(' ')) {
    const next = line === '' ? word : `${line} ${word}`;
    if (next.length * perChar > wellWidth && line !== '') {
      lines.push(line);
      line = word;
    } else {
      line = next;
    }
  }
  if (line !== '') lines.push(line);
  return lines;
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

function mainMenu(market = false) {
  const parts = gardenScreen();

  // The shared panel backdrop: white at (0.10, 0.16, 0.12, 0.55).
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Card 960 x 1580 with the economy on (left 60, top 170) and 960 x 1416
  // without it (top 252). The numbers are MainMenuScreen.CardHeight and
  // CardHeightNoMarket, which MenuLayoutTests pins - copy them from there, not
  // from a doc. The history: 832, then 1244 for the tip board and the makers
  // button (UI.md §6.3), then 1408 for the Market row (§6.10), then 1580 for
  // Today's Jobs under Play (GROWTH.md §8.2). Every child is top-anchored, so
  // nothing above the tip board has ever moved.
  const CARD_H = market ? 1580 : 1416;
  const L = 60;
  const T = 960 - CARD_H / 2;
  // slice() on both variants. The 1244 card used stretch() so its committed
  // PNG stayed byte-stable; that card no longer exists in the build, so the
  // reason went with it and the two variants now model 9-slicing the same way.
  parts.push(slice('panel_cream', L, T, 960, CARD_H, SLICE.panel_cream));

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

  // The tip board, 800 x 200 on panel_wood, card-local 592..792. The tip the
  // loading screen showed is still here, so a child who could not finish reading
  // it during the load has not lost it. Tapping it gives the next one.
  const tip = TIPS[tipIndex()];
  parts.push(stretch('panel_wood', L + 80, T + 592, 800, 200));
  parts.push(fit(tip[1], L + 96, T + 620, 144, 144));
  wrap(tip[0], 40, 552).forEach((line, i) => {
    parts.push(text(line, L + 296, T + 592 + 74 + i * 48, 40));
  });

  // Play: the hero button, 560 x 200, with the 120 play disc at x 40..160.
  parts.push(`<g transform="translate(260 ${T + 832})">`);
  parts.push(stretch('button_green', 0, 0, 560, 200));
  parts.push(fit('btn_play', 40, 40, 120, 120));
  parts.push(text('Play', 360, 118, 48, 'middle'));
  parts.push(`</g>`);

  // Today's Jobs, card-local 1072..1204, in BOTH variants - the builder places
  // it before the economy branch, so a build with the economy off still has a
  // daily-jobs row. 560 x 132 at Heading 48, not the halves' Reading 40:
  // GROWTH.md §8.2, "this is the child's day, not a fourth utility button".
  // Glyph reward_badge 84, centred at x 86 (so 44..128), swapped for
  // mark_correct once all three are done. Label well 148..528, centre 338.
  parts.push(`<g transform="translate(260 ${T + 1072})">`);
  parts.push(slice('button_orange', 0, 0, 560, 132, SLICE.button_orange));
  parts.push(fit('reward_badge', 44, 24, 84, 84));
  parts.push(text("Today's Jobs", 338, 83, 48, 'middle'));
  parts.push(`</g>`);

  // The split row, card-local 1244..1376. Settings keeps the right half in
  // both variants; the left half is Market with the economy on and the credits
  // without it.
  if (market) {
    // UI.md §6.10: Market takes the left half of §6.3's split row, beside
    // Settings. "Who made this?" goes back to the full 560 x 132 secondary
    // wide button one row lower, card-local 1408..1540.
    parts.push(`<g transform="translate(260 ${T + 1244})">`);
    parts.push(slice('button_orange', 0, 0, 272, 132, SLICE.button_orange));
    parts.push(fit('tool_basket', 12, 34, 64, 64));
    parts.push(text('Market', 172, 80, 40, 'middle'));
    parts.push(`</g>`);
    parts.push(`<g transform="translate(548 ${T + 1244})">`);
    parts.push(slice('button_blue', 0, 0, 272, 132, SLICE.button_blue));
    parts.push(fit('btn_settings', 12, 34, 64, 64));
    parts.push(text('Settings', 172, 80, 40, 'middle'));
    parts.push(`</g>`);
    parts.push(`<g transform="translate(260 ${T + 1408})">`);
    parts.push(slice('button_cream', 0, 0, 560, 132, SLICE.button_cream));
    parts.push(fit('reward_heart', 34, 34, 64, 64));
    parts.push(text('Who made this?', 318, 80, 40, 'middle'));
    parts.push(`</g>`);
    return parts;
  }

  // Economy off: §6.3's Makers | Settings, both 272. The credits never get a
  // row of their own here, which is why the card ends 164 units earlier.
  parts.push(`<g transform="translate(260 ${T + 1244})">`);
  parts.push(slice('button_cream', 0, 0, 272, 132, SLICE.button_cream));
  parts.push(fit('reward_heart', 12, 34, 64, 64));
  parts.push(text('Makers', 172, 80, 40, 'middle'));
  parts.push(`</g>`);
  parts.push(`<g transform="translate(548 ${T + 1244})">`);
  parts.push(slice('button_blue', 0, 0, 272, 132, SLICE.button_blue));
  parts.push(fit('btn_settings', 12, 34, 64, 64));
  parts.push(text('Settings', 172, 80, 40, 'middle'));
  parts.push(`</g>`);

  return parts;
}

// ---------------------------------------------------------------------------
// The Developers panel - docs/UI.md section 6, DevelopersPanel
//
// Drawn over the dimmed garden like every other panel, because that is what a
// child sees: the main menu is hidden underneath it.
// ---------------------------------------------------------------------------

// Five rows, not four: the README names three students and the panel expects
// the adviser as well - docs/UI.md §6.1. The card grew from 1078 to 1208 to
// hold the fifth, which is 640 of grid instead of 510 and nothing else moved.
// Names are the README's; the name-to-role pairing is Jerry's to confirm.
const MAKERS = [
  ['Jerry Solis', 'Programmer', 'tool_trowel'],
  ['Jessica Mae A. Dolenzo', 'Artist', 'tool_watering_can'],
  ['Miles G. Gonzales', 'Designer', 'tool_basket'],
  ['Kim Britney J. Surigao', 'Tester', 'tool_seed_packet'],
  ['[Adviser]', 'Teacher', 'icon_book'],
];

function creditsPanel() {
  const parts = gardenScreen();
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Card 960 x 1208, centred: left 60, top 356.
  const L = 60;
  const T = 356;
  parts.push(stretch('panel_cream', L, T, 960, 1208));

  parts.push(text('Who made this?', 540, T + 94, 56, 'middle'));
  parts.push(text('Our team', 540, T + 167, 32, 'middle', 'rgb(97,89,75)'));
  parts.push(fit('btn_close', L + 828, T + 12, 120, 120));

  // Five 860 x 120 rows, 10 apart, starting 212 down. That is exactly the
  // badge row - same cell, same spacing, same 88 glyph - so this panel is
  // AchievementsScreen.BuildCell with different strings in it.
  MAKERS.forEach(([name, role, glyph], i) => {
    const top = T + 212 + i * 130;
    // ppuM 2 - docs/UI.md §6.9. At 1 the sprite's 64 borders do not fit a
    // 120-tall row and the button's own outline is drawn through the Role line.
    parts.push(slice('button_cream', L + 50, top, 860, 120, SLICE.button_cream, 2));
    parts.push(fit(glyph, L + 74, top + 16, 88, 88));
    parts.push(text(name, L + 182, top + 48, 40));
    parts.push(text(role, L + 182, top + 98, 32, 'start', 'rgb(97,89,75)'));
  });

  parts.push(text('Made for our school project.', 540, T + 922, 32, 'middle', 'rgb(97,89,75)'));
  parts.push(text('Thank you for playing!', 540, T + 970, 32, 'middle', 'rgb(97,89,75)'));

  parts.push(`<g transform="translate(260 ${T + 1028})">`);
  parts.push(stretch('button_green', 0, 0, 560, 140));
  parts.push(fit('btn_back', 44, 28, 84, 84));
  parts.push(text('Back', 354, 88, 48, 'middle'));
  parts.push(`</g>`);

  return parts;
}

// ---------------------------------------------------------------------------
// The Loading scene - docs/UI.md section 6.2, "Loading scene"
//
// The one screen in the game with no garden behind it, because the garden does
// not exist yet. It draws the same sky, hills, ground and fence at the same
// horizon the world canvas uses, so the hand-off to the garden has no jump.
// ---------------------------------------------------------------------------

function loadingScene(helper = null, wallpaper = false) {
  const parts = [`<rect width="${W}" height="${H}" fill="${C.sky}"/>`];

  // The wallpaper replaces the whole world canvas - docs/UI.md §6.7. Anchor-
  // stretched to the canvas exactly as Sky and Ground are, so nothing is ever
  // cropped and nothing is ever letterboxed; the price is up to 11% of aspect
  // distortion across the supported envelope, which the contract makes
  // invisible by forbidding motifs whose shape matters.
  if (wallpaper) {
    parts.push(stretch('wallpaper_default', 0, 0, W, H));
    parts.push(...loadingUi(helper));
    return parts;
  }

  // Horizon at +400, the same constant SampleGardenBuilder uses.
  const HORIZON = y(400);
  parts.push(stretch('bg_hills', -80, HORIZON - 260, 1240, 300));
  parts.push(`<rect x="0" y="${HORIZON + 20}" width="${W}" height="${H - HORIZON - 20}" fill="${C.grass}"/>`);
  for (let i = 0; i < 4; i++) parts.push(fit('fence', -80 + i * 320, HORIZON - 142, 320, 170));
  // The same set dressing and walkway the garden has, at the same positions,
  // so the hand-off to the garden is the plots appearing rather than a cut.
  parts.push(fit('tree', 540 - 390 - 190, HORIZON - 20 - 380, 380, 380));
  parts.push(fit('bush', 540 + 400 - 150, HORIZON - 28 - 150, 300, 150));
  parts.push(fit('sign', 540 + 175 - 100, HORIZON - 24 - 200, 200, 200));
  // The walkway is at the garden's own -560, 250 tall. the loading scene's world is the
  // garden's world, built by the same code: the hand-off is then the plots and
  // the HUD appearing over a backdrop that never moved, so no cross-fade is
  // needed and there is one description of the scenery, not two.
  for (let i = 0; i < 5; i++) parts.push(fit('tile_soil_path', -80 + i * 250, y(-560) - 250, 250, 250));

  // The stack is 876 tall and hangs from +600, which is what keeps the meter
  // label off the walkway: ink on tile_soil_path is 2.26:1 and unreadable,
  // ink on grass is 5.94:1.
  //
  // There is no app_mark here. The Android splash showed it for two seconds
  // immediately before this screen drew - as the second of its two logos,
  // studio_mark then app_mark - so repeating it is the same picture twice, and
  // the wordmark plate is the thing app_mark could not carry.
  parts.push(...loadingUi(helper));
  return parts;
}

/**
 * Everything on the Loading scene's UI canvas: wordmark, tip card, meter,
 * label and the helper. Shared by both backdrops, because §6.7 changes what is
 * *behind* this screen and nothing at all about the screen itself.
 */
function loadingUi(helper) {
  const parts = [];
  parts.push(stretch('panel_wood', 140, y(760), 800, 260));
  parts.push(text('Little Garden', 540, y(760) + 116, 56, 'middle'));
  parts.push(text('Helpers', 540, y(760) + 183, 56, 'middle'));

  // The tip card, 880 x 352.
  const tip = TIPS[tipIndex()];
  const CT = y(300);
  parts.push(stretch('panel_cream', 100, CT, 880, 352));
  parts.push(text('Did you know?', 540, CT + 76, 40, 'middle', 'rgb(97,89,75)'));
  parts.push(fit(tip[1], 140, CT + 132, 160, 160));
  // The text well is 620 x 200 and the type is midline-left, so one line and
  // two lines both centre against the glyph beside them.
  const tipLines = wrap(tip[0], 40, 620);
  tipLines.forEach((line, i) => {
    parts.push(text(line, 320, CT + 112 + (200 - tipLines.length * 48) / 2 + 36 + i * 48, 40));
  });

  // The meter, 480 x 120 - 4:1, because Image.Type.Filled does not slice.
  const MT = y(-92);
  const fillArg = process.argv.find((a) => a.startsWith('progress='));
  const p = fillArg ? Number(fillArg.slice(9)) : 0.55;
  parts.push(stretch('meter_frame', 300, MT, 480, 120));
  parts.push(`<clipPath id="loadfill"><rect x="300" y="${MT}" width="${480 * p}" height="120"/></clipPath>`);
  parts.push(`<g clip-path="url(#loadfill)">${stretch('meter_fill_growth', 300, MT, 480, 120)}</g>`);
  parts.push(text('Getting your garden ready', 540, y(-236) + 30, 32, 'middle'));

  // The helper - docs/UI.md section 6.6. One 390 x 390 Image at (0, -700), so
  // the rect is -505..-895 and the drawn figure inside it is -521..-877.
  //
  // Below the walkway on purpose, and centre-anchored to match it. Skin
  // (#C98A5E) on tile_soil_path (#A97C50) is 1.28:1 at the same hue, so the
  // bare arms and legs vanish on the path - the hat brim may cross its near
  // edge (gold on soil is 2.35:1 and the brim is a 146 px shape), nothing
  // else may. The tightest clearance is the waving hand at -579, 19 units
  // below the walkway's -560.
  // One rect serves both children: they are the same body at the same drawn
  // height, so every clearance above is true of either.
  if (helper) parts.push(fit(`kid_helper_${helper}`, 345, y(-505), 390, 390));

  return parts;
}

function tipIndex() {
  const arg = process.argv.find((a) => a.startsWith('tip='));
  return arg ? Number(arg.slice(4)) % TIPS.length : 0;
}

// ---------------------------------------------------------------------------
// The Unity splash screen
//
// The one "screen" in the game that no scene draws and no C# lays out: Unity's
// own splash, configured by PlayerSettingsSetup.ApplySplash(). It matters here
// for one reason - its background is near-black (C.splash, mirroring
// ProjectSettings.asset's m_SplashScreenBackgroundColor), which is the single
// hostile background in the whole project. INK on it is 1.1:1. Any mark that
// goes here has to be checked against it rather than against the white of the
// contact sheet, which flatters everything.
//
// Two honest limitations, both worth knowing before trusting this preview:
//
//   1. The logo BOX is an assumption. Unity scales a splash logo to fit the
//      screen preserving aspect, and the exact fraction it picks is not
//      something the repo can tell us. 60% of the canvas width is a plausible
//      middle. Both logos are square 512s precisely so that whatever fraction
//      Unity actually uses, it uses the same one for both and the sequence
//      stays consistent - `size=` is here to check the mark still reads if
//      Unity draws it smaller than this.
//   2. Unity's own logo may also appear. showUnityLogo is deliberately left
//      alone in PlayerSettingsSetup - see the comment there - so this preview
//      shows our logo only.
// ---------------------------------------------------------------------------

function splashScreen() {
  const arg = (k, dflt) => {
    const a = process.argv.find((v) => v.startsWith(`${k}=`));
    return a ? a.slice(k.length + 1) : dflt;
  };
  const box = Number(arg('size', 648));
  const mark = arg('mark', 'studio_mark');

  return [
    `<rect width="${W}" height="${H}" fill="${C.splash}"/>`,
    fit(mark, (W - box) / 2, (H - box) / 2, box, box),
  ];
}

// ---------------------------------------------------------------------------
// The learning panel - docs/UI.md section 6 (QuizPanel) and section 6.8 (the
// narrator, and the Pick step that makes three lessons reachable).
//
// Five things to look at, and they are five different screens:
//
//   node preview-ui.mjs quiz step=pick        which lesson
//   node preview-ui.mjs quiz step=lesson      the narrator, longest page
//   node preview-ui.mjs quiz step=last        the last page, "Start quiz"
//   node preview-ui.mjs quiz step=wrong       feedback, longest explanation
//   node preview-ui.mjs quiz step=results     the score
//
// The strings are the real authored content from docs/LESSONS.md, not lorem:
// the only question worth asking of this preview is whether the longest one
// still fits, and a placeholder cannot answer it.
// ---------------------------------------------------------------------------

const LESSONS = [
  { title: 'Garden Basics', done: true },
  { title: 'Our Four Vegetables', done: false },
  { title: 'From Seed to Harvest', done: false },
];

// The longest page and the longest explanation in the whole authored set -
// docs/LESSONS.md's own worst-case table. Change them there and here together.
const LONGEST_PAGE =
  'Pechay is a leafy vegetable. We eat its green leaves and white stalks. '
  + 'It grows fastest of the four. It is ready in about one month.';
const LAST_PAGE =
  'When the food is ripe it is ready to pick. Pick it gently. On some plants, '
  + 'picking the ripe food helps new food grow.';
const LONGEST_PROMPT = 'You watered and weeded your plot today. What happens next?';
const LONGEST_CHOICES = ['Your plant keeps growing', 'Your plant stops', 'Your plant turns into a weed'];
const LONGEST_EXPLANATION = 'A plant only grows while it has water. Dry soil makes it wait.';

const MUTED = 'rgb(97,89,75)';          // Ink at 0.80 on cream, as section 8 measures it
const TINT_CORRECT = 'tintCorrect';     // QuizScreen.CorrectTint (0.72, 0.90, 0.66)
const TINT_WRONG = 'tintWrong';         // QuizScreen.WrongTint   (0.96, 0.74, 0.72)

/** QuizScreen tints the button graphic, which is a multiply - so is this. */
const tintDefs = () =>
  `<defs>
     <filter id="${TINT_CORRECT}" color-interpolation-filters="sRGB"><feColorMatrix type="matrix"
       values="0.72 0 0 0 0  0 0.90 0 0 0  0 0 0.66 0 0  0 0 0 1 0"/></filter>
     <filter id="${TINT_WRONG}" color-interpolation-filters="sRGB"><feColorMatrix type="matrix"
       values="0.96 0 0 0 0  0 0.74 0 0 0  0 0 0.72 0 0  0 0 0 1 0"/></filter>
   </defs>`;

/** A line of type centred in a band, the way TMP sets it. */
const midText = (t, x, cy, size, anchor = 'middle', fill = INK) =>
  text(t, x, cy + size * 0.35, size, anchor, fill);

function quizCard() {
  const arg = (k, dflt) => {
    const a = process.argv.find((v) => v.startsWith(`${k}=`));
    return a ? a.slice(k.length + 1) : dflt;
  };
  const step = arg('step', 'lesson');
  const picking = step === 'pick';

  // Section 6.8: the card is 900 on the two steps that hold three things -
  // choosing a lesson, and reading a score - and 1540 whenever the lesson text
  // or the answer rows plus their feedback are on it. Everything is anchored to
  // the card's own top, centre or bottom, so the two heights need no second
  // layout.
  const HC = picking || step === 'results' ? 900 : 1540;
  const TOP = 960 - HC / 2;
  const BOT = 960 + HC / 2;
  const L = 70;

  const parts = gardenScreen();
  parts.push(tintDefs());
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);
  parts.push(slice('panel_cream', L, TOP, 940, HC, SLICE.panel_cream));

  const titles = {
    pick: 'Learn and Play',
    lesson: 'Our Four Vegetables',
    last: 'From Seed to Harvest',
    question: 'From Seed to Harvest',
    wrong: 'From Seed to Harvest',
    results: 'From Seed to Harvest',
  };
  const progress = {
    pick: 'You finished 1 of 3.',
    lesson: 'Lesson 4 of 4',
    last: 'Lesson 4 of 4',
    question: '6 of 8',
    wrong: '6 of 8',
    results: 'All done!',
  };
  parts.push(midText(titles[step] ?? titles.lesson, 540, TOP + 74, 56));
  parts.push(midText(progress[step] ?? progress.lesson, 540, TOP + 156, 32, 'middle', MUTED));
  parts.push(fit('btn_close', 878, TOP + 12, 120, 120));

  // --- Pick: the three lessons, in the answer buttons' own rects -----------
  if (picking) {
    // Caption at the top of the Body rect, which TMP sets to Top.
    parts.push(midText('Choose a lesson.', 540, TOP + 206 + 24, 40));

    LESSONS.forEach((lesson, i) => {
      const top = 854 + i * 152;
      const row = slice('button_cream', 140, top, 800, 132, SLICE.button_cream);
      parts.push(lesson.done ? `<g filter="url(#${TINT_CORRECT})">${row}</g>` : row);
      parts.push(midText(String(i + 1), 140 + 88, top + 66, 40, 'middle', MUTED));

      parts.push(midText(lesson.title, 540 + 36, top + 66, 40));

      // A finished lesson gets the tick as well as the tint - the same two
      // channels the chosen seed packet and the earned badge already use, and
      // section 8's rule that colour is never the only one. A second line of
      // type was tried first and is why this is a sprite: two 40 lines in a
      // 132 row put the word "Done" through button_cream's base plate.
      if (lesson.done) parts.push(fit('mark_correct', 940 - 32 - 64, top + 34, 64, 64));
    });

    return parts;
  }

  // --- Lesson: the bubble, the narrator, and her name ----------------------
  if (step === 'lesson' || step === 'last') {
    parts.push(slice('speech_bubble', 110, TOP + 212, 860, 480, SLICE.speech_bubble));

    const page = step === 'last' ? LAST_PAGE : LONGEST_PAGE;
    const lines = wrap(page, 40, 700);
    const wellTop = TOP + 294;                 // 700 x 288 at (0, -438)
    const first = wellTop + (288 - lines.length * 48) / 2 + 34;
    lines.forEach((line, i) => parts.push(text(line, 190, first + i * 48, 40)));

    // 420 x 420, bottom pivot, feet at card-local -350. The tail apex lands at
    // card-local +96 and her ink starts at +53, so the tail points at her head
    // with 43 units to spare - the same kind of clearance section 6.6 holds
    // between her waving hand and the walkway.
    parts.push(fit('kid_helper_girl', 246, TOP + 700, 420, 420));
    // Reading 40, not Label 32. It is four characters, and it is the one
    // string in the game that carries the manuscript's "named character":
    // at 32 it is 14 sp on a phone, which is not a name a child reads.
    parts.push(midText('Maya', 456, TOP + 1160, 40, 'middle', MUTED));

    parts.push(slice('button_green', 260, 1550, 560, 140, SLICE.button_green));
    parts.push(midText(step === 'last' ? 'Start quiz' : 'Next', 540, 1620, 48));
    return parts;
  }

  // --- Question, feedback and results: section 6's card, unchanged ---------
  if (step !== 'results') {
    wrap(LONGEST_PROMPT, 40, 736).forEach((line, i) =>
      parts.push(midText(line, 540, TOP + 206 + 24 + i * 48, 40)));

    LONGEST_CHOICES.forEach((choice, i) => {
      const top = 854 + i * 152;
      const row = slice('button_cream', 140, top, 800, 132, SLICE.button_cream);
      // The child picked C and the answer was A - both are marked, which is
      // what QuizScreen.ShowAnswerFeedback does.
      const tint = step === 'wrong' && i === 2 ? TINT_WRONG
        : step === 'wrong' && i === 0 ? TINT_CORRECT : null;
      parts.push(tint ? `<g filter="url(#${tint})">${row}</g>` : row);
      parts.push(midText('ABC'[i], 140 + 88, top + 66, 40, 'middle', MUTED));
      parts.push(midText(choice, 540 + 36, top + 66, 40));
    });

    if (step === 'wrong') {
      parts.push(fit('mark_wrong', 135, 1395, 110, 110));
      const lines = wrap(LONGEST_EXPLANATION, 40, 664);
      lines.forEach((line, i) =>
        parts.push(midText(line, 608, 1450 - (lines.length - 1) * 24 + i * 48, 40)));
    }
  } else {
    ['You got 6 out of 8 right!', '', 'Well done! Try again to get them all.']
      .forEach((line, i) => parts.push(midText(line, 540, TOP + 206 + 24 + i * 48, 40)));
    // Stars are centre-anchored at card-local -60, so they sit where they sit
    // whatever the card height is: canvas 950..1090.
    for (let i = 0; i < 3; i++) {
      parts.push(fit(i < 2 ? 'reward_star' : 'star_empty', 540 + (i - 1) * 160 - 70, 950, 140, 140));
    }
  }

  const nextLabel = step === 'results' ? 'Back to garden'
    : step === 'wrong' ? 'Next question' : 'Next';
  if (step !== 'question') {
    parts.push(slice('button_green', 260, BOT - 180, 560, 140, SLICE.button_green));
    parts.push(midText(nextLabel, 540, BOT - 110, 48));
  }

  return parts;
}

// ---------------------------------------------------------------------------
// The Settings panel - docs/UI.md section 6.9
//
//   node preview-ui.mjs settings                 the four rows
//   node preview-ui.mjs settings hold=0.6        ...mid hold on the teacher row
//   node preview-ui.mjs settings step=confirm    the one confirmation in the game
//   node preview-ui.mjs settings rows=2          before v3, with no profiles
//
// Drawn over the dimmed main menu, because that is where it is opened from.
// ---------------------------------------------------------------------------

function settingsPanel() {
  const arg = (k, dflt) => {
    const a = process.argv.find((v) => v.startsWith(`${k}=`));
    return a ? a.slice(k.length + 1) : dflt;
  };
  const step = arg('step', 'default');
  const hold = Number(arg('hold', '0'));
  const rowCount = Number(arg('rows', '4'));
  const muted = process.argv.includes('muted');

  const parts = mainMenu();
  parts.push(tintDefs());
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Card 960 x (432 + grid). Four rows is 510 of grid and a 942 card.
  const GRID = rowCount * 120 + (rowCount - 1) * 10;
  const HC = 432 + GRID;
  const L = 60;
  const T = 960 - HC / 2;

  parts.push(slice('panel_cream', L, T, 960, HC, SLICE.panel_cream));
  parts.push(midText('Settings', 540, T + 74, 56));
  parts.push(midText('For you and your teacher', 540, T + 156, 32, 'middle', MUTED));
  parts.push(fit('btn_close', L + 828, T + 12, 120, 120));

  // The four rows are AchievementsScreen.BuildCell again - 860 x 120, an 88
  // glyph at 24, Title 40 and Detail 32 in the badge cell's own two bands.
  const ROWS = [
    [muted ? 'btn_sound_off' : 'btn_sound_on', 'Sound', muted ? 'Off' : 'On'],
    ['reward_star', 'Switch gardener', 'Maria Angelica'],
    ['hint_plant', 'Start a new garden', 'Your points and badges stay.'],
    ['btn_locked', 'Gardeners', 'Hold to open.'],
    // Before v3 there are no profiles, so rows 2 and 4 do not exist and the
    // card is two rows shorter. The panel is built from a list for that reason.
  ].filter((_, i) => (rowCount === 2 ? i === 0 || i === 2 : true));

  ROWS.forEach(([glyph, title, detail], i) => {
    const top = T + 212 + i * 130;
    // pixelsPerUnitMultiplier 2, and it is a bug fix rather than a style: at
    // ppuM 1 this sprite's 64-unit borders total 128 in a 120-tall row, so
    // Unity clamps them and the button's dark base plate rides up through the
    // Detail line. See docs/UI.md section 6.9, "The 120-tall row was broken".
    parts.push(slice('button_cream', L + 50, top, 860, 120, SLICE.button_cream, 2));
    parts.push(fit(glyph, L + 74, top + 16, 88, 88));
    parts.push(text(title, L + 182, top + 48, 40));

    // The teacher row's detail band holds the hold meter instead of its
    // sentence while a finger is down. 208 x 52 is 4:1, which is what
    // meter_frame and meter_fill_growth require - Image.Type.Filled does not
    // slice, so any other ratio squashes the rounded caps (section 6).
    if (title === 'Gardeners' && hold > 0) {
      parts.push(stretch('meter_frame', L + 182, top + 60, 208, 52));
      parts.push(`<clipPath id="holdfill"><rect x="${L + 182}" y="${top + 60}"`
        + ` width="${208 * hold}" height="52"/></clipPath>`);
      parts.push(`<g clip-path="url(#holdfill)">${stretch('meter_fill_growth', L + 182, top + 60, 208, 52)}</g>`);
    } else {
      parts.push(text(detail, L + 182, top + 98, 32, 'start', MUTED));
    }
  });

  parts.push(`<g transform="translate(260 ${T + 212 + GRID + 40})">`);
  parts.push(stretch('button_green', 0, 0, 560, 140));
  parts.push(fit('btn_back', 44, 28, 84, 84));
  parts.push(text('Back', 354, 88, 48, 'middle'));
  parts.push('</g>');

  if (step !== 'confirm') return parts;

  // --- The one confirmation in the game -----------------------------------
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  const CH = 680;
  const CT = 960 - CH / 2;
  parts.push(slice('panel_cream', 110, CT, 860, CH, SLICE.panel_cream));

  parts.push(midText('Start a new garden?', 540, CT + 80, 56));

  // The name gets its own line, which is what buys PROFILES.md its 14-character
  // budget: a 14-character name inside the sentence would wrap it.
  ['Maria Angelica', 'This empties your garden.', 'Your points and badges stay.']
    .forEach((line, i) => parts.push(midText(line, 540, CT + 176 + i * 48, 40)));

  // Safe first and larger; destructive second and smaller. Never side by side -
  // section 4's "no destructive tap next to a common one".
  parts.push(`<g transform="translate(260 ${CT + 336})">`);
  parts.push(stretch('button_green', 0, 0, 560, 140));
  parts.push(fit('btn_back', 44, 28, 84, 84));
  parts.push(text('Keep my garden', 354, 88, 48, 'middle'));
  parts.push('</g>');

  // button_orange, not button_red: Ink on C.wrong is 3.15:1 and fails AA for a
  // label. Orange is 5.93:1 and is already the game's caution colour.
  parts.push(`<g transform="translate(260 ${CT + 508})">`);
  parts.push(stretch('button_orange', 0, 0, 560, 132));
  parts.push(fit('hint_plant', 44, 24, 84, 84));
  parts.push(text('Start again', 354, 82, 40, 'middle'));
  parts.push('</g>');

  return parts;
}

// ---------------------------------------------------------------------------
// The badge cabinet - docs/UI.md section 6, BadgesPanel
//
//   node preview-ui.mjs badges 0.703             at rest, scrolled to the top
//   node preview-ui.mjs badges scroll=450 0.703  dragged to the bottom
//   node preview-ui.mjs badges 0.703 grey        the colour-blind check
//   node preview-ui.mjs badges count=10          the pre-v4-B2 catalogue
//
// The point of this render is the one thing the ruling turns on: the viewport
// is 1230, not 1300, so row 10 is cut exactly in half at rest. A row with its
// title showing and its sentence sliced off is the scroll affordance - there
// is no scrollbar, and a child is not going to read one.
// ---------------------------------------------------------------------------

// AchievementContent.cs, in catalogue order. The glyph is BadgeStyle's sprite.
const BADGES = [
  ['reward_star',  'First Seed',         'Plant your very first seed.',                    null],
  ['reward_star',  'First Harvest',      'Harvest a plant you grew yourself.',             null],
  ['reward_heart', 'Green Thumb',        'Water your plants 10 times.',                    [10, 10]],
  ['reward_badge', 'Weed Warrior',       'Pull out 10 weeds.',                             [4, 10]],
  ['reward_badge', 'Bookworm',           'Read a gardening lesson all the way through.',   null],
  ['reward_star',  'Quiz Star',          'Answer every question in a quiz correctly.',     null],
  ['reward_heart', 'Kamatis King',       'Harvest a tomato.',                              null],
  ['reward_badge', 'Busy Farmer',        'Harvest 10 plants.',                             [2, 10]],
  ['reward_star',  'Full Basket',        'Harvest every kind of vegetable at least once.', [1, 4]],
  ['reward_coin',  'Rich Gardener',      'Collect 50 coins.',                              [18, 50]],
  ['reward_badge', 'First Job Done',     "Finish one of today's jobs.",                    null],
  ['reward_badge', 'Busy Helper',        'Finish ten jobs.',                               [3, 10]],
  ['reward_star',  'Three Days Running', 'Finish all your jobs three days in a row.',      [1, 3]],
];

// A believable half-hour-in child: the three the catalogue is ordered to give
// first.
const EARNED = 3;

/** TextMeshPro's Ellipsis overflow, at the project's 0.48 em per character. */
function clipText(t, size, wellWidth) {
  const perChar = size * 0.48;
  if (t.length * perChar <= wellWidth) return t;
  const keep = Math.max(1, Math.floor(wellWidth / perChar) - 1);
  return `${t.slice(0, keep)}…`;
}

function badgesPanel() {
  const count = Number(argValue('count', String(BADGES.length)));
  const rows = BADGES.slice(0, count);

  const CELL = 120;
  const GAP = 10;
  const VIEW = 1230;                               // NOT 1300 - see the header
  const content = rows.length * CELL + (rows.length - 1) * GAP;
  const maxScroll = Math.max(0, content - VIEW);
  const scroll = Math.min(maxScroll, Number(argValue('scroll', '0')));

  const parts = gardenScreen();
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  const HC = 1540;
  const L = 60;
  const T = 960 - HC / 2;                          // 190

  parts.push(slice('panel_cream', L, T, 960, HC, SLICE.panel_cream));
  parts.push(midText('My Badges', 540, T + 74, 56));
  parts.push(midText(`${EARNED} of ${rows.length} badges earned`, 540, T + 156, 32, 'middle', MUTED));
  parts.push(fit('btn_close', L + 828, T + 12, 120, 120));

  const VX = L + 40;                               // 880 centred in 960
  const VY = T + 212;
  parts.push(`<clipPath id="badgeview"><rect x="${VX}" y="${VY}" width="880" height="${VIEW}"/></clipPath>`);
  parts.push('<g clip-path="url(#badgeview)">');

  rows.forEach(([glyph, title, detail, progress], i) => {
    const top = VY + i * (CELL + GAP) - scroll;
    if (top > VY + VIEW || top + CELL < VY) return;   // outside the mask

    const earned = i < EARNED;
    // The detail well is 860 - 132 - 24 = 704, and TMP is set to NoWrap plus
    // Ellipsis, so anything longer is sliced rather than wrapped.
    const line = earned || !progress ? detail : `${detail}  (${progress[0]} / ${progress[1]})`;

    parts.push(slice(earned ? 'button_green' : 'button_cream', VX + 10, top, 860, CELL,
      earned ? SLICE.button_green : SLICE.button_cream, 2));
    parts.push(fit(earned ? glyph : 'btn_locked', VX + 34, top + 16, 88, 88));
    parts.push(text(clipText(title, 40, 704), VX + 142, top + 48, 40));
    parts.push(text(clipText(line, 32, 704), VX + 142, top + 98, 32));
  });

  parts.push('</g>');
  return parts;
}

// ---------------------------------------------------------------------------
// The profile picker - docs/UI.md section 6.11
//
//   node preview-ui.mjs picker 0.703                 child mode, eight gardeners
//   node preview-ui.mjs picker count=2 0.703         ...two (1 and 0 never show it)
//   node preview-ui.mjs picker picked=3 0.703        ...the 250 ms after a tap
//   node preview-ui.mjs picker corrupt=5 0.703       ...a save that will not load
//   node preview-ui.mjs picker step=teacher count=7  teacher mode, with the add tile
//   node preview-ui.mjs picker step=edit             the gardener card, keyboard up
//   node preview-ui.mjs picker step=remove           the remove confirmation
//
// Geometry is §6.11's. Tiles are 432 x 296 in two columns, 16 apart, because a
// 14-character name at Reading 40 needs ~269 units and a three-column tile's
// well is 240 - see "Why two columns" there.
// ---------------------------------------------------------------------------

// PROFILES.md §6's avatar list, in the order profiles are given them.
const AVATARS = ['reward_star', 'reward_heart', 'butterfly', 'icon_water_drop',
  'tool_watering_can', 'tool_basket', 'tool_seed_packet', 'tool_glove'];

// A roster with the two things a real class has: two Marias, and an ñ.
// "Maria Angelica" is the 14-character budget exactly.
const GARDENERS = ['Maria Angelica', 'Jose Miguel', 'Kim Britney', 'Maria Luz',
  'Christian A.', 'Jessica Mae', 'Paolo', 'Juan Niño'];

const TILE_W = 432;
const TILE_H = 296;
const GAP = 16;
const gridHeight = (slots) => {
  const rows = Math.ceil(slots / 2);
  return rows * TILE_H + (rows - 1) * GAP;
};

/**
 * One tile: button_cream at ppuM 2 (its outline would otherwise sit 30 up from
 * the bottom, through the name's descenders), a 192 avatar 24 from the top, and
 * the name at Reading 40 in a 48 band 224..272.
 */
function pickerTile(x, y, { glyph, name, picked = false, corrupt = false, add = false }) {
  const out = [];
  const k = picked ? 1.06 : 1;
  const cx = x + TILE_W / 2;
  const cy = y + TILE_H / 2;
  out.push(`<g transform="translate(${cx} ${cy}) scale(${k}) translate(${-cx} ${-cy})">`);
  out.push(slice(picked ? 'button_green' : 'button_cream', x, y, TILE_W, TILE_H,
    SLICE.button_cream, 2));
  out.push(fit(corrupt ? 'btn_locked' : glyph, x + 120, y + 24, 192, 192));
  out.push(midText(corrupt ? 'Ask your teacher' : name, cx, y + 248, 40, 'middle',
    corrupt || add ? MUTED : INK));
  if (picked) out.push(fit('mark_correct', x + TILE_W - 80, y + 16, 64, 64));
  out.push('</g>');
  return out.join('\n');
}

function pickerPanel() {
  const arg = (k, dflt) => {
    const a = process.argv.find((v) => v.startsWith(`${k}=`));
    return a ? a.slice(k.length + 1) : dflt;
  };
  const step = arg('step', 'child');
  const teacher = step !== 'child';
  const count = Math.max(0, Math.min(8, Number(arg('count', teacher ? '7' : '8'))));
  const picked = Number(arg('picked', '-1'));
  const corrupt = Number(arg('corrupt', '-1'));

  const parts = gardenScreen();
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Child mode: 340 + grid.  Teacher mode: 504 + grid, and one more slot for the
  // add tile whenever the tablet is not full.
  const slots = teacher && count < 8 ? count + 1 : count;
  const GRID = gridHeight(Math.max(slots, 1));
  const HC = (teacher ? 504 : 340) + GRID;
  const L = 60;
  const T = 960 - HC / 2;

  parts.push(slice('panel_cream', L, T, 960, HC, SLICE.panel_cream));
  parts.push(midText(teacher ? 'Gardeners' : 'Who is playing?', 540, T + 74, 56));
  parts.push(teacher
    ? midText('Tap a gardener to change it.', 540, T + 156, 32, 'middle', MUTED)
    : midText('Tap your picture.', 540, T + 160, 40));
  // The close disc exists only when the picker was opened from Settings. The
  // cold-start picker has none: there is nothing behind it to go back to.
  if (teacher || arg('from', '') === 'settings') {
    parts.push(fit('btn_close', L + 828, T + 12, 120, 120));
  }

  const GX = L + 40;
  const GY = T + 212;
  for (let i = 0; i < slots; i++) {
    const x = GX + (i % 2) * (TILE_W + GAP);
    const yy = GY + Math.floor(i / 2) * (TILE_H + GAP);
    if (i === count) {
      parts.push(pickerTile(x, yy, { glyph: 'hint_plant', name: 'New gardener', add: true }));
    } else {
      parts.push(pickerTile(x, yy, {
        glyph: AVATARS[i], name: GARDENERS[i], picked: i === picked, corrupt: i === corrupt,
      }));
    }
  }

  const FOOT = GY + GRID + 32;
  if (!teacher) {
    parts.push(midText('Not here? Ask your teacher.', 540, FOOT + 28, 40, 'middle', MUTED));
  } else {
    parts.push(midText(count >= 8 ? '8 of 8. This tablet is full.' : `${count} of 8 gardeners`,
      540, FOOT + 24, 32, 'middle', MUTED));
    parts.push(`<g transform="translate(260 ${FOOT + 80})">`);
    parts.push(stretch('button_green', 0, 0, 560, 140));
    parts.push(fit('btn_confirm', 44, 28, 84, 84));
    parts.push(text('Done', 354, 88, 48, 'middle'));
    parts.push('</g>');
  }

  if (step !== 'edit' && step !== 'remove') return parts;

  // --- The gardener card: top-anchored, so the name field stays above the
  // Android keyboard, which takes roughly the bottom 45% of a portrait screen.
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);
  const EH = 1128;
  const ET = 80;
  const EL = 110;
  parts.push(slice('panel_cream', EL, ET, 860, EH, SLICE.panel_cream));
  parts.push(midText('Change gardener', 540, ET + 80, 56));
  parts.push(fit('btn_close', EL + 728, ET + 12, 120, 120));

  // Name field, 780 x 120: button_cream at ppuM 2, typed text at Heading 48.
  parts.push(slice('button_cream', EL + 40, ET + 144, 780, 120, SLICE.button_cream, 2));
  parts.push(text('Maria Angelica', EL + 72, ET + 204 + 17, 48));
  parts.push(`<rect x="${EL + 72 + 14 * 48 * 0.48 + 6}" y="${ET + 176}" width="4" height="56" fill="${INK}"/>`);
  parts.push(text('1 to 14 letters. Two can share a name.', EL + 56, ET + 296 + 11, 32, 'start', MUTED));

  // Avatar grid: 4 x 2 cells of 180, 16 apart, 768 x 376. The glyph is 144 -
  // PROFILES.md §6's floor, and never smaller.
  const current = 0;
  AVATARS.forEach((a, i) => {
    const x = EL + 46 + (i % 4) * 196;
    const yy = ET + 344 + Math.floor(i / 4) * 196;
    const taken = i !== current && i < 7;
    parts.push(slice(i === current ? 'button_green' : 'button_cream', x, yy, 180, 180,
      SLICE.button_cream, 2));
    parts.push(`<g opacity="${taken ? 0.35 : 1}">${fit(a, x + 18, yy + 18, 144, 144)}</g>`);
    if (i === current) parts.push(fit('mark_correct', x + 124, yy - 4, 60, 60));
    if (taken) parts.push(fit('btn_locked', x + 124, yy - 4, 60, 60));
  });

  parts.push(`<g transform="translate(260 ${ET + 760})">`);
  parts.push(stretch('button_green', 0, 0, 560, 140));
  parts.push(fit('btn_confirm', 44, 28, 84, 84));
  parts.push(text('Save', 354, 88, 48, 'middle'));
  parts.push('</g>');

  parts.push(`<g transform="translate(260 ${ET + 956})">`);
  parts.push(stretch('button_orange', 0, 0, 560, 132));
  parts.push(fit('mark_wrong', 44, 24, 84, 84));
  parts.push(text('Remove', 354, 82, 40, 'middle'));
  parts.push('</g>');

  if (step !== 'remove') return parts;

  // --- §6.9's confirmation card, byte-for-byte, with remove's words.
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);
  const CH = 680;
  const CT = 960 - CH / 2;
  parts.push(slice('panel_cream', 110, CT, 860, CH, SLICE.panel_cream));
  parts.push(midText('Remove this gardener?', 540, CT + 80, 56));
  ['Maria Angelica', 'Their garden, points and badges', 'go away from this tablet.']
    .forEach((line, i) => parts.push(midText(line, 540, CT + 176 + i * 48, 40)));
  parts.push(`<g transform="translate(260 ${CT + 336})">`);
  parts.push(stretch('button_green', 0, 0, 560, 140));
  parts.push(fit('btn_back', 44, 28, 84, 84));
  parts.push(text('Keep gardener', 354, 88, 48, 'middle'));
  parts.push('</g>');
  parts.push(`<g transform="translate(260 ${CT + 508})">`);
  parts.push(stretch('button_orange', 0, 0, 560, 132));
  parts.push(fit('mark_wrong', 44, 24, 84, 84));
  parts.push(text('Remove', 354, 82, 40, 'middle'));
  parts.push('</g>');

  return parts;
}


// ---------------------------------------------------------------------------
// The Market panel - docs/UI.md section 6.10 (LGH-2)
//
//   node preview-ui.mjs shop step=menu            the entry point on the menu
//   node preview-ui.mjs shop tab=sell             selling, basket T1
//   node preview-ui.mjs shop tab=sell state=bonus ...with basket T2 owned
//   node preview-ui.mjs shop tab=sell state=empty the empty basket
//   node preview-ui.mjs shop tab=buy              buying, 45 coins
//   node preview-ui.mjs shop tab=buy state=poor   a fresh profile, 0 coins
//   node preview-ui.mjs shop tab=buy state=t2     glove + can T2 owned; T3 on offer
//   node preview-ui.mjs shop tab=buy state=owned  every tool at max tier
//   node preview-ui.mjs shop tab=buy step=confirm the purchase confirmation
//
// Drawn over the dimmed main menu with the Market row, because that is where
// it is opened from.
// ---------------------------------------------------------------------------

function shopPanel() {
  const arg = (k, dflt) => {
    const a = process.argv.find((v) => v.startsWith(`${k}=`));
    return a ? a.slice(k.length + 1) : dflt;
  };
  const step = arg('step', 'default');
  const tab = arg('tab', 'sell');
  const state = arg('state', 'default');

  const parts = mainMenu(true);
  if (step === 'menu') return parts;
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Card 960 x 1480, centred: left 60, top 220. The same height on both tabs,
  // so switching tabs never moves the title, the tabs or the close disc.
  const HC = 1480;
  const L = 60;
  const T = 960 - HC / 2;
  parts.push(slice('panel_cream', L, T, 960, HC, SLICE.panel_cream));
  parts.push(midText('Market', 540, T + 74, 56));
  parts.push(fit('btn_close', L + 828, T + 12, 120, 120));

  // Wallet chip, card-local 136..200: coin 64 + number at Heading 48, centred
  // as a pair. The HUD's counter is behind the backdrop, so the card has its own.
  const coins = tab === 'buy'
    ? (state === 'poor' ? 0 : state === 'owned' ? 1240 : state === 't2' ? 64 : 45)
    : (state === 'empty' ? 45 : 26);
  const label = coins.toLocaleString('en-US');
  const numW = label.length * 27;
  const groupW = 64 + 8 + numW;
  parts.push(fit('reward_coin', 540 - groupW / 2, T + 136, 64, 64));
  parts.push(midText(label, 540 - groupW / 2 + 72, T + 168, 48, 'start'));

  // Tabs, card-local 224..356: two 432 x 132, 16 apart. Sell first, because
  // selling is what pays for buying. Selected = button_green + tick + Heading.
  [['sell', 'Sell', 'reward_coin', 100], ['buy', 'Buy', 'tool_watering_can', 548]]
    .forEach(([id, word, glyph, x]) => {
      const on = id === tab;
      parts.push(slice(on ? 'button_green' : 'button_cream', x, T + 224, 432, 132,
        on ? SLICE.button_green : SLICE.button_cream));
      parts.push(fit(glyph, x + 30, T + 248, 84, 84));
      parts.push(midText(word, x + 246, T + 290, 48));
      if (on) parts.push(fit('mark_correct', x + 356, T + 258, 64, 64));
    });

  // Rows: 860 x 212, 16 apart, from card-local 380. Three lines at Reading 40
  // centred at 58 / 106 / 154 inside the row, a 120 icon centred at x 84, and
  // a 200 x 140 pill at x 636..836.
  const rowTop = (i) => T + 380 + i * 228;
  const X0 = L + 50;

  const pill = (x0, y0, afford, word) => {
    parts.push(slice(afford ? 'button_orange' : 'button_cream', x0 + 636, y0 + 36, 200, 140,
      afford ? SLICE.button_orange : SLICE.button_cream));
    parts.push(fit('reward_coin', x0 + 652, y0 + 74, 64, 64));
    parts.push(midText(word, x0 + 774, y0 + 106, 48));
  };

  if (tab === 'sell') {
    const bonus = state === 'bonus';
    const counts = state === 'empty' ? [0, 0, 0, 0] : [12, 0, 3, 1];
    const CROPS = [
      ['pechay_3_ripe', 'Pechay', 1, false],
      ['okra_3_ripe', 'Okra', 15, true],
      ['tomato_3_ripe', 'Tomato', 20, true],
      ['eggplant_3_ripe', 'Eggplant', 30, true],
    ];
    let total = 0;
    CROPS.forEach(([sprite, name, price, long], i) => {
      const y0 = rowTop(i);
      const n = counts[i];
      total += n * (price + (bonus && long ? 5 : 0));
      parts.push(slice('button_cream', X0, y0, 860, 212, SLICE.button_cream, 2));
      parts.push(fit(sprite, X0 + 16, y0 + 26, 160, 160));
      parts.push(midText(name, X0 + 196, y0 + 58, 40, 'start'));
      parts.push(midText(price === 1 ? '1 coin each' : `${price} coins each`, X0 + 196, y0 + 106, 40, 'start'));
      if (bonus && long) {
        parts.push(fit('tool_basket', X0 + 468, y0 + 82, 48, 48));
        parts.push(midText('+5', X0 + 524, y0 + 106, 40, 'start'));
      }
      parts.push(midText(n > 0 ? `You have ${n}.` : 'You have none yet.', X0 + 196, y0 + 154, 40, 'start', MUTED));
      pill(X0, y0, n > 0, 'Sell');
    });

    if (total > 0) {
      parts.push(`<g transform="translate(260 ${T + 1308})">`);
      parts.push(slice('button_orange', 0, 0, 560, 132, SLICE.button_orange));
      parts.push(fit('reward_coin', 34, 34, 64, 64));
      parts.push(text(`Sell all for ${total}`, 318, 80, 40, 'middle'));
      parts.push('</g>');
    } else {
      parts.push(midText('Your basket is empty.', 540, T + 1350, 40));
      parts.push(midText('Pick ripe food in your garden.', 540, T + 1398, 40));
    }
    return parts;
  }

  // --- Buy ------------------------------------------------------------------
  // One row per tool, offering its next tier. Fixed order: glove, can, basket.
  // state=t2: glove and can T2 bought, so the can row offers T3 at 100 with
  // one pip filled - the only way T3 is ever shown, which is why the shop can
  // never draw BuyOutcome.RequiresMissing.
  const owned = state === 'owned';
  const t2 = state === 't2';
  const TOOLS = [
    // sprite, title, effect, price, pip slots, filled pips, max tier owned
    ['tool_glove', 'Glove', 'Pulls 2 weeds.', 10, 1, owned || t2 ? 1 : 0, owned || t2],
    ['tool_watering_can', 'Watering can', owned || t2 ? 'Waters all plants.' : 'Waters 2 plants.',
      t2 ? 100 : 30, 2, owned ? 2 : t2 ? 1 : 0, owned],
    ['tool_basket', 'Basket', null, 60, 1, owned ? 1 : 0, owned],
  ];
  TOOLS.forEach(([sprite, title, effect, price, slots, filled, isMax], i) => {
    const y0 = rowTop(i);
    parts.push(slice('button_cream', X0, y0, 860, 212, SLICE.button_cream, 2));
    parts.push(fit(sprite, X0 + 16, y0 + 26, 160, 160));
    // Pips: icon / 3 = 52, overhanging the 160 icon's bottom-right by 8, 4
    // apart - TOOLS.md §6.1's rule at this row's icon size. Last slot centred
    // at row x 158, the one before at 102; bottom edge at row y 194.
    // tier_pip_on / tier_pip_off are pack sprites since LGH-12.
    for (let s = 0; s < slots; s++) {
      const cx = 158 - (slots - 1 - s) * 56;
      parts.push(fit(s < filled ? 'tier_pip_on' : 'tier_pip_off', X0 + cx - 26, y0 + 142, 52, 52));
    }
    parts.push(midText(title, X0 + 196, y0 + 58, 40, 'start'));
    if (effect) {
      parts.push(midText(effect, X0 + 196, y0 + 106, 40, 'start'));
    } else {
      // Three 48-unit crop icons were drawn here first and were mush at 0.703.
      parts.push(midText('+5 for slow crops.', X0 + 196, y0 + 106, 40, 'start'));
    }
    let status;
    if (isMax) {
      status = 'It is yours!';
      parts.push(fit('mark_correct', X0 + 688, y0 + 58, 96, 96));
    } else {
      const afford = coins >= price;
      status = afford ? 'You have enough.' : `You need ${price - coins} more.`;
      pill(X0, y0, afford, String(price));
    }
    parts.push(midText(status, X0 + 196, y0 + 154, 40, 'start', MUTED));
  });

  // Below the three rows, centred in the band 1064..1440 that the Sell tab's
  // fourth row and footer occupy: the one sentence of the tool law a child needs.
  parts.push(midText('Tools make your work faster.', 540, T + 1232, 40, 'middle', MUTED));
  parts.push(midText('Plants still grow at their own speed.', 540, T + 1280, 40, 'middle', MUTED));

  if (step !== 'confirm') return parts;

  // --- The purchase confirmation: §6.9's ConfirmPanel, same rects ----------
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);
  const CH = 680;
  const CT = 960 - CH / 2;
  parts.push(slice('panel_cream', 110, CT, 860, CH, SLICE.panel_cream));
  parts.push(midText('Buy the watering can?', 540, CT + 80, 56));
  ['It waters 2 plants.', 'It costs 30 coins.', 'You will have 15 left.']
    .forEach((line, i) => parts.push(midText(line, 540, CT + 176 + i * 48, 40)));

  parts.push(`<g transform="translate(260 ${CT + 336})">`);
  parts.push(slice('button_green', 0, 0, 560, 140, SLICE.button_green));
  parts.push(fit('btn_back', 44, 28, 84, 84));
  parts.push(text('Keep my coins', 338, 88, 48, 'middle'));
  parts.push('</g>');

  parts.push(`<g transform="translate(260 ${CT + 508})">`);
  parts.push(slice('button_orange', 0, 0, 560, 132, SLICE.button_orange));
  parts.push(fit('tool_watering_can', 44, 24, 84, 84));
  parts.push(text('Buy for 30', 338, 82, 40, 'middle'));
  parts.push('</g>');

  return parts;
}

// ---------------------------------------------------------------------------
// Gardener level - docs/LEVELS.md section 6 (LGH-4, LGH-11), art from LGH-12
//
//   node preview-ui.mjs level xp=0        the Progress panel's level row, fresh
//   node preview-ui.mjs level xp=58       ...mid level (Level 3, 23/40)
//   node preview-ui.mjs level xp=1250     ...past the top level
//   node preview-ui.mjs level-toast n=4   the level-up toast over the garden
//   node preview-ui.mjs level-toast n=10  ...the longest title
//
// The curve and titles are LevelCurve's (Scripts/Core/Levels.cs), copied so
// the preview needs no build; LEVELS.md section 7.1 holds the same numbers.
// ---------------------------------------------------------------------------

const XP_TO_REACH = [0, 3, 35, 75, 130, 210, 340, 520, 800, 1200];
const LEVEL_TITLES = ['New Gardener', 'Seed Planter', 'Water Helper', 'Weed Puller', 'Sprout Helper',
  'Plant Keeper', 'Green Grower', 'Crop Farmer', 'Harvest Hero', 'Garden Master'];
const levelFor = (xp) => XP_TO_REACH.filter((t) => Math.max(0, xp) >= t).length;

const argValue = (k, dflt) => {
  const a = process.argv.find((v) => v.startsWith(`${k}=`));
  return a ? a.slice(k.length + 1) : dflt;
};

/** The level number TMP draws on level_badge: centre (0, -11) of a 120 icon. */
function levelBadge(x, iconTop, n) {
  return [
    fit('level_badge', x, iconTop, 120, 120),
    midText(String(n), x + 60, iconTop + 60 + 11, 48),
  ].join('\n');
}

function levelRow() {
  const xp = Number(argValue('xp', '0'));
  const n = levelFor(xp);
  const top = n === XP_TO_REACH.length;
  const progress = top ? 1 : (xp - XP_TO_REACH[n - 1]) / (XP_TO_REACH[n] - XP_TO_REACH[n - 1]);

  const parts = gardenScreen();
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Card 960 x 1540, centred: left 60, top 190. Layout A, section 6.1.
  const L = 60;
  const T = 960 - 1540 / 2;
  parts.push(slice('panel_cream', L, T, 960, 1540, SLICE.panel_cream));
  parts.push(midText('My Work', 540, T + 74, 56));
  // ProgressScreen's summary; the job counts are illustrative, not derived.
  const jobs = xp === 0 ? 0 : xp < 1200 ? 34 : 612;
  parts.push(midText(jobs === 0 ? 'Your garden is waiting for you!' : `You have done ${jobs} garden jobs`,
    540, T + 156, 32, 'middle', MUTED));
  parts.push(fit('btn_close', L + 828, T + 12, 120, 120));

  // LevelRow: 860 x 132 at card-local 228; its vertical middle is row y 66.
  const RX = L + 50;
  const RY = T + 228;
  parts.push(slice('button_cream', RX, RY, 860, 132, SLICE.button_cream, 2));
  parts.push(levelBadge(RX + 16, RY + 6, n));
  parts.push(midText(`Level ${n}: ${LEVEL_TITLES[n - 1]}`, RX + 152, RY + 34, 40, 'start'));

  // LevelMeter 192 x 48 at (152, -30): meter_frame, then the Filled child.
  const id = 'levelFill';
  parts.push(stretch('meter_frame', RX + 152, RY + 72, 192, 48));
  parts.push(`<clipPath id="${id}"><rect x="${RX + 152}" y="${RY + 72}" width="${192 * progress}" height="48"/></clipPath>`);
  parts.push(`<g clip-path="url(#${id})">${stretch('meter_fill_level', RX + 152, RY + 72, 192, 48)}</g>`);
  parts.push(midText(top ? 'Top level!' : `${XP_TO_REACH[n] - xp} more to Level ${n + 1}`,
    RX + 360, RY + 96, 32, 'start'));

  // Context only, so the row is judged against its neighbours: the stat grid's
  // six empty cells, moved down to card-local 380 by this layout.
  for (let i = 0; i < 6; i++) {
    const cx = L + 40 + (i % 3) * 300;
    const cy = T + 380 + Math.floor(i / 3) * 152;
    parts.push(slice('button_cream', cx, cy, 280, 132, SLICE.button_cream, 2));
  }
  return parts;
}

function levelToast() {
  const n = Math.min(10, Math.max(1, Number(argValue('n', '4'))));
  const parts = gardenScreen();

  // AchievementToast at its shown position: banner 880 x 200, top edge 170
  // below the canvas top (shownY -170, pivot y 1), centred, so left 100.
  const BX = 100;
  const BY = 170;
  parts.push(slice('panel_cream', BX, BY, 880, 200, SLICE.panel_cream));
  parts.push(levelBadge(BX + 44, BY + 40, n));
  // Title and description wells: 652 wide, left 196, centres at 70 and 128.
  parts.push(midText(`Level ${n}!`, BX + 196, BY + 70, 48, 'start'));
  parts.push(midText(`You are a ${LEVEL_TITLES[n - 1]} now.`, BX + 196, BY + 128, 32, 'start', MUTED));
  return parts;
}

// ---------------------------------------------------------------------------

const args = process.argv.slice(2);
const grey = args.includes('grey');
const SCREENS = {
  menu: [mainMenu, 'menu-tip-preview.png'],
  credits: [creditsPanel, 'credits-preview.png'],
  loading: [() => loadingScene(null), 'loading-preview.png'],
  wall: [() => loadingScene('girl', true), 'loading-wallpaper-preview.png'],
  // The beta build's loading screen. A separate output file on purpose: §6.2
  // embeds loading-preview.png and Kai built the scene against it, so the two
  // PNGs side by side are the flip-to-compare, for free.
  beta: [() => loadingScene('girl'), 'loading-beta-preview.png'],
  'beta-boy': [() => loadingScene('boy'), 'loading-beta-boy-preview.png'],
  // Named after the step, so the five states of one panel are five files that
  // can be flipped between rather than one that keeps being overwritten.
  quiz: [quizCard,
    `quiz-${(args.find((a) => a.startsWith('step=')) ?? 'step=lesson').slice(5)}-preview.png`],
  // One file per state, named after the step and any state flag, so the child
  // grid, a two-gardener tablet and the teacher's view sit side by side.
  picker: [pickerPanel, `picker-${(args.find((a) => a.startsWith('step=')) ?? 'step=child').slice(5)}${
    ['count', 'picked', 'corrupt', 'from'].map((k) => args.find((a) => a.startsWith(`${k}=`)))
      .filter(Boolean).map((a) => `-${a.replace('=', '')}`).join('')}-preview.png`],
  // One file per scroll position: at rest and dragged to the bottom, which
  // is the pair that shows the half-cut row doing its job.
  badges: [badgesPanel, `badges-scroll${argValue('scroll', '0')}${
    args.includes('grey') ? '-grey' : ''}-preview.png`],
  settings: [settingsPanel,
    `settings-${(args.find((a) => a.startsWith('step=')) ?? 'step=default').slice(5)}-preview.png`],
  // Named after tab, state and step, so every state of the Market panel is its
  // own file - UI.md §6.10 embeds them side by side.
  shop: [shopPanel, (() => {
    const v = (k, d) => (args.find((a) => a.startsWith(`${k}=`)) ?? `${k}=${d}`).slice(k.length + 1);
    if (v('step', 'default') === 'menu') return 'shop-menu-preview.png';
    const stepPart = v('step', 'default') === 'confirm' ? '-confirm' : '';
    const statePart = v('state', 'default') === 'default' ? '' : `-${v('state', 'default')}`;
    return `shop-${v('tab', 'sell')}${statePart}${stepPart}-preview.png`;
  })()],
  // One file per state, and a -grey suffix, because LEVELS.md section 8.1's
  // finding is a greyscale one: the colour and grey files are the comparison.
  level: [levelRow,
    `level-row-xp${(args.find((a) => a.startsWith('xp=')) ?? 'xp=0').slice(3)}${args.includes('grey') ? '-grey' : ''}-preview.png`],
  'level-toast': [levelToast,
    `level-toast-${(args.find((a) => a.startsWith('n=')) ?? 'n=4').slice(2)}${args.includes('grey') ? '-grey' : ''}-preview.png`],
  // Named after the mark, so `mark=app_mark` does not overwrite the publisher
  // logo's preview - the two files side by side are the sequence check.
  splash: [splashScreen,
    `splash-${((args.find((a) => a.startsWith('mark=')) ?? 'mark=studio_mark').slice(5)).replace(/_/g, '-')}-preview.png`],
};
const which = args.find((a) => a in SCREENS) ?? 'ui';
const scaleArg = args.find((a) => !(a in SCREENS) && a !== 'grey'
  && !a.includes('=') && !Number.isNaN(Number(a)));
const scale = Number(scaleArg ?? 1) || 1;

const [draw, file] = SCREENS[which] ?? [gardenScreen, 'ui-preview.png'];
const parts = draw();
const OUT = join(OUT_DIR, file);

let svg = doc(W, H, parts.join('\n'));
if (grey) svg = svg.replace('<svg ', '<svg style="filter:grayscale(1)" ');

mkdirSync(dirname(OUT), { recursive: true });
writeFileSync(OUT, new Resvg(svg, {
  fitTo: { mode: 'width', value: Math.round(W * scale) },
  font: { loadSystemFonts: true },
}).render().asPng());

console.log(`${which} preview at ${scale}x${grey ? ' (greyscale)' : ''} -> ${OUT}`);
