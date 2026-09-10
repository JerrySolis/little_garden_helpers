/**
 * The world the plots sit in: sky, hills, ground tiles, and the scenery that
 * dresses the garden screen.
 *
 * These are the only sprites drawn wider than they are tall, and the only ones
 * that mostly go without outlines - a dark line around a hill would pull the
 * eye away from the plots, which are the part a child is meant to tap.
 */

import { C, INK } from '../lib/palette.mjs';
import { at, circle, ellipse, groundShadow, leaf, line, lump, path, poly, rect, stack, OUTLINE } from '../lib/svg.mjs';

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

/**
 * A limb: an ink stroke with a coloured stroke laid over it, so an arm or a
 * leg gets the pack's outline without being a closed shape. It is the same
 * two-pass trick the watering can's handle uses in icons.mjs.
 *
 * A character needs this and the tree does not: the tree's branches are drawn
 * as a bare coloured stroke, and at 380 units of canopy nobody reads the join.
 * An arm at 40 units across with no outline reads as a smear of skin against a
 * cream shirt.
 */
const limb = (x1, y1, x2, y2, w, colour) => stack(
  line(x1, y1, x2, y2, { stroke: INK, sw: w + OUTLINE * 2 }),
  line(x1, y1, x2, y2, { stroke: colour, sw: w }),
);

/**
 * The two garden helpers, drawn as one body with four things swapped.
 *
 * A wholly separate second child would have been two sprites' worth of drawing
 * for the same two sprites' worth of PNG, and would have drifted: the placement
 * in docs/UI.md 6.6 is one rect, tuned to one set of clearances, and it only
 * stays true for both children if both children are the same height, the same
 * stance and the same footprint. So they are.
 *
 * What a child actually reads as "the other one", at the 250 px this is drawn
 * at, is three channels and two of them are shape:
 *
 *   1. the head       - a wide gold brim, or short dark hair and no hat;
 *   2. the prop       - a grey watering can, or a terracotta pot of soil;
 *   3. shorts / shoes - blue and red, swapped.
 *
 * Colour alone is never one of them, which is 8's rule and matters more here
 * than usual: the two figures are never on screen together on the loading
 * screen, so a child compares one against a memory, not against a neighbour.
 */
function helperFigure({ prop, hair, hat, shorts, shortsHi, shoes }) {
  return stack(
    groundShadow(256, 466, 112, 22),

    // The prop, first, so the arm and the shirt close over the joins.
    prop,

    // --- legs and shoes ----------------------------------------------------
    limb(228, 374, 220, 438, 38, C.skin),
    limb(286, 374, 294, 438, 38, C.skin),
    rect(182, 428, 78, 34, 17, { fill: shoes }),
    rect(258, 428, 78, 34, 17, { fill: shoes }),

    // --- shorts ------------------------------------------------------------
    rect(194, 312, 126, 78, 26, { fill: shorts }),
    rect(202, 320, 40, 54, 20, { fill: shortsHi, stroke: null, opacity: 0.5 }),

    // --- arms, drawn before the shirt so the shirt closes over the roots ----
    // The hand reaches all the way down to the prop. At its first length the
    // arm ran from the shoulder to y 306 and the sleeve - which then reached
    // y 286 - covered every visible unit of it, so the hand read as a ball of
    // skin floating on top of a grey bucket. The sleeve is 44 deep now, not
    // 58, and the arm is 60 long, not 40.
    limb(192, 262, 152, 318, 36, C.skin),
    circle(150, 326, 25, { fill: C.skin }),
    // The wave clears the head on purpose. Drawn tucked in at head height it
    // disappeared into the hair, and the figure read as a child with long hair
    // and both arms down.
    limb(322, 258, 414, 142, 38, C.skin),
    circle(424, 130, 28, { fill: C.skin }),

    // --- neck, then the shirt over it --------------------------------------
    // Both children wear the same cream shirt, on purpose. It is the one
    // colour on either figure that clears 2.5:1 against skin, and two helpers
    // in the same shirt read as two of the same thing - which is the game's
    // own title.
    rect(236, 196, 40, 40, 14, { fill: C.skin }),
    rect(190, 220, 134, 112, 34, { fill: C.cream }),
    rect(174, 226, 52, 44, 22, { fill: C.cream }),
    rect(288, 226, 52, 44, 22, { fill: C.cream }),
    rect(200, 232, 30, 88, 15, { fill: C.white, stroke: null, opacity: 0.6 }),
    ellipse(302, 300, 26, 30, { fill: C.creamDark, stroke: null, opacity: 0.7 }),

    // --- head --------------------------------------------------------------
    hair,
    circle(256, 158, 80, { fill: C.skin }),
    hat,
    circle(226, 176, 13, { fill: INK, stroke: null }),
    circle(286, 176, 13, { fill: INK, stroke: null }),
    circle(230, 171, 5, { fill: C.white, stroke: null }),
    circle(290, 171, 5, { fill: C.white, stroke: null }),
    circle(198, 196, 17, { fill: C.tomatoLight, stroke: null, opacity: 0.55 }),
    circle(314, 196, 17, { fill: C.tomatoLight, stroke: null, opacity: 0.55 }),
    path('M230 200 Q256 228 282 200', { fill: 'none', stroke: INK, sw: OUTLINE * 0.9 }),
  );
}

