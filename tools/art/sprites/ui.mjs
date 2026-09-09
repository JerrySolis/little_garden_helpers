/**
 * Interface furniture: buttons, panels, meters, and the small glyphs that go
 * on them.
 *
 * The buttons and panels are drawn to be sliced. Their corners are a constant
 * 48 units of the 512-unit authoring space, which is what the art postprocessor
 * turns into a sprite border - so one button stretches to any label length
 * without the corners smearing.
 */

import { C, INK } from '../lib/palette.mjs';
import { at, circle, drop, ellipse, leaf, line, path, poly, rect, stack, star, veinedLeaf, OUTLINE } from '../lib/svg.mjs';

const S = 512;
const M = S / 2;

/** Corner radius that the 9-slice border is derived from. Keep them in step. */
export const SLICE = 48;

/**
 * A chunky pressable button: a dark base plate with a lighter face sitting a
 * little proud of it. The offset is what makes it read as pressable to a child
 * rather than as a coloured rectangle.
 */
function button(fill, dark, w = S, h = 192) {
  return stack(
    rect(10, 22, w - 20, h - 32, SLICE, { fill: dark }),
    rect(10, 10, w - 20, h - 40, SLICE, { fill }),
    rect(34, 26, w - 68, 34, 17, { fill: C.white, stroke: null, opacity: 0.35 }),
  );
}

/** A soft cream card for dialogue, lessons, and quiz questions. */
function panel(w, h, { fill = C.cream, dark = C.creamDark } = {}) {
  return stack(
    rect(10, 20, w - 20, h - 30, SLICE + 8, { fill: dark }),
    rect(10, 10, w - 20, h - 40, SLICE + 8, { fill }),
    rect(38, 30, w - 76, 26, 13, { fill: C.white, stroke: null, opacity: 0.55 }),
  );
}

/** An empty meter track. The fill sprite is drawn to sit inside it. */
const meterFrame = (w = S, h = 128) => stack(
  rect(8, 8, w - 16, h - 16, (h - 16) / 2, { fill: C.creamDark, sw: OUTLINE * 1.4 }),
  rect(26, 26, w - 52, 26, 13, { fill: C.white, stroke: null, opacity: 0.4 }),
);

/** The bar that fills the track. Unity drives it with Image.fillAmount. */
const meterFill = (fill, light, w = S, h = 128) => stack(
  rect(20, 20, w - 40, h - 40, (h - 40) / 2, { fill, stroke: null }),
  rect(34, 32, w - 68, 22, 11, { fill: light, stroke: null, opacity: 0.7 }),
);

// ---------------------------------------------------------------------------
// Glyphs for the round icon buttons
// ---------------------------------------------------------------------------

const tick = (colour = C.white) =>
  path('M-96 6 L-34 68 L96 -68', { fill: 'none', stroke: colour, sw: OUTLINE * 3.4 });

const cross = (colour = C.white) => stack(
  line(-80, -80, 80, 80, { stroke: colour, sw: OUTLINE * 3.4 }),
  line(80, -80, -80, 80, { stroke: colour, sw: OUTLINE * 3.4 }),
);

const chevronLeft = (colour = C.white) =>
  path('M46 -96 L-46 0 L46 96', { fill: 'none', stroke: colour, sw: OUTLINE * 3.4 });

const playTriangle = (colour = C.white) =>
  poly([[-58, -86], [-58, 86], [90, 0]], { fill: colour, sw: OUTLINE * 2 });

const homeGlyph = (colour = C.white) => stack(
  poly([[-110, -6], [0, -104], [110, -6]], { fill: colour, sw: OUTLINE * 2 }),
  rect(-80, -14, 160, 122, 18, { fill: colour, sw: OUTLINE * 2 }),
  rect(-30, 40, 60, 68, 12, { fill: C.action, stroke: INK, sw: OUTLINE * 1.4 }),
);

// Six squared-off teeth, not eight rounded ones - the rounded version read as
// a flower, which is not a thing a child should have to disambiguate to find
// the settings.
const gearGlyph = (colour = C.white) => stack(
  ...[0, 60, 120].map((a) => at(0, 0, a, 1, rect(-40, -134, 80, 268, 12, { fill: colour, sw: OUTLINE * 1.6 }))),
  circle(0, 0, 96, { fill: colour, sw: OUTLINE * 1.6 }),
  circle(0, 0, 42, { fill: C.metalDark, sw: OUTLINE * 1.6 }),
);

const speakerBody = (colour = C.white) => stack(
  poly([[-96, -34], [-40, -34], [22, -96], [22, 96], [-40, 34], [-96, 34]], { fill: colour, sw: OUTLINE * 1.8 }),
);

