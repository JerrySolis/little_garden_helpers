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
 *
 * Arguments are order-free: a number is the scale, "grey" is greyscale, and
 * "menu", "credits", "loading", "beta", "beta-boy" or "splash" picks a screen
 * other than the garden.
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

function mainMenu() {
  const parts = gardenScreen();

  // The shared panel backdrop: white at (0.10, 0.16, 0.12, 0.55).
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Card 960 x 1244, centred on the canvas: left 60, top 338. It was 832
  // before the tip board and the makers button; every child is top-anchored,
  // so nothing above the tip board moved.
  const L = 60;
  const T = 338;
  parts.push(stretch('panel_cream', L, T, 960, 1244));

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

  // The one secondary row: the route to the Developers panel. Cream, so it
  // does not compete with the hero, and 560 x 132 - the size ladder's
  // secondary wide button, unused since the badges row split.
  parts.push(`<g transform="translate(260 ${T + 1072})">`);
  parts.push(stretch('button_cream', 0, 0, 560, 132));
  parts.push(fit('reward_heart', 44, 34, 64, 64));
  parts.push(text('Who made this?', 324, 80, 40, 'middle'));
  parts.push(`</g>`);

  return parts;
}

// ---------------------------------------------------------------------------
// The Developers panel - docs/UI.md section 6, DevelopersPanel
//
// Drawn over the dimmed garden like every other panel, because that is what a
// child sees: the main menu is hidden underneath it.
// ---------------------------------------------------------------------------

const MAKERS = [
  ['Jerry Solis', 'Programmer', 'tool_trowel'],
  ['[Team member]', 'Artist', 'tool_watering_can'],
  ['[Team member]', 'Designer', 'tool_basket'],
  ['[Adviser]', 'Teacher', 'icon_book'],
];

function creditsPanel() {
  const parts = gardenScreen();
  parts.push(`<rect width="${W}" height="${H}" fill="rgb(26,41,31)" fill-opacity="0.55"/>`);

  // Card 960 x 1078, centred: left 60, top 421.
  const L = 60;
  const T = 421;
  parts.push(stretch('panel_cream', L, T, 960, 1078));

  parts.push(text('Who made this?', 540, T + 94, 56, 'middle'));
  parts.push(text('Our team', 540, T + 167, 32, 'middle', 'rgb(97,89,75)'));
  parts.push(fit('btn_close', L + 828, T + 12, 120, 120));

  // Four 860 x 120 rows, 10 apart, starting 212 down. That is exactly the
  // badge row - same cell, same spacing, same 88 glyph - so this panel is
  // AchievementsScreen.BuildCell with different strings in it.
  MAKERS.forEach(([name, role, glyph], i) => {
    const top = T + 212 + i * 130;
    parts.push(stretch('button_cream', L + 50, top, 860, 120));
    parts.push(fit(glyph, L + 74, top + 16, 88, 88));
    parts.push(text(name, L + 182, top + 48, 40));
    parts.push(text(role, L + 182, top + 98, 32, 'start', 'rgb(97,89,75)'));
  });

  parts.push(text('Made for our school project.', 540, T + 792, 32, 'middle', 'rgb(97,89,75)'));
  parts.push(text('Thank you for playing!', 540, T + 840, 32, 'middle', 'rgb(97,89,75)'));

  parts.push(`<g transform="translate(260 ${T + 898})">`);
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