/**
 * The watering can, standing on the grass with a hand on its handle rather
 * than carried. Carried, it had to hang from a 40-unit stub of arm and the
 * fist covered the whole handle - the prop read as a grey bucket stuck to her
 * hip. Standing, it also says the brief's sentence more plainly: the gear is
 * down, she has not gone yet.
 */
const wateringCanProp = at(150, 380, 0, 0.78, stack(
  // Carry handle: ink pass, then metal over it. A bare coloured stroke (the way
  // the tree's branches are drawn) has no outline, and at this size the handle
  // then reads as a scratch. It is drawn wider than the body so it still shows
  // either side of the fist.
  path('M-66 0 Q-66 -66 0 -66 Q66 -66 66 0',
    { fill: 'none', stroke: INK, sw: OUTLINE * 3.4 }),
  path('M-66 0 Q-66 -66 0 -66 Q66 -66 66 0',
    { fill: 'none', stroke: C.metal, sw: OUTLINE * 1.9 }),
  // Spout, rising away from the body, and fat. The first pass drew it thin
  // with a small rose and the whole prop read as a grey bucket - the rose is
  // the shape that says "watering can", so it is 68 units across even though
  // that is out of proportion.
  poly([[-52, 46], [-110, 8], [-132, 46], [-64, 86]], { fill: C.metal }),
  at(-124, 28, 38, 1, stack(
    rect(-34, -26, 68, 52, 20, { fill: C.metalDark }),
    rect(-22, -15, 24, 30, 11, { fill: C.white, stroke: null, opacity: 0.45 }),
  )),
  // No water falling out of it. The child has not gone yet; a pouring can is a
  // picture of watering, which is the next screen's job.
  path('M-56 2 L56 2 L46 106 Q44 120 30 120 L-30 120 Q-44 120 -46 106 Z',
    { fill: C.metal }),
  rect(-62, -18, 124, 32, 16, { fill: C.metalDark }),
  line(-34, 22, -28, 104, { stroke: C.white, sw: OUTLINE * 1.6, opacity: 0.5 }),
));

/**
 * A clay pot with soil in it, at the same size and in the same place the can
 * stands. Terracotta is the only colour on the loading screen that nothing
 * else uses, which is most of why the second child reads as a second child.
 *
 * The pot is empty of plants on purpose. A seedling in it was drawn and cut:
 * leaf green measures 1.08:1 against the grass it would stand on, so the
 * sprout was a green shape on a green field - invisible in greyscale and to a
 * deuteranope both. Soil is 2.00:1 against the same grass, and "a pot of soil"
 * is the more accurate picture anyway: he has not planted yet either.
 */
