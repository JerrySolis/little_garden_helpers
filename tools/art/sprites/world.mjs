/**
 * The world the plots sit in: sky, hills, ground tiles, and the scenery that
 * dresses the garden screen.
 *
 * These are the only sprites drawn wider than they are tall, and the only ones
 * that mostly go without outlines - a dark line around a hill would pull the
 * eye away from the plots, which are the part a child is meant to tap.
 */

import { C, INK } from '../lib/palette.mjs';
import { at, circle, ellipse, leaf, line, lump, path, poly, rect, stack, OUTLINE } from '../lib/svg.mjs';

/**
 * Draws a shape at its position and again one tile-width to either side, so
 * decoration that runs off one edge reappears on the other. The SVG viewport
 * clips the copies, which is what makes the tile repeat without a visible seam.
 */
function wrapX(size, x, draw) {
  return stack(draw(x - size), draw(x), draw(x + size));
}

const sunDisc = (cx, cy, r) => stack(
  circle(cx, cy, r * 1.34, { fill: C.sun, stroke: null, opacity: 0.28 }),
  circle(cx, cy, r, { fill: C.sun, stroke: null }),
  circle(cx - r * 0.3, cy - r * 0.32, r * 0.26, { fill: '#FFF0A8', stroke: null, opacity: 0.85 }),
);

const cloud = (cx, cy, s) => at(cx, cy, 0, s, stack(
  lump([[-88, 10, 52], [-20, -22, 68], [58, 4, 50], [110, 22, 36]],
    { fill: C.cloud, stroke: null }),
  ellipse(10, 44, 150, 26, { fill: C.cloudShade, stroke: null, opacity: 0.8 }),
));

/** One blade of grass, drawn as a tapering curve rather than a triangle. */
const blade = (x, y, h, tilt, colour) =>
  path(`M${x} ${y} Q${x + tilt} ${y - h * 0.6} ${x + tilt * 1.8} ${y - h}`,
    { fill: 'none', stroke: colour, sw: 9 });

const treeCanopy = (cx, cy, s) => at(cx, cy, 0, s, stack(
  lump([[-96, 20, 84], [-6, -46, 108], [96, 14, 86], [24, 62, 76], [-56, 74, 64]],
    { fill: C.leaf, sw: OUTLINE * 1.2 }),
  ellipse(-52, -46, 52, 34, { fill: C.leafLight, stroke: null, opacity: 0.55 }),
  ellipse(52, 62, 62, 34, { fill: C.leafDark, stroke: null, opacity: 0.4 }),
));

// ---------------------------------------------------------------------------

