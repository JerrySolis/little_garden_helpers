/**
 * SVG drawing primitives shared by every sprite in the pack.
 *
 * Two conventions hold the style together, and sprites should not break them:
 *
 *   1. Everything is authored in a 512-unit space, whatever the sprite is
 *      finally rendered at. A 256px icon and a 512px plant therefore carry the
 *      same *proportional* outline weight, which is what makes them look like
 *      siblings when they sit next to each other in the HUD.
 *   2. Every solid form gets the one dark outline (INK) at OUTLINE width, with
 *      round joins. Shading is two-tone only: a darker shape low, a lighter
 *      shape high, both drawn without an outline of their own.
 */

import { INK } from './palette.mjs';

/** Outline weight in the 512-unit authoring space. */
export const OUTLINE = 10;

const fmt = (n) => (Math.round(n * 100) / 100).toString();

function paint({ fill = 'none', stroke = INK, sw = OUTLINE, opacity, extra = '' } = {}) {
  let s = `fill="${fill}"`;
  if (stroke) s += ` stroke="${stroke}" stroke-width="${fmt(sw)}" stroke-linejoin="round" stroke-linecap="round"`;
  if (opacity !== undefined) s += ` opacity="${fmt(opacity)}"`;
  if (extra) s += ` ${extra}`;
  return s;
}

// ---------------------------------------------------------------------------
// Document + grouping
// ---------------------------------------------------------------------------

/**
 * Wraps drawn content in a complete SVG document. Width and height are the
 * authoring dimensions; the rasteriser decides the final pixel size, so a
 * sprite never needs to know how big it will be exported.
 */
export function doc(w, h, body) {
  return [
    `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">`,
    body,
    '</svg>',
  ].join('\n');
}

/** A transform group. Rotation is in degrees, about the group's own origin. */
export function at(x = 0, y = 0, rot = 0, scale = 1, body = '') {
  const t = [];
  if (x || y) t.push(`translate(${fmt(x)} ${fmt(y)})`);
  if (rot) t.push(`rotate(${fmt(rot)})`);
  if (scale !== 1) t.push(`scale(${fmt(scale)})`);
  return `<g transform="${t.join(' ')}">${body}</g>`;
}

/** Joins pieces, dropping empty ones, so sprites can use `cond && piece`. */
export const stack = (...parts) => parts.filter(Boolean).join('\n');

// ---------------------------------------------------------------------------
// Basic shapes
// ---------------------------------------------------------------------------

export const circle = (cx, cy, r, o) =>
  `<circle cx="${fmt(cx)}" cy="${fmt(cy)}" r="${fmt(r)}" ${paint(o)}/>`;

export const ellipse = (cx, cy, rx, ry, o) =>
  `<ellipse cx="${fmt(cx)}" cy="${fmt(cy)}" rx="${fmt(rx)}" ry="${fmt(ry)}" ${paint(o)}/>`;

export const rect = (x, y, w, h, r = 0, o) =>
  `<rect x="${fmt(x)}" y="${fmt(y)}" width="${fmt(w)}" height="${fmt(h)}" rx="${fmt(r)}" ry="${fmt(r)}" ${paint(o)}/>`;

export const path = (d, o) => `<path d="${d}" ${paint(o)}/>`;

export const line = (x1, y1, x2, y2, o) =>
  `<path d="M${fmt(x1)} ${fmt(y1)} L${fmt(x2)} ${fmt(y2)}" ${paint({ fill: 'none', ...o })}/>`;

export const poly = (points, o) =>
  path('M' + points.map(([x, y]) => `${fmt(x)} ${fmt(y)}`).join(' L') + ' Z', o);

// ---------------------------------------------------------------------------
// Garden shapes
// ---------------------------------------------------------------------------

/**
 * A leaf growing from (0,0) toward +x, `len` long and `wid` across. Drawn in
 * local space so callers position it with `at()` - which is how one definition
 * serves the sprout, the leafy plant, the weed and the pechay.
 */
export function leaf(len, wid, o) {
  const d = `M0 0 Q${fmt(len * 0.45)} ${fmt(-wid)} ${fmt(len)} 0 Q${fmt(len * 0.45)} ${fmt(wid)} 0 0 Z`;
  return path(d, o);
}

/** A leaf with its midrib drawn in, for the larger plants that can carry it. */
export function veinedLeaf(len, wid, o, veinColor) {
  return stack(
    leaf(len, wid, o),
    line(len * 0.12, 0, len * 0.78, 0, { stroke: veinColor, sw: OUTLINE * 0.6 }),
  );
}

/** A teardrop with its point up, centred on (0,0). Water, and seeds. */
export function drop(r, o) {
  const d = `M0 ${fmt(-r * 1.75)} C${fmt(r * 0.9)} ${fmt(-r * 0.5)} ${fmt(r)} ${fmt(r * 0.1)} ${fmt(r)} ${fmt(r * 0.35)}` +
            ` A${fmt(r)} ${fmt(r)} 0 1 1 ${fmt(-r)} ${fmt(r * 0.35)}` +
            ` C${fmt(-r)} ${fmt(r * 0.1)} ${fmt(-r * 0.9)} ${fmt(-r * 0.5)} 0 ${fmt(-r * 1.75)} Z`;
  return path(d, o);
}

/** A rounded five-pointed star centred on (0,0), point up. */
export function star(r, o, points = 5, innerRatio = 0.46) {
  const pts = [];
  for (let i = 0; i < points * 2; i++) {
    const rr = i % 2 === 0 ? r : r * innerRatio;
    const a = (Math.PI / points) * i - Math.PI / 2;
    pts.push([Math.cos(a) * rr, Math.sin(a) * rr]);
  }
  return poly(pts, o);
}

/**
 * A soft irregular lump - clouds, hills, bushy foliage. `bumps` are
 * [dx, dy, r] triples; they are drawn as one merged silhouette rather than
 * separate circles so the outline reads as a single object.
 */
export function lump(bumps, o) {
  const body = bumps.map(([x, y, r]) => circle(x, y, r, { ...o, stroke: null })).join('');
  const rim = bumps.map(([x, y, r]) => circle(x, y, r, { fill: 'none', ...o })).join('');
  // Outline first, then refill on top: overlapping rims vanish inside the mass.
  return stack(rim, body);
}

// ---------------------------------------------------------------------------
// Shading helpers
// ---------------------------------------------------------------------------

/** A highlight: a fill-only shape, no outline, sitting over the base colour. */
export const hi = (shape) => shape;

/**
 * The pack's standard "sticker" backing - a soft shadow ellipse that sits a
 * plant or character on the ground instead of letting it float.
 */
export const groundShadow = (cx, cy, rx, ry = rx * 0.3) =>
  ellipse(cx, cy, rx, ry, { fill: '#000000', stroke: null, opacity: 0.13 });