const soundOn = (colour = C.white) => stack(
  speakerBody(colour),
  path('M56 -52 Q92 0 56 52', { fill: 'none', stroke: colour, sw: OUTLINE * 2.4 }),
  path('M100 -88 Q152 0 100 88', { fill: 'none', stroke: colour, sw: OUTLINE * 2.4 }),
);

const soundOff = (colour = C.white) => stack(
  speakerBody(colour),
  line(64, -52, 148, 52, { stroke: colour, sw: OUTLINE * 2.6 }),
  line(148, -52, 64, 52, { stroke: colour, sw: OUTLINE * 2.6 }),
);

const lockGlyph = (colour = C.white) => stack(
  path('M-62 -20 L-62 -66 Q-62 -122 0 -122 Q62 -122 62 -66 L62 -20',
    { fill: 'none', stroke: colour, sw: OUTLINE * 2.8 }),
  rect(-96, -24, 192, 152, 28, { fill: colour, sw: OUTLINE * 1.8 }),
  circle(0, 46, 26, { fill: C.actionDark, stroke: null }),
);

/**
 * An open book with a shoot rising out of the spine: the "learn about growing"
 * mark that goes on the Learn button.
 *
 * Three big shapes and nothing else. It is shown at 84 units on a 560-wide
 * button, which is about 59 real pixels on the floor tablet, and the first
 * draft's ruled text lines vanished at that size - the same lesson the sowing
 * hint taught. See docs/ART.md.
 */
const bookGlyph = stack(
  // Boards, drawn first so the pages sit proud of them.
  path('M-14 -70 Q-104 -110 -182 -86 L-182 104 Q-104 80 -14 116 Z', { fill: C.correctDark }),
  path('M14 -70 Q104 -110 182 -86 L182 104 Q104 80 14 116 Z', { fill: C.correctDark }),

  // Pages.
  path('M-14 -88 Q-98 -124 -166 -100 L-166 74 Q-98 50 -14 90 Z', { fill: C.cream }),
  path('M14 -88 Q98 -124 166 -100 L166 74 Q98 50 14 90 Z', { fill: C.cream }),

  // The shoot. Deliberately as heavy as the book itself, or it reads as a
  // bookmark rather than a plant.
  line(0, 96, 0, -56, { stroke: C.stem, sw: OUTLINE * 3.2 }),
  at(-8, -78, -34, 1, leaf(120, 54, { fill: C.leaf, sw: OUTLINE * 1.4 })),
  at(8, -44, 214, 1, leaf(104, 46, { fill: C.leafDark, sw: OUTLINE * 1.4 })),
);

/** A round icon button: coloured disc, glyph on top. */
const discButton = (fill, dark, glyph) => stack(
  circle(M, M + 12, 224, { fill: dark }),
  circle(M, M, 224, { fill }),
  circle(M, M - 88, 150, { fill: C.white, stroke: null, opacity: 0.22 }),
  at(M, M, 0, 1, glyph),
);

// ---------------------------------------------------------------------------
// The app's mark
// ---------------------------------------------------------------------------

/**
 * The launcher icon and the splash logo: sky, soil and a sprout on a rounded
 * square.
 *
 * Deliberately carries no lettering. An icon is read at 48 dp on a launcher,
 * where a word is a grey smear - and resvg only renders text with whatever
 * font the building machine happens to have installed, which would break the
 * pack's "byte-identical on any machine" guarantee. The game's name goes on
 * the Main Menu in TextMeshPro type instead, where it is legible and where
 * Unity owns the font.
 *
 * Three shapes, three colours: that is all that survives the shrink. The
 * sprout is the same stalk-and-two-leaves silhouette as the crops' stage-1
 * sprite, drawn larger, so the icon and the game are recognisably the same
 * drawing.
 */
const MARK_PAD = 16;      // keeps the plate's outline off the raster's edge
const MARK_RADIUS = 100;  // ~20% of the square, the Android launcher feel
const MARK_GROUND = 372;  // where the sprout meets the soil
const MARK_STALK = 'M0 0 C-8 -74 12 -150 3 -226';

/** The soil mound and the sprout standing in it, without any backing. */
const markSubject = (ground = MARK_GROUND) => stack(
  // The soil is an ellipse, not a rect: it never reaches the plate's rounded
  // corners, so the mark needs no clip path to stay inside them.
  ellipse(M, ground + 30, 172, 66, { fill: C.soil }),
  ellipse(M, ground + 12, 138, 38, { fill: C.soilLight, stroke: null }),

  at(M, ground, 0, 1, stack(
    path(MARK_STALK, { fill: 'none', stroke: INK, sw: 26 + OUTLINE }),
    path(MARK_STALK, { fill: 'none', stroke: C.stem, sw: 26 }),
  )),

  at(M - 6, ground - 172, -34, 1, veinedLeaf(168, 72, { fill: C.leaf }, C.leafDark)),
  at(M + 6, ground - 142, 214, 1, veinedLeaf(156, 66, { fill: C.leaf }, C.leafDark)),
  circle(M + 3, ground - 232, 19, { fill: C.leafLight }),
);

