# The 2D asset pack

Little Garden Helpers ships its own sprite pack. Every sprite is drawn in code
as SVG and rasterised to PNG, so the whole pack is version-controlled, diffable,
and reproducible — re-running the build on any machine produces byte-identical
output.

> **What this is not.** These are flat vector sprites generated from shape
> primitives, not illustrated or painted artwork. They are a complete, coherent,
> shippable set for a capstone build, and they are deliberately easy to replace
> one file at a time when someone draws something better in Canva.

![Contact sheet](art/contact-sheet.png)

## Where things live

| What | Where |
| --- | --- |
| Sprite PNGs (what the game loads) | `src/LittleGardenHelpers/Assets/_Project/Art/Pack/<Group>/` |
| SVG sources (editable, diffable) | `art/svg/<group>/` |
| Machine-readable index | `art/asset-pack.json` |
| Contact sheet | `docs/art/contact-sheet.png` |
| Plot preview at true size | `docs/art/plot-preview.png` |
| Garden screen preview at true size | `docs/art/ui-preview.png` |
| Main menu preview at true size | `docs/art/menu-tip-preview.png` (the shipped card; `menu-preview.png` is the old 832 one, kept as a record) |
| Splash screen, publisher then title | `docs/art/splash-studio-mark-preview.png`, `docs/art/splash-app-mark-preview.png` |
| Loading screen, with and without a helper | `docs/art/loading-preview.png`, `docs/art/loading-beta-preview.png`, `docs/art/loading-beta-boy-preview.png` |
| Loading screen on the wallpaper | `docs/art/loading-wallpaper-preview.png` |
| Wallpaper validator | `tools/art/check-wallpaper.mjs` |
| How the sprites are laid out on screen | [UI.md](UI.md) |
| The generator | `tools/art/` |

