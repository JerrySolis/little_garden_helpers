/**
 * Action hints, gardening tools, and reward icons.
 *
 * The four hint icons are the ones GardenPlotView indexes by PlotAction, so
 * their order matters more than their names: StillGrowing (no icon), Planted,
 * Watered, Weeded, Harvested. Each sits on a cream disc, because a bare glyph
 * on brown soil is not legible at arm's length on a tablet.
 */

import { C } from '../lib/palette.mjs';
import { at, circle, drop, ellipse, leaf, line, path, poly, rect, stack, star, OUTLINE } from '../lib/svg.mjs';
import { weed } from './plots.mjs';

const S = 512;
const M = S / 2;

/** The cream disc every hint glyph is stamped on. */
const badge = (body, tint = C.cream) => stack(
  circle(M, M, 224, { fill: tint, sw: OUTLINE * 1.4 }),
  circle(M, M, 224, { fill: 'none', stroke: C.white, sw: OUTLINE * 0.9, opacity: 0.5 }),
  body,
);

const arrowUp = (x, y, h, colour) => stack(
  line(x, y, x, y - h, { stroke: colour, sw: OUTLINE * 2.2 }),
  poly([[x - 34, y - h + 10], [x + 34, y - h + 10], [x, y - h - 34]], { fill: colour }),
);

// ---------------------------------------------------------------------------
// Glyphs, drawn centred on (0,0) so they can be reused outside the hint discs
// ---------------------------------------------------------------------------

const waterDropGlyph = stack(
  at(0, 14, 0, 1, drop(88, { fill: C.water })),
  ellipse(-30, 6, 18, 26, { fill: C.waterLight, stroke: null, opacity: 0.8 }),
  ellipse(22, 48, 30, 26, { fill: C.waterDark, stroke: null, opacity: 0.35 }),
);

const seedPacketGlyph = stack(
  rect(-92, -104, 184, 216, 20, { fill: C.cream }),
  path('M-92 -104 L0 -40 L92 -104 Z', { fill: C.creamDark }),
  at(0, 34, 0, 1, stack(
    line(0, 46, 0, -6, { stroke: C.stem, sw: OUTLINE * 1.5 }),
    at(-2, 4, -34, 1, leaf(56, 24, { fill: C.leaf })),
    at(2, 14, 212, 1, leaf(50, 22, { fill: C.leafDark })),
  )),
  ellipse(-58, 96, 22, 16, { fill: C.seed }),
  ellipse(52, 108, 20, 15, { fill: C.seed }),
);

const basketGlyph = stack(
  // Produce first, so the basket rim overlaps it and the fruit sits inside.
  circle(-48, -34, 46, { fill: C.tomato }),
  circle(46, -40, 42, { fill: C.tomato }),
  at(4, -70, 16, 1, ellipse(0, 0, 28, 40, { fill: C.eggplant })),
  path('M-136 -6 L-108 108 Q-104 130 -80 130 L80 130 Q104 130 108 108 L136 -6 Z', { fill: C.wood }),
  line(-72, 4, -52, 122, { stroke: C.woodDark, sw: OUTLINE * 0.8, opacity: 0.7 }),
  line(-24, 4, -17, 122, { stroke: C.woodDark, sw: OUTLINE * 0.8, opacity: 0.7 }),
  line(24, 4, 17, 122, { stroke: C.woodDark, sw: OUTLINE * 0.8, opacity: 0.7 }),
  line(72, 4, 52, 122, { stroke: C.woodDark, sw: OUTLINE * 0.8, opacity: 0.7 }),
  rect(-150, -30, 300, 46, 23, { fill: C.woodDark }),
  rect(-134, -22, 120, 16, 8, { fill: '#E0BC8C', stroke: null, opacity: 0.6 }),
);

/**
 * The can is built back-to-front - handle, then spout, then the body last -
 * so the body's outline closes over both joins. Drawing the body first left
 * the handle floating clear of it, which is what the first pass looked like.
 */
