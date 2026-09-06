/**
 * The crops, four growth stages each: seed, sprout, leafy, ripe.
 *
 * Every crop is built by the same `crop()` generator and differs only in its
 * colours and the fruit it carries at the ripe stage. That is deliberate - a
 * child has to recognise "this is the same plant, further along", and four
 * separately drawn plants would not give them that.
 *
 * PlantDefinitionAsset expects exactly one more sprite than there are growth
 * stages, so a crop with three stages ships these four files and no others.
 */

import { C, INK } from '../lib/palette.mjs';
import { at, circle, ellipse, groundShadow, leaf, line, path, stack, star, veinedLeaf, OUTLINE } from '../lib/svg.mjs';

const W = 512, H = 512;
const BASE = 452; // where every plant meets the soil

/**
 * A curved stalk with a proper outline: the same path stroked twice, dark and
 * fat underneath, the fill colour thinner on top. Outlining a curve any other
 * way means describing both of its sides by hand.
 */
const stalk = (d, w, fill, ink = INK) => stack(
  path(d, { fill: 'none', stroke: ink, sw: w + OUTLINE }),
  path(d, { fill: 'none', stroke: fill, sw: w }),
);

// ---------------------------------------------------------------------------
// Fruits - the only thing that really distinguishes one ripe crop from another
// ---------------------------------------------------------------------------

const calyx = (col = C.stemDark) => stack(
  star(30, { fill: col, sw: OUTLINE * 0.8 }, 5, 0.35),
  circle(0, 0, 7, { fill: col, stroke: null }),
);

const fruits = {
  tomato: (s = 1) => at(0, 0, 0, s, stack(
    circle(0, 0, 52, { fill: C.tomato }),
    ellipse(-18, -16, 16, 12, { fill: C.tomatoLight, stroke: null, opacity: 0.75 }),
    ellipse(10, 22, 26, 16, { fill: C.tomatoDark, stroke: null, opacity: 0.45 }),
    at(0, -46, 0, 1, calyx()),
  )),

  eggplant: (s = 1) => at(0, 0, 0, s, stack(
    at(0, 6, 14, 1, ellipse(0, 0, 40, 60, { fill: C.eggplant })),
    at(0, 6, 14, 1, ellipse(-14, -18, 11, 20, { fill: C.eggplantLight, stroke: null, opacity: 0.7 })),
    at(0, 6, 14, 1, ellipse(12, 26, 20, 24, { fill: C.eggplantDark, stroke: null, opacity: 0.4 })),
    at(-10, -52, -14, 0.85, calyx()),
  )),

  // Drawn point-down, hanging off the stem the way okra actually fruits, and
  // in a pale yellow-green so it separates from the dark foliage behind it.
  okra: (s = 1) => at(0, 0, 0, s, stack(
    at(0, 0, -14, 1, stack(
      path('M0 76 C24 40 28 -14 16 -58 L-16 -58 C-28 -14 -24 40 0 76 Z', { fill: C.okraPod }),
      line(-5, 52, -9, -46, { stroke: C.okraPodDark, sw: OUTLINE * 0.6 }),
      line(9, 50, 13, -44, { stroke: C.okraPodDark, sw: OUTLINE * 0.6 }),
      at(0, -58, 0, 0.66, calyx(C.foliageDeepDark)),
    )),
  )),

  // Pechay does not fruit - the harvest *is* the head, so its "fruit" is a
  // full pak-choi bunch: pale swollen stalks with the dark leaf flaring above.
  // It has to be big, or the ripe plant is indistinguishable from the leafy one.
  pechay: (s = 1) => at(0, 0, 0, s, stack(
    at(-46, -18, -22, 1, leaf(122, 58, { fill: C.pechayDark })),
    at(46, -18, 202, 1, leaf(122, 58, { fill: C.pechayDark })),
    at(-26, -66, -46, 1, leaf(112, 50, { fill: C.pechay })),
    at(26, -66, 226, 1, leaf(112, 50, { fill: C.pechay })),
    at(0, -92, -90, 1, leaf(96, 42, { fill: C.pechayLight })),
    // Three splayed stalks rather than one solid ellipse - drawn as a single
    // mass it read as an egg sitting in the plant, which is not a vegetable.
    at(-26, 22, -9, 1, path('M-17 58 Q-21 -6 -13 -52 L13 -52 Q21 -6 17 58 Z', { fill: C.pechayStalkDark })),
    at(26, 22, 9, 1, path('M-17 58 Q-21 -6 -13 -52 L13 -52 Q21 -6 17 58 Z', { fill: C.pechayStalkDark })),
    at(0, 26, 0, 1, path('M-24 58 Q-29 -8 -18 -60 L18 -60 Q29 -8 24 58 Z', { fill: C.pechayStalk })),
    line(-2, -34, -6, 70, { stroke: C.pechayStalkDark, sw: OUTLINE * 0.7, opacity: 0.7 }),
  )),
};

// ---------------------------------------------------------------------------
// Growth stages
// ---------------------------------------------------------------------------

