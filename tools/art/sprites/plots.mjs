/**
 * The bed a crop grows in, and the weeds that turn up in it.
 *
 * GardenPlotView tints the soil image toward a pale dry colour as the water
 * meter falls, so `soil` is drawn at full moisture and left alone. `soil_dry`
 * exists for screens that want the cracked bed outright rather than a tint.
 */

import { C, INK } from '../lib/palette.mjs';
import { at, circle, ellipse, groundShadow, leaf, line, path, poly, rect, stack, OUTLINE } from '../lib/svg.mjs';

const S = 512;

/** Scattered grit, seeded off a fixed table so every rebuild is identical. */
const GRIT = [
  [96, 132, 9], [188, 96, 6], [318, 118, 8], [412, 168, 7],
  [128, 268, 7], [262, 238, 6], [382, 306, 9], [166, 386, 8],
  [300, 404, 6], [420, 396, 7], [232, 330, 5], [72, 330, 6],
];

function bed({ fill, dark, light, cracked = false }) {
  return stack(
    rect(24, 24, S - 48, S - 48, 56, { fill }),
    // A lighter band along the top edge reads as sunlight falling on the bed.
    rect(48, 48, S - 96, 116, 44, { fill: light, stroke: null, opacity: 0.55 }),
    rect(48, S - 150, S - 96, 102, 40, { fill: dark, stroke: null, opacity: 0.4 }),
    // Furrows: shallow, widely spaced, so they never fight the plant on top.
    ...[168, 264, 360].map((y) =>
      path(`M74 ${y} C170 ${y - 16} 340 ${y + 16} ${S - 74} ${y}`,
        { fill: 'none', stroke: dark, sw: OUTLINE * 0.9, opacity: 0.55 })),
    ...GRIT.map(([x, y, r]) => circle(x, y, r, { fill: dark, stroke: null, opacity: 0.5 })),
    cracked ? stack(
      path('M150 200 L196 262 L164 318 L214 372', { fill: 'none', stroke: dark, sw: OUTLINE * 0.8, opacity: 0.7 }),
      path('M330 168 L306 236 L352 288 L326 356', { fill: 'none', stroke: dark, sw: OUTLINE * 0.8, opacity: 0.7 }),
      path('M196 262 L268 244', { fill: 'none', stroke: dark, sw: OUTLINE * 0.7, opacity: 0.6 }),
    ) : '',
  );
}

/**
 * One weed, drawn as a low sprawling rosette with a seed head on top.
 *
 * It has to be unmistakably *not* a crop at a glance, so it splays sideways
 * where the crops grow upright, uses the drab yellow-green, and carries ragged
 * lobed leaves instead of the crops' smooth ones. `variant` tilts it so a plot
 * of three does not look like one weed stamped three times.
 */
export function weed(variant = 0, colour = C.weed, dark = C.weedDark) {
  const tilt = [-9, 7, -3][variant % 3];

  // Ragged, dandelion-ish leaf: a lobed blade rather than a smooth oval.
  const raggedLeaf = (len, wid, fill) => path(
    `M0 0 Q${len * 0.2} ${-wid} ${len * 0.34} ${-wid * 0.45}`
    + ` Q${len * 0.46} ${-wid * 1.25} ${len * 0.6} ${-wid * 0.5}`
    + ` Q${len * 0.76} ${-wid * 1.15} ${len} 0`
    + ` Q${len * 0.72} ${wid * 0.95} ${len * 0.58} ${wid * 0.4}`
    + ` Q${len * 0.44} ${wid * 1.15} ${len * 0.3} ${wid * 0.4}`
    + ` Q${len * 0.16} ${wid * 0.9} 0 0 Z`,
    { fill, sw: OUTLINE * 0.85 });

  // Splayed low and wide - the silhouette does most of the "this is a weed"
  // work. Angles come in mirrored pairs: up-right, then its up-left twin.
  const blades = [
    [-22, 118, 42, dark],    [202, 114, 40, dark],
    [-44, 100, 34, colour],  [224, 104, 34, colour],
    [-6, 86, 28, colour],    [186, 88, 28, colour],
  ];

  return at(0, 0, tilt, 1, stack(
    ...blades.map(([rot, len, wid, fill], i) =>
      at(0, -12 - Math.floor(i / 2) * 16, rot, 1, raggedLeaf(len, wid, fill))),
    line(0, -6, 6, -104, { stroke: dark, sw: OUTLINE * 1.5 }),
    // The seed head: the bit a child learns to pull *before* it spreads.
    circle(7, -116, 20, { fill: '#E8EDD6', sw: OUTLINE * 0.85 }),
    line(-4, -128, -14, -146, { stroke: '#E8EDD6', sw: OUTLINE * 0.7 }),
    line(18, -130, 30, -148, { stroke: '#E8EDD6', sw: OUTLINE * 0.7 }),
    line(8, -136, 8, -156, { stroke: '#E8EDD6', sw: OUTLINE * 0.7 }),
  ));
}