const soilPotProp = at(150, 380, 0, 0.85, stack(
  path('M-58 -30 L58 -30 L46 76 Q44 90 30 90 L-30 90 Q-44 90 -46 76 Z',
    { fill: C.pot }),
  rect(-66, -52, 132, 34, 14, { fill: C.potDark }),
  // The soil is drawn *after* the rim and outlined, and it is soilDark rather
  // than soil. Drawn before the rim it was covered completely; drawn in soil
  // it measured 1.1:1 against the potDark rim around it and the pot read as
  // empty either way. Outlined and two steps darker, the mouth is a hole.
  ellipse(0, -36, 48, 13, { fill: C.soilDark }),
  ellipse(-14, -39, 16, 5, { fill: C.soil, stroke: null, opacity: 0.7 }),
  // A trowel standing in it. It is what makes the prop read as "about to
  // plant" rather than "a flowerpot", and its handle is the one vertical in
  // either child's props - the girl's spout is horizontal, so the two
  // silhouettes differ below the waist as well as above the neck.
  // The handle is aubergine, not wood. In wood it measured 1.13:1 against skin
  // and the trowel and his forearm came out as two parallel brown sticks -
  // in greyscale they were the same stick. Aubergine is 2.06:1 against skin
  // and is already in the palette.
  line(-8, -40, -46, -116, { stroke: INK, sw: OUTLINE * 3.6 }),
  line(-8, -40, -46, -116, { stroke: C.eggplant, sw: OUTLINE * 2 }),
  at(-52, -126, 27, 1, rect(-20, -18, 40, 36, 15, { fill: C.eggplantDark })),
  line(-34, -80, -22, -56, { stroke: C.metal, sw: OUTLINE * 2.4 }),
));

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
      name: 'kid_helper_girl', group: 'World',
      note: 'Garden helper: a girl in a straw hat, with a watering can',
      w: 512, h: 512, out: 512,
      // The pack's first person, and the loading screen's "a child about to go
      // to the garden" - docs/UI.md 6.6.
      //
      // Front-facing rather than a back view walking away, which was the other
      // way to say "about to go". A back view carries the direction better and
      // a face carries everything else: this is a game for six-to-twelve year
      // olds, and the figure has to be someone they recognise as themselves.
      // The going is carried by the gear, the hat and the fade instead.
      body: helperFigure({
        prop: wateringCanProp,
        // Hair is a rim around the face, not a mass behind it: the first pass
        // used tufts at 74 units with a radius of 48 and the head came out as
        // a mane that ate the shoulders and the raised arm both.
        hair: at(256, 150, 0, 1,
          lump([[0, 0, 90], [-62, 44, 38], [62, 44, 38]], { fill: C.hair })),
        hat: stack(
          path('M198 100 Q202 26 256 26 Q310 26 314 100 Z', { fill: C.gold }),
          rect(200, 76, 112, 26, 13, { fill: C.goldDark, stroke: null }),
          ellipse(256, 104, 136, 30, { fill: C.gold }),
          ellipse(256, 100, 118, 18, { fill: C.goldLight, stroke: null, opacity: 0.5 }),
        ),
        shorts: C.waterDark, shortsHi: C.water, shoes: C.tomato,
      }),
    },
    {
      name: 'kid_helper_boy', group: 'World',
      note: 'Garden helper: a boy with short hair, with a pot of soil',
      w: 512, h: 512, out: 512,
      // The same body as kid_helper_girl, so one placement rect in
      // docs/UI.md 6.6 is true of both.
      //
      // Bare-headed on purpose, and it is the biggest single decision in this
      // sprite. A second straw hat would have made the two children read as
      // one child with different hair, because at 250 px a 146 px gold brim is
      // the loudest shape on either figure. Losing it costs the "gardener"
      // signal the hat carries and buys three things back: an unmistakable
      // silhouette, the strongest background separation on either figure
      // (hair on grass is 4.15:1, better than any other part of either child),
      // and a whole face instead of one a brim cuts in half. The pot of soil
      // carries the gardening.
      body: helperFigure({
        prop: soilPotProp,
        // Two shapes, and the split is the whole trick. A single lump behind
        // the face cannot say "short": lumps are circles, so every version of
        // it either stopped above the eyebrows or hung past the ears in a bob,
        // and the bob is what he read as for two passes. A dome *behind* plus
        // a crescent hairline *over* the face is the flat-vector way to draw
        // short hair, and the crescent is what gives him a hairline at all.
        //
        // A cowlick was drawn and cut: an ink-outlined dark shape laid on top
        // of a dark mass shows nothing but its own outline, so it read as a
        // hairband across his head. Anything meant to be seen against the hair
        // has to break the silhouette, not sit inside it.
        hair: ellipse(256, 122, 90, 96, { fill: C.hair }),
        // Over the face, which is why it uses the hat slot. Its top is y 26 -
        // the same as the girl's hat crown - so both sprites are drawn to
        // exactly the same height and one rect in 6.6 serves both.
        hat: path('M176 154 Q176 70 256 70 Q336 70 336 154 Q336 106 256 102 Q176 106 176 154 Z',
          { fill: C.hair, stroke: null }),
        shorts: C.tomatoDark, shortsHi: C.tomato, shoes: C.waterDark,
      }),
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