/** Stage 0: a seed resting in the bed, with the first pale root showing. */
function seed(cfg) {
  return stack(
    groundShadow(W / 2, BASE + 6, 54),
    at(W / 2, BASE - 26, -14, 1, stack(
      ellipse(0, 0, 40, 30, { fill: C.seed }),
      ellipse(-13, -9, 13, 9, { fill: C.seedLight, stroke: null, opacity: 0.8 }),
      ellipse(9, 9, 20, 13, { fill: C.seedDark, stroke: null, opacity: 0.45 }),
      line(-6, -22, 6, 20, { stroke: C.seedDark, sw: OUTLINE * 0.7 }),
    )),
    // The first shoot, barely out - the visible promise that a tap did something.
    at(W / 2 + 6, BASE - 52, 0, 1, stalk('M0 0 C2 -14 4 -22 2 -34', 12, cfg.stem)),
    at(W / 2 + 8, BASE - 86, -30, 0.65, leaf(56, 26, { fill: cfg.leafLight })),
  );
}

/** Stage 1: a sprout - one stalk, one pair of leaves. */
function sprout(cfg) {
  return stack(
    groundShadow(W / 2, BASE + 6, 66),
    at(W / 2, BASE, 0, 1, stalk('M0 0 C-6 -50 8 -100 2 -150', 18, cfg.stem)),
    at(W / 2 - 4, BASE - 118, -34, 1, veinedLeaf(104, 44, { fill: cfg.leaf }, cfg.leafDark)),
    at(W / 2 + 4, BASE - 96, 214, 1, veinedLeaf(96, 40, { fill: cfg.leaf }, cfg.leafDark)),
    at(W / 2 + 2, BASE - 152, 0, 1, circle(0, 0, 13, { fill: cfg.leafLight })),
  );
}

/** Stage 2: leafy and full-grown, but carrying nothing yet. */
function leafy(cfg) {
  return stack(
    groundShadow(W / 2, BASE + 6, 92),
    at(W / 2, BASE, 0, 1, stalk('M0 0 C-10 -80 12 -170 4 -262', 24, cfg.stem)),
    // Lower leaves read as older: bigger, angled down, in the darker green.
    at(W / 2 - 8, BASE - 84, -18, 1, veinedLeaf(126, 54, { fill: cfg.leafDark }, cfg.stemDark)),
    at(W / 2 + 6, BASE - 66, 198, 1, veinedLeaf(120, 50, { fill: cfg.leafDark }, cfg.stemDark)),
    at(W / 2 - 4, BASE - 160, -32, 1, veinedLeaf(132, 56, { fill: cfg.leaf }, cfg.leafDark)),
    at(W / 2 + 10, BASE - 142, 212, 1, veinedLeaf(126, 52, { fill: cfg.leaf }, cfg.leafDark)),
    at(W / 2 + 2, BASE - 236, -44, 1, veinedLeaf(96, 42, { fill: cfg.leafLight }, cfg.leaf)),
    at(W / 2 + 6, BASE - 224, 226, 1, veinedLeaf(90, 38, { fill: cfg.leafLight }, cfg.leaf)),
  );
}

/** Stage 3: ripe. The same plant as stage 2, now carrying its crop. */
function ripe(cfg) {
  const fruit = fruits[cfg.id];
  return stack(
    leafy(cfg),
    ...cfg.fruitAt.map(([x, y, s]) => at(W / 2 + x, BASE + y, 0, 1, fruit(s))),
  );
}

// ---------------------------------------------------------------------------
// Crop definitions
// ---------------------------------------------------------------------------

const CROPS = [
  {
    id: 'tomato', label: 'Tomato / Kamatis',
    leaf: C.leaf, leafDark: C.leafDark, leafLight: C.leafLight,
    stem: C.stem, stemDark: C.stemDark,
    fruitAt: [[-74, -128, 0.86], [72, -196, 0.78], [8, -104, 1]],
  },
  {
    id: 'eggplant', label: 'Eggplant / Talong',
    leaf: C.foliageWarm, leafDark: C.foliageWarmDark, leafLight: C.foliageWarmLight,
    stem: C.stemWarm, stemDark: C.stemWarmDark,
    fruitAt: [[-78, -120, 0.9], [76, -176, 0.8]],
  },
  {
    id: 'okra', label: 'Okra',
    leaf: C.foliageDeep, leafDark: C.foliageDeepDark, leafLight: C.foliageDeepLight,
    stem: C.stemDeep, stemDark: C.stemDeepDark,
    // Pods hang clear of the leaf mass rather than behind it.
    fruitAt: [[-96, -132, 0.9], [98, -190, 0.8], [10, -96, 0.95]],
  },
  {
    id: 'pechay', label: 'Pechay',
    leaf: C.pechay, leafDark: C.pechayDark, leafLight: C.pechayLight,
    stem: C.pechayStem, stemDark: C.pechayStemDark,
    fruitAt: [[0, -118, 1.42]],
  },
];

/** Every crop sprite in the pack, ready for the builder to rasterise. */
export function plantSprites() {
  const out = [];
  for (const cfg of CROPS) {
    const stages = [
      ['0_seed', seed(cfg)],
      ['1_sprout', sprout(cfg)],
      ['2_leafy', leafy(cfg)],
      ['3_ripe', ripe(cfg)],
    ];
    for (const [suffix, body] of stages) {
      out.push({
        name: `${cfg.id}_${suffix}`,
        group: 'Plants',
        note: `${cfg.label}, stage ${suffix[0]}`,
        w: W, h: H, out: 512,
        body,
      });
    }
  }
  return out;
}

export const CROP_IDS = CROPS.map((c) => c.id);