The PNGs are **committed** (through Git LFS, like all the project's binaries).
A teammate who only wants to open the project in Unity needs nothing from this
page — they need `git lfs pull` and nothing else. Node is only needed to
*change* a sprite.

## What is in it

84 sprites, in eight groups:

- **Plot** (7) — the soil bed watered, dry and with a planting hole; the timber
  raised-bed frame; a weed and a weed patch; a clay pot.
- **Plants** (16) — four crops (tomato, eggplant/talong, okra, pechay) at four
  stages each: seed, sprout, leafy, ripe.
- **Hints** (4) — the tap-hint discs, one per `PlotAction`: plant, water, weed,
  harvest.
- **Tools** (7) — watering can, trowel, glove, basket, seed packet, and the two
  tier pips (`tier_pip_on`, `tier_pip_off`) the Market row places beside a tool
  icon, one per tier above the first ([UI.md](UI.md) §6.10). They export at
  128 px, not 256: they are shown at 52 units.
- **Rewards** (7) — coin, star, badge, heart, sun, water drop, and
  `level_badge`, the gold sprout disc for the gardener level (`docs/LEVELS.md`
  §6, §8, from the LGH-4 level spec). Its cream centre is left empty on purpose: TextMeshPro draws the
  level number on it, so no digits are baked into the art.
- **UI** (31) — buttons, panels, meters (including `meter_fill_level`, the
  gardener-level fill, which alone among the fills carries an INK outline so
  its length survives greyscale on the track), round icon buttons, quiz marks, a
  speech bubble, the lesson book glyph, the 1×1 white fill, the app mark
  (`app_mark` plus the two Android adaptive-icon layers `app_icon_bg` and
  `app_icon_fg`) and the studio mark (`studio_mark`) — see "The app mark, and
  the studio mark" below.
- **Wallpaper** (1) — `wallpaper_default`, the Loading scene's backdrop. It is the
  one sprite in the pack meant to be **replaced** rather than edited: a release
  drops a new wallpaper in and ships. [UI.md](UI.md) §6.7 has the contract a
  replacement has to satisfy, and `check-wallpaper.mjs` enforces it.
- **World** (11) — sky, hills, seamless grass and earth tiles, fence, tree, bush,
  signboard, butterfly, and the two garden helpers (`kid_helper_girl` and
  `kid_helper_boy` — the pack's only people, one body with the head, the prop
  and two colours swapped, drawn for the beta loading screen; see
  [UI.md](UI.md) §6.6).

`art/asset-pack.json` lists every sprite with its pixel size and both paths.

## Rebuilding

```sh
cd tools/art
npm install          # once per machine
node build-art.mjs           # rebuild every sprite
node build-art.mjs --sheet   # ...and refresh the contact sheet
node build-art.mjs tomato    # rebuild only sprites matching "tomato"

node preview-plot.mjs        # render the plot at the size the game shows it
node preview-plot.mjs 2      # ...at 2x, to inspect detail

node preview-ui.mjs          # render the whole garden screen at reference size
node preview-ui.mjs 0.703    # ...at an 800x1280 tablet's real pixel scale
node preview-ui.mjs 1 grey   # ...in greyscale, for the colour-blind check

node preview-ui.mjs menu 0.703          # the main menu instead of the garden
node preview-ui.mjs menu 0.703 chips=   # ...in its all-growing state

node preview-ui.mjs shop tab=sell 0.703          # the Market panel (UI.md §6.10)
node preview-ui.mjs shop tab=buy step=confirm 0.703   # ...its purchase confirmation

node preview-ui.mjs loading 0.703       # the loading screen
node preview-ui.mjs beta 0.703          # ...with the girl helper in it
node preview-ui.mjs beta-boy 0.703      # ...and with the boy
node preview-ui.mjs wall 0.703          # ...on the swappable wallpaper instead

node preview-ui.mjs splash 0.703             # the publisher logo on the real
                                             # near-black splash background
node preview-ui.mjs splash 0.703 mark=app_mark  # ...the title logo after it
node preview-ui.mjs splash 0.703 size=324    # ...at half size, the shrink test

node check-wallpaper.mjs                # is the pack wallpaper still legal?
node check-wallpaper.mjs mine.png --helper   # is a candidate one?
```

![The plot at true size](art/plot-preview.png)

**Check the previews, not just the contact sheet.** The sheet shows every
sprite at ~240 px; the plot's hint icon is 84 px and its water meter is 26 px
tall (UI.md moves them to 96 and 48), and the HUD's score icons are 64. A hint
that reads perfectly on the sheet can be mush on an actual plot — that is
exactly what happened to the first sowing
and weeding hints, and why both are now two big shapes rather than six small
ones. It happened again to `icon_book`'s ruled page lines, which is why that
sprite is three shapes.

`preview-plot.mjs` shows one plot; `preview-ui.mjs` shows the whole garden
screen, or the main menu with `menu`, laid out to [UI.md](UI.md). Both copy
their geometry from the code, so when a layout moves, move it there too or they
stop telling the truth. **That is not hypothetical:** `preview-ui.mjs` went on
drawing the pre-split badges row after the builder stopped producing it, and
nothing failed — see [UI.md](UI.md) §15.

Then let Unity reimport. `ArtPack.Refresh()` clears the editor-side name index
if you are calling it from a script in the same session.

The build only ever writes files; it never deletes. If you rename a sprite, the
old PNG and its `.meta` stay behind until you delete them by hand.

## How the style holds together

Two rules do almost all the work, and breaking either is what makes a new sprite
look bolted on:

1. **One palette.** `tools/art/lib/palette.mjs` is the only file allowed to
   contain a hex code. A sprite that needs a new colour gets a *named* colour
   there first.
2. **One authoring space.** Every sprite is drawn in a 512-unit coordinate
   space, whatever pixel size it is finally exported at, and outlined in the one
   ink colour at `OUTLINE` width. That is why a 256 px icon and a 512 px plant
   carry the same visual line weight when they sit next to each other.

Beyond that: flat fills, two-tone shading (one darker shape low, one lighter
high, neither outlined), rounded corners everywhere, and high contrast — it is
being read by children, at arm's length, on a tablet.

### Adding a sprite

Add an entry to the relevant module in `tools/art/sprites/`, returning
`{ name, group, note, w, h, out, body }`. Compose `body` from the primitives in
`lib/svg.mjs` rather than raw SVG strings, and take colours from the palette.
Then rebuild with `--sheet` and *look at the contact sheet* — it is the only
practical way to catch a sprite that is technically fine and visually illegible.

If the sprite needs words in it — which so far only `studio_mark` does —
take the glyphs from `lib/letters.mjs` and never emit an `<svg:text>`
element: `resvg` would render it with the build machine's fonts and the pack
would stop being reproducible. See "The app mark, and the studio mark".

**A filtered build truncates the manifest.** `build-art.mjs` rewrites
`art/asset-pack.json` from whatever survived the filter, so
`node build-art.mjs tomato` leaves a one-sprite manifest behind. Filter while
you iterate; run it unfiltered before you finish.

## How Unity picks it up

- `ArtImportSettings` is an `AssetPostprocessor` that gives anything landing
  under `Assets/_Project/Art/` the right import settings on its **first** import:
  Sprite, transparent, no mipmaps, repeat wrapping for `tile_*`, and 9-slice
  borders for the stretchable buttons and panels. It deliberately does nothing
  on later reimports, so your own tweaks in the Inspector survive.
- Because of that, art Unity imported *before* this script existed keeps
  whatever settings it got then — a sliced button with a zero border, for
  instance. **`Little Garden Helpers > Apply Art Import Settings`** forces the
  defaults back onto everything under `Art/`. Run it if a sliced sprite's
  corners look stretched. It overwrites Inspector tweaks, which is why it is a
  menu item and not automatic.
- `ArtPack.Load("tomato_3_ripe")` finds a sprite by bare name, wherever in the
  pack it is filed.
- `Little Garden Helpers > Build Sample Garden Scene` builds the garden scene,
  the plot prefab and all four crop assets from the pack.

The earlier code-drawn placeholder sprites and their generator have been
removed: the pack covers everything the game draws, and a menu item that
regenerated ten unused binaries was just clutter. It is in the git history if
anyone wants it back.

## The app mark, and the studio mark

Four sprites in the UI group are identity rather than furniture, and they are
wired into Player Settings by
**Little Garden Helpers → Apply Player Settings**, not by hand:

| Sprite | Where it goes |
|---|---|
| `app_mark` | Splash-screen logo #2, Windows standalone icon, and the mark beside the wordmark on the Main Menu |
| `app_icon_bg` | Android adaptive icon, background layer |
| `app_icon_fg` | Android adaptive icon, foreground layer |
| `studio_mark` | Splash-screen logo #1 — "New Normal Studio", the publisher mark |

The splash draw mode is **All Sequential**, so the two logos play one after the
other, publisher then title, 2s each. Both are square 512s so Unity draws them
at the same size and the pair reads as one sequence.

![The publisher logo on the splash](art/splash-studio-mark-preview.png)

**No lettering on the app mark, on purpose.** There are two separate reasons,
and only one of them is absolute:

1. An icon is read at 48 dp, where a word is a grey smear. This is why
   `app_mark` carries no name — the game's name goes on the Main Menu in
   TextMeshPro type, where Unity owns the font.
2. `resvg` renders `<text>` with whatever font the building machine happens to
   have installed, which would break the pack's "byte-identical on any machine"
   guarantee.

**The splash logo is the exception to (1), and never to (2).** A splash is
full-screen, so a word is legible there; and Unity's splash draws *sprites and
nothing else*, with no TextMeshPro fallback, so a name that is not baked into
the PNG appears nowhere at all. `studio_mark` therefore has "NEW NORMAL
STUDIO" in it — as hand-authored geometry from `tools/art/lib/letters.mjs`,
not as `<text>`. **No sprite in this pack may ever emit an `<svg:text>`
element.** If you need lettering, add glyphs to `letters.mjs`.

**The splash background is the pack's one hostile background.**
`m_SplashScreenBackgroundColor` is near-black (`C.splash`, #231F20), and an
INK outline on that is 1.1:1 — it is simply not there. Both marks solve it the
same way, with a light plate whose *fill* does the separating: `app_mark`'s
rounded sky plate, and `studio_mark`'s cream disc. Check any new splash art
with `node preview-ui.mjs splash 0.703`, never against the contact sheet.

`studio_mark` is drawn for that one background and is not a general-purpose
logo: its lettering is a cream fill with no outline, so on anything light the
words disappear. A light-background variant would be a second sprite.

**Two layers, on purpose.** `AndroidMinSdkVersion` is 26, and at 26+ adaptive
is the *only* icon kind Unity 6 offers for Android. The launcher owns the
silhouette — circle, squircle or teardrop, depending on the phone's skin —
masks both layers to it, and parallaxes the foreground against the background
when the icon is touched. So the two layers are drawn full-bleed with no
rounded corners of their own, and everything that must survive the mask sits
inside the middle 66% of the square. `app_mark`'s rounded plate is for the
places that are *not* masked; putting it into an adaptive layer would come out
as a small square inside a circle.

## Sliced sprites

Buttons, panels, the meter track and the speech bubble are drawn to be
stretched. Set the Image to **Sliced** in Unity; the borders are already applied
by the postprocessor. The numbers live in `ArtImportSettings.SliceBorders` and
are derived from the corner radius in `tools/art/sprites/ui.mjs` — change one
and change the other.

## Licence

The pack is original work for this project, generated by
`tools/art/build-art.mjs`. It carries no third-party asset licence and nothing
in it needs attribution in the build.
