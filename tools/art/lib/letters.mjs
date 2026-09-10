/**
 * A hand-built monoline uppercase alphabet, for the one place in the pack that
 * needs baked-in lettering.
 *
 * WHY THIS EXISTS AT ALL. `docs/ART.md` says the app mark carries no lettering,
 * for two reasons: a word is a grey smear at 48 dp, and `resvg` renders
 * `<text>` with whatever font the building machine has installed, which breaks
 * the pack's "byte-identical on any machine" guarantee. The first reason does
 * not apply to a full-screen splash logo. The second one binds absolutely.
 *
 * So: no sprite in this pack may ever emit an `<svg:text>` element. A splash
 * logo that has to say a name says it in geometry, and this is that geometry.
 * Unity's splash screen draws sprites and nothing else - there is no
 * TextMeshPro fallback on it - so a name that is not in the PNG is nowhere.
 *
 * HOW IT IS DRAWN. Every glyph is one or two stroked polylines with round caps
 * and round joins, which is the same treatment `MARK_STALK` and the tick and
 * cross glyphs already use. That buys three things: one uniform weight across
 * the whole alphabet for free, the pack's rounded feel without a single corner
 * radius to tune, and no fill/outline pair to keep in step.
 *
 * THE COORDINATE SPACE. Glyphs are authored on a cap-100 body: the cap line is
 * y = 0, the baseline is y = 100, and the pen starts at x = 0. Widths below are
 * *centreline* widths, so a glyph's inked box is `w + sw` across. Callers scale
 * the whole word with `at()`, exactly as sprites scale everything else, so the
 * one alphabet serves any size.
 *
 * There are no lowercase forms, no digits and no punctuation. Thirteen capitals
 * spell "NEW NORMAL STUDIO" and speculative glyphs would be untested code.
 */

import { at, stack } from './svg.mjs';

/**
 * Stroke weight on the cap-100 body. At the wordmark's cap 52 this comes out
 * at 11.4, i.e. near - not exactly on - svg.mjs's OUTLINE of 10. Deliberately
 * a touch heavier: the letters are an unoutlined fill doing their own
 * separating, where an outlined shape has INK helping it.
 */
export const LETTER_WEIGHT = 22;

/**
 * The alphabet. `w` is the centreline width; `d` is one or more SVG path data
 * strings, drawn in order. Single continuous polylines are preferred: round
 * caps overlapping at a T-junction bulge very slightly, so E, T, R and A - the
 * four glyphs that genuinely need a second stroke - are the only ones that
 * have one.
 */
const GLYPHS = {
  A: { w: 70, d: ['M0 100 L35 0 L70 100', 'M13 63 L57 63'] },
  D: { w: 62, d: ['M0 100 L0 0 L22 0 C50 0 62 22 62 50 C62 78 50 100 22 100 Z'] },
  E: { w: 52, d: ['M52 0 L0 0 L0 100 L52 100', 'M0 50 L44 50'] },
  I: { w: 6, d: ['M3 0 L3 100'] },
  L: { w: 50, d: ['M0 0 L0 100 L50 100'] },
  M: { w: 88, d: ['M0 100 L0 0 L44 60 L88 0 L88 100'] },
  N: { w: 62, d: ['M0 100 L0 0 L62 100 L62 0'] },
  O: { w: 62, d: ['M0 50 C0 20 14 0 31 0 C48 0 62 20 62 50 C62 80 48 100 31 100 C14 100 0 80 0 50 Z'] },
  R: { w: 58, d: ['M0 100 L0 0 L22 0 C48 0 58 12 58 28 C58 44 48 56 22 56 L0 56', 'M28 56 L58 100'] },
  S: { w: 58, d: ['M56 22 C56 8 42 0 28 0 C13 0 2 10 2 24 C2 38 14 44 30 50 C46 56 58 63 58 76 C58 90 46 100 30 100 C15 100 2 92 0 78'] },
  T: { w: 64, d: ['M32 0 L32 100', 'M0 0 L64 0'] },
  U: { w: 62, d: ['M0 0 L0 62 C0 84 14 100 31 100 C48 100 62 84 62 62 L62 0'] },
  W: { w: 88, d: ['M0 0 L18 100 L44 38 L70 100 L88 0'] },
};

/**
 * Lays a string out on the cap-100 body and returns `{ w, body }`, where `w`
 * is the centreline width. `track` is the gap between two adjacent letters and
 * `space` is what a space character advances instead - a space is not a
 * tracked glyph, so the word gap is exactly `space` and does not drift when
 * tracking is opened up.
 *
 * Throws on an unknown character rather than dropping it: a silently missing
 * letter in a logo is the kind of thing that ships.
 */
export function word(s, { track = 26, space = 60 } = {}) {
  const parts = [];
  let x = 0;
  let prev = false;

  for (const ch of s.toUpperCase()) {
    if (ch === ' ') {
      x += space;
      prev = false;
      continue;
    }
    const g = GLYPHS[ch];
    if (!g) throw new Error(`letters.mjs has no glyph for "${ch}" (in "${s}").`);
    if (prev) x += track;
    // Bare <path> elements. The paint is declared once by the wrapping group
    // in wordAt(), so the whole word carries one stroke weight by construction
    // rather than by thirteen copies of the same attribute.
    parts.push(at(x, 0, 0, 1, g.d.map((d) => `<path d="${d}"/>`).join('\n')));
    x += g.w;
    prev = true;
  }

  return { w: x, body: parts.join('\n') };
}

/**
 * A word placed in a sprite's own space: horizontally centred on `cx`, with
 * its cap line at `capTop`, scaled so the capitals are `cap` units tall.
 *
 * The letters are a *fill*, not an outlined form. That is deliberate and it is
 * the one place the pack's "every solid form gets an INK outline" rule is set
 * aside: a monoline stroke is already only ~11 units wide at cap 52, and
 * wrapping a 10-unit outline around it leaves no letter in the middle. The
 * colour therefore has to do the whole job of separating the word from its
 * background, which is why `studio_mark` is drawn for one known background.
 */
export function wordAt(s, cx, capTop, cap, { fill, sw = LETTER_WEIGHT, track, space } = {}) {
  const k = cap / 100;
  const { w, body } = word(s, { track, space });
  // Centre the *inked* box, which is sw wider than the centreline run.
  const left = cx - ((w + sw) * k) / 2 + (sw * k) / 2;
  return at(left, capTop, 0, k, stack(
    `<g fill="none" stroke="${fill}" stroke-width="${sw}" stroke-linejoin="round" stroke-linecap="round">`,
    body,
    '</g>',
  ));
}

/** Centreline-plus-ink width of a string at a given cap height. Layout maths. */
export const wordWidth = (s, cap, { sw = LETTER_WEIGHT, track, space } = {}) =>
  (word(s, { track, space }).w + sw) * (cap / 100);