/** The sky plate the subject stands on, with the pack's top gloss. */
const markPlate = () => stack(
  // One plate, not the pack's usual dark-plate-under-a-proud-face: at 48 dp on
  // a launcher the lip is a single muddy pixel row, and losing it buys the
  // sprout the height instead.
  rect(MARK_PAD, MARK_PAD, S - MARK_PAD * 2, S - MARK_PAD * 2, MARK_RADIUS, { fill: C.sky }),
  rect(MARK_PAD + 46, MARK_PAD + 28, S - MARK_PAD * 2 - 92, 40, 20,
    { fill: C.white, stroke: null, opacity: 0.35 }),
);

// ---------------------------------------------------------------------------

export function uiSprites() {
  return [
    // A 1x1 white pixel. Unity's UI needs a sprite even for a flat colour fill,
    // and this is the one every plain panel and bar in the scene stretches.
    { name: 'white', group: 'UI', note: 'Flat white fill for tinted UI rectangles', w: 8, h: 8, out: 8,
      body: rect(0, 0, 8, 8, 0, { fill: C.white, stroke: null }) },

    // --- wide buttons, 9-sliceable --------------------------------------
    { name: 'button_green', group: 'UI', note: 'Confirm / go, sliceable', w: S, h: 192, out: 512,
      body: button(C.correct, C.correctDark) },
    { name: 'button_orange', group: 'UI', note: 'Primary action, sliceable', w: S, h: 192, out: 512,
      body: button(C.action, C.actionDark) },
    { name: 'button_red', group: 'UI', note: 'Cancel / quit, sliceable', w: S, h: 192, out: 512,
      body: button(C.wrong, C.wrongDark) },
    { name: 'button_blue', group: 'UI', note: 'Neutral / secondary, sliceable', w: S, h: 192, out: 512,
      body: button(C.water, C.waterDark) },
    { name: 'button_cream', group: 'UI', note: 'Quiz answer button, sliceable', w: S, h: 192, out: 512,
      body: button(C.cream, C.creamDark) },

    // --- panels ----------------------------------------------------------
    { name: 'panel_cream', group: 'UI', note: 'Dialogue and lesson card, sliceable', w: S, h: 384, out: 512,
      body: panel(S, 384) },
    { name: 'panel_wood', group: 'UI', note: 'Signboard panel, sliceable', w: S, h: 384, out: 512,
      body: panel(S, 384, { fill: C.wood, dark: C.woodDark }) },
    { name: 'panel_sky', group: 'UI', note: 'HUD strip, sliceable', w: S, h: 192, out: 512,
      body: panel(S, 192, { fill: C.sky, dark: C.skyDeep }) },

    // --- meters ----------------------------------------------------------
    { name: 'meter_frame', group: 'UI', note: 'Empty meter track, sliceable', w: S, h: 128, out: 512,
      body: meterFrame() },
    { name: 'meter_fill_water', group: 'UI', note: 'Water meter fill', w: S, h: 128, out: 512,
      body: meterFill(C.water, C.waterLight) },
    { name: 'meter_fill_growth', group: 'UI', note: 'Growth progress fill', w: S, h: 128, out: 512,
      body: meterFill(C.leaf, C.leafLight) },

    // --- round icon buttons ---------------------------------------------
    { name: 'btn_close', group: 'UI', note: 'Close', w: S, h: S, out: 256,
      body: discButton(C.wrong, C.wrongDark, cross()) },
    { name: 'btn_back', group: 'UI', note: 'Back', w: S, h: S, out: 256,
      body: discButton(C.water, C.waterDark, chevronLeft()) },
    { name: 'btn_confirm', group: 'UI', note: 'Confirm', w: S, h: S, out: 256,
      body: discButton(C.correct, C.correctDark, tick()) },
    { name: 'btn_play', group: 'UI', note: 'Play / start', w: S, h: S, out: 256,
      body: discButton(C.action, C.actionDark, playTriangle()) },
    { name: 'btn_home', group: 'UI', note: 'Home', w: S, h: S, out: 256,
      body: discButton(C.action, C.actionDark, homeGlyph()) },
    { name: 'btn_settings', group: 'UI', note: 'Settings', w: S, h: S, out: 256,
      body: discButton(C.metalDark, '#6E7B84', gearGlyph()) },
    { name: 'btn_sound_on', group: 'UI', note: 'Sound on', w: S, h: S, out: 256,
      body: discButton(C.water, C.waterDark, soundOn()) },
    { name: 'btn_sound_off', group: 'UI', note: 'Sound off', w: S, h: S, out: 256,
      body: discButton(C.metalDark, '#6E7B84', soundOff()) },
    { name: 'btn_locked', group: 'UI', note: 'Locked level or crop', w: S, h: S, out: 256,
      body: discButton(C.metalDark, '#6E7B84', lockGlyph()) },

    // --- button glyphs ---------------------------------------------------
    // No disc: this one is stamped inside a wide coloured button, which is
    // already the plate. icon_water_drop is drawn bare for the same reason.
    { name: 'icon_book', group: 'UI', note: 'Lesson / learn - open book with a shoot', w: S, h: S, out: 256,
      body: at(M, M, 0, 1.12, bookGlyph) },

    // --- quiz feedback ---------------------------------------------------
    { name: 'mark_correct', group: 'UI', note: 'Right answer stamp', w: S, h: S, out: 256,
      body: stack(
        circle(M, M, 224, { fill: C.correct }),
        circle(M, M - 84, 152, { fill: C.white, stroke: null, opacity: 0.2 }),
        at(M, M, 0, 1.25, tick()),
      ) },
    { name: 'mark_wrong', group: 'UI', note: 'Wrong answer stamp - gentle, not harsh', w: S, h: S, out: 256,
      body: stack(
        circle(M, M, 224, { fill: C.action }),
        circle(M, M - 84, 152, { fill: C.white, stroke: null, opacity: 0.2 }),
        at(M, M, 0, 1.15, cross()),
      ) },
    { name: 'star_empty', group: 'UI', note: 'Unearned star on a results screen', w: S, h: S, out: 256,
      body: at(M, M, 0, 1.4, stack(
        star(150, { fill: C.creamDark }),
        star(150, { fill: 'none', stroke: C.white, sw: OUTLINE * 0.8, opacity: 0.5 }),
      )) },
    // --- identity --------------------------------------------------------
    // Exported at 512 rather than the UI group's usual 256: these are icon and
    // splash art, and Unity would rather downscale than have Android upscale.
    //
    // Three files rather than one, because Android decides how an icon is
    // shaped and it needs the pieces separately:
    //
    //   app_mark      the whole thing on its rounded plate. The splash logo,
    //                 the Windows standalone icon, and the mark that sits
    //                 beside the wordmark on the Main Menu.
    //   app_icon_bg   flat sky, full bleed, no corners.
    //   app_icon_fg   the sprout alone, on transparency.
    //
    // The last two are the two layers of an Android adaptive icon. The launcher
    // owns the silhouette - circle, squircle, teardrop, whatever the phone's
    // skin uses - masks both layers to it, and slides the foreground against
    // the background when the icon is touched. Drawing our own rounded square
    // into that gets it masked a second time and comes out as a smaller square
    // inside a circle. Since minSdk is 26, adaptive is the *only* icon kind
    // Unity 6 offers for Android, so this is not optional.
    { name: 'app_mark', group: 'UI', note: 'App icon and splash mark - no lettering', w: S, h: S, out: 512,
      body: stack(markPlate(), markSubject()) },

    { name: 'app_icon_bg', group: 'UI', note: 'Android adaptive icon, background layer', w: S, h: S, out: 512,
      body: rect(0, 0, S, S, 0, { fill: C.sky, stroke: null }) },

    // Scaled to 0.88 about the centre so the whole sprout sits inside the
    // central 66% that every launcher mask is guaranteed to show. Anything
    // outside that band is decoration the phone is allowed to crop.
    { name: 'app_icon_fg', group: 'UI', note: 'Android adaptive icon, foreground layer', w: S, h: S, out: 512,
      body: at(M, M, 0, 0.88, at(-M, -M, 0, 1, markSubject(MARK_GROUND - 24))) },

    { name: 'speech_bubble', group: 'UI', note: 'Tip bubble, sliceable body', w: S, h: 384, out: 512,
      // The tail is filled after the panel so the panel's bottom outline does
      // not run across its mouth, then only its two sides are stroked back in.
      body: stack(
        poly([[196, 250], [268, 250], [214, 366]], { fill: C.creamDark }),
        panel(S, 330),
        poly([[192, 268], [270, 268], [214, 366]], { fill: C.cream, stroke: null }),
        path('M192 276 L214 366 L268 272', { fill: 'none' }),
      ) },
  ];
}