const wateringCanGlyph = stack(
  // Carry handle, arcing over the top of the body.
  path('M-56 -54 Q-56 -158 4 -158 Q64 -158 64 -54',
    { fill: 'none', stroke: C.metalDark, sw: OUTLINE * 3.6 }),
  path('M-56 -54 Q-56 -158 4 -158 Q64 -158 64 -54',
    { fill: 'none', stroke: C.metal, sw: OUTLINE * 1.8 }),

  // Spout: it has to *rise* away from the body. Angled down, the same shape
  // read as a ladle rather than a watering can.
  // It also has to reach well clear of the body: at its first length the body
  // was drawn over it and all that showed was a nub.
  path('M-86 116 L-252 -26 L-204 -82 L-48 50 Z', { fill: C.metal }),
  at(-238, -58, 42, 1, stack(
    rect(-46, -34, 92, 68, 20, { fill: C.metalDark }),
    rect(-32, -22, 28, 38, 14, { fill: C.white, stroke: null, opacity: 0.45 }),
  )),

  // Body.
  path('M-96 -66 L112 -66 L92 128 Q90 150 68 150 L-72 150 Q-94 150 -96 128 Z', { fill: C.metal }),
  rect(-108, -92, 232, 42, 20, { fill: C.metalDark }),
  path('M-70 -40 L-56 122', { fill: 'none', stroke: C.white, sw: OUTLINE * 2, opacity: 0.5 }),
  path('M76 -40 L62 122', { fill: 'none', stroke: C.metalDark, sw: OUTLINE * 1.4, opacity: 0.55 }),

  // Water, so the icon says "watering" and not just "can".
  at(-252, 26, 0, 0.5, drop(58, { fill: C.water })),
  at(-196, 76, 0, 0.36, drop(58, { fill: C.water })),
);

/**
 * A trowel, tilted so it does not read as a hand mirror - which is exactly
 * what a symmetrical blade on a straight handle did read as. The blade comes
 * to a point at the bottom, and the handle sits at an angle to it.
 */
const trowelGlyph = at(0, 0, 24, 1, stack(
  // Blade: wide at the collar, tapering to a digging point.
  path('M-78 -108 Q-96 10 0 128 Q96 10 78 -108 Z', { fill: C.metal }),
  path('M-52 -84 Q-66 4 -6 92', { fill: 'none', stroke: C.white, sw: OUTLINE * 1.2, opacity: 0.55 }),
  path('M0 -96 L0 74', { fill: 'none', stroke: C.metalDark, sw: OUTLINE * 1.1, opacity: 0.5 }),

  // Collar and handle, above the blade.
  rect(-40, -156, 80, 56, 16, { fill: C.metalDark }),
  rect(-46, -278, 92, 132, 34, { fill: C.wood }),
  rect(-32, -258, 30, 92, 15, { fill: '#E0BC8C', stroke: null, opacity: 0.6 }),
));

const gloveGlyph = stack(
  path('M-96 130 L-96 -20 Q-96 -56 -62 -56 Q-28 -56 -28 -20 L-28 -44 Q-28 -104 6 -104 Q40 -104 40 -44 L40 -30 Q40 -84 74 -84 Q108 -84 108 -30 L108 34 Q108 130 40 130 Z', { fill: C.action }),
  rect(-104, 122, 220, 62, 26, { fill: C.actionDark }),
  // Without these the fingers merge into one mitten shape.
  path('M-28 -30 L-28 66', { fill: 'none', stroke: C.actionDark, sw: OUTLINE * 0.9, opacity: 0.7 }),
  path('M40 -22 L40 66', { fill: 'none', stroke: C.actionDark, sw: OUTLINE * 0.9, opacity: 0.7 }),
  path('M-96 40 Q-62 62 -28 46', { fill: 'none', stroke: C.actionDark, sw: OUTLINE * 0.9, opacity: 0.7 }),
);

const coinGlyph = stack(
  circle(0, 0, 150, { fill: C.goldDark }),
  circle(0, -10, 132, { fill: C.gold }),
  circle(-44, -54, 34, { fill: C.goldLight, stroke: null, opacity: 0.75 }),
  at(0, -10, 0, 1, stack(
    line(0, 62, 0, -4, { stroke: C.stemDark, sw: OUTLINE * 1.4 }),
    at(-2, 6, -36, 1, leaf(60, 26, { fill: C.stem })),
    at(2, 18, 214, 1, leaf(54, 24, { fill: C.stemDark })),
    circle(0, -30, 20, { fill: C.leafLight }),
  )),
);

const starGlyph = stack(
  at(0, 6, 0, 1, star(150, { fill: C.goldDark })),
  at(0, -6, 0, 0.92, star(150, { fill: C.gold })),
  at(0, -6, 0, 0.92, star(150, { fill: 'none', stroke: C.goldLight, sw: OUTLINE * 0.8, opacity: 0.6 })),
);

const badgeGlyph = stack(
  poly([[-70, 60], [-70, 210], [0, 164], [70, 210], [70, 60]], { fill: C.ribbon }),
  poly([[-70, 60], [-70, 150], [0, 118], [70, 150], [70, 60]], { fill: C.ribbonDark, stroke: null, opacity: 0.45 }),
  circle(0, -30, 132, { fill: C.goldDark }),
  circle(0, -38, 112, { fill: C.gold }),
  at(0, -38, 0, 0.52, star(150, { fill: C.white, sw: OUTLINE * 1.6 })),
);