export function plotSprites() {
  return [
    {
      name: 'soil', group: 'Plot', note: 'Watered plot bed', w: S, h: S, out: 512,
      body: bed({ fill: C.soil, dark: C.soilDark, light: C.soilLight }),
    },
    {
      name: 'soil_dry', group: 'Plot', note: 'Thirsty, cracked plot bed', w: S, h: S, out: 512,
      body: bed({ fill: C.soilDry, dark: C.soil, light: '#C79C6D', cracked: true }),
    },
    {
      name: 'soil_hole', group: 'Plot', note: 'Empty bed with a planting hole', w: S, h: S, out: 512,
      body: stack(
        bed({ fill: C.soil, dark: C.soilDark, light: C.soilLight }),
        ellipse(S / 2, 300, 84, 54, { fill: C.soilDark }),
        ellipse(S / 2, 292, 60, 36, { fill: '#4E321D', stroke: null, opacity: 0.65 }),
      ),
    },
    {
      name: 'plot_frame', group: 'Plot', note: 'Raised-bed timber frame, drawn over the soil', w: S, h: S, out: 512,
      body: stack(
        rect(12, 12, S - 24, S - 24, 44, { fill: 'none', stroke: INK, sw: OUTLINE * 4.4 }),
        rect(12, 12, S - 24, S - 24, 44, { fill: 'none', stroke: C.wood, sw: OUTLINE * 3 }),
        rect(12, 12, S - 24, S - 24, 44, { fill: 'none', stroke: C.woodDark, sw: OUTLINE * 0.8, opacity: 0.55 }),
        ...[130, 256, 382].map((x) => stack(
          line(x, 16, x, 54, { stroke: C.woodDark, sw: OUTLINE * 0.7, opacity: 0.6 }),
          line(x, S - 54, x, S - 16, { stroke: C.woodDark, sw: OUTLINE * 0.7, opacity: 0.6 }),
        )),
      ),
    },
    {
      name: 'weed', group: 'Plot', note: 'A single weed to overlay on a plot', w: 256, h: 256, out: 256,
      body: stack(groundShadow(128, 214, 58), at(128, 214, 0, 0.88, weed(0))),
    },
    {
      name: 'weed_patch', group: 'Plot', note: 'Three weeds - a badly neglected plot', w: 512, h: 512, out: 512,
      body: stack(
        groundShadow(256, 424, 168, 34),
        at(150, 418, 0, 0.9, weed(1)),
        at(360, 408, 0, 0.85, weed(2)),
        at(256, 440, 0, 1.15, weed(0)),
      ),
    },
    {
      name: 'pot', group: 'Plot', note: 'Clay pot, for the pot-grown crops in lessons', w: 512, h: 512, out: 512,
      body: stack(
        groundShadow(256, 470, 150, 28),
        path('M124 250 L152 448 Q156 470 180 470 L332 470 Q356 470 360 448 L388 250 Z', { fill: C.pot }),
        path('M140 356 L152 448 Q156 470 180 470 L332 470 Q356 470 360 448 L372 356 Z',
          { fill: C.potDark, stroke: null, opacity: 0.45 }),
        rect(108, 210, 296, 62, 26, { fill: C.pot }),
        rect(130, 224, 90, 22, 11, { fill: '#E9A180', stroke: null, opacity: 0.6 }),
        ellipse(256, 272, 132, 22, { fill: C.soilDark, stroke: null, opacity: 0.85 }),
      ),
    },
  ];
}
