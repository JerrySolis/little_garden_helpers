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
| Main menu preview at true size | `docs/art/menu-preview.png` |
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

79 sprites, in eight groups:

- **Plot** (7) — the soil bed watered, dry and with a planting hole; the timber
  raised-bed frame; a weed and a weed patch; a clay pot.
- **Plants** (16) — four crops (tomato, eggplant/talong, okra, pechay) at four
  stages each: seed, sprout, leafy, ripe.
- **Hints** (4) — the tap-hint discs, one per `PlotAction`: plant, water, weed,
  harvest.
- **Tools** (5) — watering can, trowel, glove, basket, seed packet.
- **Rewards** (6) — coin, star, badge, heart, sun, water drop.
- **UI** (29) — buttons, panels, meters, round icon buttons, quiz marks, a
  speech bubble, the lesson book glyph, the 1×1 white fill, and the app mark
  (`app_mark` plus the two Android adaptive-icon layers `app_icon_bg` and
  `app_icon_fg` — see "The app mark" below).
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

node preview-ui.mjs loading 0.703       # the loading screen
node preview-ui.mjs beta 0.703          # ...with the girl helper in it
node preview-ui.mjs beta-boy 0.703      # ...and with the boy
node preview-ui.mjs wall 0.703          # ...on the swappable wallpaper instead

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

## The app mark

Three sprites in the UI group are the game's identity rather than furniture,
and they are wired into Player Settings by
**Little Garden Helpers → Apply Player Settings**, not by hand:

| Sprite | Where it goes |
|---|---|
| `app_mark` | Splash-screen logo, Windows standalone icon, and the mark beside the wordmark on the Main Menu |
| `app_icon_bg` | Android adaptive icon, background layer |
| `app_icon_fg` | Android adaptive icon, foreground layer |

**No lettering, on purpose.** An icon is read at 48 dp, where a word is a grey
smear — and `resvg` renders text with whatever font the building machine
happens to have installed, which would break the pack's "byte-identical on any
machine" guarantee. The game's name goes on the Main Menu in TextMeshPro type,
where Unity owns the font.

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