const heartGlyph = path(
  'M0 132 C-150 34 -142 -84 -70 -110 C-24 -128 0 -84 0 -60 C0 -84 24 -128 70 -110 C142 -84 150 34 0 132 Z',
  { fill: C.wrong });

const sunGlyph = stack(
  at(0, 0, 0, 1, poly([[-22, -122], [22, -122], [0, -184]], { fill: C.sunDark })),
  at(0, 0, 45, 1, poly([[-22, -122], [22, -122], [0, -184]], { fill: C.sunDark })),
  at(0, 0, 90, 1, poly([[-22, -122], [22, -122], [0, -184]], { fill: C.sunDark })),
  at(0, 0, 135, 1, poly([[-22, -122], [22, -122], [0, -184]], { fill: C.sunDark })),
  at(0, 0, 180, 1, poly([[-22, -122], [22, -122], [0, -184]], { fill: C.sunDark })),
  at(0, 0, 225, 1, poly([[-22, -122], [22, -122], [0, -184]], { fill: C.sunDark })),
  at(0, 0, 270, 1, poly([[-22, -122], [22, -122], [0, -184]], { fill: C.sunDark })),
  at(0, 0, 315, 1, poly([[-22, -122], [22, -122], [0, -184]], { fill: C.sunDark })),
  circle(0, 0, 122, { fill: C.sun }),
  circle(-38, -40, 30, { fill: '#FFF0A8', stroke: null, opacity: 0.8 }),
);

// The hint has to show the same plant the plot does, or a child learns that
// the icon and the weed on the bed are two different things. So it reuses the
// plot's rosette outright rather than drawing a second, tidier weed.
const weedGlyph = weed(0);

/**
 * The sowing hint, drawn as one bold seed with a shoot out of it.
 *
 * The seed packet used here first is a better *picture* of sowing, but the hint
 * renders at 84 px on the plot and at that size the packet was a blank envelope
 * with an invisible sprout inside it. Two big shapes survive the shrink; six
 * small ones do not. The packet is still in the pack as tool_seed_packet, where
 * it is shown large.
 */
const sowGlyph = stack(
  at(0, 96, -12, 1, stack(
    ellipse(0, 0, 78, 58, { fill: C.seed, sw: OUTLINE * 1.3 }),
    ellipse(-26, -18, 26, 17, { fill: C.seedLight, stroke: null, opacity: 0.8 }),
    ellipse(18, 18, 38, 25, { fill: C.seedDark, stroke: null, opacity: 0.4 }),
  )),
  line(0, 54, 8, -60, { stroke: C.stem, sw: OUTLINE * 3.2 }),
  at(4, -50, -32, 1, leaf(118, 52, { fill: C.leaf, sw: OUTLINE * 1.3 })),
  at(10, -22, 214, 1, leaf(104, 46, { fill: C.leafDark, sw: OUTLINE * 1.3 })),
);

/**
 * The disc every tier pip sits on. Pips are shown at about a third of the tool
 * icon beside them (52 units next to a 160 icon in the Market row), so they
 * carry 2.4x OUTLINE to land at the same on-screen line weight as that icon;
 * at 1x the ring would draw under 1 px and vanish. The hint discs set the
 * precedent at 1.4x.
 *
 * The disc is what keeps an empty pip visible: a bare creamDark star on a
 * cream row nearly disappeared (TOOLS.md §6.2, rejected variant B).
 */
const pipDisc = circle(M, M, 230, { fill: C.cream, sw: OUTLINE * 2.4 });

// ---------------------------------------------------------------------------