export function worldSprites() {
  return [
    {
      name: 'bg_sky', group: 'World', note: 'Full-screen sky with sun and clouds, 16:9',
      w: 1024, h: 576, out: 1920,
      body: stack(
        '<defs><linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">' +
        `<stop offset="0" stop-color="${C.skyDeep}"/>` +
        `<stop offset="0.62" stop-color="${C.sky}"/>` +
        '<stop offset="1" stop-color="#DFF3FB"/>' +
        '</linearGradient></defs>',
        rect(0, 0, 1024, 576, 0, { fill: 'url(#sky)', stroke: null }),
        sunDisc(856, 108, 78),
        cloud(220, 132, 0.85),
        cloud(640, 74, 0.6),
        cloud(120, 300, 0.5),
        cloud(880, 286, 0.68),
      ),
    },
    {
      name: 'bg_hills', group: 'World', note: 'Rolling hill band for the horizon, sits over bg_sky',
      w: 1024, h: 320, out: 1536,
      body: stack(
        path('M0 150 Q150 62 320 128 Q470 190 620 108 Q790 20 1024 132 L1024 320 L0 320 Z',
          { fill: C.hillDark, stroke: null }),
        path('M0 214 Q190 140 360 196 Q540 254 720 186 Q880 128 1024 200 L1024 320 L0 320 Z',
          { fill: C.hill, stroke: null }),
        path('M0 262 Q220 210 440 254 Q680 302 1024 250 L1024 320 L0 320 Z',
          { fill: C.grass, stroke: null }),
      ),
    },
    {
      name: 'tile_grass', group: 'World', note: 'Seamless grass ground tile', w: 256, h: 256, out: 256,
      body: stack(
        rect(0, 0, 256, 256, 0, { fill: C.grass, stroke: null }),
        ...[[28, 210, 46, 8], [96, 246, 54, -10], [168, 214, 42, 9], [236, 250, 50, -8],
            [62, 128, 40, -7], [140, 150, 46, 8], [206, 118, 38, -9], [12, 76, 44, 7],
            [92, 52, 40, -8], [178, 62, 46, 9], [246, 92, 38, -7]]
          .map(([x, y, h, t], i) => wrapX(256, x, (xx) => blade(xx, y, h, t, i % 2 ? C.grassDark : C.hill))),
      ),
    },
    {
      name: 'tile_soil_path', group: 'World', note: 'Seamless earth path tile', w: 256, h: 256, out: 256,
      body: stack(
        rect(0, 0, 256, 256, 0, { fill: C.soilLight, stroke: null }),
        ...[[40, 60, 11], [128, 34, 8], [206, 82, 10], [76, 138, 9], [166, 166, 12],
            [26, 206, 8], [232, 216, 9], [110, 226, 7], [190, 122, 6], [58, 96, 6]]
          .map(([x, y, r]) => wrapX(256, x, (xx) => circle(xx, y, r, { fill: C.soil, stroke: null, opacity: 0.55 }))),
        ...[[0, 118], [0, 190]].map(([, y]) =>
          path(`M-10 ${y} Q120 ${y - 14} 266 ${y}`, { fill: 'none', stroke: C.soil, sw: 8, opacity: 0.4 })),
      ),
    },
    {
      name: 'fence', group: 'World', note: 'Picket fence section, tiles horizontally', w: 512, h: 256, out: 512,
      // Pickets are spaced a whole 128 apart and the rails run past both edges,
      // so two copies laid side by side meet without a gap or a doubled post.
      body: stack(
        ...[10, 138, 266, 394].map((x) => stack(
          path(`M${x} 250 L${x} 84 L${x + 54} 30 L${x + 108} 84 L${x + 108} 250 Z`,
            { fill: C.wood, sw: OUTLINE * 0.9 }),
          line(x + 54, 44, x + 54, 242, { stroke: C.woodDark, sw: OUTLINE * 0.6, opacity: 0.45 }),
        )),
        rect(-12, 108, 536, 36, 12, { fill: C.wood, sw: OUTLINE * 0.9 }),
        rect(-12, 190, 536, 36, 12, { fill: C.wood, sw: OUTLINE * 0.9 }),
        rect(-12, 114, 536, 12, 6, { fill: '#E0BC8C', stroke: null, opacity: 0.5 }),
        rect(-12, 196, 536, 12, 6, { fill: '#E0BC8C', stroke: null, opacity: 0.5 }),
      ),
    },
    {
      name: 'tree', group: 'World', note: 'Background tree', w: 512, h: 512, out: 512,
      body: stack(
        ellipse(256, 494, 128, 22, { fill: '#000000', stroke: null, opacity: 0.13 }),
        path('M212 494 L228 300 Q232 268 256 268 Q280 268 284 300 L300 494 Z', { fill: C.wood }),
        path('M262 330 L318 268', { fill: 'none', stroke: C.wood, sw: OUTLINE * 2.6 }),
        path('M250 348 L196 292', { fill: 'none', stroke: C.wood, sw: OUTLINE * 2.6 }),
        treeCanopy(256, 236, 1.05),
      ),
    },
    {
      name: 'bush', group: 'World', note: 'Filler shrub', w: 512, h: 256, out: 512,
      body: stack(
        ellipse(256, 240, 150, 20, { fill: '#000000', stroke: null, opacity: 0.12 }),
        at(256, 150, 0, 0.86, stack(
          lump([[-118, 34, 66], [-30, -18, 88], [70, 20, 72], [140, 48, 54]],
            { fill: C.leafDark, sw: OUTLINE * 1.1 }),
          ellipse(-56, -22, 44, 26, { fill: C.leaf, stroke: null, opacity: 0.6 }),
        )),
      ),
    },
    {
      name: 'sign', group: 'World', note: 'Wooden garden signboard, room for a label', w: 512, h: 512, out: 512,
      body: stack(
        ellipse(256, 486, 96, 18, { fill: '#000000', stroke: null, opacity: 0.13 }),
        rect(228, 250, 56, 236, 16, { fill: C.woodDark }),
        rect(40, 92, 432, 216, 32, { fill: C.wood }),
        rect(72, 122, 368, 156, 20, { fill: C.woodDark, stroke: null, opacity: 0.35 }),
        rect(72, 122, 368, 30, 15, { fill: '#E0BC8C', stroke: null, opacity: 0.5 }),
        at(96, 200, -20, 0.8, leaf(72, 30, { fill: C.leaf })),
        at(416, 200, 200, 0.8, leaf(72, 30, { fill: C.leaf })),
      ),
    },
    {
      name: 'butterfly', group: 'World', note: 'Idle-scene decoration', w: 256, h: 256, out: 256,
      body: at(128, 128, 0, 1, stack(
        at(-12, 0, -18, 1, ellipse(-46, -14, 48, 40, { fill: C.action })),
        at(12, 0, 18, 1, ellipse(46, -14, 48, 40, { fill: C.action })),
        at(-10, 0, -10, 1, ellipse(-40, 34, 34, 28, { fill: C.gold })),
        at(10, 0, 10, 1, ellipse(40, 34, 34, 28, { fill: C.gold })),
        ellipse(0, 8, 13, 46, { fill: INK, stroke: null }),
        line(-6, -34, -26, -62, { stroke: INK, sw: OUTLINE * 0.7 }),
        line(6, -34, 26, -62, { stroke: INK, sw: OUTLINE * 0.7 }),
      )),
    },
  ];
}
