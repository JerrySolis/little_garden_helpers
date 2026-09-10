/**
 * The Loading scene's backdrop.
 *
 * This is the one sprite in the pack that is meant to be REPLACED rather than
 * edited: a release drops a new wallpaper in and ships. What is here is the
 * pack's own default - the thing a clone falls back to, and the reference a
 * new wallpaper is checked against.
 *
 * It is deliberately not a picture of the garden. docs/UI.md §6.7 has the
 * argument: the loading screen used to share the garden's sky and horizon so
 * the hand-off read as the plots appearing rather than a cut, and a wallpaper
 * gives that up. A wallpaper that *nearly* matches the garden turns a clean
 * cut into a near-miss, which is worse. So this is a warm paper wash - calm,
 * plain, and obviously its own thing.
 *
 * Every rule in §6.7's wallpaper contract is satisfied by construction here,
 * and `node check-wallpaper.mjs` proves it rather than trusting it.
 */

import { C } from '../lib/palette.mjs';
import { circle, rect, stack } from '../lib/svg.mjs';

/** The authoring canvas: the UI reference resolution, 1:1. */
const W = 1080;
const H = 1920;

/**
 * Band edges, as §6.7 defines them, in authoring pixels.
 *
 *   A   0 ..  660   the wordmark plate's band
 *   B 660 .. 1240   the tip card, the meter and the meter label
 *   C 1240 .. 1920  the helper's band
 *
 * Band B is the strict one: the meter label is full-ink TMP drawn straight
 * onto the wallpaper with no card under it, so the wallpaper is the only thing
 * standing between that sentence and being unreadable.
 */
const BAND_B_TOP = 660;
const BAND_B_BOTTOM = 1240;

/**
 * A soft motif blob.
 *
 * Drawn in the palette's lightest cream, never in a darker tone, and that is a
 * rule rather than a preference: a motif that can only *lighten* the base can
 * never push a block under its band's luminance floor. It is the cheapest way
 * to make a decorated wallpaper safe by construction instead of by testing.
 */
const blob = (cx, cy, r, opacity) =>
  circle(cx, cy, r, { fill: C.cream, stroke: null, opacity });

export function wallpaperSprites() {
  return [
    {
      name: 'wallpaper_default', group: 'Wallpaper',
      note: 'Loading scene backdrop - the pack default, replaced per release',
      w: W, h: H, out: 720,
      body: stack(
        // A cool wash, and the coolness is the whole point rather than a taste.
        // The first pass was a warm cream-to-tan paper and it failed on
        // looking: every piece of furniture on this screen is warm - panel_wood
        // for the wordmark, panel_cream for the tip card, the helper's gold hat
        // and her skin - so a warm ground gave the title plate almost no
        // separation at all. It read as a slightly darker patch of the same
        // paper. Cool ground, warm furniture: everything on top pops, and
        // nothing had to change size or move.
        //
        // It is also still not the garden. The garden's sky is saturated blue
        // and goes DEEPER at the top; this is desaturated and goes deeper at
        // the BOTTOM, which is the opposite gesture and reads as paper rather
        // than as air.
        //
        // The wash reaches slate by 0.62 and then holds it, rather than easing
        // all the way to the bottom edge. That is aimed, not stylistic: a
        // gradient still moving through band C left the band AVERAGING 0.558,
        // which is 0.016 from the watering can's metal and 0.061 from the hat's
        // gold - R5 caught both. Flat slate across band C puts the average at
        // slate's own 0.424, clear of every fill the helper is drawn in.
        '<defs><linearGradient id="wall" x1="0" y1="0" x2="0" y2="1">' +
        `<stop offset="0" stop-color="${C.white}"/>` +
        `<stop offset="0.24" stop-color="${C.cloudShade}"/>` +
        `<stop offset="0.62" stop-color="${C.slate}"/>` +
        `<stop offset="1" stop-color="${C.slate}"/>` +
        '</linearGradient></defs>',
        rect(0, 0, W, H, 0, { fill: 'url(#wall)', stroke: null }),

        // Motifs live in Band A and Band C only. Band B is left flat on
        // purpose - it is not that a shape there would fail the luminance
        // floor, it is that the *busyness* rule forbids a hard edge under the
        // tip card's neighbourhood, and the simplest way to pass a rule is to
        // have nothing to check.
        blob(210, 250, 300, 0.30),
        blob(880, 120, 220, 0.24),
        blob(980, 520, 260, 0.20),

        // Half the opacity of the band A motifs, and R5 is why: at 0.26 they
        // lifted band C's average to 0.478, within 0.064 of the watering can.
        // Kept off the helper's own column (she occupies roughly x 345..735),
        // so a motif edge never runs behind her face or her prop.
        blob(120, 1520, 300, 0.13),
        blob(980, 1420, 260, 0.11),
        blob(60, 1880, 240, 0.09),

        // A hairline to prove the band edges in the preview. Invisible at
        // 0.02 - it exists so a person eyeballing the PNG in an image viewer
        // can see where the contract's bands fall without opening the doc.
        rect(0, BAND_B_TOP, W, 2, 0, { fill: C.white, stroke: null, opacity: 0.02 }),
        rect(0, BAND_B_BOTTOM, W, 2, 0, { fill: C.white, stroke: null, opacity: 0.02 }),
      ),
    },
  ];
}