export function iconSprites() {
  return [
    // --- hints, in PlotAction order -------------------------------------
    {
      name: 'hint_plant', group: 'Hints', note: 'PlotAction.Planted - tap to sow', w: S, h: S, out: 256,
      body: badge(at(M, M - 24, 0, 1.05, sowGlyph)),
    },
    {
      name: 'hint_water', group: 'Hints', note: 'PlotAction.Watered - tap to water', w: S, h: S, out: 256,
      body: badge(at(M, M - 6, 0, 1, waterDropGlyph)),
    },
    {
      name: 'hint_weed', group: 'Hints', note: 'PlotAction.Weeded - tap to pull a weed', w: S, h: S, out: 256,
      // No pull-arrow: at 84 px on the plot the arrow and the rosette were two
      // small shapes competing, and the result read as neither. The rosette
      // alone, filling the disc, is what survives the shrink.
      body: badge(at(M, M + 84, 0, 1.55, weedGlyph)),
    },
    {
      name: 'hint_harvest', group: 'Hints', note: 'PlotAction.Harvested - tap to pick', w: S, h: S, out: 256,
      body: badge(at(M, M - 4, 0, 0.88, basketGlyph)),
    },

    // --- tools ----------------------------------------------------------
    { name: 'tool_watering_can', group: 'Tools', note: 'Watering can', w: S, h: S, out: 256,
      body: at(M + 66, M + 26, 0, 0.82, wateringCanGlyph) },
    { name: 'tool_trowel', group: 'Tools', note: 'Hand trowel', w: S, h: S, out: 256,
      body: at(M + 14, M - 20, 0, 0.92, trowelGlyph) },
    { name: 'tool_glove', group: 'Tools', note: 'Gardening glove - weeding', w: S, h: S, out: 256,
      body: at(M, M - 10, 0, 0.94, gloveGlyph) },
    { name: 'tool_basket', group: 'Tools', note: 'Harvest basket', w: S, h: S, out: 256,
      body: at(M, M, 0, 1.1, basketGlyph) },
    { name: 'tool_seed_packet', group: 'Tools', note: 'Seed packet', w: S, h: S, out: 256,
      body: at(M, M, 0, 1.1, seedPacketGlyph) },

    // --- tool tier pips (LGH-12; docs/TOOLS.md §6, placed by UI.md §6.10) ---
    // Composited in uGUI beside the tool icon, one per tier above T1, so a
    // future tier is a layout change and not new art. Filled vs empty is
    // carried by the INK-outlined star being present or absent, not by gold vs
    // cream (1.46:1), so the pair survives greyscale.
    { name: 'tier_pip_on', group: 'Tools', note: 'Tool tier bought - filled star pip', w: S, h: S, out: 128,
      body: stack(pipDisc, at(M, M + 14, 0, 1, star(196, { fill: C.gold, sw: OUTLINE * 2.4 }))) },
    { name: 'tier_pip_off', group: 'Tools', note: 'Tool tier not bought yet - empty pip', w: S, h: S, out: 128,
      body: stack(pipDisc, at(M, M + 14, 0, 1, star(196, { fill: C.creamDark, stroke: null }))) },

    // --- rewards --------------------------------------------------------
    { name: 'reward_coin', group: 'Rewards', note: 'Coin - the currency', w: S, h: S, out: 256,
      body: at(M, M, 0, 0.94, coinGlyph) },
    { name: 'reward_star', group: 'Rewards', note: 'Star - points', w: S, h: S, out: 256,
      body: at(M, M, 0, 0.94, starGlyph) },
    { name: 'reward_badge', group: 'Rewards', note: 'Achievement badge', w: S, h: S, out: 256,
      body: at(M, M - 20, 0, 0.9, badgeGlyph) },
    { name: 'reward_heart', group: 'Rewards', note: 'Life / affection', w: S, h: S, out: 256,
      body: at(M, M - 4, 0, 1.02, heartGlyph) },
    { name: 'icon_sun', group: 'Rewards', note: 'Sun - sunlight lessons', w: S, h: S, out: 256,
      body: at(M, M, 0, 1.06, sunGlyph) },
    { name: 'icon_water_drop', group: 'Rewards', note: 'Plain water drop, no disc', w: S, h: S, out: 256,
      body: at(M, M, 0, 1.4, waterDropGlyph) },

    // --- gardener level (LGH-12; docs/LEVELS.md §8, placed by §6) ----------
    // Gold disc with a sprout: "a reward that grows". The centre is left empty
    // cream so TextMeshPro draws the level number on it; no digits are baked in.
    // The disc sits 46/512 below the sprite centre, hence LevelNumber's y -11.
    { name: 'level_badge', group: 'Rewards', note: 'Gardener level - number drawn by TMP', w: S, h: S, out: 256,
      body: stack(
        line(M, M - 150, M, M - 192, { stroke: C.stem, sw: OUTLINE * 2.6 }),
        at(M, M - 188, -144, 1, leaf(96, 42, { fill: C.leaf, sw: OUTLINE * 1.3 })),
        at(M, M - 188, -36, 1, leaf(96, 42, { fill: C.leafDark, sw: OUTLINE * 1.3 })),
        circle(M, M + 46, 200, { fill: C.gold, sw: OUTLINE * 1.4 }),
        circle(M, M + 66, 170, { fill: C.goldDark, stroke: null, opacity: 0.35 }),
        circle(M, M + 46, 164, { fill: C.cream, sw: OUTLINE * 1.2 }),
      ) },
  ];
}
