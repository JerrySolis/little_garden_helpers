# The interface

How the game's screens are laid out, why, and the numbers to build them with.
Sections 2 to 5 are the garden; section 6 is every panel over it, including the
main menu.

[ART.md](ART.md) is the *pipeline* — how a sprite gets made. This is the
*surface* — how those sprites are arranged into something a seven-year-old can
operate at arm's length on a cheap tablet. If the two disagree about a sprite,
ART.md is right.

Everything here is expressed in the vocabulary `SampleGardenBuilder`'s
`MakeImage` / `MakeLabel` / `MakeButton` already take, so it transcribes
straight into `Scripts/Editor/SampleGardenBuilder.cs`. **The scene is
generated** — change the builder and re-run
`Little Garden Helpers > Build Sample Garden Scene`. Never hand-edit
`Garden.unity` (see [ARCHITECTURE.md](ARCHITECTURE.md) §4).

![The garden screen at the size a child sees it](art/ui-preview.png)

> Rebuild that image with `node preview-ui.mjs 0.703` in `tools/art` — 0.703 is
> the pixel scale an 800x1280 tablet gets. `node preview-ui.mjs 1` for the
> reference size, `node preview-ui.mjs 0.703 grey` for the colour-blind check,
> `node preview-ui.mjs menu 0.703` for the main menu (§6), and
> `node preview-ui.mjs quiz step=lesson 0.703` for the learning panel (§6.8),
> whose five steps are `pick`, `lesson`, `last`, `wrong` and `results`, and
> `node preview-ui.mjs settings 0.703` for the Settings panel (§6.9), which
> also takes `step=confirm`, `hold=0.6`, `rows=2` and `muted`, and
> `node preview-ui.mjs shop tab=buy 0.703` for the Market panel (§6.10), which
> takes `tab=sell|buy`, `state=bonus|empty|poor|t2|owned` and
> `step=confirm|menu`, and
> `node preview-ui.mjs picker 0.703` for the profile picker (§6.11), which takes
> `count=N`, `picked=i`, `corrupt=i`, `from=settings` and
> `step=teacher|edit|remove`.

What the child actually *reads* on that learning panel — every lesson page,
question, answer and explanation, and the facts behind them — is
**[LESSONS.md](LESSONS.md)**. This document sizes the well; that one writes what
goes in it.

---

## 0. Two assumptions, stated so they can be corrected

1. **Audience: roughly ages 6-12, Grade 3 reading level.** The manuscript and
   the repo both say only "children". Every type size, string length and quiz
   difficulty below is set for that band. If the beta is actually Grade 4-6
   only, the type scale can drop one step and the strings can get longer —
   **ask the adviser once and then treat it as fixed.**
2. **A plot has no "selected" state, and this document does not invent one.**
   `GardenService.Tap` acts immediately on whatever plot was touched; the only
   selection in the game is the seed packet. So the plot's job is not "am I
   chosen?" but **"what do I need right now?"**, and that is what the hint disc
   answers. Adding a plot-focus ring would mean new state in `LGH.Core`, and
   nothing asked for it.

---

## 1. The design language, taken from the mute button

`BuildMuteButton` (`SampleGardenBuilder.cs:3267`) is the quality bar. Five
rules come out of it, and everything else in this document is those five rules
applied outward.

| Rule | Why it works | Where it applies |
|---|---|---|
| **A disc is `Image.Type.Simple` with `preserveAspect`, never Sliced** | Slicing a circle smears its border | every `btn_*` sprite, every hint |
| **State changes by swapping the sprite, not by tinting** | A tint is one channel and it is colour; a swapped glyph is shape *and* colour | mute, seed packets, badge cells, quiz answers |
| **Icon-only where the icon is unambiguous; icon *and* word where it is not** | A six-year-old reads a speaker instantly and "Badges" slowly | HUD, buttons, plot hints |
| **The control owns nothing** | `MuteToggle` asks `AudioManager` for state instead of caching it, so `GardenScreen` never has to know it exists | every new control below |
| **One size for one role** | 96 means "secondary, always there"; there is no third disc size | see the size ladder |

### The size ladder

| Role | Size (reference units) | Type | Examples |
|---|---|---|---|
| Primary disc | **120 x 120** | Simple | panel close buttons |
| Secondary disc | **96 x 96** | Simple | HUD mute, plot hint |
| In-button glyph | **84 x 84** | Simple | `icon_book`, `reward_badge` |
| Chip icon | **64 x 64** | Simple | HUD points and coins |
| Hero button | **560 x 200** | Sliced | Play — the one action a screen exists for |
| Primary wide button | **560 x 140** | Sliced | Learn and Play, Next |
| Secondary wide button | **560 x 132** | Sliced | `MakersButton` on the main menu (§6.3) |
| Split wide button | **272 x 132** | Sliced | Badges, My Work |
| List / answer row | **800-860 x 120-132** | Sliced | quiz choices, badge rows |
| Cell | **180 x 200** | Sliced | seed packets |
| Unit | **320 x 320** | Simple | a garden plot |
| Market row | **860 x 212** | Sliced, PPUM 2 | §6.10 — a 160 icon and three Reading lines |
| Price pill | **200 x 140** | Sliced | §6.10 — a status plate inside a row, never a target |
| Tab | **432 x 132** | Sliced | §6.10 — Sell / Buy |

**Hero is a role, not a size someone liked.** It exists because the main menu
has exactly one thing to do, and a 140-tall button among nothing else reads as
one option out of several that were left out. It is used **once**, on
`PlayButton` (§6); a second hero button anywhere would mean two primary
actions on one screen, which is the thing the role is for ruling out. Its
in-button glyph is the 120 disc rather than the 84, for the same reason the
272-wide split buttons take the 64 — the glyph is sized to the button, and all
three pairings (64 on 132, 84 on 140, 120 on 200) leave the label well its
room.

### The type scale

Five steps, ratio ~1.2, all on the 4-grid. **There is no sixth step.** The
current build uses eleven sizes (24, 26, 28, 30, 32, 34, 38, 40, 44, 46, 52),
which is not a scale.

| Name | Size | Used for |
|---|---|---|
| **Display** | 56 | panel titles |
| **Heading** | 48 | HUD title, HUD numbers, button labels |
| **Reading** | 40 | lesson body, quiz questions and answers, the message line, weed count |
| **Label** | 32 | seed packet names, progress lines, badge detail |
| **Micro** | 28 | absolute floor; only where an icon carries the same meaning |

**Anything a child must read in order to act is Reading (40) or larger.** The
reason is in §7: 32 is 14 sp on the floor device and 40 is 18 sp, and 16 sp is
the practical minimum for this age group.

### Spacing

One step: **4**, used in multiples of 8 above 16.

| Gap | Between |
|---|---|
| 8 | an icon and its own number |
| 16 | items inside one card |
| 24 | a title and the thing it titles |
| 32 | one button row and the next |
| 40 | one screen band and the next; any panel edge margin |

### Colour

`tools/art/lib/palette.mjs` is still the only file allowed to hold a hex code.
This pass **adds no colours** — it stops the scene inventing them instead.

**The single highest-value change in this document is one line.** The art pack
has exactly one ink, `INK = #3A3226`, and every sprite in it is outlined in
that colour. The scene invented a second, lighter one:

```csharp
// SampleGardenBuilder.cs:159, as it stood then — and the same literal in
// SeedPicker.cs and AchievementsScreen.cs
private static readonly Color Ink = new Color(0.22f, 0.28f, 0.20f);   // #384733
```

Set it to the pack's own ink instead — `new Color(0.227f, 0.196f, 0.149f)` —
and **every text pair in the build gains about 1.3x contrast at once**:

| Pair | `#384733` (today) | `#3A3226` (the pack's ink) |
|---|---|---|
| on `panel_cream` | 9.17 : 1 | **11.72 : 1** |
| on `button_green` | **3.98 : 1 — fails AA** | **5.09 : 1** |
| on `button_blue` | **3.81 : 1 — fails AA** | **4.87 : 1** |
| on `button_orange` | 4.64 : 1 | **5.93 : 1** |
| on `C.sky` | 6.73 : 1 | **8.60 : 1** |

Every ratio quoted anywhere else in this document assumes the fix. Without it,
a seed packet name on a chosen green cell fails AA.

*(Shipped: `SampleGardenBuilder.cs:159` and the seven runtime views all
hold `#3A3226` now, and the comment at `:154-158` keeps the count.)*

- Ink is the only text colour on light surfaces. The "muted" variants in the
  scene today are alpha 0.45-0.65; **use 0.80** — see §8 for what 0.65
  measures.
- Cream (`panel_cream`) is the only surface text sits on. Not wood, not sky.
- Colour never carries meaning alone. Every state pair below has a second
  channel (shape, icon, size, or position) and is checked in greyscale.

---

## 2. The vertical column, re-derived

Canvas: `Screen Space - Overlay`, `ScaleWithScreenSize`, reference **1080 x
1920**, `matchWidthOrHeight = 0.5`. Positions are measured **from the canvas
centre**, as the builder's own comment does.

> **The comment at `SampleGardenBuilder.cs:~470` is stale** — it predates
> `BadgesButton` and says Learn is at -770..-650 and Message "around -800". The
> code actually puts Learn at -640..-520, Badges at -765..-655 (a **15 px** gap,
> too tight to read as two separate buttons) and Message at -880..-800. Replace
> that comment with the table below when you make the change.

### The layout

| Object | anchorMin / anchorMax | pivot | anchoredPosition | sizeDelta | Band at 1080x1920 |
|---|---|---|---|---|---|
| `HUD` | (0,1) / (1,1) | (0.5,1) | (0, -20) | (-40, 140) | **+800 .. +940** |
| `SeedPicker` | (0.5,1) / (0.5,1) | (0.5,1) | (0, -196) | (1000, 296) | +468 .. +764 |
| ` └ Caption` | (0.5,1) / (0.5,1) | (0.5,0.5) | (0, -28) | (700, 44) | **+714 .. +758** |
| ` └ Row` | (0.5,1) / (0.5,1) | (0.5,0.5) | (0, -178) | (1000, 224) | **+474 .. +698** |
| `GardenGrid` | (0.5,0.5) | (0.5,0.5) | (0, 40) | (720, 720) | rect +400..-320; **cells +380 .. -300** |
| `LearnButton` | (0.5,0) | (0.5,0.5) | (0, 446) | (560, 140) | **-584 .. -444** |
| `BadgesButton` | (0.5,0) | (0.5,0.5) | **(-144, 278)** | **(272, 132)** | **-748 .. -616** |
| `ProgressButton` | (0.5,0) | (0.5,0.5) | **(144, 278)** | **(272, 132)** | **-748 .. -616** |
| `MessagePanel` | (0.5,0) | (0.5,0.5) | (0, 110) | (760, 140) | **-920 .. -780** |

**Badges and Progress share the one band.** The split is horizontal — 272 + 16
+ 272 is the same 560 the Learn button above occupies — so every band and every
gap on this page is the same number it was before the Progress panel existed.
That is the whole reason the row was split rather than a fourth one added: the
envelope arithmetic below has no 164 units to give. See §6 for the two buttons'
own geometry.

`PlotFx`, `QuizPanel`, `BadgesPanel`, `ProgressPanel`, `MainMenuPanel` and
`AchievementToast` are full-screen stretches and take no position. **Build
order is load-bearing** (ARCHITECTURE.md §3): HUD, SeedPicker, GardenGrid,
MessagePanel, LearnButton, BadgesButton, ProgressButton, PlotFx, QuizPanel,
BadgesPanel, ProgressPanel, **MainMenuPanel**, AchievementToast.

**The menu goes after the other three panels and before the toast**, and that
is not arbitrary. `GardenScreen.Start` calls `CheckAchievements()` *before* it
leaves Boot, so a badge the profile already qualified for can be announced
while the menu is the thing on screen. The toast has to be the last sibling or
it drops in behind the menu card.

### What changed and why

- **The seed picker is now top-anchored, not centre-anchored.** Centred, its
  distance below the HUD swings by 170 units across the devices we ship to. Top-
  anchored it is **42 px below the HUD on every one of them**, which is what
  makes "the packets live under the title bar" a thing a child can learn once.
- **The grid moved from +60 to +40** and the cells stayed 320 with 40 spacing.
  See the envelope arithmetic below for why +40 and not +60.
- **The Learn/Badges gap went from 15 to 32**, and the message got a card so it
  is not floating text on garden art.

### Device check

`scale = sqrt(W/1080) * sqrt(H/1920)`; the canvas in reference units is
`screen / scale`.

| Device | Screen | scale | Canvas (ref units) | half-width | half-height |
|---|---|---|---|---|---|
| Reference | 1080 x 1920 | 1.0000 | 1080 x 1920 | 540.0 | 960.0 |
| Tall phone (20:9) | 1080 x 2400 | 1.1180 | 966.0 x 2146.6 | 483.0 | 1073.3 |
| Budget tablet (16:10) | 800 x 1280 | 0.7027 | 1138.5 x 1821.5 | 569.2 | 910.8 |

Vertical gaps that the layout produces, in reference units:

| Gap | Reference | Tall phone | Budget tablet |
|---|---|---|---|
| HUD bottom → caption top | 42 | 42 | 42 |
| caption bottom → packet row top | 16 | 16 | 16 |
| packet row bottom → grid cells top | 94 | 207.3 | **44.7** |
| grid cells bottom → Learn top | 144 | 257.3 | 94.7 |
| Learn → button row | 32 | 32 | 32 |
| button row → Message | 32 | 32 | 32 |
| Message → screen bottom | 40 | 40 | 40 |

**44.7 is the tightest gap in the design** (the current build's equivalent is 39
on the reference device with a packet selected, and it was the one the old
comment called out). Everything clears 40.

The big empty band between the plots and the buttons on a tall phone is not
dead space in the game — the world canvas draws grass, fence and set dressing
there. `preview-ui.mjs` renders flat sky because it only knows about the UI
canvas.

### The supported aspect envelope, and the 4:3 fallback

Solving the two constraints — grid top must clear the packet row by 40, grid
bottom must clear Learn by 40 — for the grid's `anchoredPosition.y` gives:

```
y ≤ half_h − 866        (clear the packets)
y ≥ 896 − half_h        (clear the Learn button)
```

| Aspect | half-height | Allowed y |
|---|---|---|
| 20:9 (0.450) | 1073.3 | −177.3 … 207.3 |
| 16:9 (0.563) | 960.0 | −64 … 94 |
| 16:10 (0.625) | 910.8 | −14.8 … 44.8 |
| **4:3 (0.750)** | 831.4 | 64.6 … **−34.6 — empty** |

**y = 40** satisfies every row except 4:3. So:

> **Supported portrait envelope: aspect 0.45 to 0.625.** That covers
> 1080x1920, 1080x2400, 800x1280 and 1200x1920 — every device the beta is
> likely to meet. A **4:3 portrait tablet is out of the envelope**: it gives
> the canvas only 1663 reference units of height, and no fixed layout with
> 320 px plots survives it.

If a 4:3 tablet does turn up, the drop-in fix is smaller plots — verified
against all four aspects above:

```
GridLayoutGroup.cellSize = (280, 280)   spacing = (40, 40)
GardenGrid  anchoredPosition = (0, 5)   sizeDelta = (600, 600)
```

Nothing else moves. The cost is plots 12.5% smaller (still 125 dp on the
phone), and slightly more empty sky at 16:9.

---

## 3. HUD

`panel_cream` replaces the `white` sprite tinted `(0.99, 0.96, 0.88, 0.95)`.
Not `panel_sky`: `panel_sky`'s fill **is** `C.sky`, the same colour the world
canvas paints behind it, so it would be an invisible bar.

The two 24 px caption words ("points", "coins") are **deleted** and replaced by
the reward icons the `FeedbackLayer` already flies into those counters — so the
coin that flies out of a harvested plot lands next to a coin.

| Child | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `HUD` | (0,1)/(1,1) | (0.5,1) | (0, -20) | (-40, 140) | `panel_cream`, **Sliced**, `pixelsPerUnitMultiplier = 2`, colour white, `raycastTarget = false` |
| `Title` | (0,0.5) | (0.5,0.5) | **(198, 0)** | (340, 110) | TMP **48**, Left, Ink, "My Garden" |
| `MuteButton` | (0,0.5) | (0.5,0.5) | (440, 0) | (96, 96) | **unchanged — do not touch** |
| `PointsIcon` | (1,0.5) | (0.5,0.5) | (-360, 0) | (64, 64) | `reward_star`, Simple, `preserveAspect`, raycast off |
| `Points` | (1,0.5) | (0.5,0.5) | (-262, 0) | (116, 110) | TMP 48, **Right**, Ink |
| `CoinsIcon` | (1,0.5) | (0.5,0.5) | (-156, 0) | (64, 64) | `reward_coin`, Simple, `preserveAspect`, raycast off |
| `Coins` | (1,0.5) | (0.5,0.5) | (-70, 0) | (92, 110) | TMP 48, **Right**, **Ink** (was gold) |
| `PointsCaption`, `CoinsCaption` | — | — | — | — | **delete** |

`pixelsPerUnitMultiplier = 2` is required, not cosmetic: `panel_cream`'s
9-slice border is 80 px top and bottom (160 total) and the HUD is only 140 tall,
so at PPUM 1 the two borders overlap and the panel renders wrong. PPUM 2 halves
them to 40 each.

### Two bugs this fixes

**The title is currently drawn off the left edge of the screen.** `MakeLabel`
always sets `pivot = (0.5, 0.5)`, but the comment above the call does its
arithmetic as though the pivot were 0. With `anchoredPosition.x = 28` and
`sizeDelta.x = 340`, the rect runs from HUD-local **-142** to 198 — i.e. from
canvas x -662, which is 122 units past the canvas's left edge at -540. The
label is left-aligned, so roughly "My G" is cut off. **198 is the value that
puts the rect where the comment says it is** (HUD-local 28..368).

**The coin number fails contrast.** `(0.72, 0.55, 0.10)` on the cream HUD is
**2.83:1** — under AA even for large text. Ink is 11.6:1 on the cream HUD. The coin
identity moves to the icon, where colour belongs.

### The horizontal arithmetic

HUD width is `canvas width - 40`. Left-anchored children keep their HUD-local
positions on every device; right-anchored children keep their distance from the
HUD's right edge. The only thing that can collide is the right-hand group
sliding left into the mute disc as the HUD narrows.

Distances back from the HUD's right edge (these are device-independent, which
is the whole point of anchoring right):

```
             margin  24
coins number     24 …116   (92 wide)   anchoredPosition.x = −70
                  8
coin icon       124 …188   (64)        anchoredPosition.x = −156
      chip gap  16
points number   204 …320   (116)       anchoredPosition.x = −262
                  8
star icon       328 …392   (64)        anchoredPosition.x = −360
```

The leftmost pixel of the score group is therefore always **392 from the HUD's
right edge**, and that single number is what has to clear the mute disc:

| Device | HUD width | Mute disc, canvas x | Star icon left, canvas x | Clearance |
|---|---|---|---|---|
| Reference | 1040 | -128 .. -32 | +128 | **160** |
| Tall phone | 926 | -71 .. +25 | +71 | **46** |
| Budget tablet | 1098.4 | -177.2 .. -81.2 | +157.2 | **218** |

The tall phone is the binding case, exactly as the original comment said, and
46 px of clearance is within a hair of the 48 the current build already has. The title rect
ends at HUD-local 368 and the mute disc starts at 392 — **24 px, on every
device**, because both are left-anchored.

**Longest string.** At TMP 48 a digit is about 27 units. The points rect at 116
holds **four digits**; the coins rect at 92 holds **three**. Coins accrue
slowly (50 is a badge target), so three is right, and a right-aligned number
that outgrows its rect grows leftward into its own icon rather than off the
panel. If a beta profile does pass 999 coins, widen the coins rect to 116 and
drop the chip gap from 16 to 8 — the 392 stays 392.

> **Amended by §6.10.** The market makes 999 coins reachable, so the widening
> is now part of LGH-9. The sum is **408, not 392** (+24 − 8), and the tall
> phone's clearance falls from 46 to **30**. The new positions are coins −82,
> coin icon −180, points −278, star −376. §6.10 carries the arithmetic.

---

## 4. SeedPicker

The picker already does the single most important thing right — the chosen
packet is marked by **scale and a tick**, not by colour. This pass adds a third
channel and makes the crop names readable.

| What | Value |
|---|---|
| `SeedPicker` root | anchor/pivot (0.5,1); `anchoredPosition` (0, -196); `sizeDelta` (1000, 296) |
| `Caption` | anchor (0.5,1); `anchoredPosition` (0, -28); `sizeDelta` (700, 44); TMP **36**, Center, `#293D2E`; "Choose a seed" |
| `Row` | anchor (0.5,1); `anchoredPosition` (0, -178); `sizeDelta` (1000, 224) |
| `HorizontalLayoutGroup` | spacing 24, MiddleCenter, no child control or expand — **unchanged** |

In `SeedPicker.cs`:

| Field / element | From | To |
|---|---|---|
| `cellSize` | (180, 180) | **(180, 200)** |
| `selectedScale` | 1.12 | 1.12 — unchanged |
| Cell `Icon` | anchor (0.5,1), pos (0,-14), size (110,110) | anchor/pivot (0.5,1), pos **(0,-8)**, size **(104,104)** |
| Cell `Name` | anchor (0.5,0), pos (0,12), size (164,40), TMP 26 | anchor (0.5,0), pivot (0.5,0.5), pos **(0,56)**, size **(164,48)**, TMP **32** |
| Cell `Chosen` | (1,1), pos (-4,-4), size (56,56) | (1,1), pos (-4,-4), size **(58,58)** |
| Cell background sprite | always `cellSprite` | `cellSprite` when not chosen, **new `selectedCellSprite` when chosen** |

Set `cellSprite = button_cream` and `selectedCellSprite = button_green`. That
is one new `[SerializeField] Sprite` and one line inside the existing `Select`
loop — the same sprite-swap idiom as the mute button, so the chosen packet now
carries **size + tick + fill**, three channels, none of which is colour alone.

**Why the name sits at 56 and not lower.** `button_cream` is drawn with a dark
base plate occupying the bottom ~15.6% of its height; on a 200-tall cell that
is 31 units. The name's band is 120..168 from the cell top, which clears both
the plate below and the 104 px icon above by 8.

**Caption position.** The caption always lands at least +664 above the canvas
centre on every supported aspect, and the world canvas's horizon is fixed at
+400 — so it is always drawn on sky. Ink-dark on `C.sky` is 7.93:1.

**A hard limit worth writing down:** four packets at 180 wide with 24 spacing
is 792 units. The tall phone's canvas is 966 wide, so a **fifth crop (996
units) would be clipped**. If a fifth crop is ever added, drop `cellSize.x` to
150 or put the row in a horizontal `ScrollRect`.

---

## 5. GardenGrid — the plot's furniture

The plot art is settled and untouched: soil, dry overlay, hole, weeds, plant,
frame all stay exactly as they are. What changes is the four pieces of
interface stacked on top of them.

`GridLayoutGroup` is unchanged: `cellSize (320,320)`, `spacing (40,40)`, 2
fixed columns, MiddleCenter.

Positions are in the 320 x 320 prefab, and every one of these is created
**after** `Frame` in `CreatePlotPrefab`, so they draw over it.

| Child | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `WaterMeter` | (0.5,1) | (0.5,1) | (0, -14) | **(192, 48)** | **`meter_frame`**, `Image.Type.Simple`, `preserveAspect = false`, raycast off |
| ` └ Fill` | stretch | — | offsets 0 | — | **`meter_fill_water`**, Filled / Horizontal / Left, `fillAmount` driven by the view |
| `Hint` | **(1,0)** | **(1,0)** | **(-14, 14)** | **(96, 96)** | `hintSprites[]`, Simple, `preserveAspect`, raycast off |
| `WeedBadge` | (0,1) | (0,1) | (14, -76) | (76, 64) | **new** — `panel_cream`, Sliced, `pixelsPerUnitMultiplier = 4`, raycast off |
| ` └ WeedCount` | stretch | — | offsets 0 | — | TMP **40**, Center, **Ink** |

Resulting geometry inside the plot, in plot pixels from the top-left:

```
water meter   x  64…256   y  14… 62
weed badge    x  14… 90   y  76…140      (14 below the meter)
hint disc     x 210…306   y 210…306      (bottom right, on bare soil)
plant         x  40…280   y  68…308
```

### Why each change

**The meter becomes real art at its true aspect.** Today it is two `white`
quads tinted `(0.20,0.24,0.28,0.55)` and `(0.35,0.68,0.95)` at 220 x 26 — a
26-unit bar is **3.1 mm** on the floor tablet, which is not a thing a child
reads. `meter_frame` and `meter_fill_water` have been in the pack unused since
it was built. The catch is that **`Image.Type.Filled` does not slice**: the
sprite is drawn whole and revealed, so a 512 x 128 source stretched into a
220 x 26 rect squashes its rounded caps by 2.1x. **192 x 48 is exactly 4:1, the
source's own aspect**, so nothing distorts, `Type` stays Simple on the frame,
and the bar is 6.5 mm tall.

The fill sprite is authored inset inside the same 512 x 128 space as the frame,
so stretching both to the same rect stacks them correctly with no offsets.

`GardenPlotView.Refresh` already does
`waterFill.transform.parent.gameObject.SetActive(hasPlant)`, and the parent is
still the frame — **no C# change is needed for the meter.**

**The hint disc moves to the bottom right and grows to 96.** At the top right
it now collides with the taller meter, and at every stage past sprout it covers
the crop — which is the one thing on screen the game is teaching. In the bottom
right it sits on bare soil at all four stages, at maximum contrast, and never
hides a tomato. It grows from 84 to 96 to match the secondary-disc size and
because it is the single most important "what do I do next" signal on the
screen. The pulse animation in `TickHintPulse` is unchanged.

Trade-off to watch in playtest: the bottom-right corner is where a right-handed
child's own finger lands. If observation shows children covering the hint as
they reach, move it to the bottom **left** and the weed badge to the top right.

**The weed count gets a chip, because the number is currently invisible.** Green
`(0.36,0.52,0.16)` on `C.soil` measures **1.28:1**. Cream text would fix it on
soil (5.18:1) and fail on the weed sprite (2.64:1). A cream chip with Ink text
is **11.7 : 1 regardless of what is behind it**, and it reads as a count badge,
which is the right idiom. The existing `weedLabel` becomes a child of it and
`RefreshWeeds` toggles the badge's GameObject instead of the label's — one
changed line.

Its `anchoredPosition.x` also fixes the same pivot slip as the HUD title: at
`(14, -52)` with a centred pivot the label's rect runs from **-28**, off the
left edge of the plot.

### Considered and rejected: a growth meter

`meter_fill_growth` exists and stays unused, deliberately.

A second 48-unit bar plus its 8 px gap takes 104 of the plot's 320 units.
Anywhere it fits, it covers either the plant's crown or its base. And the
information is already on screen in the strongest possible form: the plant
sprite itself changes through seed → sprout → leafy → ripe. A bar that
duplicates the sprite, costs a per-plot graphic rebuild on the shared tick, and
takes a fifth of the plot is a bad trade.

**Where `meter_fill_growth` should be used instead: the Progress panel** that
[NEXT_TASKS.md](NEXT_TASKS.md) §3 already scopes. There it can be wide, it has
room for a label, and it is answering a question the garden screen does not.

---

## 6. The rest of the canvas

### MessagePanel (was a bare `Message` label)

A 38 px sentence floating on garden art, for two seconds, over whatever happens
to be behind it. Ink on grass is 5.94:1, but the panel changes with the world
art and nothing guarantees it.

| Child | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `MessagePanel` | (0.5,0) | (0.5,0.5) | (0, 110) | (760, 140) | `panel_cream`, Sliced, `pixelsPerUnitMultiplier = 2.5`, raycast off, **starts inactive** |
| ` └ Message` | stretch | — | offsetMin (32,16), offsetMax (-32,-16) | — | TMP **40**, Center, wrap **true**, Ink |

Two lines in `GardenScreen`: `ShowMessage` activates the panel, and the branch
in `Update` that clears the text deactivates it. The panel appearing *is*
feedback — an empty cream bar sitting there permanently is clutter.

**Longest string:** "It is still growing. Come back soon!" — 36 characters. At
TMP 40 that is about 690 units against 696 available, so it just fits on one
line, and the 108 units of vertical room hold two 48-unit lines if a future
string is longer.

### LearnButton, BadgesButton and ProgressButton

Text-only buttons for children who are still learning to read. All three get a
glyph. `reward_badge` already exists; `icon_book` is new (§9); `tool_glove` is
already in the pack and unused until now.

**Badges and Progress share one row.** A third full-width button plus its 32
gap costs 164 units, and the only place that can come from is the
grid-to-Learn gap — which §2 shows is already the binding constraint on the
supported aspect envelope, so a fourth row would narrow the envelope rather
than cost nothing. 272 + 16 + 272 is the same 560 the row above occupies, so
the bottom of the screen still reads as one column.

| | LearnButton | BadgesButton | ProgressButton |
|---|---|---|---|
| sprite | `button_green`, Sliced | `button_orange`, Sliced | `button_blue`, Sliced |
| anchor / pivot | (0.5,0) / (0.5,0.5) | (0.5,0) / (0.5,0.5) | (0.5,0) / (0.5,0.5) |
| anchoredPosition | (0, 446) | **(-144, 278)** | **(144, 278)** |
| sizeDelta | (560, 140) | **(272, 132)** | **(272, 132)** |
| icon | `icon_book`, anchor (0,0.5), pos (86,0), size (84,84), Simple, `preserveAspect`, raycast off | `reward_badge`, pos **(44,0)**, size **(64,64)** | `tool_glove`, pos **(44,0)**, size **(64,64)** |
| label rect | offsetMin (148, 16), offsetMax (-32, -16) | offsetMin **(88, 14)**, offsetMax **(-16, -14)** | offsetMin **(88, 14)**, offsetMax **(-16, -14)** |
| label | TMP **48**, Center, Ink, **"Learn and Play"** | TMP **40**, Center, Ink, **"Badges"** | TMP **40**, Center, Ink, **"My Work"** |

The two split buttons drop to **Reading 40** and to the **64 chip-icon glyph**
because the label well is 168 units instead of 380. At Heading 48 with an 84
glyph the well is 148 units and neither word fits. 40 is still at or above 18
sp on every device in §7, so nothing crosses the readability floor.

**"My Work", not "Progress".** Progress fails the same Grade 3 test that spells
the ampersand out as "and", and at Reading 40 it is also wider than the well.
The panel carries the same two words as the button, so a child never has to
work out that what opened is what they tapped. If the panel needs the
manuscript's own word for the defence, "My Progress" fits the card title at
Display 56 — change both together, never one.

`MakeButton` currently hard-codes the label insets to `(28,12)/(-28,-12)`. It
needs one optional `leftInset` parameter (default 28) so the label can be
pushed clear of the icon. "Learn and Play" at 48 is about 336 units against 380
available.

**Spell the ampersand out.** "&" is not a Grade 3 character; "and" is read
faster and takes 20 more units. If the label ever needs to be shorter, cut it
to **"Learn"** rather than shrinking the type — the book glyph carries the rest.

### QuizPanel

The backdrop stays a full-screen `white` quad at `(0.10, 0.16, 0.12, 0.55)`
with `raycastTarget = true`. That is a screen of alpha blending, which this
canvas otherwise bans — but it is only alive while a panel is open, the screen
behind it is static, and **it is what stops a child hitting a plot through the
quiz**. Do not "optimise" it away.

The card grows from 1360 to **1540** to fit legible type. That still leaves 61
units of margin even on a 4:3 canvas.

> **§6.8 makes this card 900 on two of its steps — `Pick` and `Results` — and
> adds a fifth step in front of the four below.** Every band in this table is
> the 1540 case. Build the height as a field the render sets, not as a constant,
> or the picker and the score page come out with two thirds of the card empty.

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `Card` | centre | (0, 0) | **(940, 1540)** | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -74) | (620, 80) | TMP **56**, Center, Ink |
| `Progress` | (0.5,1) | (0, -156) | (720, 48) | TMP 32, Center, **Ink at 0.80 alpha** |
| `CloseButton` | (1,1) | (-72, -72) | **(120, 120)** | `btn_close`, **Simple**, `preserveAspect` |
| `Body` | (0.5,1) | (0, -416) | (800, 420) | TMP **40**, Top, wrap, Ink |
| `Choice_0/1/2` | centre | (0, 40 - i*152) | (800, 132) | **`button_cream` — all three**, Sliced |
| ` └ Key` | (0,0.5) of choice | (56, 0) | (64, 64) | TMP 40, Center, Ink 0.80; "A" / "B" / "C" |
| ` └ Label` | stretch | offsetMin (104,14), offsetMax (-32,-14) | — | TMP **40**, Center, wrap, Ink |
| `FeedbackMark` | (0.5,0) | (-350, 280) | (110, 110) | Simple, `preserveAspect` |
| `Explanation` | (0.5,0) | (68, 280) | (664, 152) | TMP **40**, Center, wrap, Ink |
| `Star_0/1/2` | centre | ((i-1)*160, -60) | (140, 140) | `preserveAspect` |
| `NextButton` | (0.5,0) | (0, 110) | (560, 140) | `button_green`, label TMP 48 |

Card-local bands, top to bottom: title +656..+736, progress +590..+638, body
+144..+564, choices +106..-26 / -46..-178 / -198..-330, the explanation row
-414..-566 (with the mark beside it, not above it), Next -590..-730, and 40
units of margin at the bottom.

**Three colours on the three answer buttons is a bug, not a style.** Choice 2 is
`button_green`, which is the game's "correct" colour — before the child has
chosen. `mark_wrong` is `C.action` orange, which is choice 1's colour. Under
deuteranopia the orange and green choices converge, so the only two that a
colour-blind child can tell apart are also the two carrying false meaning.

Neutral cream answers fix that **and fix the existing tint mechanism for free**:
`QuizScreen.Tint` multiplies `CorrectTint (0.72,0.90,0.66)` and
`WrongTint (0.96,0.74,0.72)` into the button graphic. On a coloured base that
multiply muddies; on cream it reads true — 8.32:1 and 7.26:1 with Ink. **No
change to `QuizScreen.cs` is needed**, only the sprite in the builder.

The mark moves beside the explanation rather than above it because in the
Feedback step the choices, the mark, the explanation **and** the Next button are
all on screen at once — and at the current card size the mark (-335..-225)
already overlaps Choice_2 (-325..-195).

### BadgesPanel

**The cabinet scrolls.** The catalogue is **13** (`Scripts/Editor/AchievementContent.cs`)
and a fixed grid cannot hold it: 13 x 120 + 12 gaps of 10 = **1680** against a
1300 grid, so badges 12 and 13 draw outside the card entirely and badge 11
starts on its bottom edge. Meanwhile `AchievementsScreen` writes "*{earned}* of
13 badges earned", so the summary counts three goals a child cannot reach. The
fix is a `ScrollRect` on `BadgeGrid`, which is the item `LEVELS.md` §14 O5
already decided ("ScrollRect first, `[S]`") and §4.2 already made a blocker.
**The card does not grow and nothing moves on any other screen.**

> **Why the card cannot grow instead.** The overhead above and below the grid is
> 240 (title, summary, margin), so 13 rows want a **1920** card. §2's floor
> device gives the canvas 1821.5 units, a half-height of 910.8 — a card may not
> exceed **1821**, and the tallest one the game ships is the teacher picker at
> 1736. 1920 is 99 over the hard ceiling. There is no version of "make it
> taller" that works, and the next badge would break it again anyway.

#### The layout

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `Card` | centre | (0,0) | **(960, 1540)** — unchanged | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -74) | (620, 80) | TMP **56**, Center, Ink |
| `Summary` | (0.5,1) | (0, -156) | (720, 48) | TMP 32, Center, **Ink 0.80** |
| `CloseButton` | (1,1) | (-72,-72) | **(120,120)** | `btn_close`, Simple |
| **`BadgeScroll`** *(new)* | (0.5,1), pivot (0.5,1) | (0, -212) | **(880, 1230)** | `ScrollRect` + `RectMask2D` + a transparent `Image` |
| ` └ BadgeGrid` | (0.5,1), pivot (0.5,1) — **unchanged** | **(0, 0)** | **(880, h)**, `h` set by `Rebuild` | `GridLayoutGroup`, cell **(860, 120)**, spacing (0, 10), 1 column, UpperCenter |

`BadgeGrid` is the same object it was, with the same `GridLayoutGroup` and the
same cells — `AchievementsScreen`'s `grid` reference does not change meaning. It
gains a parent and loses its fixed height.

Card-local bands, measured from the card's centre as everything in §6 is:
title +736..+656, summary +638..+590, scroll viewport **+558 .. -672**, and
**98 of cream below the mask edge** before the card ends at -770. That lip is
load-bearing, not slack — see below.

#### 1230, not 1300, and that is the whole design

A `ScrollRect` is only as good as its affordance. Content below an edge that
gives no cue is not discovered, and a primary-school child will not go looking:
they will read the ten rows in front of them and close the panel. So the
viewport is sized to **cut a row in half rather than land in a gap**.

```
rows sit at        top = (n-1) * 130,  bottom = top + 120
viewport 1300  ->  ends at 1300, inside the 1290..1300 gap   -> looks complete. WRONG.
viewport 1230  ->  ends 60 into row 10's 120                 -> row 10 is halved.
```

At rest the child sees **nine whole rows and the top half of row 10**: its icon
sliced through the middle, its `Title` line readable (the title band is 2..54
*above* the cell's centre, so it survives), its `Detail` line gone. A row that
is visibly cut in half is the strongest "there is more" signal in interface
design and it needs no new art, no arrow, no scrollbar and no words. The 98-unit
cream lip below it is what makes the cut legible as a cut: if the mask edge sat
on the card edge you could not tell clipping from cropping.

Scroll range is 1680 − 1230 = **450**. At the bottom, row 4 is cut at the *top*
by the same mechanism, which is the matching "there is more above" cue.

`ScrollRect` settings, all of them:

| Field | Value | Why |
|---|---|---|
| `horizontal` | false | one column |
| `vertical` | true | |
| `movementType` | `Elastic`, `elasticity` 0.1 | an over-drag springs back, so even an accidental touch says "this moves" |
| `inertia` | true, `decelerationRate` **0.135** | Unity's default flick feel; a child's flick is not precise |
| `scrollSensitivity` | **30** | the mouse wheel on the Windows standalone (Ch. I claims computers) |
| `viewport` | `BadgeScroll`'s own `RectTransform` | |
| `content` | `BadgeGrid` | |
| `verticalScrollbar` | **none** | a 12-unit bar would force the viewport to 840 and the cell to 820, and no six-year-old reads a scrollbar |

Two things that are easy to get wrong:

- **`RectMask2D`, not `Mask`.** `Mask` costs a stencil pass and two extra draw
  calls; `RectMask2D` costs none. On the i3 / 4 GB floor this panel should stay
  at the draw-call count it has today.
- **The viewport needs a raycast target of its own.** Cells are `Image`s so a
  drag that starts on one bubbles up to the `ScrollRect`, but a drag starting in
  a 10-unit gap hits the `Card` behind — which is the ScrollRect's *ancestor*,
  so the event never reaches it and the list refuses to move. Put an `Image` on
  `BadgeScroll` with `ArtPack.Load("white")`, `color = (1,1,1,0)` and
  `raycastTarget = true`. One transparent quad; uGUI does not alpha-test
  raycasts, so it catches everything.

#### Content height is set, not fitted

**Do not use a `ContentSizeFitter`.** `Rebuild` destroys the old cells with
`Destroy`, which Unity defers to end of frame, so for one frame the grid holds
26 cells and a fitter would size the content for all of them — and the scroll
position lands wherever that leaves it. `Rebuild` already knows the count, so it
sets the number:

```
grid.sizeDelta = new Vector2(880, n * 120 + (n - 1) * 10);   // n = definitions.Count
scrollRect.verticalNormalizedPosition = 1f;                  // always open at the top
```

**Always open at the top, and never re-order the list.** Earned-first sorting
was considered and rejected: it moves a badge between one visit and the next, so
the child's "my star is at the top" stops being true, and earned is already
carried by the green cell, the icon and the missing progress count. Spatial
stability is worth more than saving one drag.

#### Inside a cell (`AchievementsScreen.BuildCell`) — unchanged

| Element | Change |
|---|---|
| background | earned → **`button_green`**; locked → `button_cream`; **colour stays white — drop the 0.55 alpha**; **`pixelsPerUnitMultiplier = 2`** — see below |
| `Icon` | anchor (0,0.5), pivot (0,0.5), pos (24,0), size **(88,88)**; `reward_*` when earned, `btn_locked` when not |
| `Title` | offsetMin (132, 2), offsetMax (-24, 54); TMP **40**, Left, **Ink at full opacity** |
| `Detail` | offsetMin (132, -54), offsetMax (-24, -2); TMP **32**, Left, **Ink at full opacity** |

The `Muted` colour — Ink at 0.45 over a cell already at 0.55 alpha — measures
**2.27:1**, so a locked badge's "what to do next" text is currently unreadable,
which defeats the whole point of showing locked badges. Locked/earned is now
carried by the cell sprite, the icon, and the `(3 / 10)` progress: three
channels, no contrast risk.

> **And the contrast is not the only thing wrong with that line — the cell is
> also drawing a button outline through it.** `button_cream` and `button_green`
> both carry a **64-unit** 9-slice border, so a 120-tall cell asks for 128 units
> of border in a 120-unit rect; Unity scales both to fit and the sprite's face
> outline lands at **28** from the cell's bottom, straight through the `Detail`
> capitals at 22 … 44. **Set `pixelsPerUnitMultiplier = 2` on the cell
> background — on *both* branches, earned and locked**, because the two sprites
> carry the same border and an earned badge would otherwise be the only row
> left struck through. Borders 32, nothing clamps, the outline drops to 15.
> One line, and it applies equally to §6.1's maker row and §6.9's settings row,
> which are the same 120-tall cell. Found by rendering §6.9; the full
> arithmetic is there, and **one glance at the live Badges panel confirms it
> before anyone files it** — the reasoning is Unity's documented border-clamping
> behaviour plus §6's own rect numbers, not a measurement on the device.

#### Two detail lines already truncate, and this fix does not cause it

`Detail` is `NoWrap` + `Ellipsis` in a **704**-unit well (860 − 132 − 24). At the
project's 0.48 em per character (§6.2's `wrap`), TMP 32 gives 15.36 units a
character, so the well holds about **45 characters**. Two locked lines are over
it today, and both lose the progress count that is the reason the line exists:

| Badge | Locked line | chars | units | shown |
|---|---|---|---|---|
| `full-basket` | `Harvest every kind of vegetable at least once.  (1 / 4)` | 55 | 845 | `…at least onc…` |
| `streak_three` | `Finish all your jobs three days in a row.  (0 / 3)` | 50 | 768 | `…in a row. (…` |

`AchievementService.Target` returns `allCropIds.Count` for `HarvestedEveryCrop`,
so `full-basket` has always been over. **Out of scope for the ScrollRect** — the
fix is copy, not layout: shorten to "Harvest one of every vegetable." (31) and
"Do all your jobs 3 days in a row." (33), both of which clear the well with the
count attached. One `AchievementContent.cs` edit, `[XS]`, and it wants the
teacher's eye on the wording before it goes in.

#### What Kai builds

`[S]`, one sitting. Nothing here is a rule change, so **`LGH.Core` and its
EditMode tests are untouched**.

1. **`SampleGardenBuilder.BuildBadgesPanel`** — insert `BadgeScroll` between
   `Card` and `BadgeGrid` with the rects above; add `ScrollRect`, `RectMask2D`
   and the transparent `Image`; set `grid` on the `ScrollRect`'s `content` and
   itself as `viewport`; leave `BadgeGrid`'s `GridLayoutGroup` exactly as it is
   but drop its fixed 1300 height. Replace the "no ScrollRect, so an eleventh
   badge would be invisible" comment with the 1230 arithmetic — **that comment
   is the rule v4-B2 broke, so it has to stop saying something false.**
2. **`AchievementsScreen`** — add a serialized `ScrollRect` field; in `Rebuild`,
   set `grid.sizeDelta` from `definitions.Count` and
   `verticalNormalizedPosition = 1f` after the cells are built. Reparent old
   cells (`SetParent(null)`) before `Destroy` so the deferred destroy cannot be
   measured. The summary string needs no change: it stops lying the moment all
   13 are reachable.
3. **`AchievementCabinetTests`** (new, `Tests/EditMode/Content/`) — the reason
   569 tests passed with three invisible badges is that nothing asserted
   capacity. `ResourceSystem.Achievements` reaches the shipped asset with no
   asmdef change, exactly as `QuizAssetTests` reaches the lessons. Assert the
   **reading** cap, which is what is left once the pixel cap is gone:
   `Assert.LessOrEqual(catalogue.achievements.Count, 16, "Past 16 the cabinet
   needs sections, not one list — docs/UI.md §BadgesPanel.")`, plus distinct ids
   and a non-empty `Description` on every row.
4. Rebuild the scene: **Little Garden Helpers > Build Sample Garden Scene**.

#### The rule this sets for every other capped list

Four other places in the tree carry a "no ScrollRect, so the next one is
invisible" note. **They do not all get a `ScrollRect`**, and the test is not the
widget — it is where the length comes from:

| List | Length comes from | Ruling |
|---|---|---|
| **Badges** (`AchievementContent`) | authored content, and `GROWTH.md` §7.7 and `LEVELS.md` §4.2 queue more | **`ScrollRect`.** Grows without asking anyone. |
| **Lessons** (`QuizContent`, picker) | authored content | **`ScrollRect` when a fourth lesson is written**, same pattern. Not urgent: `QuizAssetTests.LessonCount_StaysWithinThePickerCeiling` already fails loudly, which is why this one has never shipped broken. |
| **Challenge slots** (`SampleGardenBuilder.cs`, `BuildChallengePanel`) | `Challenges.SlotCount`, a `const int = 3` | **No `ScrollRect`.** Assert the constant instead: `Assert.AreEqual(3, Challenges.SlotCount)` with a message naming this section. |
| **Crop shelf** (Progress panel) | the four manuscript crops | **No `ScrollRect`.** Four is a locked constraint. Assert `ResourceSystem.AllPlants.Count == 4`. |
| **Maker rows** (`SampleGardenBuilder.Makers`) | the size of the team | **No `ScrollRect`.** Six is the ceiling, five is the team; a `Debug.LogError` in the builder when `Makers.Length > 6` is proportionate. |
| **Progress panel quiz list** | "my last quizzes" | **No `ScrollRect`** — cap it to the last 3 *in code*, so it is a design decision rather than an accident of grid height. |

> **The part that generalises unconditionally is the test, not the widget.** A
> list whose length is authored gets a `ScrollRect` and a reading cap; a list
> whose length is a constant gets an assert on that constant. Either way, **a
> capped list with no test is how three invisible badges shipped past 569
> passing tests** — the ceiling was written in a comment and in this document,
> and a comment cannot fail a build.

#### Is 13 badges too many?

**The count is fine; the placement was the problem.** 13 goals is not a lot to
*own* — but the panel currently asks a Grade 3 reader to take in about 450
characters of instruction in one column, which no seven-year-old does. Scrolling
fixes that for free: the fold chunks the list into nine-and-a-bit, and the child
reads what is in front of them.

What is genuinely wrong is that v4-B2 **appended** its three job badges at
positions 11–13. `AchievementContent.cs`'s own header says the list is ordered
so the first badge lands within a minute, and its new comment claims
`challenge_first` satisfies that rule — while putting it below the fold, where a
child who has never opened a daily job will never see the thing that invites
them to. **Move `challenge_first` to position 3, straight after `first-harvest`.**
Ids are strings and saves key on `UnlockedAchievementIds`, and **nothing in
`Scripts/` or `Tests/` indexes the catalogue by position** (checked: no
`achievements[n]`, no `IndexOf`, and `ChallengeContentTests` iterates with
`foreach`) — so re-ordering is safe. `[XS]`, and it is the only content change
this whole item needs.

**Soft cap 16.** Past that, one list stops working whatever its scroll
behaviour, and the cabinet needs category headers (Growing / Learning / Every
day) — a different design, `[M]`, not a number change.

#### States

| State | What the panel does |
|---|---|
| **First run**, nothing earned | 13 locked rows, "0 of 13 badges earned". The cut row is still there, so the gesture is taught on the first visit — which is the visit that matters |
| **Mid-game** (the render) | earned rows green and in catalogue order, locked rows cream with `(n / m)` |
| **All 13 earned** | 13 green rows, every `Detail` the `Description`. Same geometry; the cabinet can now actually read "13 of 13", which it never could before |
| **Fewer than 10 badges** (a trimmed asset) | content 1200 < viewport 1230, so the `ScrollRect` does not move and no row is cut. Correct: there is nothing below to point at |
| **Reopened after scrolling** | back at the top. `Rebuild` sets `verticalNormalizedPosition = 1f` every `Open()` |
| **Longest string** | `full-basket` and `streak_three` ellipsize at 704 units — pre-existing, see above |

#### Accessibility, at the floor device

§6.4's factors: 7-inch tablet x 0.469, phone x 0.447.

| Thing | Units | Tablet | Phone |
|---|---|---|---|
| Drag surface (the viewport) | 880 x 1230 | 413 x 577 dp | 393 x 550 dp |
| Row | 860 x 120 | 56.3 dp tall | 53.6 dp |
| Half-cut row, visible | 60 | 28.1 dp | 26.8 dp |
| `CloseButton` | 120 | 56.3 dp | 53.6 dp |

Rows are not tappable, so 48 dp does not bind on them; the only touch targets
are the close disc (56 dp, over Material's 48) and the drag surface, which is
the whole panel. Contrast is unchanged by this item and was computed for §6.9:
Ink `#3A3226` on `cream #FFF6E0` is **11.7:1**, on `correct #5CB85C` **5.1:1** —
both over AA's 4.5:1 for text. Earned versus locked carries on three channels
(cell fill, star/heart/coin versus padlock, the `(n / m)` count), so the
greyscale render separates them on shape alone, and the scroll cue is position,
not colour.

Rendered with `node preview-ui.mjs badges 0.703` (and `scroll=450`, `grey`) —
`docs/art/badges-scroll0-preview.png`, `badges-scroll450-preview.png`,
`badges-scroll0-grey-preview.png`.

#### ISO/IEC 25010

- **Operability** — every badge is reachable. Three were not, which is the
  defect; a 413 x 577 dp drag surface is the correction.
- **Learnability** — the half-cut row teaches the gesture with no instruction.
  The alternative (a flush edge) teaches the wrong thing: that the list ends.
- **Functional appropriateness** — the summary counts what the child can reach.
  "3 of 13" over a cabinet that holds 10 is a functional defect, not a cosmetic
  one.
- **User interface aesthetics** — the card stays 960 x 1540, so Badges and
  Progress remain the same object at the same size.
- **Performance efficiency** — `RectMask2D` over `Mask` keeps the draw-call
  count where it is on the i3 / 4 GB floor; no new sprite, no new atlas entry.

#### Requires manuscript revision

None. Nothing here touches the engine, the tool list, the platform set, the
growth model or the crop set.

### ProgressPanel

Same card as BadgesPanel — 960 x 1540 `panel_cream`, Display 56 title, Label 32
summary, the 120 close disc — because it is the same kind of object: a
read-only cabinet the child opens, reads and closes. What differs is the
question it answers. Badges say *what you have won*; this says *what you have
done*, including the work that never won anything.

Everything on it was already in the save file and none of it was ever on
screen. `ProgressScreen` fills all three sections at runtime from
`PlayerStats` and `QuizHistory`; the builder lays out empty frames only.

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `Card` | centre | (0,0) | (960, 1540) | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -74) | (620, 80) | TMP **56**, Center, Ink, "My Work" |
| `Summary` | (0.5,1) | (0, -156) | (720, 48) | TMP 32, Center, Ink 0.80 |
| `CloseButton` | (1,1) | (-72,-72) | (120,120) | `btn_close`, Simple |
| `StatGrid` | (0.5,1), pivot (0.5,1) | (0, -228) | (880, 284) | cell **(280, 132)**, spacing (20, 20), **3 columns** |
| `CropMeterLabel` | (0.5,1) | (0, -580) | (880, 40) | TMP 32, Center, Ink |
| `CropMeter` | (0.5,1) | (0, -676) | **(480, 120)** | `meter_frame` Simple + `meter_fill_growth` Filled, Horizontal, from Left |
| `CropShelf` | (0.5,1), pivot (0.5,1) | (0, -760) | (880, 200) | cell **(208, 200)**, spacing (16, 0), **4 columns** |
| `QuizCaption` | (0.5,1) | (0, -1028) | (880, 40) | TMP 32, Center, Ink, "My last quizzes" |
| `QuizList` | (0.5,1), pivot (0.5,1) | (0, -1064) | (860, 420) | cell **(860, 132)**, spacing (0, 12), 1 column |

The list ends 1484 below the card's top edge, leaving **56 of bottom margin**.
**This panel does not scroll, and by §BadgesPanel's rule it should not.**
Both of its lists are pinned rather than authored: the crop shelf is the four
manuscript crops, and the quiz list is "my last quizzes", capped **in code** by
`ProgressScreen.MaxQuizRows` (3, or 2 once the level row is on) so that it is a
design decision rather than an accident of grid height. A fifth crop or a fourth remembered quiz would be invisible rather
than clipped, so each needs an EditMode assert on its constant — not a
`ScrollRect`.

**The crop meter is 480 x 120 because both meter sprites are 512 x 128 and
`Image.Type.Filled` does not slice** — the fill is drawn whole and then
revealed, so any rect that is not 4:1 squashes the rounded caps. Same
constraint that fixes the plot's meter at 192 x 48 (§5). This is the one place
`meter_fill_growth` is used: §5 rejects it on the plot, where it would cover the
crown of the plant and duplicate what the sprite already says, and reserves it
for here, where it is wide enough to read and answers a question the garden
screen never asks.

Inside a stat cell (`ProgressScreen.BuildStatCell`), 280 x 132:

| Element | Spec |
|---|---|
| background | `button_cream`, Sliced, white |
| `Icon` | anchor (0,0.5), pos (54,0), size (84,84), `preserveAspect` |
| `Value` | offsetMin (108, 2), offsetMax (-16, 54); TMP **48**, Left, Ink |
| `Caption` | offsetMin (108, -54), offsetMax (-16, -2); TMP **32**, Left, Ink |

The six counters, in order, are **Planted, Watered, Weeded, Picked, Quizzes,
Perfect** — read left to right they are the life of one plant, then the two
learning counts. Their glyphs are `hint_plant`, `hint_water`, `hint_weed`,
`hint_harvest`, `icon_book`, `reward_star`: the first four are the same hints
the plots use, so the picture a child learns on a plot is the picture that
counts it here.

**Every caption is at most seven characters**, because the cell is 280 wide and
108 of that belongs to the icon, leaving 156 units of well. "Picked", not
"Harvested" — it is shorter, and it is the word a seven-year-old already owns.

A crop the child has never harvested shows its **seed sprite**, not a greyed
ripe one. That is a sprite swap rather than a tint, so it survives greyscale
and colour-blindness (§8) — and it says something truer: the eggplant is not
locked, it is not grown yet.

### MainMenuPanel

![The main menu at the size a child sees it](art/menu-preview.png)

> **This image is the 832 card that is in the build.** `node preview-ui.mjs
> menu 0.703` now renders the **shipped 1416** card to
> `art/menu-tip-preview.png` instead — §6.3's tip board plus Today's Jobs
> ([GROWTH.md](GROWTH.md) §8.2), economy off. §6.3 "The shipped card" has the
> whole budget; `menu-preview.png` is left as the record of the 832 card. Add `chips=` for the all-growing state,
> `chips=harvest:1,water:1,weed:1,plant:1` for the full row, `tip=N` to pick a
> tip, `grey` for the colour-blind check.

The manuscript's Alpha Testing table opens with *"The application should start
successfully and display the main menu."* There is no main menu, so that row
is falsifiable by anyone who plays the build for five minutes
([NEXT_TASKS.md](NEXT_TASKS.md) §3). This is the screen that makes it true.

**A state and a panel, not a scene.** `GameState.MainMenu` is appended after
`Progress`, `GardenScreen.Start` ends in `GoTo(GameState.MainMenu)` instead of
`GoTo(GameState.Garden)`, and `OnStateChanged` shows and hides this panel
exactly as it does the other three. A second scene would need its own camera,
`EventSystem`, canvas and builder function, and would cost a scene load — a
visible hitch on the i3 / 4 GB floor — to reach a garden that is already built
and already caught up. The panel costs one `SetActive`.

**It is a launch screen, not a hub.** Play is the only way off it, and nothing
in the game leads back to it. That is a deliberate limit and it has a price;
see *Getting back to it* below.

**It does not duplicate the garden's buttons.** Learn and Play, Badges and My
Work stay exactly where they are, on the garden, and nothing in §2 moves. Three
reasons: a second route to each panel is a second thing to keep in step; a
badge panel opened from the menu has no honest answer to "close to where?"; and
a child who wants their badges should pass their garden on the way, because the
garden is the app. **Learnability, one route to each thing.**

#### What a returning child actually gets for the tap

The menu costs a tap on every launch. It has to pay for it, and the thing it
pays with is the one mechanic this game has that nothing on screen has ever
shown: **plants grow while the app is closed.** `GameManager.Awake` loads the
profile and runs `CatchUpAllPlants()`; `GardenScreen.Start` wires the garden and
only then leaves Boot. So by the time this panel opens, the whole absence has
already been integrated — and the row of chips on it is the first place in the
build where a child sees what that absence did.

The counts come straight from `GardenService.NextAction(profile, i, catalogue)`
over plots `0 … plotCount-1`. **That is the same call the plot hints use**, so
the menu and the plots can never tell a child two different stories. It is a
pure read of the profile: **no `LGH.Core` change, so no EditMode test change.**

> **It inherits §2 of [NEXT_TASKS.md](NEXT_TASKS.md), and that is the point.**
> `NextAction` returns `Watered` as soon as `WaterLevel01 < 1f`, which is within
> a second of planting, so until the growth cycle is re-tuned this row will read
> "3 plants are thirsty" on nearly every launch. **Do not invent a second
> threshold here to make it look better** — that would make the menu and the
> plot hints disagree, which is worse than either being wrong. The row is
> honest about the rules the game currently has, and it makes the case for
> fixing them visible on the first screen.

#### The card

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `MainMenuPanel` | stretch | offsets 0 | — | `white`, colour (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, **starts inactive** |
| `Card` | centre | (0, 0) | **(960, 832)** | `panel_cream`, Sliced — **superseded.** §6.3 grows it to 1244 for the tip board and the makers button, §6.10 to 1408 for Market, and [GROWTH.md](GROWTH.md) §8.2 to **1580** for Today's Jobs (**1416** with the economy off). §6.3 "The shipped card" is the live budget |
| `TitlePlate` | (0.5,1) | (0, -170) | (800, 260) | `panel_wood`, Sliced, raycast off |
| ` └ Title` | stretch of plate | offsetMin (40, 40), offsetMax (-40, -40) | — | TMP **56**, Center, wrap, Ink, `"Little Garden\nHelpers"` |
| `Caption` | (0.5,1) | (0, -368) | (800, 56) | TMP **40**, Center, Ink |
| `StatusRow` | (0.5,1), pivot (0.5,1) | (0, -420) | (880, 132) | cell **(208, 132)**, spacing (16, 0), **4 columns** |
| `PlayButton` | (0.5,1) | (0, -692) | **(560, 200)** | `button_green`, Sliced |
| ` └ Glyph` | (0,0.5) | (100, 0) | **(120, 120)** | `btn_play`, Simple, `preserveAspect`, raycast off |
| ` └ Label` | stretch | offsetMin (192, 24), offsetMax (-32, -24) | — | TMP **48**, Center, Ink, **"Play"** |

**No close button.** Every other panel has one because it was opened over
something; this one was not opened over anything a child asked for, and a
close disc on it would be a control whose only honest behaviour is to do what
Play already does. Play is the single exit, which is also why it cannot be a
dead end.

**The card is sized from its content, not matched to the cabinets.** Quiz,
Badges and Progress are 1540 tall because they have 1540 units of content; this
has 832 and the difference is not decoration a menu wants. Every gap is the
40 from §1's spacing table except the 24 between the caption and the row it
titles:

```
   0 …  40   card margin
  40 … 300   TitlePlate           260
 300 … 340   gap                   40
 340 … 396   Caption               56
 396 … 420   gap                   24   (a title and the thing it titles)
 420 … 552   StatusRow            132
 552 … 592   gap                   40
 592 … 792   PlayButton           200
 792 … 832   card margin           40
```

Card-local bands, measured from the card's centre: TitlePlate +376..+116,
Caption +76..+20, StatusRow -4..-136, Play -176..-376.

> **Superseded by §6.3.** The (0, -902) slot below is now the tip board's, and
> Settings takes the **right half of a split row** instead — 272 + 16 + 272,
> exactly as Progress took half of the badges row. That row now sits at
> **-1310**, below Today's Jobs; §6.3 "The shipped card" carries the live
> geometry. The reasoning below for *why Settings belongs on this card at all*
> still stands and is why the slot was kept for it.

**Where Settings goes when it exists.** [NEXT_TASKS.md](NEXT_TASKS.md) §5 wants
a Settings panel (mute, and a "start a new garden" reset). It belongs here and
nowhere else: the HUD has **no horizontal room** for another disc — §3's
arithmetic leaves 24 units between the title and the mute button and 46 units
of clearance on a tall phone — and §2's vertical budget has no room for another
row. Launch is also when a teacher setting up thirty tablets does this work.
The drop-in is one more row at the bottom of the card:

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `SettingsButton` | (0.5,1) | (0, -902) | (560, 140) | `button_blue`, Sliced; glyph `btn_settings` 84 at x 86; label offsetMin (148,16)/(-32,-16), TMP **48**, "Settings" |

`Card.sizeDelta` becomes **(960, 1012)** — 792 + 40 + 140 + 40. Every child is
top-anchored, so nothing above it moves relative to the card; the card
re-centres and the whole thing rises 90 units on screen. **Do not build this
button before the panel behind it exists** — a button that opens nothing is the
one thing §10 has no state for.

#### A chip

Built at runtime by `MainMenuScreen`, one per non-zero count, 208 x 132:

| Element | Spec |
|---|---|
| root | an empty `RectTransform`. **No background image** |
| `Glyph` | anchor (0,0.5), pivot (0.5,0.5), pos (82, 0), size (84, 84), Simple, `preserveAspect`, raycast off |
| `Count` | stretch, offsetMin (124, 14), offsetMax (-16, -14); TMP **48**, Center, Ink |

**The chips have no plate on purpose.** The first draft gave each one a
`panel_cream` background and at true size they read as a row of buttons — four
targets that do nothing when a six-year-old taps them. A false affordance is
worse than a weak grouping, the card is already the cream surface (Ink on it is
11.72:1), and dropping the plate saves four quads. The 84 glyph and the 48
number sit 8 apart and centre as a pair inside the cell, which is grouping
enough.

Four kinds, in this order, non-zero only:

| Order | `NextAction` | Glyph | Caption when it is the first one |
|---|---|---|---|
| 1 | `Harvested` | `hint_harvest` | "1 plant is ready to pick!" / "2 plants are ready to pick!" |
| 2 | `Watered` | `hint_water` | "1 plant is thirsty." / "3 plants are thirsty." |
| 3 | `Weeded` | `hint_weed` | "1 plant has weeds." / "2 plants have weeds." |
| 4 | `Planted` (an empty plot) | `hint_plant` | "Let's plant a seed!" |
| — | `StillGrowing` | **none** | "Everything is growing well." |

**`StillGrowing` gets no chip**, which is the same decision §10 already made on
the plot: growing is the one silent state, and it is silent so that "nothing to
do here" is legible without reading. It follows that the chips are a list of
what the garden needs, not a census — the counts do not add up to four, and
should not.

**The caption names the first chip**, so the sentence and the row are the same
statement twice, once in words and once in pictures. That is rule 3 of §1
applied to a band rather than to a button: the glyphs are unambiguous only to a
child who has already used the plots, and the sentence is what teaches them.
On a fresh profile (`PlayerStats.Planted == 0`) the caption is **"Welcome!
Let's plant a seed."** instead.

**With no chips the caption re-centres** over the whole 340..552 band:
`anchoredPosition` (0, **-446**). One line in `MainMenuScreen`, and it is what
keeps the all-growing state from reading as a layout bug.

**Longest string:** "Welcome! Let's plant a seed." — 28 characters, about 538
units at TMP 40 against 800 available. Every caption fits on one line with
room to spare, and the 56-unit rect holds exactly one.

**Why the row cannot overflow.** There are four kinds of chip and only four,
so however many plots the game grows to, the row is at most 4 x 208 + 3 x 16 =
880, which is exactly the grid. More plots only make the numbers bigger, and
the count well is 124..192 — 68 units, against 54 for two digits at TMP 48. So
this is the one grid in the document that needs no "if a fifth one is ever
added" note; §4's seed row and §6's badge and quiz lists all do.

#### The wordmark

The game has no logo, and this is the only screen with room for its name. The
name goes on `panel_wood` — a signboard, which is what a garden puts its name
on — at **Display 56 on two lines**, split with an explicit `\n` because
"Little Garden Helpers" is about 588 units at 56 and would otherwise sit on one
line inside the 720-wide rect.

**The title does not get a sixth type step.** §1 says there are five and there
is no sixth, and a main menu is exactly the place that argument gets tested. The
lockup gets its presence from the wood plate, the two lines and the 800 x 260
it occupies, not from a bigger number — which is worth more to the panel than a
72 would have been.

`panel_wood`'s 9-slice border is 80, so at `pixelsPerUnitMultiplier` 1 the two
vertical borders take 160 of the plate's 260 and nothing overlaps. Ink on wood
is **5.00 : 1** (§8) — AA, and this is large text, so it clears the 3:1 bar
twice over. The plate's drawn highlight bar sits about 20..60 units down; the
two 67-unit lines centre at 63..197, so the first line starts just clear of it.

**This is also the app icon and the splash screen.** All three items in
[NEXT_TASKS.md](NEXT_TASKS.md) §1 — icon, splash, and the fact that nothing
carries the game's name — are one identity problem, and two of them cannot use
type at all. The cheapest honest answer is **one new sprite, a mark with no
lettering**: the pack's own sprout over a rounded square, generated in
`tools/art/sprites/ui.mjs` like everything else, exported at 512 for the icon
and reused at 120 beside the wordmark here. It is an `[S]`, it is not needed for
this screen to ship, and it is not specified in this pass — `resvg` renders
shapes reliably and lettering only with whatever font the machine happens to
have, so a drawn wordmark is the wrong tool for this pipeline.

#### Getting back to it

There is no way back to the menu once Play is tapped. Restarting the app is the
only route, which is fine for a teacher configuring a tablet and useless mid-
session. Two alternatives, both **a decision for the team, not a design call**:

- **Android hardware Back on the Garden state → `GoTo(MainMenu)`.** Zero UI, no
  layout cost, about ten lines. But nothing in this game handles Back anywhere
  today, and whether children use it at all is a playtest question, not a
  design one. Not recommended without observing it first.
- **A `btn_home` disc in the HUD.** The art exists and is unused. It does not
  fit: §3 leaves 24 units between the title and the mute disc and 46 units of
  clearance on a tall phone, so a second disc means re-deriving the HUD's whole
  horizontal arithmetic. Cost: half a day and a re-check of every device row.

#### Wiring

Six edits, in this order. Nothing else in the project is touched.

1. **`GameManager.GameState`** — append `MainMenu` after `Progress`. Appended,
   never reordered, for the reason the enum's own comment gives.
2. **`Runtime/Views/MainMenuScreen.cs`** — new, modelled on
   `AchievementsScreen`. Serialized fields: `panel` (GameObject),
   `playButton` (Button), `captionLabel` (TMP_Text), `statusRow`
   (RectTransform), `needGlyphs` (Sprite[4], in chip order harvest / water /
   weed / plant), `plotCount` (int, 4).
   - It builds its labels at runtime, so it needs its **own `Ink` constant** —
     `new Color(0.227f, 0.196f, 0.149f)`, the pack's `#3A3226`. That makes
     **five** holders of that value (`SampleGardenBuilder`, `SeedPicker`,
     `AchievementsScreen`, `ProgressScreen`, and this one); the comment at
     `SampleGardenBuilder.cs:154-158` counts the holders, so keep it right in the same
     change. Do **not** copy `#384733` from an older file — it fails AA on
     `button_green` and `button_blue` (§1).
   - `Awake`: `panel.SetActive(false)`; `playButton.onClick` →
     `AudioManager.Play(SoundId.UiConfirm)` then
     `GameManager.Instance.GoTo(GameState.Garden)`. **`UiConfirm`, not
     `UiPanel`** — every other button in the game opens something and gets the
     panel sound; this one is the child saying yes and leaving.
   - `Open()`: destroy the previous chips, count
     `GardenService.NextAction(profile, i, GameManager.Instance)` over
     `i = 0 … plotCount-1`, build one chip per non-zero count in the table
     order, set the caption and its `anchoredPosition` (-368 with chips, -446
     without), `panel.SetActive(true)`.
   - `Hide()`: `panel.SetActive(false)`. Same shape as `ProgressScreen`: the
     panel is read-only and is rebuilt from scratch on every open, so there is
     nothing to keep in step.
3. **`GardenScreen`** — three lines: a `[SerializeField] MainMenuScreen
   mainMenuScreen` under a `[Header("Main menu")]`; `if (previous ==
   GameState.MainMenu && mainMenuScreen != null) mainMenuScreen.Hide();` in
   `OnStateChanged`; and `case GameState.MainMenu: OpenMainMenu(); break;` with
   an `OpenMainMenu()` that mirrors `OpenProgress()` exactly, null check
   included.
4. **`GardenScreen.Start`**, last line — `_game.GoTo(mainMenuScreen != null ?
   GameState.MainMenu : GameState.Garden);`. It stays last for the reason the
   comment there already gives: the `AchievementUnlocked` subscription has to
   exist before the first transition.
5. **`SampleGardenBuilder`** — `BuildMainMenuPanel(canvasRect)` called after
   `BuildProgressPanel` and **before** `BuildToast`, plus
   `screenSo.FindProperty("mainMenuScreen")`. Pass `PlotCount` into the
   screen's `plotCount` so the two never drift.
6. **Run `Little Garden Helpers > Build Sample Garden Scene`.** The scene is
   generated; never hand-edit `Garden.unity`.

#### States

Covered in §10. The one worth naming here: this panel is the **first thing a
new install shows**, and it shows four empty plots' worth of `hint_plant`
behind a sentence that says what to do about them. Nothing to dismiss, nothing
to read before playing, one green button.

---

## 6.0 Where the two new screens sit

```
  Android splash (studio_mark then         PlayerSettingsSetup.ApplySplash
  app_mark, 2 s each, 4 s total)
              │
              ▼
  ┌───────────────────────┐
  │  Loading.unity  (§6.2)   │  build index 0.  A REAL scene: it is on screen
  │  wordmark, one tip,   │  before the garden exists, which is the only
  │  a real progress bar  │  reason it is not a panel.
  └───────────┬───────────┘
              │  LoadSceneAsync("Garden", Single), activated when the bar fills
              ▼
  ┌─────────────────────────────────────────────────────────────┐
  │  Garden.unity   — one scene, panels over it (unchanged)      │
  │                                                              │
  │   Boot ──► MainMenu ◄────────────┐                           │
  │              │  │                │ Back / close              │
  │              │  └──────────────► Developers  (§6.1)          │
  │              │ Play                                          │
  │              ▼                                               │
  │           Garden ◄──► Quiz                                   │
  │              ├──────► Badges                                 │
  │              └──────► Progress                               │
  └─────────────────────────────────────────────────────────────┘
```

Two things to read off that diagram:

- **`MainMenu ◄──► Developers` is the first two-way edge the menu has ever
  had.** ARCHITECTURE.md §2.2 currently says nothing leads back to the menu;
  after this, one thing does — and only from the menu it was opened from.
- **`Garden` still has no route to `MainMenu`.** That limit, and its two
  costed alternatives, are unchanged in §6, *Getting back to it*. The credits
  panel does not quietly become a hub.

---

## 6.1 DevelopersPanel — "Who made this?"

![The Developers panel at the size a child sees it](art/credits-preview.png)

> `node preview-ui.mjs credits 0.703` in `tools/art`; add `grey` for the
> colour-blind check.

The credits screen. Adult-facing content — names, roles, a school — on a screen
a **seven-year-old will open by accident and want out of**. Everything below
follows from that one sentence.

**It exists today in neither the code nor the scene.** `GameState` has six
values (`Boot, Garden, Quiz, Badges, Progress, MainMenu`,
`Managers/GameManager.cs:30-43`) and none of them is a credits screen; nothing in
`Scripts/` or `Art/Pack/` mentions credits, developers or an about box. This is
new work, not a refinement.

*(Shipped since: `GameState.Developers` at `GameManager.cs:38`, and
`Runtime/Views/DevelopersScreen.cs` exists. What follows is now the record
of what was built.)*

**A panel and a state, not a scene** — the same argument `MainMenuScreen`'s own
class comment makes, and it holds harder here: this panel is opened *from* a
screen that is already drawn, so a scene load would tear the garden down and
build it again to show four lines of text.

### The one thing that is genuinely new: an edge back to the menu

`GameState.MainMenu` is documented in
[ARCHITECTURE.md](ARCHITECTURE.md) §2.2 as *"entered once, from Boot, and
nothing leads back to it"*. **This panel is the first thing that leads back to
it**, because it is the first panel opened *from* the menu rather than from the
garden.

> **For whoever builds this: the close button calls
> `GoTo(GameState.MainMenu)`, not `GoTo(GameState.Garden)`.** Every other
> panel's close goes to the garden, so pattern-matching gets this wrong, and
> the failure is invisible in code review and obvious to a child — they tap the
> credits from the menu and land in the garden having never pressed Play.
>
> ARCHITECTURE.md §2.2's sentence needs one clause added in the same change.

Nothing else about the state machine moves. `OnStateChanged` already hides
`MainMenuScreen` when `previous == GameState.MainMenu`, and `Open()` rebuilds
the menu from scratch on the way back — so the round trip needs no special
case at all.

### The card

`GameState.Developers`, **appended after `MainMenu`** (values are appended,
never reordered). Card sized from content: 960 x **1208**.

> **Revised from 1078 to 1208 — the card holds five rows, not four.** The
> README names three students (Jessica Mae A. Dolenzo, Miles G. Gonzales, Kim
> Britney J. Surigao) and the panel expects Jerry and the adviser as well, so
> the grid is **5 x 120 + 4 x 10 = 640** instead of 510 and the card grows by
> exactly that 130. Nothing else on the card moved relative to the grid: the
> band ladder below is the same ladder with one more row in it, and 1208 clears
> the floor device's 1821-unit canvas by 613. The **name-to-role pairing is
> Jerry's to confirm** — the count and the geometry are what is settled here.

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `DevelopersPanel` | stretch | offsets 0 | — | `white`, colour (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, **starts inactive** |
| `Card` | centre | (0, 0) | **(960, 1208)** | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -74) | (620, 80) | TMP **56**, Center, Ink, **"Who made this?"** |
| `Subtitle` | (0.5,1) | (0, -156) | (720, 48) | TMP **32**, Center, Ink 0.80, **"Our team"** |
| `CloseButton` | (1,1) | (-72, -72) | (120, 120) | `btn_close`, **Simple**, `preserveAspect` |
| `MakerGrid` | (0.5,1), pivot (0.5,1) | (0, -212) | **(880, 640)** | cell **(860, 120)**, spacing (0, 10), 1 column |
| `Note` | (0.5,1) | (0, **-940**) | (800, 96) | TMP **32**, Center, wrap, Ink 0.80 |
| `BackButton` | (0.5,1) | (0, **-1098**) | (560, 140) | `button_green`, Sliced |
| ` └ Glyph` | (0,0.5) | (86, 0) | (84, 84) | `btn_back`, Simple, `preserveAspect`, raycast off |
| ` └ Label` | stretch | offsetMin (148, 16), offsetMax (-32, -16) | — | TMP **48**, Center, Ink, **"Back"** |

```
   0 …  34   card margin (the Badges/Progress title inset, matched)
  34 … 114   Title                 80
 132 … 180   Subtitle              48
 180 … 212   gap                   32
 212 … 852   MakerGrid            640   (5 x 120 + 4 x 10)
 852 … 892   gap                   40
 892 … 988   Note                  96   (two lines at 32)
 988 …1028   gap                   40
1028 …1168   BackButton           140
1168 …1208   card margin           40
```

The card is **568 + the grid**, and the grid is `rows x 120 + (rows - 1) x 10`.
That is the whole arithmetic, so a sixth maker costs 130 and nothing else.

**Title, subtitle and close disc are byte-for-byte the Badges panel's**
(§6, `BadgesPanel`). A child who has opened Badges has already learned this
card; a novel per-screen layout would be a bug.

### Two exits, on purpose

This is the only panel in the game with **both** a close disc and a wide Back
button, and the deviation is deliberate:

- The **120 disc** is the learned gesture — it is where "out" lives on Quiz,
  Badges and Progress, and a child who has used any of them will reach for it.
- The **560 x 140 Back button** exists because this is the only panel whose
  content a child cannot read. On Badges, the rows themselves say "keep
  looking"; here they say nothing to a seven-year-old, so the screen must offer
  a large, obvious, word-and-picture way out rather than relying on a disc in a
  corner. At 66 dp on the floor device it is the biggest thing on the card.

Both call `GoTo(GameState.MainMenu)` and play `SoundId.UiBack`.

### A maker row

**860 x 120 — exactly `AchievementsScreen.BuildCell`.** Same cell, same
spacing, same 88 glyph, same two-line type pair. Build this panel by copying
that method and changing the strings; do not invent a third row shape.

| Element | Spec |
|---|---|
| background | `button_cream`, Sliced, colour white, **`pixelsPerUnitMultiplier = 2`** (§6.9: at 1 the button's own outline is drawn through the `Role` line) |
| `Icon` | anchor (0,0.5), pivot (0,0.5), pos (24, 0), size (88, 88), Simple, `preserveAspect`, raycast off |
| `Name` | TMP **40**, Left, Ink — the badge cell's `Title` band |
| `Role` | TMP **32**, Left, Ink 0.80 — the badge cell's `Detail` band |

Content, in this order:

| # | Name | Role | Glyph | Why this glyph |
|---|---|---|---|---|
| 1 | Jerry Solis | Programmer | `tool_trowel` | the tool that digs the hole |
| 2 | Jessica Mae A. Dolenzo | Artist | `tool_watering_can` | the tool that makes things grow |
| 3 | Miles G. Gonzales | Designer | `tool_basket` | the tool that carries the result |
| 4 | Kim Britney J. Surigao | Tester | `tool_seed_packet` | the thing you try before you know |
| 5 | *[adviser]* | Teacher | `icon_book` | the game's own "learn" glyph |

Names are the README's, spelled as it spells them. **Which student holds which
role is Jerry's to say** — the four roles are placeholders in the right shape,
and swapping two of them is a string edit with no geometry behind it.

**Roles are one Grade 3 word each.** "Programmer", "Artist", "Designer",
"Teacher" — not "Lead Gameplay Engineer". The row is for the panel and the
parent as much as the child, and the short word serves both.

**Every maker gets a tool as an avatar**, which is why this panel needs **zero
new art**: the four garden tools and `icon_book` are all in the pack, all drawn
to read at 88, and all already meaningful in this game.

**The ceiling is nine rows**, because there is no `ScrollRect` on this card —
and by §BadgesPanel's rule there should not be, since the length of this list is
the size of the team and not authored content: nine rows is 1160 of grid and a
**1728** card, which is the last one that clears the floor device's 1821
canvas. Five is what the team is, so there are four spare — but a tenth maker
is a backlog item (one `ScrollRect`, `[S]`), not a content edit.

**Every real name fits.** The longest, "Jessica Mae A. Dolenzo", is 22
characters, about 422 units at TMP 40 against the row's 704-unit well. The row
does not wrap, and the clip point is around 36 characters.

### The rows are tappable, and do nothing

A seven-year-old **will** tap a row. A row that does not respond is a false
affordance, which §6 already rejected once for the menu chips. So each row is a
`Button` whose only behaviour is:

- scale 1.0 → 1.06 → 1.0 over **200 ms**, ease-out (DOTween)
- `AudioManager.Play(SoundId.UiTap)`

No navigation, no state change, nothing to undo. It is the cheapest possible
honest answer to "what happens when I tap this", and it costs four `Button`
components.

### The `Note` block

Two lines at TMP 32, centred, Ink 0.80:

```
Made for our school project.
Thank you for playing!
```

**Longest string** is 28 characters, about 430 units at 32 against 800
available, so neither line wraps. This is where the school name goes if Jerry
wants one — *"Made at [School Name]."* at 32 wraps to two lines past about 50
characters, and the block holds exactly two.

### States

| State | What is on screen |
|---|---|
| **Default** | Five rows, note, Back. There is no other state — the content is static and does not depend on the profile. |
| **First run** | Identical. Nothing here is unlocked, counted or earned. |
| **Longest string** | "Jessica Mae A. Dolenzo", 22 characters, about 422 units at TMP 40 against the 704-unit row well. Past 36 characters it clips — the row does **not** wrap, deliberately, because a wrapped name would collide with the role line. The adviser's name is the one still unknown; **check it against 36 characters before beta.** |
| **Offline** | Identical. Nothing here is fetched. |
| **Error** | None possible. Nothing here can fail. |
| **Back pressed twice** | `GoTo` ignores a request for the state the game is already in, so a double tap is harmless — the existing guarantee, not a new one. |

---

## 6.2 Loading scene — the loading screen

![The Loading scene at the size a child sees it](art/loading-preview.png)

> **§6.6 is the art pass on this screen** — the garden helpers, which are what
> the beta build ships. Everything below still holds: §6.6 adds one `Image`,
> one `PlayerPrefs` int and changes nothing else.
>
> **§6.7 replaces this screen's scenery with a swappable wallpaper**, and it
> retires one argument below: *"the loading scene's world is the garden's
> world"*. The UI on this page does not move — read §6.7 for what is lost and
> why it is still worth it.

> `node preview-ui.mjs loading 0.703` in `tools/art`. `tip=15` picks a tip,
> `progress=0.45` sets the bar, `grey` for the colour-blind check.

**Nothing like this exists today.** There is exactly one scene
(`Assets/_Project/Scenes/Garden.unity`), it is build index 0, and it loads
synchronously — so the first frame the game can draw is already the finished
garden. There is no loading screen and, as the game stands, nothing to load
one *over*.

### This is the one screen that has to be a scene, and here is why

Every other screen in this game is a panel, and §6 gives the reason: a second
scene costs a camera, an `EventSystem`, a canvas and a scene load to reach a
garden that is already built.

**That argument does not apply here, and inverts.** A loading screen has to be
on screen *before* the thing it is loading exists. A panel cannot be: by the
time any panel can draw, `ResourceSystem` has loaded, `GameManager.Awake` has
run `CatchUpAllPlants`, and `GardenScreen.Start` has finished wiring. A
"loading" panel would be a picture of loading, drawn after loading.

So:

- **`Assets/_Project/Scenes/Loading.unity`, build index 0.** `Garden.unity` moves
  to index 1.

  > **It is called `Loading`, not `Boot`, on purpose.** `GameState.Boot`
  > already exists and means something else — the state `GardenScreen.Start`
  > leaves once the garden is wired. Two things called Boot, one a scene and
  > one a state, in a three-person team's logs and stand-ups, is a bug waiting
  > to be typed. The scene is `Loading.unity` and its view is
  > `LoadingScreen.cs`; `GameState.Boot` is untouched.

- It async-loads Garden with `LoadSceneMode.Single` and
  `allowSceneActivation = false`, and drives a real meter from a **weighted
  sum of two phases** — the content under `Resources/`, stepped one blocking
  `Resources.LoadAll` a frame, and `AsyncOperation.progress`. See *The
  progress affordance* below.
- `AddSceneToBuildSettings` currently *inserts at 0*
  (`SampleGardenBuilder.cs:~1710`); it needs to place Loading at 0 and Garden at 1
  rather than whichever was built last.

**What it costs to be honest:** the load it shows is real, but it is short —
roughly **0.5 to 2 s** on the i3 / 4 GB floor, and **that range is still an
estimate nobody has profiled**. It moves work off the Android splash rather
than adding work — which is now literally true rather than aspirationally so:
the content load used to happen under the splash and was moved here on purpose.
Priced in §6.2's *Cost* below.

### The loading scene's world is the garden's world

> **Superseded by §6.7.** The scenery is a swappable wallpaper now, and the
> hand-off is a cut. The reasoning below is kept because §6.7 argues *against*
> it and a reader deserves both halves.

Sky, hills, ground, walkway, fence, the three props and the butterfly, at the
**same positions and the same `HorizonY = 400`** the garden uses — because
`BuildWorld` builds both. Two consequences, both wanted:

1. **The hand-off has no cut.** Garden activating is the plots, the HUD and the
   seed picker appearing over a backdrop that never moved. No cross-fade is
   specified because none is needed.
2. **There is one description of the scenery**, not two that drift.

The butterfly comes along deliberately. It is the screen's *"the app has not
frozen"* signal, and it costs one sprite on its own nested canvas — which is
the arrangement it already has.

### The layout

Canvas: `Screen Space - Overlay`, reference 1080 x 1920, `matchWidthOrHeight =
0.5` — `ApplyScaler`, unchanged. Positions from the canvas centre.

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `TitlePlate` | centre | (0, 630) | (800, 260) | `panel_wood`, Sliced, PPUM 1, raycast off |
| ` └ Title` | stretch | offsetMin (40, 40), offsetMax (-40, -40) | — | TMP **56**, Center, wrap, Ink, `"Little Garden\nHelpers"` |
| `TipCard` | centre | (0, 124) | **(880, 352)** | `panel_cream`, Sliced, **PPUM 2**, raycast off |
| ` └ Head` | (0.5,1) of card | (0, -64) | (720, 48) | TMP **40**, Center, Ink 0.80, **"Did you know?"** |
| ` └ Glyph` | (0,0.5) of card | (120, -36) | **(160, 160)** | Simple, `preserveAspect`, raycast off |
| ` └ Text` | (0,1)/(1,1) of card | offsetMin (220, -312), offsetMax (-40, -112) | — | TMP **40**, **MidlineLeft**, wrap, Ink |
| `MeterFrame` | centre | (0, -152) | **(480, 120)** | `meter_frame`, **Simple** |
| ` └ MeterFill` | stretch | offsets 0 | — | `meter_fill_growth`, **Filled**, Horizontal, Origin Left |
| `MeterLabel` | centre | (0, -256) | (800, 40) | TMP **32**, Center, Ink, **"Getting your garden ready"** |

Bands from the canvas centre, top down:

```
+760 … +500   TitlePlate           260
+300 … - 52   TipCard              352
- 92 … -212   Meter                120
-236 … -276   MeterLabel            40
```

Three numbers in that table are load-bearing:

- **480 x 120 is 4:1**, and `Image.Type.Filled` does not slice — the fill is
  drawn whole and revealed, so any rect that is not 4:1 squashes
  `meter_fill_growth`'s rounded caps. Same constraint §6's `CropMeter` and §5's
  plot meter are under.
- **`PPUM 2` on the tip card.** `panel_cream`'s 9-slice border is 80 a side;
  the card is 352 tall, so PPUM 1 would be fine vertically but the 880 width
  leaves only 720 of middle — halving the borders keeps the corner radius
  reading at the right size next to the 260-tall plate.
- **The bottom of the stack is -276, and the walkway's top edge is -310.**
  Ink on `tile_soil_path` is **2.26:1** and unreadable. Nothing on this screen
  is allowed below -280.

**There is no `app_mark` on this screen.** The Android splash showed it for two
seconds immediately before this drew, as the second of its two logos
(`studio_mark` then `app_mark`, `PlayerSettingsSetup.SplashLogoSeconds` each);
repeating it is the same picture twice. The wordmark is the thing `app_mark`
*cannot* carry — [ART.md](ART.md) explains why the game's mark has no
lettering — so the wordmark is what this screen adds.

### The progress affordance

**The bar covers two things at once, weighted.** `LGH.Core/LoadProgress.cs` is
the rule and it is under test:

```
fill = (stepsDone / stepCount) * 0.6  +  clamp01(op.progress / 0.9) * 0.4
```

- **`AsyncOperation.progress` caps at 0.9** while `allowSceneActivation` is
  false; the last tenth is the activation itself. Map it or the bar visibly
  stalls at 90% on every launch, which is the single most common
  loading-screen bug and reads to a child as "it broke".
- **`ResourceShare = 0.6`** is weighted where the bytes are — the content phase
  pulls eight ScriptableObjects whose references reach 54 further assets,
  including a 12 MB audio pack; the scene phase is one already-built scene.
  **Neither has been profiled.** If a cold start on the floor device shows the
  split is wrong, that constant is the one number to change, and
  `LoadProgressTests` pins the behaviour rather than the value.
- **The two phases run at once, not in sequence.** `LoadSceneAsync` is started
  before the first content step, and Unity deserialises on its own thread while
  this screen steps through `Resources/` on the main one. So it is a weight,
  not a running order, and either phase can be feeding the bar at any moment.

**The fill is a rate-limited chase, not a tween.** One mechanism, not two:

```csharp
float step = Mathf.Min(Time.deltaTime, 1f / 30f) / 0.6f;
float target = LoadProgress.Combine(ResourceSystem.StepsDone, ResourceSystem.StepCount, op.progress);
fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, target, step);

if (fill.fillAmount >= 0.999f &&
    LoadProgress.IsReady(ResourceSystem.StepsDone, ResourceSystem.StepCount, op.progress))
    op.allowSceneActivation = true;
```

Three things in that are load-bearing:

- **The `1f / 30f` clamp.** The first frame after a scene load can carry a
  `deltaTime` as large as `Time.maximumDeltaTime` (0.333 s), which would put the
  bar a third of the way across before the child has seen it start. It is also
  what stops the two phases looking like two different speeds: the fill rate is
  capped whichever phase feeds it, so a phase that finishes instantly makes the
  bar *sweep*, never jump.
- **Both conditions on activation.** "The child has seen a full bar" and "there
  is genuinely nothing left to wait for" are different questions. A full bar
  with the content load still queued behind it is the exact bug this screen
  exists to prevent, so `IsReady` is asked separately rather than inferred from
  the fill reaching 1.
- **`IsReady` compares against `0.9 - 1e-4`, not `0.9`.** Comparing a float to
  the number it is documented to equal is how an app hangs forever on the one
  device that returns 0.89999998, and this comparison gates scene activation —
  its failure mode is a game that never starts.

That is smooth, cannot outrun **600 ms** from empty, and needs no DOTween
sequence to keep in step with a value that changes every frame. A bar that is
full on frame one reads as broken; the 600 ms is an *animation* duration, not a
wait — the child cannot act during it either way.

**Total dwell: `max(real load, 600 ms)`, and nothing longer.**

### The bar has to cover the work that actually costs the time

> **Corrected after Kai built it, and the original was wrong on a fact.** This
> section used to say that `ResourceSystem`'s `Resources.LoadAll` ran
> *synchronously at activation, after the bar had reached 100%*, and proposed a
> one-line fix: have `LoadingScreen.Start` ask for the tips first, so the load
> happens under a moving bar.
>
> **It never ran at activation.** `ResourceSystem.Reload` carried
> `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`,
> which runs before `Loading.unity` has a single object in it — under the
> Android splash, before any UI exists at all. The content load had therefore
> **already finished** before the bar could draw its first frame. The proposed
> fix was both already implemented and moot: asking for the tips "first" asks
> for something that is already in memory.
>
> The section's *intent* — put the expensive work under a moving bar — is now
> true, but because Kai **moved the load**, not because anyone measured it.

**What is true now.**

- `Unload()` keeps the `BeforeSceneLoad` attribute
  (`Systems/ResourceSystem.cs:188-189`), and it is there for **freshness, not
  pre-loading**: entering Play mode with domain reload turned off leaves the
  previous session's static dictionaries in place, and they would never be
  re-read. It clears; it no longer loads.
- `LoadNextStep()` (`ResourceSystem.cs:147`) runs **one `Resources.LoadAll` per
  call**, five steps in all (`StepCount = 5`): tips, plants, quizzes, badges,
  sounds. `Resources.LoadAll` is synchronous — the frame does not return until
  it comes back — so a single call cannot be *drawn* as progress. Broken into
  steps and run one a frame, the bar can move between two blocking calls, and
  that gap is the only place it can move at all.
- **Tips are step 0 and run in `Start`**, because the tip is the one piece of
  content this screen puts on its own face and it wants it on frame one. The
  other four run in `Update`.
- **Sounds are step 4, deliberately last** — 20 clips behind a 12 MB pack, and
  nothing needs a sound until the child's first tap, which is a whole scene
  away.
- `EnsureLoaded()` still finishes whatever stepping has not reached, so any
  other script that asks for a crop mid-load gets a complete catalogue. The
  class's promise — *whichever script asks first triggers the load* — is intact.

**What genuinely lands at activation**, read out of the code rather than
assumed:

| Work | Where |
|---|---|
| The save-file read — `File.Exists`, `File.ReadAllText`, `JsonUtility.FromJson`, and the backup file if the main one is unreadable | `Systems/FileSaveStore.cs:82-89`, reading through `TryRead` at `:270-277` |
| `SaveMigrator.Migrate` over the loaded profile | `FileSaveStore.cs:89` |
| The cold-start catch-up — `ProfileSession.ColdStart`, which took over from `CatchUpAllPlants()` | `Managers/GameManager.cs:177`, from `Awake` |
| All of `GardenScreen.Start` wiring the garden — **including a full JSON write**, because `CheckAchievements` calls `SaveNow()` whenever it unlocks anything, and it is called before Boot is left | `Views/GardenScreen.cs:102` |

That list is **disk I/O on both ends** — a read on the way in and possibly a
write on the way out — on a cheap tablet's flash. None of it has been measured.

> **Measure before changing anything else.** Profile a cold start on the floor
> device and look at the gap between `fillAmount == 1` and the first garden
> frame. If it is over ~250 ms, the next step is holding the bar at 0.95 until
> the first Garden frame has rendered — not making the bar lie faster.

**A known, unmeasured risk: the sounds step can block a frame.** Of the 20
clips `Resources/Content/Sounds.asset` names, **15 are `DecompressOnLoad` with
`preloadAudioData` on**, so loading the library decompresses them on the main
thread. That freeze is not new — it has always been there — but it used to sit
*under the Android splash*, where a still image is what a child expects. It now
sits under a bar, a drifting butterfly and a bobbing helper, all three of which
stop together for its duration, because a blocked frame blocks everything.

**Do not change the import settings on the strength of this paragraph.** Nobody
has profiled it, the magnitude is unknown, and the two obvious fixes
(`CompressedInMemory`, or `preloadAudioData` off) each trade the freeze for a
different cost at the child's first tap. Jerry is profiling it in Play mode; the
number decides, not this document.

### What happens when loading finishes before the tip is read — which is always

A Grade 2–3 reader reads at roughly **60–90 words a minute**, about one word a
second. The tips below are 5–7 words, so reading one takes **5–7 seconds**. The
load takes 0.5–2.

**So the tip is never finished on the loading screen. That is the normal case,
not an edge case, and no honest design can fix it on this screen** — the only
ways to buy reading time are to make the child wait, and this game does not
make children wait for text:

| Rejected | Why |
|---|---|
| **Hold until the child taps** | Adds a gate before the menu's Play gate — two taps to reach the garden, the first of which teaches nothing. |
| **A timed floor of 4–6 s with "tap to skip"** | A first-time seven-year-old does not know that tapping skips, so for them it is simply a wait — stacked on top of the Unity logo and the 2 s mark. This is the shape of a dark pattern even when the intent is good. |
| **Shorter tips** | Below five words they stop being facts. |

**The answer is that the tip does not only live here.** The tip the loading screen
showed is the tip the **main menu's tip board** shows (§6.3), on a screen whose
dwell is the child's own and where tapping it gives the next one. Nothing is
lost, and a child who wants to read the sentence has as long as they like.

### The tip set

Twenty starter tips. Every one is **five to seven words**, at most **37
characters**, concrete, true of a Philippine home garden, and paired with a
glyph that says the same thing — so a child who cannot yet read the sentence
still gets the picture.

| # | id | Text | Words | Glyph |
|---|---|---|---|---|
| 1 | `tip_water_daily` | Plants drink water every day. | 5 | `hint_water` |
| 2 | `tip_water_soil` | Water the soil, not the leaves. | 6 | `icon_water_drop` |
| 3 | `tip_water_morning` | Water early in the morning. | 5 | `icon_sun` |
| 4 | `tip_water_toomuch` | Too much water hurts the roots. | 6 | `icon_water_drop` |
| 5 | `tip_weed_steal` | Weeds steal food from your plants. | 6 | `hint_weed` |
| 6 | `tip_weed_root` | Pull a weed out with its root. | 7 | `weed` |
| 7 | `tip_sun_food` | Plants make food from sunlight. | 5 | `icon_sun` |
| 8 | `tip_sun_lots` | Most vegetables need lots of sun. | 6 | `icon_sun` |
| 9 | `tip_plant_needs` | A plant needs soil, water and sun. | 7 | `tool_seed_packet` |
| 10 | `tip_seed_deep` | Do not plant a seed too deep. | 7 | `hint_plant` |
| 11 | `tip_soil_good` | Good soil is soft and dark. | 6 | `soil` |
| 12 | `tip_soil_dry` | Dry soil turns pale and hard. | 6 | `soil_dry` |
| 13 | `tip_tomato` | Tomatoes turn from green to red. | 6 | `tomato_3_ripe` |
| 14 | `tip_eggplant` | Eggplant grows shiny and purple. | 5 | `eggplant_3_ripe` |
| 15 | `tip_okra` | Okra tastes best when it is small. | 7 | `okra_3_ripe` |
| 16 | `tip_pechay` | Pechay leaves are ready in one month. | 7 | `pechay_3_ripe` |
| 17 | `tip_harvest` | Pick ripe food so more can grow. | 7 | `hint_harvest` |
| 18 | `tip_butterfly` | Butterflies help flowers make seeds. | 5 | `butterfly` |
| 19 | `tip_hands` | Wash your hands after gardening. | 5 | `tool_glove` |
| 20 | `tip_basket` | Carry picked food in a basket. | 6 | `tool_basket` |

**Every one is checkable by a teacher**, which is the bar: pechay does mature
in about a month, okra pods do go fibrous if left on the plant, harvesting
tomato / okra / eggplant does encourage more fruit, and butterflies are
pollinators.

**Crop names are the in-game `displayName`s** — Tomato, Eggplant, Okra, Pechay
(`Resources/Content/Plant_*.asset:16`). *Talong* is the manuscript's word and
the truer one for a Philippine home garden; if the crop assets are ever
renamed, tips 13–16 are renamed in the same change. **Do not let the tip and
the seed packet disagree about what a crop is called.**

**The glyph is 160, not 84 or 120, and that number was found by looking.** At
120 on a 7-inch tablet `pechay_3_ripe` is a green smear — the plant sprites are
drawn to be read at 240 in a plot, and the contact sheet flatters them at 240
even when they die at 120. At 160 pechay reads as a leafy plant. **Any new tip
that uses a plant sprite must be previewed at true size before it ships**;
[ART.md](ART.md)'s "the contact sheet lies" is the same lesson.

### How a tip is chosen

A **shuffle bag**: the twenty indices are shuffled, drawn one at a time, and
reshuffled when the bag empties — never repeating the tip that just showed,
including across a reshuffle. Over a two-week deployment a child sees all
twenty before seeing any of them twice, which a plain `Random.Range` cannot
promise.

- **The bag is a rule, so it is `LGH.Core`** — `Scripts/Core/TipBag.cs`, with
  an EditMode test: 1 000 draws over 20 tips gives each tip 50 ± 1 and never
  two identical draws in a row.
- **The state is `PlayerPrefs`, not the save file.** Three keys:
  `lgh.tips.order` (the shuffled indices), `lgh.tips.cursor`, and
  `lgh.tips.current` (the tip on screen now, which is how the menu knows which
  one Boot showed). **This deliberately does not touch `SaveData`** — a schema
  change means a `schemaVersion` bump, a migration and a test that loads the
  old shape, and a decorative sentence does not earn that.
  [NEXT_TASKS.md](NEXT_TASKS.md) §5 already sanctions `PlayerPrefs` for the
  mute setting; this is the same argument.
- **The content is a ScriptableObject**, `Runtime/Data/TipsAsset.cs`, generated
  into `Resources/Content/Tips_Garden.asset` by `Editor/TipContent.cs` — the
  `QuizContent` pattern, for the reason ARCHITECTURE.md §4 gives: starter
  content is generated, not hand-authored and committed by one person.

### States

| State | What is on screen |
|---|---|
| **Default** | Wordmark, one tip, a bar filling. |
| **First run** | Identical — there is no profile to read, and nothing here depends on one. `PlayerPrefs` missing means "shuffle a fresh bag". |
| **Instant load** (warm start) | The 600 ms fill floor still plays, so the screen is seen rather than flashed. A sub-200 ms flash of a full-screen UI reads as a glitch. |
| **Slow load** (cold start, 4 GB tablet) | The bar keeps moving, the butterfly keeps drifting. Nothing else changes. |
| **Load fails** | Cannot happen for a scene inside the APK. If `op` is somehow null, the screen logs once and loads Garden synchronously — a stall, not a dead end. |
| **Offline** | Identical. Nothing here is fetched; the game is offline by design. |
| **Audio** | `AudioManager` lives in Garden, so **the loading scene is silent**. That is correct: the first sound in the game should be the child's own first tap. |
| **No tips asset** | The card hides itself and the wordmark and bar re-centre. Same shape as `AudioManager` no-oping on a missing clip: a clone without `git lfs pull` gets a plain loading screen, not a console full of errors. |

---

## 6.3 What §6.1 and §6.2 change on the main menu

![The main menu as it ships, economy off](art/menu-tip-preview.png)

> **This image is the card in the build, not §6.3's card.** `node
> preview-ui.mjs menu 0.703` renders the **shipped economy-off menu, 960 x
> 1416** — §6.3's tip board, plus Today's Jobs ([GROWTH.md](GROWTH.md) §8.2)
> and Makers | Settings. §6.3's own 1244 card and the §6.10 1408 card are
> history; "The shipped card" below has the layout the code holds.
> `art/menu-preview.png` is the older 832 card and is left as a record.

Two things arrive on the menu card: a **tip board** (§6.2's tip, on a screen
where the child can read it at their own pace) and a **"Who made this?"**
button (§6.1's only route in). The card grows from **832 to 1244**.

Every child on the card is top-anchored, so **nothing above the tip board
moves**: `TitlePlate`, `Caption` and `StatusRow` keep the exact
`anchoredPosition` values §6 gives them. Two numbers change and two are new.

> **The next two tables and the budget block are §6.3's card, kept as the record
> of what this section decided. They are not the shipped positions** — the card
> has grown twice since. "The shipped card", below, has the live numbers, and
> `MainMenuScreen`'s constants beat both.

| Child | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|
| `Card` | (0, 0) | **(960, 1244)** | was (960, 832) |
| `TitlePlate` | (0, -170) | (800, 260) | unchanged |
| `Caption` | (0, -368) / (0, -446) | (800, 56) | unchanged |
| `StatusRow` | (0, -420) | (880, 132) | unchanged |
| **`TipBoard`** | **(0, -692)** | **(800, 200)** | `panel_wood`, Sliced, PPUM 1, **`Button`** |
| ` └ Glyph` | (0,0.5), (96, 0) | **(144, 144)** | Simple, `preserveAspect`, raycast off |
| ` └ Text` | stretch | offsetMin (216, 24), offsetMax (-32, -24) | TMP **40**, **MidlineLeft**, wrap, Ink |
| `PlayButton` | **(0, -932)** | (560, 200) | was (0, -692); sprite, glyph and label unchanged |
| **`MakersButton`** | **(0, -1138)** | **(560, 132)** | `button_cream`, Sliced |
| ` └ Glyph` | (0,0.5), (66, 0) | (64, 64) | `reward_heart`, Simple, `preserveAspect`, raycast off |
| ` └ Label` | stretch | offsetMin (108, 14), offsetMax (-32, -14) | TMP **40**, Center, Ink, **"Who made this?"** |

```
   0 …  40   card margin           40
  40 … 300   TitlePlate           260
 300 … 340   gap                   40
 340 … 396   Caption               56
 396 … 420   gap                   24
 420 … 552   StatusRow            132
 552 … 592   gap                   40
 592 … 792   TipBoard             200   ← new
 792 … 832   gap                   40
 832 …1032   PlayButton           200
1032 …1072   gap                   40
1072 …1204   MakersButton         132   ← new
1204 …1244   card margin           40
```

Card half-height is **622** against the floor device's 910.8, so the card
clears the screen by 289 units on every aspect in §2's supported envelope.
(That clearance is §6.3's. The shipped card is taller — see "The shipped
card" below, where it is 120.8 with the economy on.)

**The tip board sits above Play, not below it.** The card then reads top to
bottom as *this is the game → this is what your garden needs → here is
something to know → Play*, and the one action the screen exists for is still
the last thing and the lowest thing, in the thumb zone. Putting the board below
Play would leave the hero button stranded in the middle of the card.

**The board is `panel_wood` and the makers button is `button_cream`**, and the
pairing is not arbitrary: on this card wood means *signage* (the wordmark plate
is already wood) and cream means *button*. Two cream rounded rectangles stacked
would read as two buttons of equal weight, one of which is a sentence.

`speech_bubble` was the obvious sprite for a tip and is rejected: its bottom
9-slice border is **150** (`ArtImportSettings.SliceBorders`) because the tail
lives in it, which forces the band to at least 230 units, and the tail would
point at nothing.

**The glyph is 144 here and 160 on the loading screen, and both are the same
rule.** §6.2 found by looking that a plant sprite dies at 120; the board's well
is 152 units tall after its 24 insets, so 144 is the largest that fits. Checked
at true size with `node preview-ui.mjs menu 0.703 tip=15` — pechay reads. **A
tip glyph is never smaller than 144 on either screen**; if a future tip needs a
sprite that fails at 144, change the sprite, not the size.

**Tapping the board gives the next tip** — `TipBag` draws, the glyph and text
swap, the text scales 0.96 → 1.0 over 150 ms ease-out, and
`SoundId.UiTap` plays. That is "something else to tap while waiting" (the
no-dead-ends rule) on the one screen in the game that is pure waiting.

**`MakersButton` uses the size ladder's *Secondary wide button*, 560 x 132** —
the role §1 lists as unused since the badges row split. It is cream so it does
not compete with the green hero above it.

**Where Settings goes now.** §6 reserved (0, -902) at 560 x 140 for a Settings
button and that slot is now the tip board's. Settings takes the **right half of
the makers row** instead, exactly as Progress took the right half of the badges
row:

| Child | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|
| `MakersButton` | (-144, **-1310**) | **(272, 132)** | `button_cream`; glyph `reward_heart` 64 at x 44; label offsetMin (88,14)/(-16,-14), TMP **40**, **"Makers"** |
| `SettingsButton` | (144, **-1310**) | **(272, 132)** | `button_blue`; glyph `btn_settings` 64 at x 44; label as above, **"Settings"** |

"Makers" at TMP 40 is about 134 units against the 168-unit well, the same fit
"Badges" has. **The row was at -1138 when this section was written**; Today's
Jobs took that slot and pushed the whole split row down one band — see below.

### The shipped card — the layout the code holds

**This supersedes every position above and every position in §6.10's entry-point
table.** The numbers live once, as constants on
`Scripts/Runtime/Views/MainMenuScreen.cs` (`CardHeight`, `CardHeightNoMarket`,
`PlayY`, `ChallengeY`, `UtilityRowY`, `MakersWideY`); the builder reads them and
`Tests/EditMode/Content/MenuLayoutTests.cs` pins them to the budget below. **The
code is the source of truth — if this table and the constants disagree, the
table is wrong.**

| Child | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|
| `Card`, economy **on** | (0, 0) | **(960, 1580)** | was 1408 |
| `Card`, economy **off** | (0, 0) | **(960, 1416)** | was 1244 |
| `PlayButton` | (0, -932) | (560, 200) | unchanged since §6.3 |
| **`ChallengeButton`** | **(0, -1138)** | **(560, 132)** | `button_orange`, Sliced; glyph `reward_badge` 84 at x 86, swapped for `mark_correct` when all three are done; label offsetMin (148, 16) / offsetMax (-32, -16), TMP **48**, Center, Ink, **"Today's Jobs"**. Both economy states. [GROWTH.md](GROWTH.md) §8.2 |
| `MarketButton` (economy on) | (-144, **-1310**) | (272, 132) | `button_orange`; otherwise §6.10's spec, unchanged |
| `MakersButton` (economy off) | (-144, **-1310**) | (272, 132) | `button_cream`, **"Makers"**, glyph at x 44 |
| `SettingsButton` | (144, **-1310**) | (272, 132) | `button_blue`, unchanged otherwise |
| `MakersButton` (economy on) | (0, **-1474**) | (560, 132) | `button_cream`, **"Who made this?"**, glyph `reward_heart` 64 at x **66**, label offsetMin (108, 14) / offsetMax (-32, -14) |

```
   0 …  40   card margin                 40
  40 … 300   TitlePlate                 260
 300 … 340   gap                         40
 340 … 396   Caption                     56
 396 … 420   gap                         24
 420 … 552   StatusRow                  132
 552 … 592   gap                         40
 592 … 792   TipBoard                   200
 792 … 832   gap                         40
 832 …1032   PlayButton                 200
1032 …1072   gap                         40
1072 …1204   ChallengeButton            132   ← "Today's Jobs", 560 wide
1204 …1244   gap                         40
1244 …1376   Market | Settings          132     (Makers | Settings, economy off)
           ┌──────────────────────────────────────────────────────────────┐
           │ economy OFF ends here: 1376 + 40 card margin = card 1416      │
           └──────────────────────────────────────────────────────────────┘
1376 …1408   gap                         32   (a button row and the next, §1)
1408 …1540   MakersButton               132   ("Who made this?", 560 wide)
1540 …1580   card margin                 40   ← economy ON: card 1580
```

Half-heights **790** (economy on) and **708** (off) against §2's floor device
budget of 910.8: clearances of **120.8** and **202.8**. The teacher profile
picker already ships at 1736, so the menu is not the tallest card in the game —
`MenuLayoutTests.BothCards_ClearTheFloorDevice` asserts exactly that.

**Nothing above Play has ever moved.** Every child is top-anchored, so the four
card heights this section has been through — 832, 1244, 1408, 1580 — changed
only what is below the tip board.

**Why Today's Jobs sits here and not at GROWTH §8.2's (0, -902).** That slot was
the tip board's from §6.3 onward and §6.10 filled the card out to 1408 with no
free units left in it, so the row could not be inserted without moving
something. Three options were measured; this one — append below Play, grow the
card — was chosen because it keeps the child's daily control adjacent to Play
(nearer than the teacher's Settings), leaves every other row where the build
already had it, and costs only vertical budget the floor device has.

### States, for both new elements

| State | Tip board | Makers button |
|---|---|---|
| **Default** | The tip Boot showed, from `lgh.tips.current` | Always present, always the same |
| **First run** | A freshly shuffled bag's first tip | unchanged |
| **No tips asset** | Board hides; everything below it rises 240 units (`Card` → **1340** with the economy on, **1176** without) | unchanged |
| **Tapped** | Next tip, 150 ms pop | Opens `GameState.Developers` |
| **Longest string** | Tip 16, 37 chars, wraps to two lines in the 624-unit well; the 152-unit well holds three | "Who made this?" is 14 chars, ~269 of 420 units |

---

## 6.4 Accessibility, dp and cost for §6.1–§6.3

> **Superseded in one place.** §6.6 adds the two garden helpers to the loading
> screen, and that is two new sprites and three new palette colours. Everything
> below is still true of §6.1, §6.3, and of §6.2 without the helper — which is
> what the screen is with one `GameObject` deactivated.

**Zero new sprites.** Both screens are built entirely from the existing pack —
`panel_cream`, `panel_wood`, `button_cream`, `button_green`, `btn_close`,
`btn_back`, `reward_heart`, `meter_frame`, `meter_fill_growth`, the four
`tool_*`, `icon_book`, and the tip glyphs (all `hint_*`, `icon_sun`,
`icon_water_drop`, `soil`, `soil_dry`, `weed`, `butterfly`,
`tool_seed_packet`, and the four `*_3_ripe`). Nothing goes through
`tools/art/`, nothing new goes into Git LFS.

### Contrast (WCAG 2.1, computed)

| Pair | Ratio | Where | Verdict |
|---|---|---|---|
| Ink on `panel_cream` | **11.72 : 1** | panel titles, maker names, boot tip text | AAA |
| Ink 0.80 on `panel_cream` | **6.42 : 1** | subtitle, role line, "Did you know?" | AA |
| Ink on `button_cream` fill | **11.72 : 1** | maker rows, makers button | AAA |
| Ink over `button_cream`'s base plate | **9.03 : 1** | worst case in a row | AAA |
| Ink on `panel_wood` | **5.00 : 1** | wordmark, menu tip board | AA (and it is large text) |
| Ink on `button_green` | **5.09 : 1** | Back label | AA |
| Ink on `tile_grass` | **5.94 : 1** | boot meter label | AA |
| Ink on `tile_soil_path` | **2.26 : 1** | — | **fails; nothing is placed there** |

Every ratio assumes §1's ink fix (`#3A3226`), which is in the build.

### Greyscale and colour-blindness

Checked with `node preview-ui.mjs loading 0.703 grey` and
`... credits 0.703 grey`, looked at rather than reasoned about.

- **Credits**: nothing on it is colour-coded at all — rows differ by glyph and
  by words, and the two exits differ by shape (disc vs wide button) and by
  position. It passes trivially, which is what a static screen should do.
- **Boot**: the one colour-only pair is the meter's green fill against its
  cream track. In greyscale the edge is visible but the two greys are close.
  It carries **two other channels — a hard moving edge and position** — so it
  is not colour alone, and a progress bar that is impossible to misread is not
  worth a second sprite. **If it ever needs one**, the drop-in is swapping a
  plant sprite seed → sprout → leafy → ripe at 25 / 50 / 75 / 100 %, which
  teaches the four stages with zero new art. Costed at `[S]`; not recommended
  for alpha.

### Touch targets, on §7's factors (7-inch tablet x 0.469, phone x 0.447)

| Element | ref | 7" tablet | Phone | Verdict |
|---|---|---|---|---|
| `BackButton` (credits) | 560 x 140 | 263 x **66 dp** | 250 x 63 dp | the biggest thing on the card |
| `CloseButton` (credits) | 120 | **56 dp** | 54 dp | matches every other panel |
| Maker row | 860 x 120 | 403 x **56 dp** | 384 x 54 dp | above 48 |
| `TipBoard` (menu) | 800 x 200 | 375 x **94 dp** | 358 x 89 dp | ties Play for the largest |
| `MakersButton` (menu) | 560 x 132 | 263 x **62 dp** | 250 x 59 dp | above 48, matches Badges |
| Boot screen | — | — | — | **nothing is tappable** |

Type: Display 56 = 26 sp, Heading 48 = 22 sp, Reading 40 = **19 sp**, Label 32 =
15 sp on the floor device. Every string a child must read to act — the tips,
the names, both exit labels — is Reading or above.

### Cost

| Item | Size | Notes |
|---|---|---|
| `GameState.Developers` + `DevelopersScreen.cs` + `BuildDevelopersPanel` | `[S]` ~½ day | Modelled on `AchievementsScreen`; no `LGH.Core` change, no test change |
| Menu card: tip board, makers button, Play moves | `[S]` ~2 h | Two `MakeImage`s, one `MakeButton`, three numbers |
| `Loading.unity` + `LoadingScreen.cs` + `BuildLoadingScene` + build-order fix | `[M]` ~1 day | Own camera, `EventSystem`, canvas; `BuildWorld` extracted so both scenes call it |
| `TipBag` in `LGH.Core` + EditMode test | `[S]` ~2 h | One of the two rules in this piece of work |
| `LoadProgress` in `LGH.Core` + EditMode test | `[S]` ~2 h | The other. Added when the bar became two-phase — weighting and the activation gate are float arithmetic with edge cases, which is what earns Core and a test rather than a place inside `LoadingScreen` |
| `TipsAsset` + `TipContent.cs` + 20 tips | `[S]` ~2 h | Generated, like the quiz |
| **Runtime cost on the floor device** | — | Credits: ~14 quads while open, otherwise one inactive `GameObject`. Menu: +2 Images, +1 TMP. Loading: a second scene of ~20 objects, unloaded the moment Garden activates; peak memory rises for roughly one frame during activation. No new textures, so no atlas change. |

---

## 6.5 Wiring — the build order for §6.1 to §6.3

Two independent pieces of work. **Do them in this order**: the credits panel
needs nothing from the loading screen, the loading screen needs `TipBag` and
`TipsAsset`, and the menu's tip board needs all three.

### A. The credits panel — seven edits

1. **`Managers/GameManager.cs:30-43`** — append `Developers` after `MainMenu`.
   Appended, never reordered, for the reason the enum's own comment gives.
2. **`Runtime/Views/DevelopersScreen.cs`** — new, modelled on
   `AchievementsScreen`. Serialized fields: `panel` (GameObject),
   `closeButton` (Button), `backButton` (Button), `makerGrid` (RectTransform),
   `makers` (a small `[System.Serializable]` struct array of name / role /
   sprite), `rowSprite` (Sprite).
   - It builds its rows at runtime, so it needs **its own `Ink` constant** —
     `new Color(0.227f, 0.196f, 0.149f)`. That makes six holders of that value;
     the comment at `SampleGardenBuilder.cs:154-158` counts them, so update it in
     the same change. **Do not copy `#384733` from an older file.**
   - `Awake`: `panel.SetActive(false)`; both buttons →
     `AudioManager.Play(SoundId.UiBack)` then
     `GameManager.Instance.GoTo(GameState.MainMenu)`. **`MainMenu`, not
     `Garden`** — see §6.1.
   - `Open()` / `Hide()`: the `ProgressScreen` shape. Read-only, rebuilt from
     scratch, nothing to keep in step.
   - Each row is a `Button` whose listener is the 200 ms bounce and
     `SoundId.UiTap`, and nothing else.
3. **`GardenScreen`** — three lines, mirroring the main menu's exactly: a
   `[SerializeField] DevelopersScreen developersScreen`; `if (previous ==
   GameState.Developers && developersScreen != null) developersScreen.Hide();`
   in `OnStateChanged`; and `case GameState.Developers: OpenDevelopers();
   break;` with a null-checked `OpenDevelopers()`.
4. **`MainMenuScreen`** — one serialized `Button makersButton`, wired in
   `Awake` to `SoundId.UiPanel` then `GoTo(GameState.Developers)`.
   **`UiPanel`, not `UiConfirm`** — this button opens something, which is the
   rule §6 states for every button except Play.
5. **`SampleGardenBuilder`** — `BuildDevelopersPanel(canvasRect)` called
   **after `BuildMainMenuPanel` and before `BuildToast`**, plus
   `screenSo.FindProperty("developersScreen")`. Build order is load-bearing
   (ARCHITECTURE.md §3): the toast must stay the last sibling.
6. **`BuildMainMenuPanel`** — the card grows to 1244, `PlayButton` moves to
   (0, -932), and `MakersButton` is added at (0, -1138). *(Built. The card and
   the makers row have moved twice since — §6.3 "The shipped card".)* Wire it into
   `MainMenuScreen`'s new field.
7. **Run `Little Garden Helpers > Build Sample Garden Scene`.**

**No `LGH.Core` change and no EditMode test change** — nothing here is a rule.

### B. The boot scene and the tips

1. **`Scripts/Core/TipBag.cs`** — the shuffle bag, engine-free. **Write
   `Tests/EditMode/TipBagTests.cs` first**: 1 000 draws over 20 tips gives
   each 50 ± 1 and never two identical draws in a row, including across a
   reshuffle. A rule without a test is not done (ARCHITECTURE.md §7).
2. **`Runtime/Data/TipsAsset.cs`** — a ScriptableObject holding
   `{ id, text, glyph }` rows; **Assets → Create → Little Garden Helpers →
   Tips**.
3. **`Editor/TipContent.cs`** — generates `Resources/Content/Tips_Garden.asset`
   from §6.2's table, the `QuizContent` pattern. Called from
   `BuildScene` beside `QuizContent.CreateOrUpdate()`.
4. **`ResourceSystem`** — one more typed lookup, the same shape as the sound
   library.
5. **`SampleGardenBuilder`** — extract the existing `BuildWorld(Transform)` so
   both scenes call it (§6.6 changes it again, to hand back its canvas for the
   helper), then add `BuildLoadingScene()` creating
   `Assets/_Project/Scenes/Loading.unity` with:

   ```
   Loading.unity
   ├── --- SYSTEMS ---
   │   └── EventSystem            InputSystemUIInputModule (no taps, but the
   │                              canvas needs it and Garden expects one gone)
   ├── --- WORLD ---
   │   ├── Main Camera            orthographic, solid Sky, + AudioListener
   │   └── WorldCanvas            the same BuildWorld output, sorting -10
   └── --- UI ---
       └── Canvas                 LoadingScreen, Overlay, 1080x1920
           ├── TitlePlate │ Title
           ├── TipCard    │ Head, Glyph, Text
           ├── MeterFrame │ MeterFill
           └── MeterLabel
   ```

6. **`AddSceneToBuildSettings`** currently inserts at index 0, so the last
   scene built wins. It needs an explicit index: **Loading 0, Garden 1.** Get this
   wrong and the APK opens on the garden and never shows the loading screen — and
   it will look like the loading screen "did not work".
7. **`Runtime/Views/LoadingScreen.cs`** — new. `Start`, **in this order**:
   1. `SceneManager.LoadSceneAsync("Garden", LoadSceneMode.Single)` with
      `allowSceneActivation = false`. **`Single`**, so there is never a frame
      with two `AudioListener`s.
   2. **Then** run `ResourceSystem.LoadNextStep()` once. That is step 0, the
      tip set, and it is the only content step that runs in `Start` — the
      other four run one a frame in `Update`, so the bar can move between two
      blocking `Resources.LoadAll` calls. See §6.2, *"The bar has to cover the
      work"*, and read its correction box before you touch this: the earlier
      version of this step was written against a load that had already happened
      under the splash.
   3. Read the tip through `ResourceSystem.LoadedTips`, **not `Tips`** —
      `Tips` calls `EnsureLoaded`, which finishes the whole content load on
      the spot and leaves the bar with nothing left to report.
   4. Pick a tip through `TipBag`, reading and writing the three `PlayerPrefs`
      keys, and fill the card.

   `Update` is the rate-limited chase from §6.2 — one `LoadNextStep()`, then
   `Mathf.MoveTowards` toward `LoadProgress.Combine(stepsDone, stepCount,
   op.progress)` at `Mathf.Min(Time.deltaTime, 1f/30f) / 0.6f`, and
   `allowSceneActivation = true` only when the fill has reached 0.999 **and**
   `LoadProgress.IsReady` agrees. **No DOTween on this screen**; a tween
   fighting a per-frame target is two mechanisms doing one job.
8. **`MainMenuScreen`** — read `lgh.tips.current`, fill the tip board, and wire
   the board's `Button` to draw the next tip.
9. **Rebuild both scenes**, then check in the Device Simulator at 800 x 1280
   that the bar moves and that the hand-off shows no jump in the scenery.

**`LGH.Core` gains two files and two test files** — `TipBag` (the shuffle bag)
and `LoadProgress` (the two-phase bar's weighting and its activation gate).
Both are rules with edge cases and both are engine-free, which is what earns
them Core and a test rather than a place inside `LoadingScreen`. **`SaveData`
is not touched**, so there is no `schemaVersion` bump and no migration.

---

### AchievementToast

`panel_wood` with cream text measures **2.34:1** for the title and **2.01:1**
for the description. It is the worst contrast in the build.

| Element | Change |
|---|---|
| `Banner` | `panel_wood` → **`panel_cream`**, Sliced; sizeDelta (860,190) → **(880, 200)** |
| `Badge` icon | anchor (0,0.5), pivot (0,0.5), pos (44,0), size **(120,120)** |
| `Title` | anchor (0,0.5)/(1,0.5), pos **(82, 30)**, sizeDelta **(-228, 56)**, TMP **48**, Left, **Ink** |
| `Description` | anchor (0,0.5)/(1,0.5), pos **(82, -28)**, sizeDelta **(-228, 48)**, TMP **32**, Left, **Ink 0.80** |

`hiddenY` and `shownY` on `AchievementToast` stay at 260 / -170; the banner is
10 units taller, which is inside the tolerance of a transient drop-in. The
celebration was never coming from the wood — it comes from the badge icon, the
slide, and `SoundId.BadgeUnlocked`. `panel_wood` stays in the pack for the
signboard.

### PlotFx

No change. It must stay between `ProgressButton` and `QuizPanel` in sibling
order so drops and coins fly over the garden and under an open panel.

---

## 6.6 The beta loading screen — the garden helper

![The beta loading screen at the size a child sees it](art/loading-beta-preview.png)

> `node preview-ui.mjs beta 0.703` in `tools/art`. Same arguments as `loading`:
> `tip=15` picks a tip, `progress=0.45` sets the bar, `grey` for the
> colour-blind check. `node preview-ui.mjs loading 0.703` renders §6.2's
> version — the two PNGs side by side are the comparison.

**"A child about to go to the garden", as an art pass on §6.2 — not a redesign
of it.** Two children, in fact: one per launch, alternating. The tip card, the shuffle bag, the 4:1 meter, the `progress / 0.9`
mapping, the 600 ms fill floor and the tip carrying through to the menu's tip
board all stand unchanged. Nothing in `LGH.Core` moves, no rule changes, no
EditMode test changes.

### What "beta" means here, and what this replaces

Read plainly: this is the loading screen the **beta build** ships — the one the
25 students and 5 teachers will see — not an A/B experiment to be measured.
So it **replaces** §6.2's zero-art visual as the default.

**It replaces it as one `GameObject`.** The helper is a single `Image` added to
`Loading.unity`, carrying both children's sprites and one `PlayerPrefs` int to
pick between them; deactivating it in the Inspector gives §6.2's screen back
exactly, pixel for pixel, because nothing else moves. That is the whole
flip-to-compare mechanism:

- no boolean on `LoadingScreen`, no `#if`, no second scene, no build variant;
- a `[SerializeField] GameObject helper` that is simply left null in a scene
  that does not want one is the *only* code the toggle needs, and it is only
  needed at all because of the fade below;
- and for comparing without opening Unity, `docs/art/loading-preview.png` and
  `docs/art/loading-beta-preview.png` are both checked in.

### It is new art, and there was nothing to reuse

The pack had **no person in it** — 76 sprites across seven groups, and the
closest things to a figure were `tool_glove`, `tool_watering_can` and
`tool_basket`, which are objects. So:

> **§6.4's "Zero new sprites" no longer covers this screen.** It is still true
> of §6.1 (credits) and of §6.2 as originally specified. This subsection is the
> exception, and it is the whole cost of the change.

| | |
|---|---|
| **New sprites** | 2 — `kid_helper_girl` and `kid_helper_boy` |
| **New named colours** | 3 — `skin`, `skinDark`, `hair` in `lib/palette.mjs`. `skinDark` is the family's low shade and is **currently unused**: at 250 px a shaded forearm is two greys nobody can tell apart. It is defined because the palette's every family is base/dark/light and a later, larger use of these figures will want it. **The boy needed none of his own** — his cap-less head, terracotta pot and aubergine trowel are all colours the pack already had |
| **New PNGs in Git LFS** | `Art/Pack/World/kid_helper_girl.png` and `kid_helper_boy.png`, 512 px each |
| **Pack total** | 76 → **78**; World group 9 → **11** |
| **Atlas / material** | none. Both are World-group props on a scene that is unloaded at activation, not UI-atlas sprites |
| **Sliced sprites** | none added; `ArtImportSettings.SliceBorders` needs no new row |

### The sprites — two children, one body

| Sprite | Group | Authored | Exported | Source |
|---|---|---|---|---|
| `kid_helper_girl` | World | 512-unit space, one `OUTLINE` ink line | 512 px | `tools/art/sprites/world.mjs` |
| `kid_helper_boy` | World | same | 512 px | same |

Rebuild: `cd tools/art && node build-art.mjs kid_helper` builds both, then
`node build-art.mjs --sheet` unfiltered to refresh the sheet and the manifest.

> **Do not finish on a filtered build.** `build-art.mjs` rewrites
> `art/asset-pack.json` from whatever survived the filter, so
> `node build-art.mjs kid_helper` leaves a two-sprite manifest behind. Filter to
> iterate; run it unfiltered before you stop.

**They are one drawing with four things swapped, and that is a design decision,
not a saving.** A wholly separate second child would have been two sprites'
worth of drawing for the same two sprites' worth of PNG — and it would have
drifted. The placement below is **one rect**, tuned to one set of clearances,
and it is only true of both children if both children are the same height, the
same stance and the same footprint. `helperFigure()` in `world.mjs` guarantees
that by construction rather than by care.

What a child actually reads as "the other one", at the 250 px this is drawn at:

| Channel | Girl | Boy | Survives greyscale? |
|---|---|---|---|
| **Head** | wide gold straw hat, shoulder-length hair | no hat, short dark hair | **yes** — 0.62 vs 0.05 luminance, the biggest step on either figure |
| **Prop** | grey watering can, spout left | terracotta pot of soil, aubergine trowel standing in it | **yes** — different silhouette, and terracotta is a colour nothing else on this screen uses |
| Shorts / shoes | blue shorts, red shoes | red shorts, blue shoes | **no** — see below |

**The shorts-and-shoes swap is a bonus channel and is not load-bearing.**
`waterDark` and `tomatoDark` are 0.198 and 0.137 — in greyscale they are the
same dark, and to a deuteranope red and blue are the pair that survives, but
the *swap* between two figures never seen side by side is not something anyone
can hold in memory. §8's rule is satisfied by the two shape channels above it;
the colour swap is there because it costs nothing, not because it works.

Five decisions in these sprites are worth recording, because each is a thing
that was drawn and then changed after looking at it at 250 px:

1. **Front-facing, not a back view walking away.** A back view carries "about
   to go" better than anything else, and it would also have dodged the
   skin/path problem below outright. It loses the face, and for
   six-to-twelve-year-olds the face is worth more than the direction cue — this
   figure has to be someone a child recognises as themselves. The going is
   carried by the hat, the gear and the fade instead.
2. **Filipino skin, named in the palette.** `skin` `#C98A5E` / `skinDark`
   `#A96C46`. A pink default would be the wrong picture of the children this is
   made for, and `palette.mjs` is the only place a colour is allowed to be
   invented.
3. **The boy is bare-headed, and it is the biggest single call in the pair.**
   A second straw hat made the two children read as *one child with different
   hair*, because at 250 px a 146 px gold brim is the loudest shape on either
   figure. Losing it costs the "gardener" signal the hat carries and buys back
   an unmistakable silhouette, the strongest background separation on either
   figure (hair on grass, **4.15:1**), and a whole face instead of one a brim
   cuts in half. The pot of soil carries the gardening.
4. **One prop each, and both are gear that is still on the ground.** A basket
   was drawn and cut: a basket is what you carry *back*, so a child holding one
   has already harvested and the tense of the picture is wrong. The can stands
   on the grass with a hand on its handle; the pot stands on the grass with a
   hand on its rim. Carried, the can hung from a 40-unit stub of arm that its
   own sleeve completely covered, and the hand came out as a ball of skin
   floating on a grey bucket.
5. **The boy's pot holds soil, not a seedling.** A sprout was drawn and cut:
   leaf green measures **1.08:1** against the grass it stands on, so it was a
   green shape on a green field — gone in greyscale and gone to a deuteranope.
   Soil is 2.00:1 against the same grass, and "a pot of soil" is the more
   accurate picture anyway: he has not planted yet either.

### Where it goes, and why exactly there

> **§6.7 retires the reasoning in this subsection but keeps every number.**
> The walkway is gone with the rest of the scenery, so "she stands below it on
> grass" no longer means anything — her rect is unchanged because it is also
> simply where a 250 px figure fits between the meter label and the bottom of
> the floor device. What guarantees her contrast now is §6.7's band C floor,
> not the measurement below. The measurement is left here because it is why the
> floor is the number it is.

The walkway is the constraint, and it is **centre-anchored** —
`SampleGardenBuilder.cs:1184-1188` puts it at `anchoredPosition (0, -560)`,
250 tall, `pivotY 0`, anchors `(0, 0.5)`–`(1, 0.5)`. So it occupies
**-560 … -310 on every aspect in the envelope**, and it cuts the only free band
on the screen in half.

**Skin on the path is 1.28:1 at the same hue**, which no outline rescues:
rendered on a `tile_soil_path` swatch the arms and legs stop having edges and
the wave stops reading. So the helper goes **below** the walkway, on grass, and
is **centre-anchored to match it** — bottom-anchoring would let the gap between
her and the path swing by 160 units across the envelope, and on the 16:10 floor
device it would push her head onto the path, which is the one thing the
placement exists to prevent.

That leaves **-560 down to -910.8** (the floor device's bottom edge, §2's
device check) — 350 units — and the figure is drawn 356 tall, i.e. at the
largest size that fits.

| Child | anchors | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `Helper` | (0.5, 0.5) both | **(0.5, 0)** | **(0, -895)** | **(390, 390)** | `kid_helper_girl` at author time, swapped at runtime; **Simple**, `preserveAspect` **on**, `raycastTarget` **off** |

That is exactly what `MakeProp` produces — bottom pivot, preserve aspect,
raycast off — so she is built the same way the tree, the bush and the sign are,
and her position is the y her feet stand at rather than the y of her middle.

The sprite has transparent margin, so the rect and the ink are not the same
band. Both matter:

```
rect        -505 … -895      390
drawn ink   -521 … -877      356      = 250 px on the floor device
```

Every clearance in that placement, worst case first:

| | Value | Against |
|---|---|---|
| **Waving hand, top** | **-579** | walkway near edge -560 — clears by **19**. The tightest number in the placement, and it is bare skin. Measured to the outside of the ink stroke, not the fill |
| Face circle, top | -564 | **already 4 below the walkway edge on both children**, before anything is drawn over it |
| Girl: hat brim, bottom | -607 | what actually covers her forehead |
| Boy: hair crescent, inner edge | -583 | what actually covers his — he has no brim, so the crescent hairline does the same job 24 units lower |
| Girl: brim top / boy: hair top | -525 | both cross the path's near edge by 35 units, on purpose — it grounds them in the scene. Gold on soil is 2.35:1, hair on soil 2.09:1 |
| Ink bottom (shadow) | -877 | floor device's bottom edge -910.8 — clears by **34** |
| Ink top | -525 | `MeterLabel` bottom -276 — clears by **241** |

**So "no bare skin on the path" is true of both children and true twice over:**
the face circle's own top is already below the walkway's near edge, and on top
of that the girl's brim and the boy's hairline each cover its upper arc. The one
piece of bare skin that comes near the brown is the waving hand, and it clears
by 19. Confirmed in `loading-beta-boy-preview.png` as well as by the numbers —
the boy's hair overlaps the brown exactly as the girl's brim does, and his face
is wholly on green.

**§6.2's "nothing below -280" is unchanged and unbroken.** That rule is about
ink-on-path *text*: the label would be 2.26:1 against the tile's dark speckle.
A world sprite is a different object — it carries its own fills and its own
outline, which is why every plant in the game sits on soil. The helper is
placed by the skin/path number above, not by the text rule.

**Outside the envelope.** On a 4:3 portrait tablet — which §2 already declares
unsupported — half-height is 831.4 and her shoes and shadow clip. The fix is the
same shape as §2's: `Helper` moves to `(0, -640)`. Nothing else changes.

### Which child, and when they swap — read this before building it

![The next launch](art/loading-beta-boy-preview.png)

> `node preview-ui.mjs beta-boy 0.703`. Same tip and same fill as
> `beta`, so the two images differ in exactly one thing.

**The brief was "alternating every time the loading screen is navigated". The
architecture cannot deliver what that sentence sounds like, and the gap has to
be said before the mechanism.**

`Loading.unity` is build index 0, and **nothing in the codebase ever loads
it.** The only two runtime scene loads in the project are
`LoadingScreen.cs:135` and `:147`, and both go to *Garden*. There is no
quit-to-menu, no restart, no `Application.Quit`. Every other screen is a panel
over a garden that is already running. So:

> **A "navigation to the loading screen" is an app launch, and only an app
> launch.** "Alternate every navigation" therefore means **alternate every
> launch**: one child per sitting, and a child never sees both in one sitting.

**And it is weaker than that.** §10's *Resume from background* row is already
on the record: Android keeps this app in memory for hours, `OnApplicationPause`
catches the plants up, and the child lands back where they were. A child who
opens the game every afternoon may not get a cold start for **days**, so
"alternate every launch" can mean the same helper greets them all week. That is
not a bug in the mechanism; it is the mechanism meeting Android.

**Three honest options, and my recommendation is the first.**

| | What it does | Cost |
|---|---|---|
| **A. Alternate per launch** *(recommended, and what is specced below)* | Exactly what was asked, at the only rate the architecture offers. One identifiable helper greets you; sometimes it is a girl, sometimes a boy. | one `PlayerPrefs` int |
| B. Both on screen at once | A child meets both every time and the plural in *Little Garden Helpers* is finally a picture. But two 250 px figures in a 350-unit band means two **175 px** figures, under the pack's proven floor, and it turns a character a child identifies with into a scene they watch. | a re-spec of the placement |
| C. Add a route back to the loading screen | Rejected outright. It is a new navigation whose only content is a progress bar, it re-runs `CatchUpAllPlants`, and §4's "no dead ends" is easier to keep if there is nowhere to go that has nothing in it. | — |

**A is recommended because one helper is a character and two are scenery.** For
six-to-twelve-year-olds a single figure who greets you is someone to be; the
alternation is what makes that person sometimes a girl and sometimes a boy,
which is the inclusive intent. If Jerry wants both visible in one sitting after
seeing the two renders, B is a placement change and no new art — say so and I
will re-spec it.

#### The mechanism

One `PlayerPrefs` int, `lgh.helper.current`, advanced in `LoadingScreen.Start`.

**It does not get a class in `LGH.Core`, and `TipBag` did.** That is not
inconsistency, it is the line: `TipBag` earned Core and an EditMode test because
a shuffle bag has a *rule* — a seam where a fresh bag must not open with the tip
the last one closed on, and a stored order that has to be validated against a
tip set that may have grown. Alternating between two has none of that. It has
exactly one edge case — C#'s `%` returns a negative for a negative input, so a
`PlayerPrefs` key somebody edited by hand could index −1 — and that is handled
by one wrap expression, not by a class and a test file.

```csharp
public static class HelperStore
{
    public const string CurrentKey = "lgh.helper.current";

    /// <summary>The helper for this launch, advanced and remembered.</summary>
    public static int Next(int count)
    {
        if (count <= 0) return 0;
        int next = PlayerPrefs.GetInt(CurrentKey, -1) + 1;
        next = ((next % count) + count) % count;   // a hand-edited key can be negative
        PlayerPrefs.SetInt(CurrentKey, next);
        PlayerPrefs.Save();
        return next;
    }
}
```

`SaveData` is **not touched** — no `schemaVersion` bump, no migration, no test
that loads the old shape. Same argument §6.2 makes for the tip bag and
[NEXT_TASKS.md](NEXT_TASKS.md) §5 makes for the mute setting: losing this key
costs a child one repeated helper and nothing else.

**Default −1 so the first launch shows index 0, the girl.** A fresh install
therefore always opens on the same child, which is what makes a first-run
screenshot reproducible for the defence panel.

### Reuse on the other screens: all three dropped, and the render is why

I said earlier that putting the helper on the main menu, the credits panel and
the empty states would cost **zero extra art**. That was true about art and
wrong about the thing that actually matters, and rendering it is what showed me:

> **Every other screen in this game is a panel over the running garden, so
> "the space below the card" is not empty — it is the garden's own
> Learn / Badges / Progress / Message stack at −444 … −920.** The loading screen
> is the only screen in the build whose lower third is genuinely free, because
> it is the only one with no garden UI behind it.

Rendered rather than reasoned about: two helpers below the credits card stand
squarely on top of the dimmed **Badges** and **My Work** buttons and the message
panel, and read as stickers pasted over a screen rather than as part of it.

| Surface | Free band on the floor device | Verdict |
|---|---|---|
| **Main menu** | card half-height 622 → 289 units below it | **Dropped.** 289 units is a 203 px figure, and it would wave and bob directly under `PlayButton` — §11's one rule is that no idle animation competes with the thing you want tapped, and Play is that thing. |
| **Credits panel** | card half-height 539 → 371 units below it | **Dropped.** The band is over the garden's button stack (see the render). Squeezed to 320 units to clear the card, each face lands at **70 px**, under the pack's proven 84 px floor. |
| **Empty states** | Badges card is 1540 → 140 units; the menu's all-growing caption band is 212 | **Dropped.** Out of room in both. The garden's own "waiting" state has room only where the buttons are, and a character in the garden competes with the plots, which are the thing to tap. |

**Nothing is lost by dropping them.** The helper's job is to be the first
picture of the game a child sees. She does that on the one screen that has
space for her, and a mascot that turns up on every surface stops being a
greeting and becomes wallpaper.

### What actually moves

Two things, and both are one line each in `LoadingScreen.Update`.

| | Spec | Job |
|---|---|---|
| **Fade out** | `helperImage.color.a = 1 − Mathf.InverseLerp(0.62f, 1f, fill)` | The hand-off. ~230 ms at the 600 ms fill floor — **but see the caveat below**, which is the two-phase bar's one consequence for this screen |
| **Bob** | `y = homeY + Mathf.Sin(Time.time * 3.9f) * 8f` — period 1.6 s, amplitude 8 units ≈ 5.6 px. `homeY` is read from the scene in `Start`, so it is **-895** and nobody has to keep two copies of the number in step | She reads as a character rather than a decal |

**The bob is slow and small on purpose.** §11's rule is that no idle animation
competes with the thing you want tapped; nothing on this screen is tappable and
the thing to watch is the bar, so a 1.6 s, 5.6 px bob is peripheral. If it
tests badly, set the amplitude to 0 — it is one number.

**The fade exists because §6.2's "the hand-off has no cut" is now half-true,
and that has to be said out loud.** The scenery still does not move: sky, hills,
grass, walkway, fence and props are the same `BuildWorld` call in both scenes.
But the helper is **not** in `BuildWorld` — the garden's -584…-920 band is
`LearnButton`, `BadgesButton`/`ProgressButton` and `MessagePanel`, and a shared
world prop standing there would sit behind three buttons. So she is built in
`BuildLoadingScene` only, and at activation she is gone.

Fading her over the last 38% of the bar turns that pop into an exit, and the
thing that lands where she stood is the garden's own button stack — so the eye
has somewhere to go. **Do not cross-fade the scenery**; it is identical, and
fading identical pixels is work that looks like a flicker.

#### The two-phase bar and the fade: a caveat, not a change

The bar §6.2 now specifies is weighted 0.6 content / 0.4 scene, and the scene
phase usually finishes first, so the **content** phase's plateaus are at
0.40 / 0.52 / 0.64 / 0.76 / 0.88. Three of those sit above `HelperFadeStart`,
and the helper's alpha at each is:

| Plateau | 0.64 | 0.76 | **0.88** |
|---|---|---|---|
| Helper alpha | 0.95 | 0.63 | **0.32** |

So on paper the fade can be caught half-done. **In practice it almost never is,
and the reason is timing rather than luck:**

- Step 0 (tips) runs in `Start`; steps 1–4 run one per `Update` frame. All five
  are therefore done within **four frames — 67 ms at 60 fps, 133 ms at 30**.
  Through all of them the rate cap binds and not the target: the target is
  already 0.24 on the first `Update`, and the bar can only have climbed 0.03.
- The bar needs **372 ms** just to *reach* 0.62, and 528 ms to reach 0.88.

By the time the bar arrives anywhere near the fade zone the content target has
long since become 1.0, so there is no plateau left to sit on: the bar sweeps
continuously and the fade is exactly the clean ~230 ms exit specified above.

**And the audio freeze is milder than it looks.** The one content step that
could block for a long time is the sounds library (step 4, the 12 MB pack —
§6.2's unmeasured risk). It runs on the **fourth `Update` frame**, and because
`LoadNextStep` is called *before* the fill is advanced, only three fill updates
have happened when it blocks: the bar is at **0.08 at 60 fps, 0.17 at 30** —
far below `HelperFadeStart`. A blocked frame
freezes the bar, the butterfly and the helper's bob together, but it freezes the
helper **fully opaque**, which is the butterfly's existing failure mode and not
a new one. It cannot strand a half-faded child.

**The case that is real is a slow scene load, not a slow content load.** To
park the bar at 0.88 the content must be finished (0.6 of the bar) while
`AsyncOperation.progress` is stuck at **0.630**. A cold start on the 4 GB floor
device can do that, and then the helper does sit at alpha 0.32 for as long as
the deserialisation takes.

**Verdict: document it, do not design around it.** Three reasons, in order:

1. **It is a slow dissolve, not a frozen artefact.** `Update` is still running
   during an async scene load, so the helper keeps bobbing while translucent.
   And nothing depends on her: the bar is the progress signal and the butterfly
   is the has-not-frozen proof. A decorative character taking longer to leave is
   not a failure state.
2. **The fix costs the thing §6.2 is built on.** Making the fade time-based once
   triggered means a timer running alongside the rate-limited chase — *"a tween
   fighting a per-frame target is two mechanisms doing one job"*, which is the
   argument this screen uses to keep DOTween off it. That argument is about the
   **bar**, which carries information; the helper carries none, so a timer for
   her alone would be a defensible exception. It is still not one worth taking
   before anyone has seen the problem.
3. **It is unmeasured.** Nobody has profiled a cold start on the floor device.
   §6.2 already says the same thing about the activation gap and the audio pack,
   and the same order applies: measure, then decide.

> **The trigger for revisiting, so this is a decision and not a shrug.** In the
> Device Simulator at 800 x 1280, cold, watch whether the bar visibly parks
> anywhere above 0.62 for more than about 250 ms. If it does, the cheapest fix
> is to make the helper's fade time-based once it starts — one float and one
> bool in `LoadingScreen` — and **not** to move `HelperFadeStart`, which cannot
> help: the scene phase's contribution is continuous in `op.progress`, so the
> bar can park at *any* value, not only at the content phase's five.

### States

Everything in §6.2's state table is unchanged. Two rows are added, and one is
re-read.

| State | What is on screen |
|---|---|
| **Instant load** (warm start) | The 600 ms fill floor still plays, so she is seen and fades rather than flashing. |
| **No tips asset** | The tip card hides itself, the wordmark and bar re-centre — **and the helper does not move.** She is positioned against the walkway, not against the stack above her. |
| **`helper` not wired** | `LoadingScreen` no-ops on a null reference and the screen is §6.2's exactly. Same shape as the missing-meter and missing-clip cases: a degraded screen, never an error. |

### Accessibility

**Contrast (WCAG 2.1, computed).** The figure's silhouette is carried by the
ink outline, and its internal parts by value steps between adjacent fills.

| Pair | Ratio | Where | Verdict |
|---|---|---|---|
| Ink outline on `grass` | **5.94 : 1** | the whole silhouette | passes 3:1 for a graphical object, comfortably |
| Ink outline on `cream` shirt | 11.72 : 1 | shirt edges, sleeves | AAA |
| Ink outline on `gold` hat | 8.04 : 1 | brim, crown | passes |
| Ink outline on `metal` can | 7.11 : 1 | can body, spout, rose | passes |
| Ink outline on `skin` | 4.37 : 1 | arms, legs, face | passes |
| `hair` against `skin` | **3.77 : 1** | the face against the hair framing it | passes 3:1 on its own, before the outline |
| `skin` against `cream` shirt | 2.68 : 1 | arm over torso | below 3:1 — carried by the outline |
| `gold` hat on `tile_soil_path` | 2.35 : 1 | the one part allowed to cross the path | a 146 px shape, not a detail |
| `hair` on `grass` | **4.15 : 1** | the boy's whole head | the best background separation on either figure |
| Ink outline on `pot` | 3.86 : 1 | the boy's pot | passes |
| `soilDark` in the `potDark` rim | 2.09 : 1 | the pot's mouth | drawn in `soil` it was 1.1:1 and the pot read as empty |
| `eggplant` against `skin` | 2.06 : 1 | trowel handle beside his forearm | in `wood` it was **1.13:1** and the two read as one stick |
| **`skin` on `tile_soil_path`** | **1.28 : 1** | — | **fails, same hue; this is why they stand on grass** |
| `skin` on `grass` | 1.36 : 1 | — | luminance is no help either; hue and the outline do it |
| `leaf` on `grass` | **1.08 : 1** | — | **fails; this is why the boy's pot holds soil and not a seedling** |

Two of those are worth reading together. Against grass, skin is 1.36:1 and
against the path it is 1.28:1 — nearly the same number. The difference is that
grass is *green*: the limbs are separated by hue there and by nothing at all on
the path. **A deuteranope loses that hue difference**, which is exactly why the
ink outline at 5.94:1 is the load-bearing channel and not the decoration.

**Greyscale**, checked with `node preview-ui.mjs beta 0.703 grey` and looked at:
the value ladder holds top to bottom — hat light, hair near-black, face mid,
shirt near-white, shorts dark, legs mid, shoes dark, can light. No two touching
parts share a value. The face still reads: eyes, cheeks and smile are all
visible. Rendered a second time on a `tile_soil_path` swatch as a control, the
arms and legs lose their edges, which is the evidence behind the placement rule
above rather than an argument for it.

**Size, on §7's factors.** Nothing on this screen is tappable, so there is no
touch target to check. What matters is whether the drawing survives:

| Part | ref | Floor tablet (x 0.703) | Against |
|---|---|---|---|
| Whole figure | 356 | **250 px** | — |
| Head with hat | 165 | 116 px | — |
| Face | 122 | **86 px** | the plot's hint disc is 84 px, the pack's proven floor |
| Hat brim | 207 | 146 px | — |
| Eye | 20 | 14 px | — |
| Watering can | 92 | 65 px | the HUD's score icons are 64 |

**Nothing here is smaller than something the pack already proves legible**, and
the three faults this pass fixed were all found by rendering at 250 px and
looking: a hair mass that swallowed the raised arm, a sleeve that covered the
entire visible length of the other arm, and a figure sitting 20 units right of
a centre line every other element on the screen shares.

### Cost

| Item | Size | Notes |
|---|---|---|
| `helperFigure()` + both children in `world.mjs` + 3 palette colours | `[S]` ~5 h | Done; both sprites and all three previews are on disk |
| `HelperStore` (Runtime, ~15 lines) | `[XS]` ~15 min | One `PlayerPrefs` int. **No `LGH.Core` class and no EditMode test** — see the mechanism above for why that is a line and not an oversight |
| `BuildLoadingScene`: one `MakeImage` under the world canvas, after the props | `[XS]` ~20 min | No prefab, no new component |
| `LoadingScreen`: two fields, the sprite pick in `Start`, fade + bob in `Update` | `[XS]` ~30 min | ~20 lines; no `LGH.Core` change, no `SaveData` change, no test change |
| **Runtime, floor device** | — | +1 Image quad, and **two** 512 px sprites, not one: both are serialised references on the scene, so both load with it whichever child is shown. That is the price of picking at runtime and it is the right price — a scene that is unloaded a second later is the cheapest possible place in this game to hold a spare texture. Loaded only while `Loading.unity` is and unloaded at activation. Put the helper on its **own nested `Canvas`**: the fade writes vertex colour every frame, and without a nested canvas that re-batches the sky, hills, ground, walkway, fence and three props along with it. Nested, the rebuild is one quad. No atlas change, no new material, no DOTween, no particles. |

### Wiring — what Kai changes, and what he does not

**Two files changed, one added. Nothing else.**

> **If §6.7 is being built as well, read its wiring table first.** It reverts
> step A entirely — `BuildWorld` goes back to its pre-§6.6 signature, and the
> canvas the helper parents to comes from `BuildLoadingBackdrop` instead.

> **§6.7 undoes step A.** Loading no longer calls `BuildWorld` at all, so the
> `out` parameter below is not added — it is `BuildLoadingBackdrop` that hands
> back a canvas rect. If §6.6 and §6.7 are built together, skip straight to B
> and read §6.7's wiring table.

**A. `SampleGardenBuilder.BuildWorld` — hand back the canvas it made.**
It already returns the `ButterflyDrift`; it needs to hand back the world canvas
too, because the helper is parented under it and reaching for it with
`GetComponentInChildren` or `GetChild(0)` is the kind of implicit lookup that
breaks the next time somebody inserts a layer.

```csharp
private static ButterflyDrift BuildWorld(Transform world, out RectTransform canvasRect)
```

`canvasRect = root;` just before the existing `return BuildButterfly(root);`.
The garden's call site becomes `BuildWorld(world, out _)` — **the garden gets no
helper**, see the hand-off note above.

**B. `SampleGardenBuilder.BuildLoadingScene` — one nested canvas, one prop.**
The existing call becomes
`ButterflyDrift butterfly = BuildWorld(world, out RectTransform worldCanvas);`,
and immediately after it:

```csharp
// A nested canvas of her own, for the same reason WorldFx has one: the fade
// writes vertex colour every frame, and that re-batches whatever canvas she
// sits on. Nested, that is one quad. On the world canvas it would drag the
// sky, hills, ground, walkway, fence and three props through a rebuild on
// every frame of the fade.
var helperGo = new GameObject("HelperFx", typeof(RectTransform), typeof(Canvas));
RectTransform helperRoot = helperGo.GetComponent<RectTransform>();
helperRoot.SetParent(worldCanvas, false);
helperRoot.anchorMin = Vector2.zero;
helperRoot.anchorMax = Vector2.one;
helperRoot.offsetMin = Vector2.zero;
helperRoot.offsetMax = Vector2.zero;

Image helper = MakeProp("Helper", helperRoot, "kid_helper_girl",
    new Vector2(0f, -895f), new Vector2(390f, 390f));
```

Then pass `helper` to the `LoadingScreen` alongside `butterfly`.

**C. `HelperStore` — a new file, `Runtime/Systems/HelperStore.cs`.**
The 15 lines in *Which child, and when they swap* above. It is glue, not a
rule, so it is Runtime and not `LGH.Core`.

**D. `LoadingScreen` — two fields and one block.**

> **`ArtPack` is editor-only** — it lives in `Scripts/Editor/ArtPack.cs`
> inside `LGH.Editor.asmdef`, so `LoadingScreen` **cannot call
> `ArtPack.Load` at runtime** and will not compile if you try. The sprites come
> in as a serialised array that the builder fills, which is the pattern
> `GardenPlotView`'s `weedSprite` already uses
> (`SampleGardenBuilder.cs:452`).

```csharp
[Header("Helper")]
[Tooltip("The helper. Deactivate this GameObject in the Inspector to get " +
         "6.2's screen back exactly; nothing else moves.")]
[SerializeField] private Image helper;

[Tooltip("kid_helper_girl first, then kid_helper_boy - docs/UI.md 6.6. Index 0 " +
         "is what a fresh install shows on its first launch, so index 0 is the " +
         "child a defence-panel screenshot will always catch.")]
[SerializeField] private Sprite[] helperSprites;

/// <summary>Fill fraction at which the helper starts to leave. 0.62 to 1.0 of
/// a 600 ms bar is about 230 ms, which is inside 11's 150-300 ms band.</summary>
private const float HelperFadeStart = 0.62f;
private const float BobAmplitude = 8f;           // ~5.6 px on the floor device
private const float BobRadiansPerSecond = 3.9f;  // a 1.6 s period

private RectTransform _helperRect;
private float _helperHomeY;
```

In `Start`, before `ShowTip()`:

```csharp
if (helper != null)
{
    _helperRect = helper.rectTransform;
    _helperHomeY = _helperRect.anchoredPosition.y;

    // A scene generated before the sprites existed keeps whichever sprite is
    // on the Image rather than blanking it - a clone without git lfs pull
    // gets a helper, not a hole.
    if (helperSprites != null && helperSprites.Length > 0)
    {
        Sprite chosen = helperSprites[HelperStore.Next(helperSprites.Length)];
        if (chosen != null) helper.sprite = chosen;
    }
}
```

In `Update`, **immediately after `butterfly.Tick` and before the early
return** — the helper has to keep moving and keep fading through the activation
frames, which are the ones that actually stutter:

```csharp
if (helper != null)
{
    Vector2 p = _helperRect.anchoredPosition;
    p.y = _helperHomeY + Mathf.Sin(Time.time * BobRadiansPerSecond) * BobAmplitude;
    _helperRect.anchoredPosition = p;

    Color c = helper.color;
    c.a = 1f - Mathf.InverseLerp(HelperFadeStart, 1f,
        meterFill != null ? meterFill.fillAmount : 0f);
    helper.color = c;
}
```

**E. The builder wires both**, beside the five `SerializedObject` lines it
already has at `SampleGardenBuilder.cs:1111-1116` *(shipped — the result is at `:1117-1125`)*:

```csharp
so.FindProperty("helper").objectReferenceValue = helper;
SerializedProperty sprites = so.FindProperty("helperSprites");
sprites.arraySize = 2;
sprites.GetArrayElementAtIndex(0).objectReferenceValue = ArtPack.Load("kid_helper_girl");
sprites.GetArrayElementAtIndex(1).objectReferenceValue = ArtPack.Load("kid_helper_boy");
```

Give the `Helper` `Image` `kid_helper_girl` when you create it, so the scene
looks right when it is opened in the editor rather than showing a blank quad
until Play.

**What does not change** (and §6.7 changes only the first of these — its
wiring table is the current word on `BuildWorld`). `BuildWorld`'s contents,
`Garden.unity`, the build
order (Loading 0, Garden 1), `TipBag`, `TipStore`, `TipsAsset`,
`TipContent`, the tip set, the shuffle-bag `PlayerPrefs` keys, the
`progress / 0.9` mapping, `FillSeconds`, the activation rule, the null-meter
and missing-scene fallbacks, `MainMenuScreen`'s tip board,
`ArtImportSettings.SliceBorders`, and every EditMode test. **`LGH.Core` is not
touched, and neither is `SaveData`** — the helper index is a `PlayerPrefs` int,
like the tip bag beside it.

> **Import note.** Neither `kid_helper_girl.png` nor `kid_helper_boy.png` has a
> `.meta` until Unity imports it, and
> `ArtImportSettings.OnPreprocessTexture` only fires on that first import. If it
> either is already in the project when you pull, run **Little Garden Helpers >
> Apply Art Import Settings** once. Both are Simple sprites, so there is no
> slice border to get wrong.

**Verify in the Device Simulator at 800 x 1280**, which is the case the
placement is tuned to: the shadow should sit about 24 px above the bottom
edge, the hat brim (or the boy's hair) should just overlap the near edge of the
walkway, and no bare arm or leg should be over the brown. **Check both
children** — clear `lgh.helper.current` from `PlayerPrefs` between runs, or
swap the index by hand in the Inspector.

### The argument for the panel — ISO/IEC 25010

- **User interface aesthetics.** The screen now has a subject rather than a
  wordmark over scenery, and it is drawn in the pack's own system — 512-unit
  authoring space, one `OUTLINE` ink weight, named palette colours only — so it
  reads as part of the game and not as clip art dropped on top.
- **Accessibility.** The figure's every internal boundary carries a value step
  as well as a hue step, verified in greyscale rather than reasoned about; the
  placement is decided by a measured 1.28:1 failure, not by taste.
- **Learnability.** The child holds the watering can before the game has taught
  watering. The loading screen is the first picture of the game a child ever
  sees, and it now shows the loop's first verb.
- **Performance efficiency.** One quad and one texture on the i3 / 4 GB floor,
  on a scene that is unloaded seconds later; the nested canvas keeps the fade
  from dragging nine other sprites through a rebuild.
- **User-error protection.** Unchanged, and still trivially satisfied: there is
  nothing on this screen to tap and nothing to get wrong.

### Requires manuscript revision

**None.** Both helpers are generated by `tools/art/`, which is Node and SVG and
is already how all 76 other sprites in this project are made — the manuscript
names **Canva** as the tool for hand-made art, and this sprite is not hand-made
art. If the panel asks how it was drawn, the honest answer is "in code, like the
rest of the pack, and any of it can be replaced one PNG at a time by a Canva
drawing" — which is [ART.md](ART.md)'s standing position, not a new claim.

---

## 6.7 The wallpaper — replacing the Loading scene's world

![The Loading scene on the wallpaper](art/loading-wallpaper-preview.png)

> `node preview-ui.mjs wall 0.703` in `tools/art`. `node preview-ui.mjs beta
> 0.703` renders §6.6's version on the garden's own scenery, for comparison.

The Loading scene's `WorldCanvas` — sky, hills, ground, walkway, fence, tree,
bush, sign — is replaced by **one full-bleed image that a release can swap
without touching code**. Nothing on the UI canvas moves: the wordmark, the tip
card, the meter, the label and the helper are all exactly where §6.2 and §6.6
put them. This section changes what is *behind* the screen and nothing about
the screen.

### The verdict, first, because this breaks something I argued for

**I endorse it, with one condition.** §6.2's case for sharing `BuildWorld` was
that same-sky, same-horizon makes the hand-off read as *the plots appearing*
rather than a cut. **A wallpaper is a cut, and that argument is simply lost.**
No amount of contract writing recovers it, and I am not going to pretend
otherwise.

What survives is the stronger half of §6.2, which is untouched: a loading
screen has to be on screen before the thing it is loading exists, so it has to
be a scene. That was always the load-bearing argument; continuity was the
polish on top.

**The condition is that the wallpaper must not try to be the garden.** A
wallpaper that *nearly* matches — a similar blue sky, a similar green band —
turns a clean cut into a near-miss, and a near-miss is worse than a cut. A
child reads a clearly different backdrop as "title card, now the game", which
is a convention they already know from every other app. They read an
almost-right backdrop as a glitch. So: **the further the wallpaper is from the
garden, the better the hand-off works** — which is the opposite of the instinct
this change invites, and it is the single most important line in this section.

**Nothing cheap recovers the continuity and I am not specifying anything that
pretends to.** The wordmark plate is the same object on both screens, the
helper already fades out (§6.6), and that is the whole of the bridge. A
cross-fade between two full-screen images would cost a second texture resident
at the exact moment peak memory matters, to smooth a transition a child sees
once per launch.

### What this actually costs — and it is not what it looks like

**The current backdrop is free, and that is the thing to understand before
pricing the wallpaper.** Loading and Garden both call `BuildWorld`
(`SampleGardenBuilder.cs:573` and, until §6.7 replaced the Loading
backdrop with `BuildLoadingBackdrop` at `:994`, a second call in the
Loading builder), so they referenced the *same nine
sprites*. Unity loads those textures once and shares them. During the async
load both scenes are resident, so today the Loading scene's entire backdrop —
14.47 MB of RGBA32 across nine textures — costs **zero extra bytes**. It is
Garden's own art, shown early.

A wallpaper is a texture Garden does **not** use. So this is an addition, not a
saving, and it lands exactly when both scenes are resident:

| | Today (shared scenery) | Wallpaper |
|---|---|---|
| Extra texture memory at peak | **0** | 720x1280 = 921,600 px |
| ...as RGBA32 | — | 3.52 MB |
| ...as ETC2 RGBA8 (Android default) | — | **0.88 MB** |
| ...as ASTC 6x6 | — | ~0.39 MB |
| Draw calls for the backdrop | ~10 | **1** |
| APK | 0 added (the nine PNGs ship for Garden regardless) | **+25 KB** for `wallpaper_default.png` |
| Git LFS | — | one binary per wallpaper kept in the build |

**0.88 MB on a 4 GB device is not a problem**, and one quad instead of ten is a
small real win. But it is an addition and it should be described as one.

> **`ArtImportSettings` does not pin texture compression** — it sets sprite,
> transparent, no mipmaps, and leaves the format to Unity's default — there is
> no `textureCompression`, `TextureImporterFormat` or
> `SetPlatformTextureSettings` assignment anywhere in the file. For 80 small sprites that has never mattered.
> The wallpaper is the first asset in this project where the format choice is
> worth more than a megabyte, so **check it in the Inspector once** and, if the
> team wants it pinned, pin it there rather than per-asset.

### The wallpaper contract

Every other contrast number in this document was **measured** against a sprite
this repo draws. A wallpaper is arbitrary art dropped in later, plausibly a
Canva export made by somebody who has never read this page. So the guarantee
has to stop being *"we measured it"* and become *"the build refuses it"*.

```sh
cd tools/art
node check-wallpaper.mjs                       # the pack default
node check-wallpaper.mjs my-wallpaper.png --helper
```

Exit 0 means safe to ship. Exit 1 prints every broken rule with the worst
offending block and where it is, so a failure is fixable rather than just red.
It reads **any** PNG, not only ones this pack generated.

#### The three bands

The screen has three horizontal zones with different needs, and the contract
follows them. Fractions of image height, so any resolution works:

```
A   0.000 … 0.344    the wordmark plate's band
B   0.344 … 0.646    the tip card, the meter, and the meter label
C   0.646 … 1.000    the helper's band
```

| Band | Floor on mean luminance | Why that number |
|---|---|---|
| **A** | **L ≥ 0.200** | Ink outline at **3:1**, WCAG's bar for a graphical object. The plate is opaque; only its outline needs the wallpaper. |
| **B** | **L ≥ 0.324** | Ink **text** at **4.5:1**. `MeterLabel` is full-ink TMP drawn straight onto the wallpaper with no card under it — the wallpaper is the only thing between that sentence and being unreadable. |
| **C** | **L ≥ 0.200**, *only if the helper is shown* | Her ink outline, same 3:1. She is toggleable (§6.6), so a build without her does not constrain the bottom of a future wallpaper for nothing. Hence the `--helper` flag. |

**There is no ceiling, deliberately.** An earlier draft of this contract had one
— "cream cards must clear the wallpaper by 1.5:1" — and it was wrong twice
over: the game's own sky is 0.666 and would have failed it, and it dressed a
taste judgement as a contrast rule. The tip card and the title plate have ink
outlines, which is the pack's separation channel and has been the answer three
times in this document. A cream card on a near-white wallpaper looking weak is
a design review, not a validator failure.

#### The rules, as the tool checks them

| | Rule | Fails when |
|---|---|---|
| **R1** | Portrait, at least 720x1280, aspect within 5% of 9:16 | landscape, too small, or the wrong shape |
| **R2** | Fully opaque — alpha 255 everywhere | any transparency, which would show the camera's clear colour through the wallpaper |
| **R3** | Band floors above, on the mean of each 32x32 block | a dark region under text or under a sprite outline |
| **R4** | Band B is calm: ≤ 0.18 luminance spread inside any block, ≤ 0.15 drift across any 3x3 neighbourhood | a hard edge or a fast gradient under the tip card and the label |
| **R5** | *Advisory.* Band C's mean is not within **0.08** of a large helper fill | a tone that matches her skin, can, hat or shirt, leaving that part of her an outline around nothing |

**Blocks are averaged before they are judged**, so one stray dark pixel is not a
failure and a JPEG-ish speckle will not trip it.

**R5 is advisory, and its threshold is calibrated rather than chosen.** The
garden version of this screen stood the helper on grass (L 0.444) with her metal
can (L 0.542) in front of it — 0.097 apart — and that render was looked at and
reads fine. A threshold of 0.10 would flag a case we have shipping proof works,
so it is 0.08: under the proven separation, and still enough to catch the 0.016
and 0.061 clashes that the first two drafts of `wallpaper_default` had.

#### What a wallpaper author should actually do

- **Keep band B empty.** Not because a shape there fails the floor, but because
  R4 forbids a hard edge and the simplest way to pass a rule is to have nothing
  to check.
- **Draw motifs lighter than the base, never darker.** A motif that can only
  lighten can never push a block under its floor. That is safety by
  construction rather than by testing, and it is how the default is built.
- **Go cool if the furniture is warm.** Every object on this screen is warm —
  `panel_wood`, `panel_cream`, the helper's gold hat and her skin. The first
  cool-vs-warm question this design faced was decided by looking, not arguing:
  see the render verdict below.
- **720x1280 is enough**, and that closes the argument before someone reopens
  it. A wallpaper that needs 1080x1920 to look right has already failed R4.

### Resolution, aspect and fit

**Authored 1080x1920** — the UI reference resolution, 1:1, so a band boundary in
this document is a pixel row in the file. **Exported 720x1280.**

**Anchor-stretched to the canvas, exactly as `Sky` and `Ground` already are.**
So:

- **Nothing is ever cropped.** The whole image is always visible; there is no
  safe rect to remember, because there is no unsafe region.
- **Nothing is ever letterboxed.** §2's rule stands: a child's tablet fills its
  screen, and grey bars are worse than a stretched hill.
- **The price is up to 11% of aspect distortion** across §2's supported envelope
  (0.5625 reference against 0.625 on the 16:10 floor device). A circle becomes
  an 11% ellipse. **Draw nothing whose shape matters** — which the contract
  already implies, since a shape whose proportions must be right is detail, and
  detail belongs to R4.
- The helper and every card are on the **UI canvas**, not the wallpaper, so none
  of them distort.

### The swap mechanism

Optimised for exactly what was asked: drop in a PNG, ship.

| | |
|---|---|
| **The file the game loads** | `Assets/_Project/Resources/Wallpaper/loading_wallpaper.png` |
| **How** | `Resources.Load<Sprite>("Wallpaper/loading_wallpaper")` in `LoadingScreen.Start` |
| **To ship a new one** | replace that one file, run `check-wallpaper.mjs` on it, build |
| **On a fresh clone** | **`Resources/Wallpaper/` ships empty**, holding only a `.gitkeep` that explains itself. Layer 1 is override-**only** — nothing is copied there by the builder, so the pack default is never duplicated as a second LFS binary |
| **Old versions** | `art/wallpapers/loading_2026_03.png` — **outside `Resources/`, so outside the APK.** History lives there; the build only ever holds one |

**One blessed file at a fixed path, not a folder the game scans.** A
`Resources.LoadAll` over a wallpaper folder would load *every* wallpaper ever
shipped into memory to show one of them, which is the exact cost this section
is trying to keep to 0.88 MB.

**Three layers of fallback, and none of them is a blank screen:**

1. `Resources/Wallpaper/loading_wallpaper.png` — the release's wallpaper, if it
   is there and loads.
2. **`wallpaper_default`**, the pack sprite, serialised onto the `Image` by the
   builder. Always present, ships through LFS like every other sprite, and is
   what the Inspector shows so the scene looks right when it is opened.
3. The `Image`'s own tint colour. If somebody clones without `git lfs pull` and
   both sprites are missing, the screen is a flat palette colour with a legible
   UI on it — degraded, never broken. The same judgement `AudioManager` makes on
   a missing clip and `LoadingScreen` makes on a missing tip set.

**The override is not validated at runtime**, deliberately: a game does not stop
to measure its own wallpaper on a child's tablet. `check-wallpaper.mjs` is the
gate, and it belongs in whatever passes for the team's release checklist.

### The helper stays, and what now anchors her

**She stays.** She is the beta screen's subject (§6.6) and nothing about her
depends on the backdrop being scenery.

**What changes is the reason she is where she is.** §6.6 put her below the
walkway because skin on `tile_soil_path` is 1.28:1 at the same hue. There is no
walkway now, so that argument retires with it, and her rect is unchanged for a
different reason: `(0, -895)`, `(390, 390)`, ink −521…−877. It is simply where a
250 px figure fits between the meter label and the bottom edge of the floor
device, which was always the other half of the arithmetic.

**What protects her is now the contract, not a measurement.** Band C's floor
*is* her guarantee: L ≥ 0.200 means ink at 3:1 wherever she stands, on any
wallpaper anyone ever drops in. R5 warns about the softer failure the floor
cannot catch — a wallpaper whose tone matches one of her large fills.

> **The contract must not require the wallpaper to provide ground**, and it does
> not. Her sprite carries its own contact shadow, exactly as `tree`, `bush` and
> `sign` do. On a wallpaper that reads as a sticker's shadow rather than as a
> figure standing on grass, and that is the correct trade: requiring every
> future wallpaper to paint a ground line at −877 would hand a composition
> constraint to every release forever, to fix something a child will not notice.

### What changes for Loading, and what must not change for Garden

`BuildWorld` is shared. **It goes back to exactly what it was before §6.6:**

| | Change |
|---|---|
| `BuildWorld(Transform world)` | **Revert the `out RectTransform` parameter §6.6 added.** It existed only so `BuildLoadingScene` could parent `HelperFx`, and Loading no longer calls `BuildWorld` at all. Garden's `BuildWorld(world, out _)` becomes `BuildWorld(world)` again |
| `ButterflyDrift BuildLoadingBackdrop(Transform world, out RectTransform canvasRect)` | **New, Loading only, and it mirrors `BuildWorld`'s shape on purpose** — it **returns the `ButterflyDrift`** as well as handing back the canvas rect, because `LoadingScreen` holds a serialised reference to the butterfly and it would go null on the new scene otherwise. Inside: a `WorldCanvas` at sorting order −10, `ApplyScaler`, no `GraphicRaycaster`; one anchor-stretched `Image` named `Wallpaper` carrying `wallpaper_default`; then `return BuildButterfly(root)`. The rect is what `HelperFx` parents to |
| `BuildButterfly` | Unchanged, and now called from **both** `BuildWorld` and `BuildLoadingBackdrop`. It is already a separate private static, so this costs nothing |
| `Garden.unity` | **Nothing.** Same scenery, same nine sprites, same positions, same horizon |

**The butterfly stays on the loading screen.** It is the screen's proof that the
app has not frozen, and §6.6 made that more important rather than less: the
helper can be switched off and her bob is one number from zero, so without the
butterfly a build could have no liveness signal at all during the audio stall
§6.2 documents. It keeps its position at +730 — band A, where the contract's
floor is loosest and it will read on anything.

`LoadingScreen` gains the override load and one serialised `Image`; everything
else on it — the two-phase bar, `LoadProgress`, the tip, the helper, the fade —
is untouched. **`LGH.Core` is not touched.** There is no rule here: "load a
file, or fall back" is glue.

### Render verdict, contrast and greyscale

`wallpaper_default` is a cool wash — white through `cloudShade` to a new
`slate`, with soft cream motifs in bands A and C only. It passes the contract
with the tool, not by assertion:

```
band A: darkest block L=0.712 (floor 0.200), ink on it 9.16:1
band B: darkest block L=0.424 (floor 0.324), ink on it 5.70:1
band C: darkest block L=0.424 (floor 0.200), ink on it 5.69:1
band B calm: worst block spread 0.080 (limit 0.18), worst 3x3 drift 0.104 (limit 0.15)
band C mean L=0.450
PASS
```

**The first draft was warm and it failed on looking.** A cream-to-tan paper wash
was calm and passed every number — and the wordmark plate nearly vanished into
it, because `panel_wood` is tan and so was the wallpaper. Every object on this
screen is warm, so **the ground has to be cool**; that is now guidance in the
contract, and it is the whole reason the default looks the way it does.

**The second and third drafts were caught by R5**, which is the tool paying for
itself: a cool wash still moving through band C averaged 0.558, within 0.016 of
the watering can's metal, and the can read as an outline around nothing. Holding
`slate` flat across band C and halving the band C motifs brought the average to
0.450.

**Greyscale**, `node preview-ui.mjs wall 0.703 grey`, looked at rather than
reasoned about: the card, the meter track against its fill, the label and every
part of the helper separate on value. **The wordmark plate does not** — mid-grey
on light grey, carried by its ink outline alone, which is what carries it on
every other screen in this game too. Nothing on this screen has ever been carried
by hue alone and the wallpaper does not change that.

**One new palette colour**, `slate` `#A3B0BA`, and its value is chosen rather
than picked: L 0.424 is the one tone at least 0.08 from every large fill the
helper is drawn in. Grass, which she stood on until this section, is 0.444 — the
same window, which is why she read well there.

### Cost

| Item | Size | Notes |
|---|---|---|
| `wallpaper.mjs` + `slate` + the default wallpaper | `[S]` ~3 h | Done; sprite, preview and validator are on disk |
| `check-wallpaper.mjs` | `[S]` ~3 h | Done. Tested against four deliberately invalid wallpapers — too dark, a hard edge through band B, landscape, and one with transparency — and it catches all four with block coordinates |
| `BuildLoadingBackdrop` + reverting `BuildWorld`'s `out` | `[XS]` ~30 min | A net simplification: Garden-shared code goes back to its pre-§6.6 shape |
| `LoadingScreen`: the override load + one serialised field | `[XS]` ~20 min | ~10 lines, no `LGH.Core` change, no test change |
| **Runtime, floor device** | — | +0.88 MB (ETC2) at peak, ~10 backdrop draw calls down to 1 |

### The argument for the panel — ISO/IEC 25010

- **Accessibility.** The contrast guarantee on this screen stops being a
  measurement in a document and becomes a check that fails a build. That is a
  stronger claim than anything else in this file, and it is the one to make to
  the panel if they ask how the design survives someone else editing it.
- **Maintainability** — worth claiming here even though §13 is mostly usability:
  a release changes its look by replacing one file that a tool has approved.
- **Performance efficiency.** One quad and one texture on the i3 / 4 GB floor,
  and the cost is stated as an addition rather than dressed as a saving.
- **User interface aesthetics.** One palette still, one authoring space still,
  and the wallpaper's own colours come from `palette.mjs` like everything else.

### Requires manuscript revision

**None.** `check-wallpaper.mjs` is Node, like the rest of `tools/art/`. And this
change makes the manuscript's own tooling claim *more* true rather than less:
**Canva is the sanctioned tool for hand-made art**, and until now nothing in the
pack could actually be replaced by a Canva export without a designer checking it
by eye. A Canva export dropped at
`Resources/Wallpaper/loading_wallpaper.png` and run through the validator is the
first place in this project where that sentence in the manuscript is literally
executable.

---

## 6.8 The learning panel, with three lessons and someone to read them

![Choosing a lesson](art/quiz-pick-preview.png)
![A lesson page, with the narrator](art/quiz-lesson-preview.png)

> `node preview-ui.mjs quiz step=pick 0.703` and `step=lesson`. The other three
> are `step=last` (the "Start quiz" page), `step=wrong` (feedback with the
> longest explanation in the content) and `step=results`. Add `grey` for the
> colour-blind check. The strings in all five are the real authored content
> from [LESSONS.md](LESSONS.md), because the only question worth asking of a
> preview is whether the longest one still fits.

**Two assumptions, both still Jerry's to answer, both stated so the numbers
below can be corrected rather than guessed at.**

1. **Audience: ages 6-12, Grade 3 reading level** — §0's assumption, unchanged.
2. **The narrator is answer (a) to the storytelling decision**
   ([NEXT_TASKS.md](NEXT_TASKS.md), [MANUSCRIPT_REVISIONS.md](MANUSCRIPT_REVISIONS.md)
   R5 and R8): reframe what already exists by giving the lesson pages a named
   character and a speech bubble, out of sprites the pack already has. **Jerry
   has not answered.** What changes if he answers otherwise is at the end of
   this section.

Two things get built here and they are one job, because neither is worth much
alone: **two more lessons are unreachable without a way to choose them, and a
lesson page is a wall of cream text without somebody to say it.**

### The reachability problem, which is not in anybody's backlog

`GardenScreen.OpenQuiz` (`GardenScreen.cs:541`) resolved exactly one asset:

```csharp
QuizAsset asset = quiz != null ? quiz : ResourceSystem.Quiz("garden-basics");
```

So the second and third quiz assets can be authored, generated, imported and
loaded into `ResourceSystem.Quizzes` and **no child will ever see them**. That
is not a nice-to-have; it is the difference between content and dead content,
and it has to be solved in the same change that authors the content.

**The answer is a fourth step on the panel that already exists, not a fourth
panel.** `QuizScreen` has `Lesson`, `Question`, `Feedback` and `Results`; it
gets `Pick`. And the three lesson rows are the three answer buttons —
`Choice_0/1/2` are already 800 x 132 `button_cream` rows with a key glyph and a
centred label, already wired to an index, already the right touch target. A
picker built out of them is a new *state* and no new *layout*, which is §1's
"one size for one role" doing the work it exists to do.

**This fixes three at once and its ceiling is three.** There are three answer
buttons, so there can be three lessons. That is the same documented ceiling
`BadgesPanel` has at ten badges and `DevelopersPanel` has at nine makers: a
fourth lesson is a backlog item (one `ScrollRect`, `[S]`) before it is a content
edit. Say it in the code comment where the fourth author will read it.

### The card is 900 while you are choosing and 1540 once you are learning

Everything on this card is anchored to the card's own top, centre or bottom, so
the two heights need no second layout — the title follows the top, the three
rows stay on the centre, Next follows the bottom. One field changes:

| Step | `Card.sizeDelta` |
|---|---|
| `Pick` | **(940, 900)** |
| **`Results`** | **(940, 900)** — see below |
| `Lesson`, `Question`, `Feedback` | (940, 1540) — unchanged |

**`Results` gets the short card too, and that is a fix to §6 rather than
something this section needed.** Render it as it stands
(`node preview-ui.mjs quiz step=results 0.703` against a 1540 card) and the
score line, the encouragement and three stars sit in the top third of a card
with **660 units of bare cream** under them. It is the emptiest screen in the
build and it is the one the child is looking at when the panel asks "so what
does a child get out of this". Nothing moves to fix it — the stars are
centre-anchored and Next is bottom-anchored, so the same one field does it:

```
 +416 … +336   Title
 +318 … +270   Progress    "All done!"
 +244 … +100   Body        three lines: score, blank, encouragement
 +10  … -130   Star_0/1/2  centre-anchored, unmoved
 -270 … -410   NextButton  "Back to garden"
 -450          card bottom, 40 of margin
```

A snap is the required behaviour and is fine: the card is the same cream card in
the same place and only its bottom edge moves. If DOTween is in the project by
then, `DOSizeDelta(new Vector2(940, 1540), 0.2f).SetEase(Ease.OutQuad)` is
nicer and says "this is still the thing you tapped" — §11's rule that motion
has a job. It is not worth adding the dependency for.

### Pick — the three lessons

No new rects. Every child of the card keeps the position §6 gives it; the card
at 900 is what moves them into a shape that reads:

| Element | Band, card-local | What it says on this step |
|---|---|---|
| `Title` | +336 … +416 | **"Learn and Play"** — the words on the button that opened it |
| `Progress` | +270 … +318 | the count, muted 32: see the strings below |
| `CloseButton` | +278 … +398, right | unchanged; goes to the garden |
| `Body` | caption on the top line, +196 … +244 | **"Choose a lesson."** at Reading 40 |
| `Choice_0/1/2` | +106 … -26, -46 … -178, -198 … -330 | one lesson each, in `displayOrder` |
| `NextButton` | hidden | there is nothing to advance to; the row *is* the action |

Card bottom is -450, so Choice_2 clears it by 120. The gap from the progress
line to the caption is 26 and from the caption to the first row is 90 —
both fall out of §6's fixed rects and neither needed a new number.

Inside a row, on this step only:

| Element | Change from §6's answer button |
|---|---|
| `Key` | **"1" / "2" / "3"** instead of "A" / "B" / "C". Same 64 rect, same Ink 0.80. A lesson has a number; an answer has a letter |
| `Label` | the quiz's `title`. "From Seed to Harvest" is 20 characters, about 384 units against the 664-unit well, so every title is one line |
| `Tick` | **new, 64 x 64**, child of `Choice_i`: `mark_correct`, anchor (1,0.5), pivot (1,0.5), anchoredPosition **(-32, 0)**, Simple, `preserveAspect`, `raycastTarget` off, **starts inactive**. Shown when that lesson has been finished |
| tint | a finished lesson also gets `QuizScreen.CorrectTint` through the existing `Tint(i, …)` — no new mechanism |

**"Finished" means `GardenService.HasCompletedQuiz(profile, quiz.id)`, not
`CompletedLessonIds.Contains(id)`.** The two disagree, and the disagreement is a
real child: one who read all four lesson pages and closed the panel on question
one has the lesson id in `CompletedLessonIds` and nothing in `QuizHistory`. The
tick means *you did this*, which is the quiz — it is what the reward, the
badge and the `ProgressPanel`'s own quiz list are all keyed on, and it is
already a public method. A child who read the pages and left gets a plain row
and finds their place again, which is the right answer.

**The tick sits inside the label's rect and that is fine, measured.** The label
well is 104 … 768 and the tick occupies 704 … 768, so they overlap by 64 units.
The label is centred and the longest title, "From Seed to Harvest", is about
384 units — centred in that well it runs 232 … 616 and clears the tick by
**88**. No inset changes. If a future title ever needs more than about 560
units, push the label's right inset to −112 on this step rather than shrinking
the type.

**Why the tick is a sprite and not the word "Done".** The word was drawn first,
as a second line under the title, and it came out *through* `button_cream`'s
base plate: two 40-point lines are 96 units in a well that is 104, and the
bottom of that well is where the button's own shadow lives. Rendered, not
reasoned — the same lesson [ART.md](ART.md) records about the sowing hint. The
tick is also the better answer on its own terms: it is `mark_correct`, which is
already what this game's "you got it" looks like, and it is a shape, so §8's
rule that colour is never the only channel is satisfied without a word a
six-year-old has to read.

Strings on this step:

| When | `Progress` reads |
|---|---|
| nothing finished | **"Pick one to start."** |
| some finished | **"You finished 2 of 3."** |
| all three finished | **"You finished all 3!"** |

**A row plays `SoundId.UiConfirm`** (ratified 2026-09-13, closing the note Kai
left in [NEXT_TASKS.md](NEXT_TASKS.md)). The game's existing sounds already
split three ways: `UiPanel` for a button that opens a panel, `UiTap` for a tap
that answers but goes nowhere, and `UiConfirm` for "yes, this one" — Play on the
menu and Next inside this same panel. Choosing a lesson is the third kind: the
child commits to a thing and is taken into it. No new clip; §6.11's profile tile
takes the same sound for the same reason.

Tapping a row opens that lesson at page 1, every time, finished or not.
Retaking is deliberate and already paid for: `GardenService.CompleteQuiz` pays
a smaller points-only reward on a repeat, so practice is worth something and is
not a coin farm.

### Lesson — the bubble and the narrator

The lesson step is the emptiest screen in the game: the choices, the mark, the
explanation and the stars are all hidden, so §6's card runs 734 units of bare
cream between the body text and the Next button. That space is not a problem to
be filled; it is the room a speaker needs.

**The lesson text moves out of `Body` into its own label.** `Body` is shared by
the question prompt, the feedback and the results message, and moving its rect
at runtime and moving it back is the kind of thing that drifts. A second label
inside the bubble, switched on and off with its group, is how every other
per-step element on this card already works.

Four new children of `Card`, built **immediately after `Body`** so the bubble
draws over the card and under everything the other steps use:

| Child | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `LessonBubble` | (0.5,1) | (0.5,0.5) | (0, -452) | **(860, 480)** | `speech_bubble`, **Sliced**, `pixelsPerUnitMultiplier` **1**, raycast off, starts inactive |
| `LessonBody` | (0.5,1) | (0.5,0.5) | (0, -438) | **(700, 288)** | TMP **40**, **`Left`** (midline-left), wrap, Ink |
| `Narrator` | (0.5,1) | **(0.5, 0)** | **(-84, -1120)** | **(420, 420)** | `kid_helper_girl` at author time, swapped at runtime; **Simple**, `preserveAspect`, raycast off |
| `NarratorName` | (0.5,1) | (0.5,0.5) | **(-84, -1160)** | (420, 48) | TMP **40**, Center, Ink 0.80 |

Card-local bands, top to bottom, with §6's own rows for context:

```
 +736 … +656   Title            (unchanged)
 +638 … +590   Progress         "Lesson 3 of 4"
 +558 … +78    LessonBubble      480
 +476 … +188   LessonBody        288   text well, 700 wide
 +132          the bubble's panel outline, 54 up from its rect's bottom
 +96           the tail's point, at x -84
 +70 … -350    Narrator rect     420   feet at -350
 +53 … -331    her drawn ink     384
 -366 … -414   NarratorName      48
 -590 … -730   NextButton       (unchanged)
```

Every clearance in that stack, tightest first:

| | Value | Against |
|---|---|---|
| Bubble corner to first line of text | **82** | the sprite's 80-unit top border, which is where its rounded corner lives |
| Tail point to the top of her hat | **43** | it points at her rather than touching her, which is what a brim wants |
| Text baseline block to the bubble's own bottom outline | **56** | `LessonBody` bottom +188, outline +132 |
| Her feet to her name | **16** | one spacing step |
| Her name to the Next button | **176** | deliberate: Next is the only thing to tap and nothing crowds it |

**Why the narrator is at x -84 and not 0, which is the one number nobody will
guess.** `speech_bubble` is 512 x 384 and its 9-slice border is
**80 / 150 / 80 / 80** (`ArtImportSettings.SliceBorders`), with the tail drawn
*inside* the bottom border so slicing never stretches it vertically. It does
stretch it **horizontally**, because the tail sits in the bottom-centre region:

- at 860 wide the centre column scales by (860 − 160) / (512 − 160) = **1.989**,
  so the tail's native 78-unit width is drawn at **155**;
- its apex moves from native x 214 to 80 + (214 − 80) x 1.989 = **346.5** of
  860, which is **84 units left of the bubble's centre**;
- at 480 tall the bottom row is not scaled at all, so the tail keeps its 116
  units of height and its point sits **18 above the rect's bottom edge**.

So the tail points at (-84, +96) and that is where the child has to be standing.
**Do not put a `pixelsPerUnitMultiplier` on this Image** — it shrinks the
borders, which drags the apex back toward the centre and breaks the only number
here that was derived rather than chosen. Confirmed against the render: the
point lands at -85.

A wider tail than the drawing has is the price of a bubble wide enough to read
in, and it is the right trade. `SampleGardenBuilder.cs:2071-2074` rejects
`speech_bubble` for the menu's tip board on the grounds that its 150-unit bottom
border "would force the band to at least 230 units and point the tail at
nothing". Both halves of that are answered here: the band is 480, and the tail
points at somebody.

**`Left`, not `Top`.** §6's `Body` is `Top`, which is top-*centre*, and centred
type is the wrong setting for four lines a seven-year-old is decoding: a ragged
left edge makes the eye hunt for the start of every line. Midline-left is also
what the tip board already uses (`SampleGardenBuilder.cs:~1793`) and for the
same reason — a two-line page and a four-line page both sit centred against the
figure below rather than one of them riding high in the balloon.

### Who she is

**Maya, and Ben.** One name each for the two children the pack already has, and
no honorific: §6.6 built these two as *"someone a child recognises as
themselves"*, and *Ate* and *Kuya* make them the older cousin instead of the
classmate. **Maya** is also the bird every child in this country can name, which
is a free second hook. If Jerry wants the respectful register instead, **"Ate
Maya" / "Kuya Ben"** is a string change and nothing else — 8 characters is 154
units at 40 in a 420-unit well.

| Index | Sprite | Name |
|---|---|---|
| 0 | `kid_helper_girl` | **Maya** |
| 1 | `kid_helper_boy` | **Ben** |

The index is **the one the loading screen already chose for this launch**, so
the child who waved at the child on the way in is the child who teaches them.
That needs a read-only sibling to `HelperStore.Next`, because `Next` advances
and saves and calling it here would flip the helper mid-session:

```csharp
/// <summary>The helper this launch is already showing. Never advances.</summary>
public static int Current(int count)
{
    if (count <= 0) return 0;
    int i = PlayerPrefs.GetInt(CurrentKey, 0);
    return ((i % count) + count) % count;   // a hand-edited key can be negative
}
```

Default **0** here rather than `Next`'s −1: a session that never went through
`Loading` — the editor opening `Garden.unity` directly, which is how this game
is developed — must still get a real child rather than index −1. The two
defaults agree on every path that actually happens: a fresh install runs
`Next(2)` in `LoadingScreen.Start`, which writes 0, and `Current(2)` then reads
0; a second launch writes 1 and reads 1; a Garden-only editor session reads the
absent key as 0. They differ only in that `Current` never writes.

> **Never write the narrator's name, or a pronoun for her, into
> `lessonPages`.** The pages are static asset text and the narrator alternates
> per launch, so "Maya says" and "she" are wrong half the time. The name lives
> on `NarratorName` and nowhere else. [LESSONS.md](LESSONS.md) holds every
> string and none of them names her.

### Wiring — what Kai changes

Seven edits, none of them large, in this order:

**A. Content and ordering** — `Scripts/Editor/QuizContent.cs`,
`Scripts/Runtime/Data/QuizAsset.cs`, `Scripts/Runtime/Systems/ResourceSystem.cs`.
Two more assets from [LESSONS.md](LESSONS.md) §6, a new
`QuizAsset.displayOrder` (a ScriptableObject field, **not** save data — no
`schemaVersion` bump), and an ordered `ResourceSystem.AllQuizzes` beside the
existing `Quiz(id)`, sorted `displayOrder` then `title`, exactly as `AllPlants`
is.

**B. `HelperStore.Current`** — the eight lines above.

**C. The four new objects** in `SampleGardenBuilder.BuildQuizPanel`, after
`Body`, plus the `Tick` inside each `Choice_i`. Eight more `SerializedObject`
lines to bind them:
`cardRect`, `lessonGroup`, `lessonLabel`, `narrator`, `narratorName`,
`narratorSprites` (`kid_helper_girl`, `kid_helper_boy`), `narratorNames`
(`"Maya"`, `"Ben"`), and the `choiceTicks` array.

**D. `QuizScreen.Step.Pick`** — a `Pick` value, an `OpenPicker()` that fills
`_quizzes` from `ResourceSystem.AllQuizzes` and renders the rows, and an
`OnChoice` branch that opens `_quizzes[i]` instead of answering a question.
`RenderPick` sets the card to 900, hides Next, hides the lesson group, and for
each row sets the key, the title, the tick and the tint.

**E. Every `Render*` sets the card.** `RenderPick` and `RenderResults` set 900;
`RenderLesson`, `RenderQuestion` and `RenderFeedback` set 1540. All of them
except `RenderLesson` hide the lesson group; `RenderLesson` shows it, writes
`lessonLabel` instead of `bodyLabel`, and hides `bodyLabel`.

**F. `GardenScreen.OpenQuiz`** calls `quizScreen.OpenPicker()`. Keep the
serialized `quiz` field as the fallback it already is: if `AllQuizzes` comes
back empty, open that asset directly rather than showing an empty picker.

**G. A null guard on the narrator.** If `narratorSprites` is empty or the sprite
fails to load, hide `Narrator` and `NarratorName` and show the bubble and the
text anyway. A missing helper must cost the child a picture, never a lesson.

Nothing in `LGH.Core` changes and no EditMode test moves. That is worth saying
out loud: this whole section is presentation. The one rule-shaped thing in it —
"which lesson is next" — was deliberately **not** made a rule, because the
picker shows the child all three and lets them decide, which needs no algorithm
to test.

### States

| State | What is on screen |
|---|---|
| **Pick, first run** | Three plain rows, no ticks, "Pick one to start." Nothing is locked: lesson 3 is tappable before lesson 1, on purpose — §4's no dead ends, and a child who wants the one about seeds should get the one about seeds |
| **Pick, part done** | Finished rows carry the tint and the tick; "You finished 2 of 3." |
| **Pick, all done** | Three tinted rows, "You finished all 3!" Still tappable, still pays the repeat reward |
| **Pick, one quiz only** | Rows 2 and 3 hidden, exactly as `RenderQuestion` already hides an unused choice. The picker degrades to what the build does today |
| **Pick, no quizzes at all** | Cannot happen through `OpenPicker` — F's fallback opens the serialized asset. If it somehow does, the existing `Debug.LogError` and `GoTo(Garden)` path is unchanged |
| **Lesson, first page** | Bubble, narrator, name, Next reading **"Next"** |
| **Lesson, last page** | Identical but for Next reading **"Start quiz"**. Nothing else moves — the child should not have to re-find the button on the page where it changes meaning |
| **Lesson, longest page** | 132 characters, **4 lines**, centred in a well that holds 6. [LESSONS.md](LESSONS.md) §5 measures every one |
| **Lesson, boy launch** | `kid_helper_boy` and "Ben" in the same rect. §6.6's whole point: one placement serves both because they are one body |
| **Lesson, sprite missing** | Bubble and text only; the tail points at nothing and that is the acceptable failure. See G |
| **Question / Feedback** | Exactly §6, untouched. The bubble, the narrator and the name are off |
| **Results** | §6's content on the 900 card: score, encouragement, three stars, "Back to garden". Warm at every score, including zero — `QuizScreen.Encouragement` already guarantees it and nothing here changes that |
| **Wrong answer** | §6's behaviour: the chosen row goes `WrongTint`, the right one goes `CorrectTint`, `mark_wrong` and the explanation appear beside each other, Next reads "Next question". Nothing is deducted, nothing is locked, the child cannot re-tap — `QuizSession.HasAnsweredCurrent` guards it |
| **Close, at any step** | Back to the garden. Not back to the picker: a child pressing the red disc wants out, not up |
| **Offline** | Identical. Nothing here is fetched |
| **Resume from background** | The panel is a panel over a running garden; §10's existing row covers it |

### Accessibility

Contrast, on §8's method, with Ink as the pack's `#3A3226`:

| Pair | Measured | Verdict |
|---|---|---|
| Lesson text — Ink on the bubble's cream | **11.72 : 1** | AAA (the bubble's fill is the pack's `cream`, the same surface `panel_cream` is) |
| `NarratorName` — Ink 0.80 on cream | **6.40 : 1** | AA |
| Picker row title — Ink on `button_cream` | **11.72 : 1** | AAA |
| Picker row title — Ink on a `CorrectTint`-ed row | **8.32 : 1** | AAA (§8's existing measurement; the tint is the same one) |
| Row key "1/2/3" — Ink 0.80 on cream | **6.40 : 1** | AA |
| Progress line — Ink 0.80 on cream | **6.40 : 1** | AA |

**The narrator's own fills are low against cream and it does not matter, which
is worth showing rather than asserting.** Her skin is 2.68:1 on cream, her hat
1.46:1, her shirt 1.04:1 — but none of those is what draws her. Her outline is
the pack's one INK at **11.72:1** against the card, which is exactly the same
thing that separates a `button_cream` control from a `panel_cream` card
everywhere else in this document. §6.6 had to measure her fills because she
stood on grass and soil with no surface behind her; on a cream card the outline
does the whole job. Confirmed by looking at
`art/quiz-lesson-preview.png` at 0.703, which is the size a child sees.

**Colour is never the only channel.** The one new state pair is a finished
lesson against an unfinished one:

| State pair | Colour | Second channel | Third |
|---|---|---|---|
| Lesson finished / not | cream → `CorrectTint` cream | `mark_correct` tick appears at the row's right | in greyscale, a visibly darker fill |

Checked at `node preview-ui.mjs quiz step=pick 0.703 grey`: the finished row is
still obvious, and it is the tick doing it. Under deuteranopia there is no hue
pair at all here — cream and green-tinted cream differ in lightness, not in the
axis a deuteranope loses.

Touch targets and type, on §7's factors:

| Element | ref | 7" tablet | Phone | Verdict |
|---|---|---|---|---|
| Picker row | 800 x 132 | 375 x 62 dp | 358 x 59 dp | it *is* the quiz answer button; §7 already accepted it |
| Panel close disc | 120 | 56 dp | 54 dp | above 48 |
| Next | 560 x 140 | 262 x 66 | 250 x 63 | above 64 |
| Lesson body | 40 | **19 sp** | **18 sp** | at the Reading floor |
| `NarratorName` | 40 | 19 sp | 18 sp | **Reading, not Label** — see below |
| Row key, row title | 40 | 19 sp | 18 sp | at the floor |
| `Progress` line | 32 | 15 sp | 14 sp | status, not an instruction |

**Her name is Reading 40 and not Label 32 on purpose.** It is four characters,
it costs nothing, and it is the single string in the whole build that carries
the manuscript's "named character" — at 32 it is 14 sp on a phone, which is a
name a child does not read, and a narrator nobody can name is not a narrator.

`Narrator`, `NarratorName`, `LessonBubble` and every `Tick` have
`raycastTarget` **off**, so nothing decorative on this card can steal a tap
meant for Next.

### Cost

| Item | Size |
|---|---|
| Two quiz assets, `QuizAsset.displayOrder`, `ResourceSystem.AllQuizzes` | `[S]` |
| `QuizScreen.Step.Pick` and the card resize, Results included | `[S]` |
| The four narrator objects and the three ticks in the builder | `[S]` |
| `HelperStore.Current` | `[XS]` |
| **New art** | **none** |
| **New colours** | **none** — `palette.mjs` is untouched |
| **`LGH.Core` changes, save migrations, EditMode tests** | **none** |

One performance note, and it is small. `kid_helper_girl` and `kid_helper_boy`
live in the pack's **World** group and everything else on this card is **UI**,
so a lesson page may cost one extra atlas bind while it is open. On a static
panel at the i3 / 4 GB floor that is not measurable. If the Profiler ever
disagrees, the fix is to move those two PNGs into the UI atlas — not to drop the
narrator.

### The argument for the panel — ISO/IEC 25010

- **Functional appropriateness.** Lesson 3 teaches the four growth stages the
  simulation actually runs and the rule it actually enforces — growth accrues
  only while the plant is watered and below the weed stall. Three of its eight
  questions ask the child to *predict* `GrowthSimulator`, and the garden then
  does it. That is the strongest available answer to "does the software teach
  the thing it claims to teach".
- **Functional correctness.** Every fact in [LESSONS.md](LESSONS.md) §4 is
  sourced and the two that have real-world exceptions are hedged in the
  question's own wording, not in a footnote. The table goes to the five
  teachers as a questionnaire appendix.
- **Learnability.** A lesson page is now a person saying a sentence, not a
  paragraph in a box; the picker shows a child what is left to learn without
  anyone telling them there is more; and "Choose a lesson." is at Reading 40
  because it is an instruction rather than a status.
- **Operability.** No new touch target and no new gesture. The lesson picker is
  the answer button a child has already used eight times.
- **User-error protection.** There is no wrong tap on the picker — every row
  opens something and nothing is lost. In the quiz a wrong answer still
  explains, still pays, and cannot be double-counted.
- **User interface aesthetics.** No new layout, no new rect, no new colour and
  no new sprite: four steps of one card, and a fifth built out of the widgets
  the fourth already had.
- **Accessibility.** Measured above; the one new state pair carries three
  channels.
- **Performance efficiency.** One possible extra atlas bind, on a static panel.

**How to measure it, with 25 students and 5 teachers.** Beyond
[LESSONS.md](LESSONS.md) §8's content measures, three that belong to this
interface: the share of children who open a **second** lesson without being
told to (the picker's own reason for existing); time from tapping *Learn and
Play* to the first question of any lesson, which is what the Pick step costs;
and, on the smiley-face scale, whether children who met the narrator name her
back when asked who taught them — a character nobody can name has not been
built.

### If Jerry answers the storytelling decision differently

| Answer | What changes here |
|---|---|
| **(a) Reframe** *(assumed above)* | Nothing. This section is (a), built. R5 and R8 both close as **DECIDED — built, no manuscript edit**, because a named character who speaks the lessons makes FR #17 and Ch. I's "interactive characters" literally true |
| **(b) Build a story mode** | Out of scope and `[L]`, and this section is not wasted: the bubble, the tail arithmetic, the narrator rect and the name mechanism are exactly what a story mode would need, and it would reuse all four. Nothing below is thrown away |
| **(c) Revise the manuscript** to "guided lessons" | The narrator stops being load-bearing for the panel and stays worth building anyway. It is `[S]`, it needs no art, and a lesson page with a face on it is a better lesson page than one without — I would keep it and let the manuscript edit stand on its own. The Pick step is **not** affected either way: it is what makes the content reachable, not what makes it a story |

### Requires manuscript revision

**None.** This adds no claim and breaks none. It **closes** two open ones —
R5 (FR #17, interactive storytelling) and R8 (Ch. I, interactive characters) —
under answer (a), which is the answer that needs no edit at all, only a build.
Record them in [MANUSCRIPT_REVISIONS.md](MANUSCRIPT_REVISIONS.md) as
**DECIDED / N/A** once Jerry says (a) and once this ships, and not before.

---

## 6.9 SettingsPanel — the four controls, and the one confirmation

![The Settings panel at the size a child sees it](art/settings-default-preview.png)
![The one confirmation in the game](art/settings-confirm-preview.png)

> `node preview-ui.mjs settings 0.703` and `settings step=confirm 0.703`. Also
> `settings hold=0.6` (mid-hold on the teacher row), `settings rows=2` (what
> ships if this lands before v3), `settings muted`, and `grey` on any of them.

**Two decisions run through this panel and both are named where they bite.**
**D8 is answered — (c), `PlayerPrefs`** — and it decided one line of the
Sound row's behaviour and nothing about its layout. **D9 is answered — (b),
per-child profiles** — and that is what turns one reset control into three:
a child's "start again", a child's "switch gardener", and a teacher's "add
and remove".
The data behind the last two is [PROFILES.md](PROFILES.md); this section is the
surface.

### The button already exists, and its numbers are §6.3's, not §6's

[NEXT_TASKS.md](NEXT_TASKS.md) §5 still quotes §6's original reservation —
`SettingsButton` at 560 x 140, `anchoredPosition (0, -902)`, the card growing
832 → 1012. **All four numbers are superseded.** §6.3 spent that slot on the
tip board and re-sited Settings as the right half of the makers row, and the
card grew for the tip board regardless:

| | Superseded (§6, NEXT_TASKS) | **Shipped** |
|---|---|---|
| `anchoredPosition` | (0, -902) | **(144, -1310)** |
| `sizeDelta` | 560 x 140 | **272 x 132** |
| Sprite / glyph | `button_blue`, `btn_settings` at 84 | `button_blue`, `btn_settings` at **64**, x 44 |
| Card | 832 → 1012 | **1580 / 1416, unchanged by Settings** |

*(This row read (144, -1138) until Today's Jobs took that band. Settings has
never moved horizontally and has never changed size — §6.3 "The shipped
card".)*

Nothing to do: the row is already specified and already costed. Build it in the
same change as this panel and not before, exactly as NEXT_TASKS says.

> **One thing to fix on the way past.** `btn_settings` is built from
> `discButton(C.metalDark, '#6E7B84', gearGlyph())` — a raw hex outside
> `palette.mjs`, which [ART.md](ART.md)'s first style rule forbids (§15 note 8
> logged it). Name it in `palette.mjs` before this glyph is used for real. If
> the named value is the same hex the PNG is byte-identical and nothing needs
> rebuilding.

### The card

`GameState.Settings`, **appended after `Developers`** (values are appended,
never reordered). Close goes to `GoTo(GameState.MainMenu)`, not to the garden —
the same edge §6.1 added and the same way to get it wrong.

Card **960 x 942**, which is §6.1's arithmetic with no `Note` block:
**432 + grid**, and the grid is four 120 rows 10 apart.

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `SettingsPanel` | stretch | offsets 0 | — | `white`, colour (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, **starts inactive** |
| `Card` | centre | (0, 0) | **(960, 942)** | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -74) | (620, 80) | TMP **56**, Center, Ink, **"Settings"** |
| `Subtitle` | (0.5,1) | (0, -156) | (720, 48) | TMP **32**, Center, Ink 0.80, **"For you and your teacher"** |
| `CloseButton` | (1,1) | (-72, -72) | (120, 120) | `btn_close`, **Simple**, `preserveAspect` |
| `SettingsGrid` | (0.5,1), pivot (0.5,1) | (0, -212) | **(880, 510)** | cell **(860, 120)**, spacing (0, 10), 1 column |
| `BackButton` | (0.5,1) | (0, -832) | (560, 140) | `button_green`, Sliced; glyph `btn_back` 84 at x 86; label TMP **48**, **"Back"** |

```
   0 …  34   card margin
  34 … 114   Title            80
 132 … 180   Subtitle         48
 180 … 212   gap              32
 212 … 722   SettingsGrid    510   (4 x 120 + 3 x 10)
 722 … 762   gap              40
 762 … 902   BackButton      140
 902 … 942   card margin      40
```

**Two exits, for §6.1's reason.** This is adult-facing content on a screen a
child will open by accident, so it gets both the learned 120 disc and a wide
word-and-picture Back. Both call `GoTo(GameState.MainMenu)` and play
`SoundId.UiBack`.

**The card is built from a *list* of rows, not four hard-coded children**, and
that is load-bearing rather than tidy: before v3 lands there are no profiles, so
rows 2 and 4 do not exist, the grid is 250 and the card is **682**. Rendered at
`node preview-ui.mjs settings rows=2 0.703`. A Settings panel that cannot ship
before the schema does is a Settings panel that ships late.

### The 120-tall row was broken, and it is shipping

**Found by rendering this panel, and it is not this panel's bug.**
`button_cream`'s 9-slice border is **64** on every side
(`ArtImportSettings.SliceBorders`) and the sprite is 512 x 192. Drawn 120 tall
at `pixelsPerUnitMultiplier` 1, the two vertical borders want **128 units in a
120-unit rect**. Unity does not error; it scales both borders by 120/128 and
carries on. The sprite's face has its own outline **30 units up from its bottom
edge**, which lands at **28** in the row — and the `Detail` line's capitals
occupy **22 … 44**. So the button's outline is drawn straight through the middle
of the second line of text.

That is `AchievementsScreen.BuildCell`, which is **in the build**: on the
arithmetic it is why a locked badge's "what to do next" line looks struck
through, and an earned one too — `button_green` carries the same 64. It is also
§6.1's maker row, unbuilt, with the same numbers.

> **Confirm it with one glance before filing it.** The chain above is Unity's
> documented clamping (`Image` scales both borders by `rect / (border + border)`
> when they do not fit) applied to §6's own rect numbers, and it is corroborated
> by the render — but `preview-ui.mjs` overlaps where Unity clamps, a 4-unit
> difference, and the `Detail` rect in the shipped `BuildCell` should be checked
> against §6's table rather than assumed. Open Badges in the editor and look at
> a locked row.

**Fix: `pixelsPerUnitMultiplier = 2` on any `button_cream` drawn at 120 tall.**
Borders become 32, total 64 in 120, nothing clamps, and the face outline drops
to **15** — clear of the capitals at 22 and level with the descenders, which a
soft 20-unit lip does not read through. One line, three places:
`AchievementsScreen.BuildCell`, §6.1's `MakerRow`, and this panel's rows. The
corner radius halves with the border, which makes a row read as a *row* rather
than as a button — on a list that is the better shape anyway, and §6 already
sets ppuM 2 on the HUD and 2.5 on the message bar for exactly this reason.

> This also cost `preview-ui.mjs` a bug of its own, recorded because the next
> person to add a sliced preview will write it: `slice()` was dividing the
> **source** border by `ppuM` as well as the destination. `ppuM` scales how big
> a border is *drawn*, never which pixels belong to it — dividing both re-slices
> the sprite somewhere else and quietly draws a different button. Fixed; every
> `ppuM 1` render is unaffected.

### The four rows

860 x 120, `button_cream` at **ppuM 2**, an 88 glyph at x 24, and the badge
cell's own two type bands — `Title` TMP 40 at offsetMin (132, 2)/offsetMax
(-24, 54), `Detail` TMP 32 at offsetMin (132, -54)/offsetMax (-24, -2). The
whole row is the `Button`.

| # | Glyph | Title (40) | Detail (32) | Tap |
|---|---|---|---|---|
| 1 | `btn_sound_on` / `btn_sound_off` | **"Sound"** | **"On"** / **"Off"** | toggles immediately |
| 2 | the profile's `AvatarId` sprite | **"Switch gardener"** | the current `PlayerName` | opens the profile picker |
| 3 | `hint_plant` | **"Start a new garden"** | **"Your points and badges stay."** | opens the confirmation |
| 4 | `btn_locked` | **"Gardeners"** | **"Hold to open."** | **hold 2000 ms** → the picker in teacher mode |

**Row 1 — Sound.** The row reads `AudioManager.IsMuted` and calls
`AudioManager.SetMuted`, owning no state of its own, exactly as `MuteToggle`
does (§1, "the control owns nothing"). So the HUD disc and this row can never
disagree, and they are never on screen together anyway — the disc is on the
garden and this panel opens from the menu.

> **Persistence is D8, decided (c) and shipped.** `AudioManager.Awake` now
> restores the stored value instead of forcing false: `PlayerPrefs`, under
> `AudioManager.MutedKey` (`lgh.audio.muted`), defaulting to sound-on on a
> fresh install (`AudioManager.UnmutedDefault`). A teacher who mutes thirty
> tablets mutes them once. It is stored **on the device, not in the save
> file**, so a muted tablet stays muted when the next child switches gardener
> — [AUDIO.md](AUDIO.md) and [ARCHITECTURE.md](ARCHITECTURE.md) §2.3 carry that
> reasoning and this document does not repeat it; the line it draws is
> [PROFILES.md](PROFILES.md) §8's. **This row's spec did not change by one
> character**, because the row already asks the manager rather than the store.

**The HUD disc stays.** It is 43 dp on a phone and §7 already accepted the
exception; a child muting a sound they do not like should not have to leave the
garden to do it. This row is the teacher's route, not a replacement.

**Row 2 — Switch gardener.** The glyph is *the child's own avatar*, so the row
says who is playing before it says what it does, and the `Detail` line is their
name. It opens the picker whatever the profile count is — including one, where
a cold start would have skipped it ([PROFILES.md](PROFILES.md) §4) — because
from here the teacher is asking to see the list.

This row is the answer to the gap §4 of PROFILES.md leaves open: resuming from
the background never re-asks who is playing, so a tablet handed straight to the
next child would otherwise stay on the wrong garden. It is non-destructive, it
is child-safe, and it is the reason no gate is needed on it.

**Row 3 — Start a new garden.** The one destructive control in the game, and it
is deliberately the *smallest* destructive thing that is still worth having:

> **It clears the four plots. Nothing else.** `Profile.Plants.Clear()`, then
> `SaveNow()`. Points, coins, badges, quiz history, lifetime `Stats` and the
> child's name all survive, which is what the `Detail` line promises and what
> the confirmation repeats.

Wiping a *profile* is a different act with a different owner, and it lives
behind row 4. Keeping the two apart is the whole reason this row can be
child-facing at all. Even so it takes the confirmation, because the real cost in
this game is waiting (§4) and a nearly-ripe tomato is 44 hours of it.

**`interactable` is never set false on this row.** With an empty garden the tap
does nothing but it still *answers* — §2's rule that every action gets feedback
inside 100 ms does not have an exception for "there was nothing to do", and
§6.1 already rejected a silent row once as a false affordance. The row bounces
and clicks; the sentence under the title is what says why nothing happened.

**Row 4 — Gardeners, behind the hold.** `btn_locked` is the pack's own padlock,
already meaning "not yet" on a locked badge, and here it says "not for you"
without a word a child has to read.

### The gate: hold 2000 ms

Three ways to child-proof a control, and the goal decides between them: not
*security* — a twelve-year-old will defeat anything short of a PIN, and that is
fine — but **"a seven-year-old cannot stumble into it."**

| | | |
|---|---|---|
| A hidden gesture (five taps on the title) | undiscoverable by accident, and undiscoverable by the teacher too. Needs documenting in the orientation script, which means it will be forgotten | rejected |
| A PIN | real security, a real forgotten-PIN support path, and a keyboard on the one screen [PROFILES.md](PROFILES.md) §7 exists to keep keyboards off | rejected |
| **Hold to open, 2000 ms** | impossible to hit by accident, learned by an adult from three words, nothing to forget, and honest at the defence: *child-proof, not locked* | **chosen** |

**The feedback is a meter in the row's own `Detail` band**, so the gate costs no
card height:

| Element | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `HoldTrack` | (0,0.5) of the row | (132, -28) | **(208, 52)** | `meter_frame`, **Simple** |
| `HoldFill` | same | (132, -28) | **(208, 52)** | `meter_fill_growth`, **Filled**, Horizontal, Origin Left |

**208 x 52 is 4:1 and that is not a preference.** `Image.Type.Filled` does not
slice — the fill is drawn whole and then revealed — so any rect that is not the
sprites' own 4:1 squashes their rounded caps. It is the same constraint that
fixes the plot meter at 192 x 48 (§5) and the crop meter at 480 x 120 (§6).

- Finger down: `Detail` hides, the two meter objects show, `fillAmount` runs
  0 → 1 over **2000 ms, linear** (linear, not eased — the child of an eased bar
  cannot tell how long is left, and an adult holding a button wants a truthful
  clock).
- Released early: the meter hides, `Detail` comes back, **nothing happens**, no
  sound. An abandoned gate must be silent or it becomes a toy.
- Full: `SoundId.UiConfirm`, then the profile picker in **teacher mode**, where
  add, rename and remove live beside the profiles they act on
  ([PROFILES.md](PROFILES.md) §7). This panel owns the gate; the picker owns the
  operations, and there is exactly one of each.

2000 ms, not 3000: long enough that no tap and no fumble reaches it, short
enough that a teacher does not think it is broken. Worth timing on one adult
before the beta.

### The confirmation

> **No longer the only one.** §6.10's purchase confirmation is this dialog
> again, with the same rects, the same order and the same inert backdrop, built
> as one `ConfirmDialog` with two callers. Because of that it moves out of
> `SettingsPanel` to a canvas-level sibling after both panels, and §6.10 gives
> the build order. It keeps the rule that the answer
> that changes nothing is first and larger; §6.10 gives the reason that holds
> for a purchase, which is not "destructive".

The only confirmation in the game. Its own backdrop over the Settings card, so
the close disc and Back behind it are unreachable while it is open.

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `ConfirmPanel` | stretch | offsets 0 | — | `white`, (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, **inert** — see below |
| `Card` | centre | (0, 0) | **(860, 680)** | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -80) | (780, 80) | TMP **56**, Center, Ink, **"Start a new garden?"** |
| `Body` | (0.5,1) | (0, **-224**) | (780, 144) | TMP **40**, Center, wrap, Ink — three lines. *Corrected 2026-09-13 from -248, which was a typo: the ladder's 152 … 296 band centres on -224, as the preview always drew it and as Kai built it* |
| `KeepButton` | (0.5,1) | (0, -406) | **(560, 140)** | `button_green`; glyph `btn_back` 84 at x 86; label TMP **48**, **"Keep my garden"** |
| `StartButton` | (0.5,1) | (0, -574) | **(560, 132)** | `button_orange`; glyph `hint_plant` 84 at x 86; label TMP **40**, **"Start again"** |

```
   0 …  40   card margin      40
  40 … 120   Title            80
 120 … 152   gap              32
 152 … 296   Body            144   three lines at 40
 296 … 336   gap              40
 336 … 476   KeepButton      140   the safe one: first, largest, Heading 48
 476 … 508   gap              32
 508 … 640   StartButton     132   the destructive one: second, smaller, Reading 40
 640 … 680   card margin      40
```

The body, verbatim, three lines:

```
Maria Angelica
This empties your garden.
Your points and badges stay.
```

**The name gets its own line, and that is what buys
[PROFILES.md](PROFILES.md) §5 its 14-character budget.** Inside the sentence, a
14-character name pushes the line to 45 characters and wraps it; on its own
line it has all 40 characters of a 780-unit well to itself and the budget never
has to be cut to 13.

**Safe first, destructive second, never side by side.** §4 forbids a destructive
tap next to a common one, and two buttons in a row is exactly that. Stacked, the
safe one is **first in reading order, 8 units taller, and a whole type step
larger** — and *that last channel is the one that survives greyscale*, which
green-versus-orange does not.

**`button_orange`, not `button_red`.** §8: Ink on `C.wrong` is **3.15 : 1** and
fails AA for a label. Ink on `button_orange` is **5.93 : 1**, orange is already
this game's caution colour on the Badges button, and red stays where §8 leaves
it — on `btn_close`, as an icon.

**The backdrop is inert.** Tapping outside does nothing. Dismissing on a
backdrop tap would be the *safe* outcome and is still wrong here: it is an
undiscoverable gesture, and this is the one screen in the game where the child
should have to answer the question rather than escape it. Both buttons exit, so
there is no dead end.

**What "Start again" does, in order:** `Profile.Plants.Clear()`, `SaveNow()`,
close both panels, `GoTo(GameState.Garden)`, **`RefreshAll()`**, and
`ShowMessage("Your garden is ready for new seeds!")`. Landing in the garden
rather than back on the card is the point: §2's rule that the child must see
*what happened* and that it was *their doing*. Four empty plots and the seed
picker say it better than any sentence on a settings card could. The string is
35 characters against MessagePanel's measured 36-character ceiling at TMP 40
(§6) — at the limit, and checked.

> **The `RefreshAll()` is not optional and the reason is a gap in
> `GardenScreen`.** `OnStateChanged`'s `switch (next)`
> (`GardenScreen.cs:273`) had cases for Quiz, Badges, Progress, MainMenu and
> Developers and **no case for `Garden`** — coming back from a panel hides the
> panel and refreshes nothing. Today that is harmless, because no panel changes
> the garden. This one does: without a refresh the child lands on four plots
> still showing the plants that were just deleted, and they stay there until
> the next tap.
>
> Nothing is *corrupted* by that — `GardenPlotView.Refresh(plant, crop, action)`
> takes the state as an argument and caches no `PlantState`, so there are no
> orphaned references, only a stale picture. **Fix it at the switch, not at the
> call site:** add `case GameState.Garden: RefreshAll(); break;`. One line, it
> is correct for every future panel that touches the garden, and it costs one
> refresh on a transition that already rebuilds nothing else.

### States

| State | What is on screen |
|---|---|
| **Default** | Four rows, Back. Sound "On", the child's avatar and name, the reset's promise, "Hold to open." |
| **Muted** | Row 1's glyph is `btn_sound_off` and its `Detail` is "Off". Two channels — the crossed speaker and the word — so §8 holds with no reliance on the blue-to-grey change |
| **Before v3 (no profiles)** | Rows 2 and 4 are absent, grid 250, card **682**. Rendered: `settings rows=2 0.703`. The panel ships without waiting for the schema |
| **Exactly one profile** | Row 2 shows that profile and still opens the picker. Nothing is hidden on a count of one — the teacher's route to "add a gardener" runs through the same place |
| **Garden already empty** | Row 3's `Detail` reads **"Nothing to clear yet."** and tapping it opens **no confirmation** — but it still answers: scale 1.0 → 1.06 → 1.0 over **200 ms** ease-out and `SoundId.UiTap`, which is §6.1's inert maker row exactly. The words carry the state, not a dimming — §8 forbids alpha as the only channel |
| **Holding row 4** | `Detail` hides, the 208 x 52 meter fills over 2000 ms |
| **Hold released early** | Meter hides, `Detail` returns, nothing happens, no sound |
| **Hold completed** | `SoundId.UiConfirm`, then the picker in teacher mode |
| **Confirmation open** | The Settings card is behind an inert backdrop; its disc and Back cannot be reached |
| **Longest strings** | Row title: "Start a new garden" (18 ch, ~346 units against the 704-unit well). Row detail: "Your points and badges stay." (28 ch, ~431). Confirmation body line 2: 29 ch against a 40-ch line. All measured, all one line |
| **Longest name** | 14 characters ([PROFILES.md](PROFILES.md) §5) on row 2's `Detail` at 32 is ~215 units of 704, and on its own line in the confirmation at 40 is ~269 of 780 |
| **Offline / error** | Identical. Nothing here is fetched and nothing can fail |
| **Back or close, twice** | `GoTo` ignores a request for the state the game is already in — the existing guarantee |

### Accessibility

| Pair | Measured | Verdict |
|---|---|---|
| Row title — Ink on `button_cream` | **11.72 : 1** | AAA |
| Row detail — Ink 0.80 on cream | **6.40 : 1** | AA |
| Subtitle — Ink 0.80 on `panel_cream` | **6.40 : 1** | AA |
| Confirmation body — Ink on `panel_cream` | **11.72 : 1** | AAA |
| **"Keep my garden"** — Ink on `button_green` | **5.09 : 1** | AA |
| **"Start again"** — Ink on `button_orange` | **5.93 : 1** | AA |
| *rejected:* the same label on `button_red` | *3.15 : 1* | *fails — §8* |

**Colour is never the only channel**, on the two pairs this panel adds:

| State pair | Colour | Second channel | Third |
|---|---|---|---|
| Sound on / off | blue → grey disc | the speaker glyph gains a cross | the word "On" / "Off" |
| Keep / Start again | green → orange | **type step 48 → 40**, and 140 → 132 tall | different words, different glyphs, and reading order |

Checked at `node preview-ui.mjs settings step=confirm 0.703 grey`: the two
buttons do collapse to nearly the same grey — green and orange are §8's one
genuinely converging pair — and what still separates them at true size is the
**type step**, which is why the destructive label is a step smaller rather than
merely a different colour. Size, not hue, is doing the work.

Touch targets and type, on §7's factors:

| Element | ref | 7" tablet | Phone | Verdict |
|---|---|---|---|---|
| Settings row | 860 x 120 | 403 x 56 dp | 384 x 54 dp | above 48; the same class as the quiz answer |
| `KeepButton` | 560 x 140 | 262 x 66 | 250 x 63 | above 64 |
| `StartButton` | 560 x 132 | 262 x 62 | 250 x 59 | above 48 — and smaller than the safe one **on purpose** |
| `BackButton` | 560 x 140 | 262 x 66 | 250 x 63 | above 64 |
| Close disc | 120 | 56 dp | 54 dp | above 48 |
| `SettingsButton` on the menu | 272 x 132 | 128 x 62 | 122 x 59 | §6.3's, unchanged |
| Row title, confirmation body | 40 | **19 sp** | **18 sp** | at the Reading floor |
| "Keep my garden" | 48 | 22 sp | 21 sp | Heading |
| Row detail, subtitle | 32 | 15 sp | 14 sp | Label — and see below |

**The one 32-point instruction is "Hold to open.", and it is addressed to an
adult.** §1's rule is that anything *a child* must read in order to act is 40 or
larger, and every such string here is: the four row titles, both confirmation
buttons, and all three body lines. The teacher's instruction is allowed to be
Label, on the row whose padlock already says the row is not the child's.

The hold meter, both confirmation glyphs and every row glyph have
`raycastTarget` **off**; the row and the two buttons are the only things on this
panel that take a tap.

### Cost

| Item | Size |
|---|---|
| `GameState.Settings`, the panel, four rows, Back | `[S]` |
| The hold gate — a pointer-down timer and two meter Images | `[S]` |
| The confirmation card and its two buttons | `[S]` |
| `SettingsButton` on the menu (§6.3's numbers, already specified) | `[XS]` |
| **`pixelsPerUnitMultiplier = 2`** on the 120 rows, here and in `AchievementsScreen.BuildCell` and §6.1 | `[XS]` — one line, three places, and it fixes a shipped bug |
| Name `#6E7B84` in `palette.mjs` before `btn_settings` is used | `[XS]` |
| **New art** | **none** |
| **New colours** | **none** — naming an existing hex is not a new colour |
| **`LGH.Core` changes** | **none**. `Plants.Clear()` is a list operation on data `LGH.Core` already owns; no rule moves and no EditMode test changes |

Rows 2 and 4 depend on v3; rows 1 and 3, the confirmation and the gate do not.
Ship what does not.

### The argument for the panel — ISO/IEC 25010

- **Operability.** Every control is one tap on a 403 x 56 dp row, and the one
  control that must not be tapped by accident is the one that is not a tap at
  all. The teacher's whole job on this screen — mute the room, reset a garden,
  manage the roster — is reachable in at most three taps from launch.
- **User-error protection.** This is the section's centre of gravity. The game
  has exactly **one** destructive child-facing action and it (a) destroys the
  least it can, (b) says so twice before it happens, (c) puts the safe answer
  first, largest, and a type step bigger, and (d) is not adjacent to any other
  control. The genuinely dangerous action — removing a child's profile — is not
  on this card at all; it is behind a 2000 ms hold and lives beside the
  profiles it acts on.
- **Learnability.** Four rows in the shape a child has already met twice, on
  Badges and on "Who made this?". No new row, no new card, no new gesture
  except the one deliberately meant to be un-guessable.
- **User interface aesthetics.** No new sprite, no new colour, no new type step,
  and the one number that changed — ppuM 2 — changed because the old one was
  wrong.
- **Accessibility.** Measured above. Both new state pairs carry three channels
  and the greyscale check named which channel actually survives.
- **Performance efficiency.** ~20 quads on a panel with no `Update` except while
  a finger is held on one row.

**How to measure it, with 25 students and 5 teachers.** Two of these belong to
the teacher questionnaire rather than the children's: whether a teacher could
mute a tablet and reset a garden **without being shown twice**, and how long the
hold gate took them to believe in. From the children: the count of accidental
resets, which should be **zero** — a single one is a finding about the
confirmation, not about the child.

### Requires manuscript revision

**None from this panel.** It adds no claim, and if anything it retires one:
Ch. III's operational story is easier to defend when a teacher can reset a
tablet between children without reinstalling the APK.

Two dependencies that *do* touch the register, both already there and neither
created here: **R10/R11** through [PROFILES.md](PROFILES.md) (the profile
contract behind rows 2 and 4), and **D8**, which was a decision rather than a
revision and landed on (c). [AUDIO.md](AUDIO.md) now carries the line saying
that `PlayerPrefs` for a device setting is not a contradiction of
[TECH_STACK.md](TECH_STACK.md)'s "Not PlayerPrefs", which is a statement about
the Data Tier.

---

## 6.10 MarketPanel — one panel, two tabs, and the second confirmation

![The entry point: Market beside Settings](art/shop-menu-preview.png)
![Selling](art/shop-sell-preview.png)
![Buying](art/shop-buy-preview.png)
![The purchase confirmation](art/shop-buy-confirm-preview.png)

> `node preview-ui.mjs shop step=menu 0.703` for the menu, then `shop tab=sell`,
> `tab=sell state=bonus` (basket T2 owned), `tab=sell state=empty`, `tab=buy`,
> `tab=buy state=poor` (0 coins), `tab=buy state=t2` (T3 on offer),
> `tab=buy state=owned` and `tab=buy step=confirm`, all with `0.703`; add
> `grey` to any of them. Each state writes its own `docs/art/shop-*-preview.png`.

Answers GitHub issue #2 (LGH-2). Unblocks LGH-9 (the build) and hands two numbers
to LGH-3 and LGH-12. **Every price on this page comes from
[ECONOMY.md](ECONOMY.md) §1**, and if the two ever disagree, ECONOMY.md wins.
Tool *effects* are [TOOLS.md](TOOLS.md)'s (LGH-3); this section only prints
them. Level display is LGH-4's, and nothing on this panel shows a level.

**Ground truth, and three references that are not on this branch yet.** Tree
`feature-lgh-2-shop-market-spec` @ `2f53037` (ECONOMY.md from LGH-1). Paths are
relative to `src/LittleGardenHelpers/Assets/_Project/`.
[TOOLS.md](TOOLS.md) is LGH-3's, on `feature-lgh-3-tools-spec` @ `0ee3850`.
[LEVELS.md](LEVELS.md) is LGH-4's, on `feature-lgh-4-level-spec` @ `6ff6560`.
`Scripts/Core/Shop.cs`, `OwnedTools.cs` and `Inventory.cs` are LGH-5's, on
`feature-lgh-5-core-economy` @ `fd65587`. Until those merge, the three links
404 on this branch; the section quotes every number it takes from them, so it
reads standalone.

**Written under these readings, stated so they can be corrected:**

| Decision | Reading used | What changes here if it goes the other way |
|---|---|---|
| D0 | Ages 6-12, Grade 3 (fixed 2026-09-13) | — |
| D14 | Spec before the defence, build after | Nothing in the spec. The build is LGH-9 |
| D15 | NPC market that buys the child's harvest | Player-to-player trading is not this panel; it breaks locked constraint 4 |
| D16 | Seeds free, so seeds are **not** on the Buy tab | Buy gains a seed section, the card is re-derived (`[M]`), and ECONOMY §6's "never stuck at 0 coins" has to be re-proved first |
| D17 | Upgrades are tool tiers | Nothing else is for sale, so the Buy tab is three rows |
| D18 | Session 15 min (recommended, unanswered) | Nothing on the panel. The resume-to-menu route that depended on it was declined (*The loop has a gap* below) |
| D19 | Quiz coins repriced to a flat 8 (recommended, unanswered) | Nothing. The wallet shows whatever arrived |
| LGH-4 O1 | Levels do not gate tiers ([LEVELS.md](LEVELS.md) §4.3, draft) | One more row state; see *If a level ever gates a tier* |

Code names are **Market** throughout — `GameState.Market`, `MarketScreen`,
`BuildMarketPanel`, `MarketButton`. They are the word the child reads, so the
code, the button and the title stay one word. LGH-9's "one shop state" is that
one state.

### The loop, and where the panel sits in it

```
plant (free) → water → weed → wait → harvest ─┐
     ▲                                         │ +1 item into the basket
     │                                         ▼
     │                          Main Menu ── Market ── Sell tab: basket → coins
     │                                         │
     └──── the next tap is lighter ◄── Buy tab: coins → a tool tier (one confirmation)
```

Selling is the coin moment, which moved from the harvest to the sale under
ECONOMY §2. Buying is the only place coins leave. Nothing else on this panel
exists.

### The loop has a gap this panel cannot close on its own — decided: Android Back only

**The entry point is the main menu, and the garden has no route back to the
menu** (§6, *Getting back to it*; §6.0's diagram). A resume from the background
does not show the menu either (§10). So the loop above really runs like this:
**harvest today, and the tomato can only be sold after the next cold start.**
Android keeps a backgrounded app alive for hours, so that can be days away.

Nothing is lost when that happens, because items never spoil (ECONOMY §2) and
the child can still do everything in ECONOMY §6. But three things break:

1. **ECONOMY §9 assumes items sell in the session they are harvested.** Its
   tightest case, the sporadic child with no quizzes, buys the glove in session 2
   with a **1-coin margin**. With the menu as the only way in, the coins from
   session 2 wait until session 3, and the case slips from S2 to S3. That is the
   variant that proves LGH-1's "first purchase inside two sessions".
2. **The harvest's feedback has nowhere to go.** LGH-10 flies the item "to the
   basket", but the basket cannot be opened from where the child is.
3. **Settings has the same gap already**, but a teacher opens Settings once a
   day. A child wants to sell a tomato the moment it is picked.

The two cheap routes, both `[XS]`, neither needing layout:

| Route | Cost | Reaches a 6-year-old? | Verdict |
|---|---|---|---|
| ~~(a)~~ **Declined.** A resume after ≥ 600 s away shows the menu. `GameManager.OnApplicationPause(true)` stores the pause time; on `(false)`, if 600 s or more have passed **and the state is not `Quiz`** (a lesson in progress is never thrown away), call `GoTo(GameState.MainMenu)` | ~10 lines. Changes §10's "Resume from background: not shown" row | **Yes.** Every return after a real break lands on the chips and the Market button, and a break becomes a session. 600 s is under D18's 15 minutes | ~~Recommended~~ Declined (see *Decision* below) |
| **(b) Android Back on `Garden` → `GoTo(MainMenu)`** | ~10 lines | Rarely. Young children don't know Back exists, and gesture navigation fires it by accident (which is harmless here) | Recommended **as well**. It is the route a teacher and an older child will find |
| (c) `btn_home` disc in the HUD | `[S]` ½ day, and it re-derives §3, which this section already tightens to 30 units | Yes | Not recommended. It is the only option that costs layout |

**Decision (Jerry, 2026-09-14): build (b) only in LGH-9.** Android Back on
`Garden` calls `GoTo(GameState.MainMenu)`. Route (a) is declined, so §10's
*Resume from background* row stays **Not shown**, and (c) stays not recommended.
Nico recommended (a) and (b) together; the table keeps (a)'s row only as the
record of what was weighed. Tala gives the decision its number. It is not a
manuscript item.

**What this accepts.** Back reaches a teacher and an older child, but rarely a
6-year-old, and for that child the Market is still reached on a cold start.
ECONOMY §9.3's no-quiz sporadic variant can therefore still slip from S2 to S3.
The first economy playtest's *Market discovery* measure watches this. If
children do not find Back, (a) is the `[XS]` change to revisit.

### The entry point: Market beside Settings — an amendment to §6.3

The issue fixes the entry as *"the Main Menu card, beside Settings"*, and §6.3
has already filled both halves of that row (Makers left, Settings right). A
three-way split at 176 wide leaves a 72-unit label well for "Market" (115
units), so it fails. **So Market takes Makers' half, and "Who made this?" drops
to the row below at the full 560 x 132 it had before Settings split it.** Settings
does not move by one unit.

| Child | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|
| `Card` | (0, 0) | **(960, 1580)** | 1244 → 1408 for this row → **1580** once Today's Jobs took the band under Play |
| **`MarketButton`** | **(-144, -1310)** | **(272, 132)** | `button_orange`, Sliced; glyph `tool_basket` 64, anchor (0,0.5), x 44, raycast off; label offsetMin (88, 14) / offsetMax (-16, -14), TMP **40**, Center, Ink, **"Market"** |
| `SettingsButton` | **(144, -1310)** | (272, 132) | sprite, glyph and label **unchanged** (§6.9); the row moved, Settings did not |
| `MakersButton` | **(0, -1474)** | **(560, 132)** | `button_cream`; glyph `reward_heart` 64 at x **66**; label offsetMin (108, 14) / offsetMax (-32, -14), TMP 40, **"Who made this?"** |
| **`ChallengeButton`** | **(0, -1138)** | **(560, 132)** | Not this issue's, but it is what moved this row: `button_orange`, **"Today's Jobs"** at TMP 48 — [GROWTH.md](GROWTH.md) §8.2, §6.3 "The shipped card" |

```
 832 …1032   PlayButton              200   (unchanged)
1032 …1072   gap                      40
1072 …1204   ChallengeButton         132   "Today's Jobs", 560 wide
1204 …1244   gap                      40
1244 …1376   Market | Settings       132   272 + 16 + 272
1376 …1408   gap                      32   (one button row and the next, §1)
1408 …1540   MakersButton            132
1540 …1580   card margin              40
```

(With the economy off there is no Market: the row above is Makers | Settings,
"Who made this?" never gets a row of its own, and the card ends at **1416**.)

Card half-height is **790**. Against the floor device's 910.8 it clears by
**120.8**, and the tall phone (half-height 1073.3) by **283**. The "No tips
asset" state in §6.3 becomes
**1340** (1580 − 240). Every child above Play keeps its position.

> **The entry point now has two orange buttons above it, and that is the
> shipped decision.** The bullet below justified `button_orange` by "the card
> only has green, blue and cream", which Today's Jobs made false. The reason it
> keeps is different and stands on its own: see "Why Market stays orange".

**Why each choice:**

- **`button_orange`**, the palette's own `C.action`, "the do it button".
  *(Written when the card had only green, blue and cream. Today's Jobs is now
  orange too — see "Why Market stays orange" below, which replaces this
  clause's reasoning without changing its answer.)* Green-versus-orange is §8's
  one converging pair, but here the two differ by size (200 vs 132 tall), by
  position and by glyph, so the hue carries nothing on its own.
- **`tool_basket`, and never `reward_coin`.** A coin on a menu button is the
  commercial idiom for "buy coins". The basket is what a market is, and it is
  what the harvest goes into.
- **"Market", not "Shop and Market" and not "Shop".** One Grade 3 word for the
  place where you both sell and buy, the *palengke*. It fits the 168-unit well
  with 53 to spare, and it is the panel's title, so a child never has to work
  out that what opened is what they tapped (§6's "My Work" rule).
- **No badge, dot, glow or count on the button, ever**, including when the child
  can afford something. That is the child-safety block (below), and it is a
  line Kai could otherwise add "helpfully".

**If Settings has not landed when LGH-9 is built:** *(moot — both shipped.
Kept for the record: `MarketButton` would have been (0, -1310) at 560 x 132,
glyph at x 66, label offsetMin (108, 14), with `MakersButton` at (0, -1474).)*
Never leave a lone half-button. **Do not build the button before the panel.**
§6's rule is unchanged.

### Why Market stays orange, with Today's Jobs orange above it

Today's Jobs ([GROWTH.md](GROWTH.md) §8.2) put a second `button_orange` on this
card, one row above Market, so the clause that chose orange — "the card only has
green, blue and cream" — is no longer true. **The decision does not change. The
reason does.**

Rendered and looked at, at true size, all three ways: `node preview-ui.mjs shop
step=menu 0.703`, the same in `grey`, and a scratch build with Market on
`button_cream`.

**The card's colour is weight, not identity.** Green is the one thing to do.
**Orange is a place the child goes.** Blue is the teacher's control. Cream is
adult and meta. Today's Jobs and Market are both places the child goes, so
sharing `C.action` is the system working, not two buttons colliding.

**They do not read as a pair, checked rather than assumed.** 560 against 272;
Heading 48 against Reading 40; `reward_badge` against `tool_basket`; different
rows 40 units apart; and `SettingsButton` sits hard against Market's right edge,
which breaks any column reading before it starts. §8's rule is that colour is
never the only channel — here it is not even the first one.

**Cream Market was built and rejected.** `button_cream`'s face is `#FFF6E0`,
which is `panel_cream`'s fill exactly: on the card the button loses its figure
and reads as a cut-out with an outline, next to a blue Settings that shouts.
That inverts the two — the teacher's control would out-weigh the child's. It
also stacks a second cream pill directly above "Who made this?", which is the
failure §6.3 named when it made the tip board wood: *two cream rounded
rectangles reading as two buttons of equal weight, one of which is a sentence.*

**`button_red` is out on a measured number, not on taste.** Ink on `C.wrong` is
**3.15 : 1** and fails AA for a label — §8, and the same reason §6.9's
destructive confirmation is orange.

**Greyscale settles it.** Today's Jobs, Market and Settings collapse to nearly
one grey already; what separates them is size, glyph and words, all of which
survive. Orange costs nothing there. Cream Market would add a greyscale channel
between Market and Settings — but those two are the pair that already differ by
glyph and by word, so it buys a distinction nobody needed and sells the one that
matters.

**If Jerry overrules this**, the cost is a builder edit in
`SampleGardenBuilder.BuildMainMenuPanel`, a **Build Sample Garden Scene** rebuild
and a re-render of every `shop-*-preview.png` (the menu is their backdrop) —
Kai's change, not a doc change. `[S]`.

`MarketButton` → `AudioManager.Play(SoundId.UiPanel)` → `GoTo(GameState.Market)`.

### The card

`GameState.Market` is **appended at the end of the enum as it stands when LGH-9
lands**, after `Settings` if §6.9 is in, otherwise after `Developers`. Enum
values are appended and never reordered. **One exit, the 120 close disc →
`SoundId.UiBack` → `GoTo(GameState.MainMenu)`.** This is child content, like
Badges, so it gets no second wide Back button. §6.1 and §6.9 have one only
because their content is adult-facing.

Card **960 x 1480**, the same height on both tabs, so switching tabs never
moves the title, the tabs or the disc. That is under the 1540 cabinets, and the
half-height of 740 clears the floor device by 170.

| Child | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `MarketPanel` | stretch | — | offsets 0 | — | `white`, (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, **starts inactive** |
| `Card` | centre | (0.5,0.5) | (0, 0) | **(960, 1480)** | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0.5,0.5) | (0, -74) | (620, 80) | TMP **56**, Center, Ink, **"Market"** |
| `CloseButton` | (1,1) | (0.5,0.5) | (-72, -72) | (120, 120) | `btn_close`, Simple, `preserveAspect` |
| `WalletChip` | (0.5,1) | (0.5,0.5) | (0, -168) | (400, 64) | empty `RectTransform`, no image — see *Wallet chip* |
| `SellTab` | (0.5,1) | (0.5,0.5) | **(-224, -290)** | **(432, 132)** | see *Tabs* |
| `BuyTab` | (0.5,1) | (0.5,0.5) | **(224, -290)** | **(432, 132)** | see *Tabs* |
| `SellList` / `BuyList` | (0.5,1) | (0.5,1) | (0, -380) | **(860, 896)** | `MakeGrid`: cell **(860, 212)**, spacing (0, 16), 1 column. One is active at a time |
| `SellAllButton` | (0.5,1) | (0.5,0.5) | (0, -1374) | (560, 132) | `button_orange`, Sliced; glyph `reward_coin` 64 at x 66; label offsetMin (108, 14) / offsetMax (-32, -14), TMP **40**, Center, Ink. Sell tab, basket not empty |
| `EmptyNote` | (0.5,1) | (0.5,0.5) | (0, -1374) | (880, 112) | TMP **40**, Center, Ink, `"Your basket is empty.\nPick ripe food in your garden."` Sell tab, basket empty |
| `BuyNote` | (0.5,1) | (0.5,0.5) | (0, -1256) | (880, 112) | TMP **40**, Center, **Ink 0.80**, `"Tools make your work faster.\nPlants still grow at their own speed."` Buy tab only |
| `MarketFx` | stretch of `Card` | — | offsets 0 | — | nested `Canvas` + a second `FeedbackLayer`, **last child of `Card`** — see *Motion* |
| `ConfirmDialog` | stretch | — | offsets 0 | — | **not a child of this panel** — a canvas-level sibling shared with Settings; see *The second confirmation* |

Build order: `BuildMarketPanel` after the last existing panel (`SettingsPanel`
once it lands), then **`BuildConfirmDialog`**, then `BuildToast` last.

```
   0 …  34   card margin
  34 … 114   Title                 80
 136 … 200   WalletChip            64
 200 … 224   gap                   24   (a title and the thing it titles)
 224 … 356   Tabs                 132
 356 … 380   gap                   24
 380 …1276   List                 896   4 x 212 + 3 x 16
1276 …1308   gap                   32
1308 …1440   Footer               132   Sell all  /  empty note
1440 …1480   card margin           40
```

On the Buy tab the list holds three rows (380 … 1048), and `BuyNote` is centred
in the band the Sell tab's fourth row and footer use (1064 … 1440, centre 1256).
Rendered at `shop tab=buy 0.703`, the note sits between the rows and the card's
bottom edge, with about 150 units of cream above it and 130 below. That is
roughly 100 real pixels each, not the "two thirds of the card empty" §6.8 had
to fix.

### Wallet chip

The HUD's coin counter is behind the backdrop, so the card carries its own. It
has two children and is laid out at runtime so the pair centres:

| Element | Spec |
|---|---|
| `Coin` | `reward_coin`, 64 x 64, anchor/pivot (0.5,0.5), Simple, `preserveAspect`, raycast off. `x = -g/2 + 32` |
| `Amount` | TMP **48**, **Left**, Ink, anchor (0.5,0.5), **pivot (0, 0.5)**, sizeDelta (320, 64), `x = -g/2 + 72` |
| `Gain` | TMP **48**, Left, Ink, pivot (0, 0.5), sizeDelta (240, 64), `x = g/2 + 16`, **starts inactive** |

`g = 72 + Amount.preferredWidth`, recomputed whenever the number changes.
Numbers use `ToString("N0", CultureInfo.InvariantCulture)`, which gives
"1,240". Every number on the panel, prices and counts included, uses that one
format.

**Longest:** "99,999" (the cap) is 6 characters, about 162 units, so g is 234 in
a 400 rect. `Gain` at "+99,999" ends at 117 + 16 + 189 = 322 from the chip
centre, inside the card's 480 half-width.

### Tabs

Two 432 x 132, 16 apart. **Sell is on the left and Buy on the right**, because
reading order follows the loop: selling pays for buying.

| Element | Spec |
|---|---|
| background | selected **`button_green`**, unselected **`button_cream`**, Sliced, PPUM 1 (132 ≥ the 128 of borders) |
| `Glyph` | anchor (0,0.5), pos (72, 0), 84 x 84, Simple, `preserveAspect`, raycast off. **Sell `reward_coin`, Buy `tool_watering_can`** |
| `Label` | stretch, offsetMin (132, 14), offsetMax (-72, -14), TMP **48**, Center, Ink. **"Sell"** / **"Buy"** |
| `Tick` | `mark_correct`, anchor (1,0.5), pos (-44, 0), 64 x 64, raycast off, **active on the selected tab only** |

Selected is **fill + tick + the list below it**, three channels, which is the
seed packet's own idiom (§4). **A glyph is a thing you get:** coins for
selling, a tool for buying. `tomato_3_ripe` was tried first on Sell and was mush
at 84, which is §6.2's rule that plant sprites fail below 144.

**Which tab opens**, recomputed on every open and never saved:

1. The basket holds at least one item → **Sell**. A child arriving with a tomato
   lands where the tomato goes.
2. Otherwise, coins ≥ the cheapest unowned price (10 while the glove is unowned)
   → **Buy**. There is something they can do there.
3. Otherwise → **Sell**. A fresh profile, with no items and no coins, lands on
   the one screen whose sentence is an action, "Pick ripe food in your
   garden.", above the full price list. Opening on Buy would have shown
   three rows of "You need N more." and no next step (§2's second thing a child
   must always know). If every tool is owned, rule 2 has no price, so step 3
   applies.

A tap on the unselected tab plays `SoundId.UiTap` and swaps the backgrounds,
ticks, lists and footers, with no tween (§11: panels do not animate). A tap on
the selected tab plays `UiTap` and nothing else.

### A row — both tabs, one shape

**860 x 212**, `button_cream` Sliced at **`pixelsPerUnitMultiplier = 2`**,
colour white. Nothing clamps at 212, so this is not §6.9's fix. The reason is
the face outline: at PPUM 1 it sits 30 units above the bottom edge, at y 182,
straight through the pips (142 … 194) and the last line's descenders. At PPUM 2
it drops to y 197. **The whole row is the `Button`**, and
every child has `raycastTarget` **off**. The row is 403 x 99 dp on the floor
tablet, the largest target on any panel, and there is nothing inside it to
miss.

| Child | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `Icon` | (0,0.5) | (0.5,0.5) | (96, 0) | **(160, 160)** | Simple, `preserveAspect` |
| `Pip_0`, `Pip_1` | (0,0.5) | (0.5,0.5) | slot *k*: (**158 − (slots − 1 − k) x 56**, **-62**) | **(52, 52)** | `tier_pip_on` / `tier_pip_off` (LGH-12). **Buy rows only** |
| `Title` | (0,1) | (0.5,0.5) | (404, -58) | (416, 48) | TMP **40**, Left, Ink |
| `Line2` | (0,1) | (0.5,0.5) | (404, -106) | (416, 48) | TMP **40**, Left, Ink |
| `Status` | (0,1) | (0.5,0.5) | (404, -154) | (416, 48) | TMP **40**, Left, **Ink 0.80** |
| `BonusGlyph` | (0,1) | (0.5,0.5) | (492, -106) | (48, 48) | `tool_basket`. **Sell rows for okra, tomato, eggplant, while `basket_t2` is owned** |
| `BonusLabel` | (0,1) | (0, 0.5) | (524, -106) | (88, 48) | TMP 40, Left, Ink, **"+5"** — same condition |
| `Pill` | (1,0.5) | (0.5,0.5) | (-124, 0) | **(200, 140)** | `button_orange` (can act) / `button_cream` (cannot), Sliced, PPUM 1 |
| ` └ Coin` | (0,0.5) | (0.5,0.5) | (48, 0) | (64, 64) | `reward_coin` |
| ` └ Label` | stretch | — | offsetMin (84, 14), offsetMax (-12, -14) | — | TMP **48**, Center, Ink |
| `OwnedTick` | (1,0.5) | (0.5,0.5) | (-124, 0) | (96, 96) | `mark_correct`, replaces `Pill` at max tier |

Row-local geometry, from the top-left:

```
icon        x  16…176   y  26…186
pips        x  76…184   y 142…194   (can: two; glove, basket: the right one)
text well   x 196…612   lines centred at y 58 / 106 / 154
bonus tag   x 468…612   y  82…130
pill        x 636…836   y  36…176
face outline (ppuM 2)   y ≈ 197     clears the pips by 3 and the last line by 19
```

**Why 212 and 160, which are not on §1's ladder.** There are two constraints,
and both were found by rendering:

1. **A plant sprite dies below 144** (§6.2, §6.3). At 120 the okra was a green
   smudge. At 160 all four crops read at 0.703.
2. **Pips are icon / 3** (TOOLS §6.1). A 120-tall list row allows an 88 icon,
   which gives 29-unit pips (20 real pixels), under TOOLS' verified floor of 28 px.
   The 160 icon gives **52-unit pips, 37 px on the floor tablet**. They are
   comfortably legible and still clearly subordinate to the tool.

Three lines at Reading 40 plus two 26-unit margins make 212. **§1's size ladder
gains three roles, each earned rather than liked:** *Market row* 860 x 212,
*Price pill* 200 x 140 (a status plate, not a target), and *Tab* 432 x 132.

**Every line is Reading 40**, including the status line, because the price, the
count and the shortfall are what a child reads in order to act (§1). Status
drops to Ink 0.80 (6.40:1) so the three lines read as name → fact → where you
stand, with no sixth type step.

### Buy tab — one row per tool, offering its next tier

Fixed order **Glove, Watering can, Basket**, which is ECONOMY S1-S3's order and
never reshuffles. Each row shows the **next tier the child does not own**, read
through `OwnedTools.Owns` (LGH-5 branch; [LEVELS.md](LEVELS.md) §10 settles
storing owned ids rather than tiers). **The can row checks `watering_can_t3`
first:** owns T3 → max; else owns T2 → offer T3; else offer T2. So a hand-edited
save holding T3 without T2 shows max, which matches LEVELS' "T3 implies T2".

| Row | Offers | Icon | Title | Line2 | Price | Pips (slots / filled) |
|---|---|---|---|---|---|---|
| Glove | `glove_t2` | `tool_glove` | **"Glove"** | **"Pulls 2 weeds."** | 10 | 1 / 0 |
| Glove, owned | — (max) | | "Glove" | "Pulls 2 weeds." | — tick | 1 / 1 |
| Watering can | `watering_can_t2` | `tool_watering_can` | **"Watering can"** | **"Waters 2 plants."** | 30 | 2 / 0 |
| Watering can, T2 owned | `watering_can_t3` | | "Watering can" | **"Waters all plants."** | **100** | 2 / 1 |
| Watering can, T3 owned | — (max) | | "Watering can" | "Waters all plants." | — tick | 2 / 2 |
| Basket | `basket_t2` | `tool_basket` | **"Basket"** | **"+5 for slow crops."** | 60 | 1 / 0 |
| Basket, owned | — (max) | | "Basket" | "+5 for slow crops." | — tick | 1 / 1 |

Status line and pill, by what the child holds:

| Condition | `Status` | Pill | Tap |
|---|---|---|---|
| coins ≥ price | **"You have enough."** | `button_orange`, coin + price | opens the confirmation, `SoundId.UiPanel` |
| coins < price | **"You need {price − coins} more."** | **`button_cream`**, coin + price | **no dialog**: row scale 1.0 → 1.06 → 1.0 over **200 ms** ease-out + `SoundId.UiTap` (§6.9's inert row) |
| max tier owned | **"It is yours!"** | hidden; `OwnedTick` shown | same bounce + `UiTap` |

**The basket's line was three crop icons first, and they failed.** "+5 coins
for" followed by okra, tomato and eggplant at 48 units was unreadable at 0.703.
The row now says **"+5 for slow crops."**, the confirmation names the three
crops, and on the Sell tab the "+5" tag appears **only on those three rows**.
The exception is taught where it applies, which is TOOLS §5's contract that the
bonus is "seen as its own +5, next to the basket, never folded into the price".

**`RequiresMissing` cannot be drawn.** T3 is only ever offered on a row whose
T2 is owned (rendered at `shop tab=buy state=t2`). The empty second pip is what
tells a child there is more, without a price or a nudge (TOOLS §3.1).

### Sell tab — four rows, always

Fixed order **Pechay, Okra, Tomato, Eggplant**, cheapest first. That is not the
seed picker's order, on purpose: reading down the list *is* ECONOMY §4's rule,
"slower is worth more", and it needs no sentence. Names and ripe sprites come
from the crop catalogue (`PlantDefinition` display name and stage-3 sprite), so
they can never drift from the seed picker's.

| Crop | Line2 | Line2 with `basket_t2` owned |
|---|---|---|
| Pechay | **"1 coin each"** | "1 coin each" (no tag — E10 pays 0 on pechay) |
| Okra | **"15 coins each"** | "15 coins each" + `tool_basket` **"+5"** |
| Tomato | **"20 coins each"** | "20 coins each" + tag |
| Eggplant | **"30 coins each"** | "30 coins each" + tag |

| Count | `Status` | Pill | Tap anywhere on the row |
|---|---|---|---|
| ≥ 1 | **"You have {n}."** | `button_orange`, coin + **"Sell"** | **sells all of that crop**, no confirmation |
| 0 | **"You have none yet."** | `button_cream`, coin + "Sell" | bounce 200 ms + `UiTap`, nothing else |

**A row sells the whole stack, not one.** "Sell" beside "You have 12." reads as
*sell these*, and a child who wanted one pechay sold gets twelve coins instead,
which loses nothing because an item has no other use (ECONOMY §7.3). Selling one
at a time was the other reading, and for a pechay grower it means a 24-tap chore
added to the loop. **No confirmation** on either sell, because nothing is lost.

Counts are drawn whole, "You have 1,234.", with no "99+". ECONOMY §6 left this
to LGH-2. The status well holds 21 characters, which is seven digits.

`SellAllButton` reads **"Sell all for {total}"**, where total = Σ count x (price
\+ bonus). It sells every non-empty row in list order, and there is no bulk bonus
(ECONOMY §7.3). It shows whenever the basket is not empty, **including when only
one row has anything**, where it does exactly what that row does. That
duplicate is accepted: gating it on two rows would add a third footer state
(button, note, nothing) to save a harmless second route.

### What each tap does — mapped to LGH-5's outcomes

LGH-5's `Shop.Buy` / `Shop.Sell` (branch `feature-lgh-5-core-economy`,
`Scripts/Core/Shop.cs`, not yet merged) never
throw and change nothing on refusal. The UI checks affordability, ownership and
count **before** calling, so every refusal below except the first of each table
is a defensive branch that normal play cannot reach. It is still specified,
because "unreachable" is a claim about today's code.

| `BuyOutcome` (after "Buy for N") | Shown | Sound |
|---|---|---|
| **`Bought`** | dialog closes; wallet −price, `Gain` shows **"-{price}"**; one coin flies **wallet → the row's pill**; the row re-renders (next tier, or tick at max); the newly filled pip pops 1.0 → 1.25 → 1.0 over 220 ms | **`SoundId.UiConfirm`** |
| `CannotAfford` | dialog closes; all rows re-render (the status now shows the shortfall) | `UiTap` |
| `AlreadyOwned` | dialog closes; rows re-render (tick) | `UiTap` |
| `RequiresMissing` | dialog closes; rows re-render | `UiTap` |
| `NotSold` | dialog closes; rows re-render; `Debug.LogWarning` with the id | `UiTap` |
| "Keep my coins" | dialog closes, nothing else | `SoundId.UiBack` |

| `SellOutcome` | Shown | Sound |
|---|---|---|
| **`Sold`** | count → "You have none yet.", pill → cream; wallet += `CoinsPaid`, `Gain` shows **"+{CoinsPaid}"**; one coin flies **pill → wallet**; with the bonus, a **second coin from `BonusGlyph`** in the same frame (TOOLS §5) | **`SoundId.Harvest`** |
| `NotHeld` | row re-renders from the inventory; no coin | `UiTap` |
| `NotBought` | row re-renders; `Debug.LogWarning` | `UiTap` |

`SellAll` calls `Shop.Sell(..., count)` once per non-empty row and sums
`CoinsPaid`. It plays **one** `Harvest`, flies one coin per row sold plus one per
bonus (at most 7), and shows one `Gain` with the sum.

**`CoinsPaid` is shown, not `count x price`.** The two differ only at the
99,999 cap, where `Wallet.Earn` clamps. The count still empties, a coin still
flies, and `Gain` shows the smaller real number. That case is unreachable in
practice (ECONOMY §6) and honest if it is ever reached.

**Sounds: no new chime.** `UiConfirm` is the "yes, and done" the menu's Play
already uses. `Harvest` is the sound a child already associates with coins
arriving, and under ECONOMY §2 the coins now arrive here rather than at the plot.
LGH-9's AC asked for this call. **LGH-12 needs no audio.**

### The second confirmation — the mandatory reconciliation with §6.9

§6.9 calls its reset dialog "the only confirmation in the game". **Purchases
add a second one, and it reuses §6.9's dialog exactly** — same component, same
rects, same backdrop, same order rule. It is not a second design.

| Child | anchor | anchoredPosition | sizeDelta | Spec (identical to §6.9 except the strings and two sprites) |
|---|---|---|---|---|
| `ConfirmDialog` | stretch, **canvas child** | offsets 0 | — | `white`, (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, **inert**, starts inactive |
| `Card` | centre | (0, 0) | (860, 680) | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -80) | (780, 80) | TMP 56, Center, Ink |
| `Body` | (0.5,1) | (0, -224) | (780, 144) | TMP 40, Center, wrap, Ink, three lines (§6.9's corrected value; -248 was the old typo) |
| `SafeButton` | (0.5,1) | (0, -406) | (560, 140) | `button_green`; glyph `btn_back` 84 at x 86; TMP **48**, **"Keep my coins"** |
| `ActButton` | (0.5,1) | (0, -574) | (560, 132) | `button_orange`; glyph **the tool's sprite** 84 at x 86; TMP **40**, **"Buy for {price}"** |

| Offer | Title | Body line 1 | Body line 2 | Body line 3 | Act glyph |
|---|---|---|---|---|---|
| `glove_t2` | **"Buy the glove?"** | "It pulls 2 weeds at once." | "It costs 10 coins." | "You will have {coins − 10} left." | `tool_glove` |
| `watering_can_t2` | **"Buy the watering can?"** | "It waters 2 plants at once." | "It costs 30 coins." | "You will have {…} left." | `tool_watering_can` |
| `watering_can_t3` | "Buy the watering can?" | "It waters all your plants." | "It costs 100 coins." | "You will have {…} left." | `tool_watering_can` |
| `basket_t2` | **"Buy the basket?"** | "+5 for okra, tomato, eggplant." | "It costs 60 coins." | "You will have {…} left." | `tool_basket` |

**Longest:** title "Buy the watering can?" is 21 characters, about 565 of 780.
Body "+5 for okra, tomato, eggplant." is 30 characters, about 576 of 780. "You will
have 99,899 left." is 26. All are measured at 0.48 em and all fit on one line.
Line 3 teaches the subtraction the purchase is, and makes the cost concrete
without a word of pressure.

**Why the same order, and the honest reason for it.** §6.9 put the safe answer
first because its other answer is destructive. A purchase is not destructive,
so that reason does not carry over and this section does not borrow it. The
reasons that do hold:

1. **Coins leaving is the one irreversible act in the economy.** There are no
   refunds (ECONOMY §7.4). So the button that changes something is second and a
   type step smaller, exactly as in the other dialog where something changes.
2. **A child learns one dialog shape once.** In both dialogs the top green
   button with the back arrow means *leave everything as it is*. If a second
   dialog put "yes" in that slot, the same position would mean opposite things
   on two screens.
3. **Orange already means "you can act" on this card**, because it is the
   affordable pill's colour and `C.action`, so the act button matches what the
   child just tapped.
4. **The easy answer is "no".** On a purchase surface for 6-year-olds that is
   the opposite of a dark pattern, and the child-safety block is the floor.

What it costs is a child who taps the big green button by reflex and buys
nothing. They tap the row again and the same dialog answers the same way,
which is no dead end and no loss. **Watch for it:** in the playtest, count
"Keep my coins" taps that are followed within 3 s by a tap on the same row. If
that happens to 2 of 5 children or more, swap to variant B.

| Variant | Order | For | Against |
|---|---|---|---|
| **A. Same order as §6.9** (chosen) | Keep (green, 140, 48) → Buy (orange, 132, 40) | one component, one learned shape, "no" is easy | a reflex tap cancels |
| B. Act first | Buy (green, 140, 48) → Keep (cream, 132, 40) | fastest yes | the top slot means opposite things in the two dialogs; needs a per-dialog order flag |

**Build it once, and build it where both panels can reach it.** A GameObject
has one parent, so a dialog shared by Settings and Market cannot be a child of
either. **`ConfirmDialog` is a full-screen stretch child of the canvas, with its
own backdrop, built after `SettingsPanel` and `MarketPanel` and before
`AchievementToast`** (§2: build order is load-bearing, and the toast stays last).
Its view is `ConfirmDialog.Show(title, line1, line2, line3, safeLabel,
actLabel, actGlyph, onAct)` and `Hide()`. `SettingsScreen` and `MarketScreen`
each hold a serialized reference and call `Show`. The dialog is not a
`GameState`; it is an overlay over whichever panel called it, exactly as §6.9's
was. If §6.9's dialog is already in the build as a child of `SettingsPanel`,
LGH-9 moves it out to this slot, `[S]`. That is the cheapest way to make "reuse
the same dialog pattern" true in the code as well as on the page.

**The backdrop is inert**, for §6.9's reason, and both buttons exit, so there is
no dead end.

### Motion

| What | Duration | Curve | Job |
|---|---|---|---|
| Coin, pill → wallet (sale) / wallet → pill (purchase) | **750 ms** | `FeedbackLayer`'s own ease-out + 120-unit arc, end scale 0.45 | shows where the coins went — cause and effect |
| `Gain` "+N" / "-N" | pop 0.8 → 1.0 over **150 ms** ease-out, hold **600 ms**, fade **200 ms** | — | the number of the thing that just happened |
| `Amount` changes | set **in the tap frame**; scale 1.0 → 1.15 → 1.0 over **220 ms** half-sine (§11's success pop) | — | inside 100 ms, whatever the coin is doing |
| Inert row bounce | 1.0 → 1.06 → 1.0 over **200 ms** ease-out | — | "I heard you, and there is nothing to do" |
| Newly filled pip | 1.0 → 1.25 → 1.0 over **220 ms** half-sine | — | the tier that was just bought |
| Tab switch | **none** | — | panels do not animate (§11) |

**Why a second `FeedbackLayer` and not the garden's.** `PlotFx` is built before
every panel (§2's build order), so its coin would fly *under* this card.
`MarketFx` is the same class, pooled, allocating nothing, on its own nested
`Canvas`, as the **last child of `Card`**. It has `coinTarget` = `WalletChip/Coin`,
`poolSize` **8** (the sell-all ceiling of 7 plus one), and the rest at their
defaults. It needs **one new public method**, `PlayCoin(Vector2 from, Vector2
to)`, which is `PlayHarvest`'s coin half with explicit ends (four lines).
`GardenScreen.Update` ticks it beside `feedbackLayer`, null-checked, so no view
gets its own `Update`. A fresh tween would have been new code for a motion the
child has already learned on the harvest.

### States

**Lead with this: the Sell tab has no empty screen.** An empty basket is the
same four rows at zero, every price still visible, and one sentence where
"Sell all" would be. Nothing on it is a dead end, and it teaches the whole price
list before the child owns a thing.

| State | What is on screen |
|---|---|
| **Fresh profile** | Opens on **Sell** (no items, no coins): four rows at "You have none yet.", every price visible, `EmptyNote` saying what to do. Tapping **Buy** shows wallet "0", three cream pills, "You need 10 more." / "30 more." / "60 more.", all pips empty, `BuyNote`. Rendered: `tab=sell state=empty` and `tab=buy state=poor` |
| **Happy path, sell** | Opens on **Sell**. Rows with counts are orange; tap → `Harvest`, coin to the chip, "+60", count to "none yet". Rendered: `tab=sell` |
| **Empty inventory (sell tab empty)** | Four rows, "You have none yet.", cream pills, `EmptyNote` in the footer, no `SellAllButton`. Rendered: `tab=sell state=empty` |
| **Can't afford** | Cream pill with the price still on it, and "You need {n} more." in words and a number. Tap → bounce + `UiTap`, no dialog. Rendered: `tab=buy` (basket row) |
| **Happy path, buy** | Orange pill → the confirmation → "Buy for 30" → `UiConfirm`, coin to the row, "-30", pip fills. Rendered: `tab=buy step=confirm` |
| **Already owned** | `OwnedTick` in place of the pill, all pips filled, "It is yours!". Tap → bounce + `UiTap`. Rendered: `tab=buy state=owned` |
| **Next tier on offer** | Can row: "Waters all plants.", 100, one pip of two filled. Rendered: `tab=buy state=t2` |
| **Just spent to 0** | Wallet "0"; every unowned row goes cream with its shortfall. The bought row shows its next tier or the tick |
| **Basket T2 owned** | "+5" and `tool_basket` beside okra, tomato and eggplant only; "Sell all for" includes the bonus. Rendered: `tab=sell state=bonus` |
| **Everything owned** | Three ticks. Buy is still reachable and still true; coins now only grow (ECONOMY §1.2) |
| **Wallet at cap (99,999)** | Sales still go through; the count empties, a coin flies, `Gain` shows the clamped `CoinsPaid` (possibly "+0"). Chip reads "99,999". Unreachable in practice |
| **Migrated v3 profile** | Whatever coins it kept (ECONOMY §8), an empty basket, all T1. Nothing special is drawn |
| **Confirmation open** | Card behind an inert backdrop; the disc and tabs cannot be reached |
| **Sell right after a harvest, same session** | **Unreachable until route (b) exists** — see *The loop has a gap*. After LGH-9: Back → menu → Market, or the next cold start |
| **Longest strings** | Row line: 18 characters ("Waters all plants.", "You need 100 more.", "You have none yet.", "+5 for slow crops."), ~346 of 416. Footer "Sell all for 12,345", 19 characters, ~365 of 420. Chip "99,999". Confirmation, above |
| **Offline** | Identical. Nothing is fetched |
| **Close, twice** | `GoTo` ignores the current state |
| **Resume from background while open** | The panel stays; `Open()` is not re-run, and nothing it shows can change while the app is away (no clock in the economy, ECONOMY §7.6) |
| **No `MarketScreen` wired** | `MarketButton` is not built (the builder only adds it with the panel); the menu keeps §6.3's row |

**If a level ever gates a tier** (LGH-4 O1 flips — not recommended there): the
row keeps its price and gets a cream pill, `Status` reads **"At level {n}."**, and
a tap bounces. It needs no new rect. That is the whole contingency.

**ECONOMY §14 Q4, answered: no sell price on the seed packets.** The packet name
well is 164 units at Label 32 (§4) and a number would push the name out. The
Market's cheapest-first list teaches the same rule one screen away. Revisit only
if the playtest shows children abandoning long crops (ECONOMY §4.2's dial).

### Child-safety block, line by line (issue #2)

| Rule | How this panel meets it | Where |
|---|---|---|
| Every coin is earned in play | The panel's only coin source is selling harvest the child grew. There is no gift, bonus, daily reward or "free coins" row | Sell tab |
| No real money anywhere, no way to add any, nothing priced in it | No currency symbol (no ₱, no $), no "get more coins", no link, no store, no network call. Prices say "coins". The menu glyph is a basket, never a coin | whole panel, `MarketButton` |
| Banned: timers-to-skip | Nothing on the panel mentions time or growth; no item touches growth (the tool law, TOOLS §4). `BuyNote` says so to the child | Buy tab |
| Banned: random or loot purchases | Each row names exactly one effect and the confirmation restates it; no boxes, no chance, no hidden contents | Buy rows, dialog |
| Banned: scarcity and urgency | No stock counts, no "only N left", no countdown, no sale tags, no "new" badge; prices are fixed constants; items never spoil, so there is no "sell now" | whole panel |
| Banned: confirmation-shaming | Decline is "Keep my coins", neutral, first, and the easy one; no "Are you sure you want to miss out?" | dialog |
| Banned: nagging | No dot, glow or count on `MarketButton` ever; nothing outside this panel prompts a purchase; can't-afford shows a number and no "earn more!" call to action | menu, Buy rows |
| Prices visible before any tap | Every buy price and every sell price is on screen the moment the tab opens. T3's 100 appears when it is on offer (after T2); the empty pip says there is more without advertising it | both tabs |
| One plain confirmation per purchase | Exactly one dialog, three plain lines, two buttons; no second step. Selling takes none, because nothing is lost (ECONOMY §7.3) | dialog |
| Levels never gate claimed content | No level appears on this panel; seeds are not sold (D16) | — |
| Everything per profile (D9) | Wallet, basket and owned tools are read from the active profile on every `Open()` | `MarketScreen.Open` |

### Accessibility

Contrast, computed with the WCAG 2.1 formula from `palette.mjs`, Ink `#3A3226`:

| Pair | Ratio | Where | Verdict |
|---|---|---|---|
| Ink on `panel_cream` | **11.72 : 1** | title, wallet, notes, dialog body | AAA |
| Ink on `button_cream` (row, cream pill, tab) | **11.72 : 1** | row title and line 2, unaffordable price | AAA |
| Ink 0.80 on cream | **6.40 : 1** | `Status`, `BuyNote` | AA |
| Ink on `button_orange` (`C.action`) | **5.93 : 1** | price, "Sell", "Sell all", "Market", "Buy for N" | AA |
| Ink on `button_green` (`C.correct`) | **5.09 : 1** | selected tab, "Keep my coins" | AA |
| INK outline on cream | **11.72 : 1** | pill, tick, pip and icon edges | UI 3:1, passes |

**Colour is never the only channel:**

| State pair | Colour | Second channel | Third |
|---|---|---|---|
| Can buy / can't | orange → cream (**1.98 : 1**) | "You have enough." / "You need 7 more." | the dialog opens / the row bounces |
| Owned / not | pill → green tick | all pips filled | "It is yours!" |
| Tier bought / not | gold → cream star | outlined star present / absent (TOOLS §6.2) | pip count |
| Has crop / none | orange → cream pill | "You have 3." / "You have none yet." | coin flies / bounce |
| Tab on / off | green → cream (2.30 : 1) | tick | the list below |
| Keep / Buy | green → orange (**1.17 : 1**) | 140 → 132 tall, Heading 48 → Reading 40 | order, glyph, words |
| Long crop / pechay | — | "+5" tag present / absent | — |

**Greyscale, looked at** (`shop tab=sell|buy|step=confirm 0.703 grey`): the
affordable pill is visibly darker than the cream one (luminance 0.44 against
0.93). The selected tab is darker and ticked. The two dialog buttons collapse to
nearly one grey, as §6.9's do, and are separated by size, type step, glyph and
words. **In greyscale the tomato and eggplant plants look alike; the row title
names them.** Under deuteranopia the only converging hue pair is §8's
green/orange, and every use of it above carries two other channels.

**Touch targets and type**, on §7's factors (7-inch tablet x 0.469, phone x 0.447):

| Element | ref | 7" tablet | Phone | Verdict |
|---|---|---|---|---|
| Market row (the button) | 860 x 212 | **403 x 99 dp** | 384 x 95 dp | above 64; the largest target on any panel |
| Tab | 432 x 132 | 203 x **62 dp** | 193 x 59 dp | above 48; the same class as Badges |
| `SellAllButton` | 560 x 132 | 263 x 62 | 250 x 59 | above 48 |
| Close disc | 120 | 56 dp | 54 dp | above 48; matches every panel |
| `SafeButton` / `ActButton` | 560 x 140 / 132 | 263 x 66 / 62 | 250 x 63 / 59 | as §6.9 |
| `MarketButton` (menu) | 272 x 132 | 128 x 62 | 122 x 59 | above 48; matches Settings |
| `MakersButton` (menu) | 560 x 132 | 263 x 62 | 250 x 59 | unchanged class |
| Pill, pip, tick, chip | — | — | — | **not targets**, raycast off |
| Title | 56 | 26 sp | 25 sp | Display |
| Tab label, price, wallet, "Keep my coins" | 48 | 22 sp | 21 sp | Heading |
| Every row line, notes, dialog body, footer | 40 | **19 sp** | **18 sp** | at the Reading floor; nothing on this panel is under 40 |

**Audio is never load-bearing:** every sound above duplicates a visible change,
and the panel is fully operable muted.

### An amendment to §3 — the HUD coin counter, which ECONOMY §6 hands to LGH-2

A child who keeps selling passes 999 coins around week eight (ECONOMY §6), and
the coins rect holds three digits. §3's fix is "widen the coins rect to 116 and
drop the chip gap from 16 to 8 — the 392 stays 392". **The arithmetic gives
408, not 392:**

```
             margin  24
coins number     24 …140   (116)       anchoredPosition.x = −82
                  8
coin icon       148 …212   (64)        anchoredPosition.x = −180
      chip gap   8
points number   220 …336   (116)       anchoredPosition.x = −278
                  8
star icon       344 …408   (64)        anchoredPosition.x = −376
```

| Device | Clearance to the mute disc, 392 (today) | 408 (after) |
|---|---|---|
| Reference | 160 | **144** |
| Tall phone | 46 | **30** |
| Budget tablet | 218 | **202** |

(§3's table prints the budget tablet's mute disc at -177.2 .. -81.2. With the
HUD's left edge at -549.2 and the disc at HUD-local 440, it is **-157.2 ..
-61.2**, and that is what makes its 218 correct. It is a typo in one column, and
the clearance was right.)

**30 units on the tall phone is still clear**, but it is the tightest horizontal
gap in the build. Build it in LGH-9. Four digits hold 9,999 coins, which is 68
weeks of the diligent child. If a beta runs on phones and 30 looks cramped, the
other route is points 116 → 108 (exactly four digits at 27), which gives 400 and
38.

### Cost

| Item | Size | Notes |
|---|---|---|
| `GameState.Market`, `MarketScreen.cs` (open, tabs, rows built once then re-rendered in place, the tap table above) | `[M]` ~1.5 days | modelled on `AchievementsScreen`; rows are built once per open and updated in place, so a tap allocates only its strings |
| `BuildMarketPanel` in `SampleGardenBuilder`, after the last panel and before `BuildToast` | `[S]` ~½ day | `MakeImage` / `MakeLabel` / `MakeButton` / `AddButtonGlyph` / `MakeGrid` cover every rect |
| `ConfirmDialog` lifted out of §6.9 (or built once for both) | `[S]` | one component, two callers |
| `MarketFx`: second `FeedbackLayer` + `PlayCoin(from, to)` + one tick line in `GardenScreen` | `[XS]` | no new particle system |
| `Gain` label, wallet pop, row bounce, pip pop | `[XS]` | coroutines on the existing tick, no DOTween dependency |
| Menu row split + Makers re-seat | `[XS]` | three numbers |
| HUD coins widen (§3 amendment) | `[XS]` | four numbers |
| Route (b) Android Back on `Garden` → menu | `[XS]` | **decided (b) only**, build in LGH-9. Route (a) declined |
| Tier pips `tier_pip_on` / `tier_pip_off` | LGH-12's `[S]` | **at 52 units here, not TOOLS §6.1's assumed 40** |
| **New art from this spec** | **none** | the pips are LGH-12's; everything else is in the pack |
| **New colours** | **none** | |
| **New sounds** | **none** | `UiPanel`, `UiTap`, `UiBack`, `UiConfirm`, `Harvest` |
| **`LGH.Core` changes** | **none beyond LGH-5** | `Shop.Buy`, `Shop.Sell(count)`, `OwnedTools.Owns`, `Inventory` already cover every tap; no EditMode test from this spec |
| **Runtime, floor device** | — | ~65 graphics while open, zero when closed. Without an atlas that is about 20 draw calls — the four ripe sprites live in *Plants*, the tools in *Tools* — so §12's one-atlas item now pays twice; put Plants' stage-3 sprites and Tools in it. `MarketFx` ticks only while a coin is in the air |

### The argument for the panel — ISO/IEC 25010

- **Appropriateness recognisability.** Every row says what it gives and what it
  costs before any tap, in a picture and a sentence. The Sell list runs cheapest
  to dearest, so "slow crops are worth more" can be read off the list without
  being told.
- **Learnability.** One panel, one row shape on both tabs, and the one dialog
  shape the game already has. The coin flies the way the harvest coin always
  did, so a child has seen this motion before.
- **Operability.** Every row is a 403 x 99 dp target with nothing inside it to
  miss. Buying is two taps, selling one. The panel is reachable in one tap from
  launch, and from the garden with Android Back (route (b)).
- **User-error protection.** A confirmation appears exactly where coins leave
  and nowhere else. The safe answer is first and larger. A can't-afford or
  already-owned tap cannot open anything. The balance can never go negative
  (LGH-5). Selling takes no confirmation because nothing is lost.
- **User interface aesthetics.** No new colour, sprite, sound or type step. The
  size ladder gains three roles, each derived from a render.
- **Accessibility.** Contrast is computed for every pair. Every state pair has
  two non-colour channels, checked in greyscale. Every string is at Reading 40
  or above. Audio is never the only channel.
- **Functional appropriateness.** `BuyNote` puts the tool law in front of the
  child — *plants still grow at their own speed* — on the one screen where a
  child might think a tool buys growth.
- **Performance efficiency.** A static panel, pooled coins, rows re-rendered in
  place, and one atlas item named.

**How to measure it** (post-defence under D14, first economy playtest):

- Task completion, observed: *"Sell your tomato, then buy the glove."* Target 4
  of 5 unaided, and the time to do it.
- **Market discovery:** from a fresh profile with a ripe tomato, does the child
  find Market without being told? This measures route (b), Back, as much as the
  button. If children do not find Back, revisit route (a).
- **Reflex cancels:** "Keep my coins" followed by a tap on the same row within
  3 s. Two of five children or more → variant B.
- **Accidental purchases: zero.** A single one is a finding about the dialog.
- Smiley-face item: *"Was it easy to buy a tool?"* Teacher item, mapped to
  appropriateness recognisability: *"The game shows the price and what an item
  does before the child buys it."*

### Requires manuscript revision

**None new.** The panel is inside register rows that already exist:

- **R15** (the manuscript claims no shop, market or upgrades): this is the
  surface R15 describes. If the panel is unbuilt at the defence, it is
  Recommendations-chapter evidence ("designed, costed, deliberately not built")
  under D14. If it is built, add one Ch. I Scope sentence, and if Ch. III lists the
  main menu's items, add "Market". `[S]`.
- **R17** (candidate, ECONOMY §13): this panel is where "harvest earns an item
  that sells for coins" becomes visible, so if Ch. I or III says harvesting pays
  coins, R17 is the row that catches it. Nothing new is created here.

Nothing here touches locked constraints 1-7: Unity + C# + uGUI, touch-first,
offline, no real money, growth untouched (the Buy tab even says so), and the four
real crops by name.

### Handed to other issues

| To | What |
|---|---|
| **LGH-3 / TOOLS.md §6.1, §11 Q3** | The shop icon is **160**, so pips are **52 x 52**, overhang 8, gap 4, last slot centred at icon-local right + 8 − 26. TOOLS' assumed 120 / 40 is replaced |
| **LGH-12** | Build the pips at 128 px export as TOOLS §6 specifies; they are drawn at 52 units (37 px on the floor tablet), so 128 px has headroom. No audio needed |
| **LGH-5** | Nothing changes. The UI pre-checks every refusal with `Wallet`, `OwnedTools.Owns` and `Inventory.CountOf`; the basket total is the sum of four `CountOf` calls, so no Core addition is needed |
| **LGH-1 / ECONOMY.md** | §9.3's no-quiz sporadic variant can slip S2 → S3 for a child who does not find Back (route (b) only was decided). §6's HUD row: 408, not 392. §14 Q4: answered no |
| **LGH-9** | Build route (b): Android Back on `Garden` → `GoTo(GameState.MainMenu)`. Route (a) declined by Jerry, 2026-09-14 |
| **Tala** | Number the route decision (Back only) in the decision register |

---

## 6.11 ProfilePickerPanel — "Who is playing?"

![Eight gardeners, the way a child meets them](art/picker-child-preview.png)
![The 250 ms after a tap](art/picker-child-picked3-preview.png)
![Teacher mode, tablet full](art/picker-teacher-count8-preview.png)
![The gardener card, keyboard-safe](art/picker-edit-preview.png)

> `node preview-ui.mjs picker 0.703` in `tools/art`. States: `count=2`,
> `picked=3`, `corrupt=5`, `from=settings`, `step=teacher count=7` (with the add
> tile), `step=teacher count=8` (full), `step=edit`, `step=remove`. Add `grey`
> to any of them. Each state writes its own `docs/art/picker-*-preview.png`.

**The brief, in one sentence:** a child finds their own picture among up to
eight, taps it once, and is in their garden; a teacher, behind §6.9's gate, adds,
renames and removes gardeners on the same grid. **Not designed here:** the data
contract ([PROFILES.md](PROFILES.md), which this section obeys and cites), the
Settings rows that lead in (§6.9), and anything economy-shaped.

**Assumptions.** D0 is answered and fixed — ages 6-12, Grade 3 reading level
([NEXT_TASKS.md](NEXT_TASKS.md) §3, "Soft gate cleared"). One gap in the contract
is filled below and flagged as such: **what a tablet with zero profiles does**
(PROFILES.md §4 covers one and two-plus, not zero).

### Where it sits in the loop

The picker is not in the core loop; it is the door to it. Its whole job is that
the child who plants is the child whose garden it is, so the loop that
[GROWTH.md](GROWTH.md) measures per child is measured on the right child.

```
  Loading.unity ──► Garden.unity: Boot
                        │
             how many profiles are on disk?
          ┌─────────────┼───────────────────────┐
          0             1                       2..8
          │             │                       │
   create "Gardener"    │                       ▼
   (avatar 1), select   │              ┌─────────────────┐
          └──────┬──────┘              │  ProfilePicker  │ child mode, no close disc
                 │                     └────────┬────────┘
                 │                     tap a tile (250 ms)
                 ▼                              ▼
          SelectProfile(id) ───────────► MainMenu ──Play──► Garden
                                          │    ▲
                                  Settings│    │ pick (a different child)
                                          ▼    │
                                   Settings ───┴─► ProfilePicker  child mode + close disc
                                          │                         close ─► Settings
                                   hold 2000 ms
                                          ▼
                                   ProfilePicker teacher mode ── Done / close ─► Settings
```

**`GameState.ProfilePicker`, appended after `Settings`.** Kai is adding
`Settings` in a parallel worktree right now; **merge that first**, then append
this one after it. Values are appended, never reordered. Teacher mode, the
gardener card and the remove confirmation are **not states** — they are
overlays inside this one panel, exactly as §6.9's confirmation is inside
Settings.

**The picker comes before the menu, not after it.** The menu's chip row reads
the profile (§6, *What a returning child actually gets for the tap*), so a menu
shown before the pick would tell child B what child A's garden needs.

### The zero-profile state: create one and skip — a gap filled, not a new rule

A fresh v3 install has no `profiles/` directory and no v2 save to migrate. The
three possible answers:

| | | |
|---|---|---|
| **A. Create profile #1 — `PlayerName` "Gardener", `AvatarId` `reward_star` — and open it** | exactly what `GameManager.Awake` does today (`GameManager.cs:177` → `ProfileSession.ColdStart` → `FileSaveStore.LoadStartupProfile`, `FileSaveStore.cs:44-52`), and exactly what migration produces. The tablet then has one profile, which PROFILES.md §4 already says to open without asking. The teacher renames it on setup day | **recommended** |
| B. Show an empty picker with a gated "add" tile | a second gate in a second place, which PROFILES.md §7 rules out ("one gate, one keyboard"); and an empty grid on a child's first launch is a dead end | rejected |
| C. Show the picker with only "New gardener" ungated | a child can fill the tablet — the risk PROFILES.md §7 names | rejected |

A is not a new behaviour; it is today's behaviour kept. It means **the
zero-profile state is never on screen** — and teacher mode (below) will not
remove the last gardener, so it cannot be reached again afterwards.

### Why two columns — the tile, decided by the longest name

The contract fixes three numbers and they decide the grid between them: an
avatar is **never below 144 units** (PROFILES.md §6), a name is up to **14
characters, ~269 units at Reading 40** (§5), and there is **no `ScrollRect`**
(§2). Card width is 960, the same as every card, because the tall phone's canvas
is only 966 wide (§2's device table) — so the grid is 880.

| | Tile | Name | Verdict |
|---|---|---|---|
| **A. 2 columns, 432 x 296, 16 apart** | avatar **192** | Reading **40** in a 384 well — 14 characters fit with 115 to spare | **recommended** |
| B. 3 columns, 272 x 272, 32 apart | avatar 160 | 240 well cannot hold 269, so the name drops to Label 32 — which §1 forbids for anything a child reads to act | rejected; it is the only thing wrong with it |
| C. A list of 120 rows | avatar 88 | — | ruled out by the contract before it was drawn |

**The avatar is 192, not the 160 it was first drawn at.** Rendered at 160, the
two sprites with the most padding inside their own 512 box — `tool_seed_packet`
and `tool_glove` — came out visibly the smallest things on the card at true
size. 192 is 135 real pixels on the floor tablet and cost 32 units of tile
height, which the vertical budget below has.

### The card, child mode

`Card.sizeDelta.y` is **340 + grid**, where grid = `rows x 296 + (rows − 1) x
16` and rows = `ceil(profiles / 2)`. Every child is top- or bottom-anchored, so
the card re-sizes with the count and nothing needs a second layout.

| Child | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `ProfilePickerPanel` | stretch | — | offsets 0 | — | `white`, colour (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, **starts inactive** |
| `Card` | centre | (0.5,0.5) | (0, 0) | **(960, 340 + grid)** | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0.5,0.5) | (0, -74) | (620, 80) | TMP **56**, Center, Ink, **"Who is playing?"** |
| `Subtitle` | (0.5,1) | (0.5,0.5) | (0, -160) | (720, 56) | TMP **40**, Center, **Ink**, **"Tap your picture."** |
| `CloseButton` | (1,1) | (0.5,0.5) | (-72, -72) | (120, 120) | `btn_close`, Simple, `preserveAspect`. **Active only when opened from Settings** |
| `ProfileGrid` | (0.5,1) | (0.5,1) | (0, -212) | **(880, grid)** | `GridLayoutGroup`: cell **(432, 296)**, spacing **(16, 16)**, `FixedColumnCount` 2, start corner and child alignment **UpperLeft** |
| `Help` | (0.5,0) | (0.5,0) | (0, 40) | (800, 56) | TMP **40**, Center, Ink **0.80**, **"Not here? Ask your teacher."** |

```
   0 …   34   card margin (§6.1's title inset)
  34 …  114   Title                80
 132 …  188   Subtitle             56   Reading 40: it is an instruction to a child
 188 …  212   gap                  24   a title and the thing it titles
 212 … 1444   ProfileGrid        1232   (4 x 296 + 3 x 16), at eight profiles
1444 … 1476   gap                  32
1476 … 1532   Help                 56
1532 … 1572   card margin          40
```

| Profiles | Rows | Grid | Card |
|---|---|---|---|
| 1-2 (1 only from Settings) | 1 | 296 | 636 |
| 3-4 | 2 | 608 | 948 |
| 5-6 | 3 | 920 | 1260 |
| **7-8** | 4 | 1232 | **1572** |

**The subtitle is Reading 40, not §6.1's Label 32**, because on this card it is
the instruction. On every other card the subtitle is a status.

**No close disc on a cold start.** There is nothing behind the picker to go back
to, and PROFILES.md §4 makes it unskippable at two or more. The only way off it
is a tile, and every tile opens a garden — so it cannot be a dead end.

**`UpperLeft`, not centred, for an odd count.** A lone tile in the last row sits
under the left column. Centred, the fifth child's tile would sit between two
columns on a five-profile tablet and jump left when the sixth is added — and
"mine is the left one at the bottom" is the entire interaction at the bottom of
the age band (PROFILES.md §4).

**"Not here? Ask your teacher."** is PROFILES.md §2's sentence for a full tablet,
put where every child can see it rather than behind the add tile only the
teacher reaches. It covers the ninth child, the child at the wrong tablet, and a
tile marked unreadable, with one line, and it is never a dead end: every other
tile still opens.

### A tile

Built at runtime by `ProfilePickerScreen`, one per profile, in
`CreatedAtUnix`-then-`ProfileId` order (PROFILES.md §4). The whole tile is the
`Button`.

| Element | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| root | — | — | — | (432, 296) | `button_cream`, Sliced, **`pixelsPerUnitMultiplier = 2`** |
| `Avatar` | (0.5,1) | (0.5,1) | (0, -24) | **(192, 192)** | `ArtPack.Load(AvatarId)`, empty → list position (PROFILES.md §6); Simple, `preserveAspect`, raycast off |
| `Name` | (0,0)-(1,0) | (0.5,0) | (0, 24) | (-48, 48) | TMP **40**, Center, Ink, no wrap, overflow **Ellipsis**. Band **224 … 272** from the tile's top |
| `Tick` | (1,1) | (1,1) | (-16, -16) | (64, 64) | `mark_correct`, Simple, raycast off, **starts inactive** |

**ppuM 2 for §6.9's reason, re-measured for this rect.** At ppuM 1,
`button_cream`'s face outline sits 30 up from the tile's bottom — at 266 from
the top, inside the name band, through the descenders of "Angelica" and
"Miguel". At ppuM 2 it sits at 281, 9 clear of the band. Rendered, and clear.

**Longest name:** "Maria Angelica", 14 characters, ~269 units in a 384
well; the clip point is ~20 characters, which the 14 budget never reaches.
Duplicate names are expected ("Maria Angelica" and "Maria Luz" are both in the
preview) and the avatar is what separates the children.

### The tap: one tap, 250 ms, then the menu

| t | What happens |
|---|---|
| **0 ms** (pointer click) | `AudioManager.Play(SoundId.UiConfirm)`. `ProfileGrid`'s `CanvasGroup.interactable = false`, so a second tap on any tile is ignored. The tile's sprite **swaps** to `button_green` (§1: swap, never tint), `Tick` on |
| 0 → 150 ms | tile scale 1.0 → **1.06**, ease-out (DOTween `DOScale`; without DOTween, snap to 1.06). **Not 1.08:** at 1.08 the tile grows 17.3 per side into a 16 gap and over its neighbour, and a `GridLayoutGroup` draws later siblings on top — `SetAsLastSibling()` would move the tile to the last cell. 1.06 is 13 per side, inside the gap |
| **250 ms** | `GameManager.SelectProfile(id)`, then `GoTo(GameState.MainMenu)` |

**`UiConfirm`** is the menu's Play sound and §6.8's lesson-row sound: the child
saying "yes, this one" and being taken in.

**Why 250 ms rather than an immediate cut.** §2's rule is that a child must see
what happened and that it was their doing. An instant `GoTo` swaps the card for
the menu on the same frame the finger lands, and the only evidence that *their*
picture was the one chosen is gone. A quarter-second of their tile turning green
with a tick is the confirmation, and it is inside §11's 150-300 ms band.

**Why not select-then-confirm.** A second "Go" button doubles the taps on every
launch to protect against a mistake that is non-destructive: picking a wrong
tile loses nothing until a plot is tapped, and Switch gardener undoes it
(PROFILES.md §9). No "last gardener" highlight either — PROFILES.md §4 and §8 are
explicit that on a shared tablet remembering is the bug.

### States, child mode

| State | What is on screen |
|---|---|
| **0 profiles** | Never shown — profile #1 is created and opened (above) |
| **1 profile, cold start** | Never shown — opened directly (PROFILES.md §4) |
| **1 profile, from Settings** | One tile, the close disc, the help line. §6.9 opens the picker at any count because from there the teacher is asking to see the list |
| **2-8 profiles** | The grid at the table's card height. Rendered: `count=2`, and the default eight |
| **Odd count** | Last tile left-aligned (above) |
| **Tapped** | 250 ms of green, tick and scale; grid not interactable. Rendered: `picked=3` |
| **Opened from Settings** | Identical, plus the 120 close disc → `GoTo(Settings)`, `SoundId.UiBack` |
| **A save that will not load** | PROFILES.md §3: the tile is **still drawn** and the file is not touched. `Avatar` shows **`btn_locked`** (the `AvatarId` is inside the unreadable file), `Name` reads **"Ask your teacher"** in Ink 0.80. Tap: scale 1.0 → 1.06 → 1.0 over 200 ms and `SoundId.UiTap` — §6.1's inert row — and nothing else. It sorts **after** every readable profile, tie-broken on filename, because its `CreatedAtUnix` is unreadable too. Rendered: `corrupt=5` |
| **Longest name** | 14 characters, one line, 115 units spare |
| **Muted** | Identical. Sound confirms the tap; the green tile and tick carry it without sound |
| **Badge earned at boot** | Not announced over the picker: `CheckAchievements()` moves from `GardenScreen.Start` to the `ProfileChanged` handler (Wiring, below), so it runs for the child who was picked, over the menu, as §2 already builds for |
| **Resume from background** | Not shown (PROFILES.md §4). If the app was backgrounded *on* the picker, it resumes on the picker |
| **Behind a cold-start picker** | The garden under the 55% backdrop has no profile to show, so plots draw **empty soil**, the HUD's points and coins labels are **blank**, and the seed picker selects nothing, until `ProfileChanged`. Never the previous child's numbers — the preview renders a sample HUD behind the dim, and the build must not |
| **Killed during the 250 ms** | Nothing was written — `SelectProfile` had not run — so the next cold start asks again |
| **Offline** | Identical. Nothing is fetched |
| **Windows standalone** | Identical with a mouse; the tile is the click target |

### Teacher mode

Reached **only** through §6.9's 2000 ms hold on the `Gardeners` row. Same
panel, same grid, same tiles — so the teacher sees the layout the child sees and
can say "yours is the heart, second one down". What changes:

| Child | Change from child mode |
|---|---|
| `Card` | height **504 + grid**, and the grid gets **one more slot** whenever the tablet holds fewer than 8 |
| `Title` | **"Gardeners"** |
| `Subtitle` | §6.1's own: (0, -156), (720, 48), TMP **32**, Ink 0.80, **"Tap a gardener to change it."** — addressed to an adult, so Label is allowed (§6.9's argument for "Hold to open.") |
| `CloseButton` | always active → `GoTo(Settings)`, `UiBack` |
| **`AddTile`** | the slot after the last profile: the tile above with `Avatar` = **`hint_plant`** and `Name` = **"New gardener"** in Ink 0.80. Absent at 8 |
| `Help` | hidden |
| **`Status`** | anchor (0.5,0), pivot (0.5,0), (0, **212**), (800, 48), TMP **32**, Center, Ink 0.80: **"5 of 8 gardeners"** / at 8 **"8 of 8. This tablet is full."** |
| **`DoneButton`** | anchor (0.5,0), pivot (0.5,0), (0, 40), **(560, 140)**, `button_green` Sliced; glyph `btn_confirm` 84 at x 86; label TMP **48**, **"Done"** |

```
   0 …   34   card margin
  34 …  114   Title                80
 132 …  180   Subtitle             48
 180 …  212   gap                  32
 212 … 1444   ProfileGrid        1232   eight slots: 7 profiles + add, or 8 profiles
1444 … 1476   gap                  32
1476 … 1524   Status               48
1524 … 1556   gap                  32
1556 … 1696   DoneButton          140
1696 … 1736   card margin          40
```

**1736 is the tallest card in the game** and it fits: the floor tablet's canvas
is 1821.5, leaving **42.75 above and below**, over §1's 40 panel margin. The
tall phone has 2146. It does **not** fit a 4:3 tablet (1663), which §2 already
puts outside the supported envelope; if one turns up, §2's fallback applies here
as a tile height of 264 with a 160 avatar, which makes this card 1608.

**The add tile sits where the new child's tile will appear**, because a new
profile's `CreatedAtUnix` is now and it sorts last. The teacher learns the order
rule by watching it rather than by being told it.

**Tablet full is adult-facing and it is the only "no" in the game** — PROFILES.md
§2's argument, unchanged: it is a dead end for a misconfigured deployment, not
for a child. The add tile disappears; the status line says why, in words.

### The gardener card — the one keyboard

Opened by tapping a tile (edit) or the add tile (new) in teacher mode;
`SoundId.UiPanel`. Its own inert backdrop over the picker card, like §6.9's
confirmation.

**Top-anchored, not centred, and that is the keyboard.** Unity's
`TouchScreenKeyboard` does not lift the canvas on Android (PROFILES.md §7a), and
a portrait soft keyboard takes roughly the bottom 40-50% of the screen. With the
card's top at 80, the name field spans **224 … 344 from the top of the
screen** — the top 19% on the floor tablet — so it is visible above any keyboard
without moving anything.

| Child | anchor | pivot | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|---|
| `GardenerPanel` | stretch | — | offsets 0 | — | `white`, (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, **inert**, starts inactive |
| `Card` | **(0.5,1)** | **(0.5,1)** | **(0, -80)** | **(860, 1128)** edit / **(860, 940)** new | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0.5,0.5) | (0, -80) | (620, 80) | TMP **56**, Center, Ink, **"Change gardener"** / **"New gardener"** |
| `CloseButton` | (1,1) | (0.5,0.5) | (-72, -72) | (120, 120) | `btn_close` — cancel, nothing saved, `UiBack` |
| `NameField` | (0.5,1) | (0.5,1) | (0, -144) | **(780, 120)** | `TMP_InputField`; background `button_cream` Sliced **ppuM 2**; text area offsets (32, 16)/(-32, -16); text TMP **48**, Left, Ink; placeholder **"Type a name"** TMP 48, Ink 0.80; `characterLimit` **14**; `lineType` SingleLine; `shouldHideMobileInput` **false** (Android's own strip above the keyboard is the fallback if a device covers the field anyway); keyboard Enter / Done (`onSubmit`) **only deselects** — Save is the sole commit, so a half-typed name is never saved by the keyboard |
| `Hint` | (0.5,1) | (0.5,1) | (0, -272) | (780, 40) | TMP **32**, Left, Ink 0.80, **"1 to 14 letters. Two can share a name."** |
| `AvatarGrid` | (0.5,1) | (0.5,1) | (0, -344) | **(768, 376)** | `GridLayoutGroup` cell **(180, 180)**, spacing (16, 16), 4 columns — PROFILES.md §6's eight, in list order |
| `SaveButton` | (0.5,1) | (0.5,1) | (0, -760) | **(560, 140)** | `button_green`; glyph `btn_confirm` 84 at x 86; label TMP **48**, **"Save"** |
| `RemoveButton` | (0.5,1) | (0.5,1) | (0, **-956**) | **(560, 132)** | `button_orange`; glyph `mark_wrong` 84 at x 86; label TMP **40**, **"Remove"**. **Edit only, and absent when this is the last gardener** |

```
   0 …   40   card margin
  40 …  120   Title               80
 120 …  144   gap                 24
 144 …  264   NameField          120
 264 …  272   gap                  8   the field's own caption
 272 …  312   Hint                40
 312 …  344   gap                 32
 344 …  720   AvatarGrid         376   (2 x 180 + 16)
 720 …  760   gap                 40
 760 …  900   SaveButton         140   ← a new-gardener card ends here + 40 = 940
 900 …  956   gap                 56   wider than §6.9's 32: Save is the common tap
 956 … 1088   RemoveButton       132
1088 … 1128   card margin         40
```

**An avatar cell** — 180 x 180 `Button`, `button_cream` ppuM 2, glyph **144**
centred (18 inset; PROFILES.md §6's floor, exactly). Corner badge: anchor (1,1),
pivot (1,1), (4, 4), (60, 60), raycast off.

| Cell state | Background | Glyph | Badge | Tap |
|---|---|---|---|---|
| **This gardener's** | `button_green` | full | `mark_correct` | nothing new; `UiTap` bounce |
| **Free** | `button_cream` | full | none | becomes this gardener's; `UiTap` |
| **Another gardener's** | `button_cream` | **alpha 0.35** | **`btn_locked`** | 200 ms bounce, `UiTap`, nothing else |

A new gardener starts on **the first free avatar in list order** — PROFILES.md
§6's auto-assignment, so the teacher who types a name and taps Save has done
everything. At 8 of 8 an edited gardener sees seven locked cells; that is a
limitation, not a bug (see *Open questions*).

**Save.** The name is normalised by the Core rule (trim, collapse double spaces,
PROFILES.md §5's character set) and:

- **valid** → written, card closes, grid rebuilds, `UiConfirm`. A new gardener
  appears where the add tile was.
- **empty after trimming** → Save is **never `interactable = false`** (§6.9's
  rule). The tap bounces the field (1.0 → 1.04 → 1.0, 200 ms), `UiTap`, and
  `Hint` changes to **"Type a name first."** at full Ink. No red, no shake.

**Remove** opens the confirmation. It is 56 below Save, a type step smaller, 8
shorter and orange — §6.9's safe-first, destructive-second shape with more
distance, because on this card Save is the tap the teacher makes thirty times.

**The last gardener cannot be removed.** `RemoveButton` is absent and the card
is 940. Renaming is the only edit. This is what keeps the zero-profile state from
coming back after setup day.

### The remove confirmation

§6.9's confirmation card **byte-for-byte** — 860 x 680, same children, same
ladder, inert backdrop — with these strings:

| Child | String |
|---|---|
| `Title` | **"Remove this gardener?"** (21 ch, ~564 at 56 in 780) |
| `Body`, 3 lines | **"Maria Angelica"** / **"Their garden, points and badges"** / **"go away from this tablet."** |
| `KeepButton` | **"Keep gardener"**, `btn_back`, TMP 48 |
| `StartButton` → **`RemoveButton`** | **"Remove"**, `mark_wrong`, TMP 40, `button_orange` |

The name gets its own line, as in §6.9, so PROFILES.md §5's 14 characters never
wrap a sentence. The longest body line is 31 characters, ~595 units at 40 in 780.

For an **unreadable tile**, tapping it in teacher mode opens this confirmation
directly (there is no name to edit), with the body **"This gardener will not
open."** / **"Remove the tile to free the space."** / **"Ask the team to check
the file."**

**Remove does, in order:** remove the profile's files (see *Open questions*:
delete or archive), close both overlays, rebuild the grid, `UiConfirm`.

### Every way back — and the return path v3-B's reset needs

| From | Action | Goes to | Why there |
|---|---|---|---|
| Cold start picker | tap a tile | `MainMenu` | the menu's chips are the picked child's |
| Picker from Settings | tap a tile | **`MainMenu`**, not Settings | the new child sees their own garden's needs; Settings is the teacher's screen |
| Picker from Settings | close disc | `Settings` | nothing changed |
| Teacher mode | Done / close | `Settings` — **unless the active gardener was removed**: then the child-mode picker (2+ left, no close disc) or `SelectProfile` + `MainMenu` (1 left) | a removed profile must never stay loaded |
| §6.9 reset | Start again | `Garden` + `RefreshAll()` | unchanged |

**Two mechanisms, because a reset and a switch are different kinds of change.**

1. **`case GameState.Garden: RefreshAll(); break;`** in
   `GardenScreen.OnStateChanged` ([NEXT_TASKS.md](NEXT_TASKS.md), the item
   marked *prerequisite for v3-B's reset*). It re-renders plots and HUD every
   time the garden is entered. That covers §6.9's reset, which **mutates** the
   loaded `SaveData`.
2. **A `GameManager.ProfileChanged` event**, raised by `SelectProfile`. A switch
   **replaces** `GameManager.Profile`, and one view caches something from the
   old one: `SeedPicker` holds `_selected`, set once from
   `Profile.SelectedSeedId` (restored at `GardenScreen.cs:245-247`). Refreshing alone would show
   child A's chosen packet in child B's garden, and the next plot tap
   (`GardenScreen.OnPlotTapped`, `GardenScreen.cs:369`) would plant child A's crop there. The handler does:
   - `seedPicker.Select(index of Profile.SelectedSeedId, notify: false)`;
   - `CheckAchievements()`, moved here from `GardenScreen.Start`;
   - `RefreshAll()`;
   - flush `AchievementToast._pending`, so a badge queued for child A is not
     announced to child B.

   No other view holds a `SaveData` reference — every other read in `Runtime`
   goes through `_game.Profile` or `GameManager.Instance.Profile` (grep,
   2026-09-13) — so this list is complete today. **A new view that caches from
   the profile must subscribe too.**

**`SelectProfile(id)`**, in order: `SaveNow()` on the outgoing profile if there
is one; load the new one (with PROFILES.md §3's `.bak.json` fallback); run
`CatchUpAllPlants()`; set `Profile`; raise `ProfileChanged`.

**`Profile == null` is a new state, between Boot and the first pick, and
`GameManager` has to tolerate it first.** Before v3-A shipped, `Awake` ran
`CatchUpAllPlants()` unconditionally after `Load() ?? NewProfile(...)`; that
is now `ProfileSession.ColdStart` (`GameManager.cs:177`). `OnApplicationPause`
and the autosave path call `SaveNow()` (`:434-443`). At two or more profiles,
while `Profile` is null:
`Awake` skips the catch-up, and **`SaveNow`, autosave and the pause save are
no-ops**. Otherwise the first two-profile cold start throws before the picker is
drawn. This is the v3-A seam — name it in that brief.

**`GardenScreen.Start` at two or more profiles** must not read a profile that has
not been chosen. It wires everything that does not read the profile, subscribes
to `ProfileChanged`, and ends in
`GoTo(_game.Profile == null ? GameState.ProfilePicker : GameState.MainMenu)`;
lines 93-95's seed-picker initialisation, `CheckAchievements()` and
`RefreshAll()` move into the handler. At zero or one profile, `Awake` selects
before `Start` runs and nothing changes order.

### The rules this needs in `LGH.Core` — v3-A's, as data

A design that changes a rule changes `LGH.Core` and its EditMode tests. These
are the rules the screen calls; none of them is new judgement, each is a
PROFILES.md number made testable. **They belong in the v3-A brief**, not in the
view.

| Rule | Data | EditMode test asserts |
|---|---|---|
| `ProfileRoster.MaxProfiles` | **8** | `CanAdd(7)` true, `CanAdd(8)` false |
| `ProfileRoster.CanRemove(count)` | `count > 1` | `CanRemove(1)` false |
| `ProfileRoster.AskOnColdStart(count)` | `count >= 2` | 0 and 1 false, 2 and 8 true |
| `ProfileNames.Normalize` / `IsValid` | length **1-14** after trim; PROFILES.md §5's set incl. `ñ Ñ` and accented vowels | "  Maria   Luz " → "Maria Luz"; "" and "   " invalid; a 15th character invalid; an emoji invalid; "Niño" valid |
| `ProfileOrder` comparer | `CreatedAtUnix` asc, then `ProfileId`; unreadable after all readable, by filename | same-second pair stable across runs; unreadable last |
| `AvatarAssignment.FirstFree(taken)` | PROFILES.md §6's list order | empty → `reward_star`; `{star, heart}` → `butterfly`; all eight taken → the list's first (never throws) |
| UI constants, in `ProfilePickerScreen`, not Core | tap commit **250 ms**, scale **1.06**; avatar **192** (tile) / **144** (card) | — |

### Accessibility

Contrast, on §8's method, Ink as the pack's `#3A3226`:

| Pair | Measured | Verdict |
|---|---|---|
| Tile name — Ink on `button_cream` | **11.72 : 1** | AAA |
| Tapped tile name — Ink on `button_green` | **5.09 : 1** | AA |
| Title, subtitle — Ink on `panel_cream` | **11.72 : 1** | AAA |
| Help, status, hint, "New gardener", "Ask your teacher" — Ink 0.80 on cream | **6.40 : 1** | AA |
| Typed name — Ink on `button_cream` | **11.72 : 1** | AAA |
| "Save", "Done", "Keep gardener" — Ink on `button_green` | **5.09 : 1** | AA |
| "Remove" — Ink on `button_orange` | **5.93 : 1** | AA |

**Colour is never the only channel:**

| State pair | Colour | Second channel | Third |
|---|---|---|---|
| Tile tapped / not | cream → green | `mark_correct` tick appears | scale 1.0 → 1.06 |
| Readable / unreadable tile | — | avatar → `btn_locked` | "Ask your teacher" replaces the name |
| Profile tile / add tile | — | `hint_plant` instead of an avatar | muted "New gardener" |
| Avatar free / taken | — | alpha 1 → 0.35 | `btn_locked` badge |
| Avatar this gardener's / free | cream → green | `mark_correct` badge | — |
| Save / Remove | green → orange | tick glyph → cross glyph | **type 48 → 40**, 140 → 132 tall, 56 apart, different words |

**Greyscale, looked at** (`picker picked=3 0.703 grey`, `picker step=edit 0.703
grey`). The eight avatars stay eight different silhouettes — star, heart,
butterfly, drop, can, basket, packet, glove — which is what PROFILES.md §6 chose
them for, and none relies on its hue. The tapped tile is still obvious: darker,
ticked, larger. Save and Remove converge to near-identical greys, as §6.9's pair
did, and the glyph, the type step and the 56-unit gap still separate them.
**Deuteranopia:** the one hue pair that converges is heart (red) and glove
(orange); their silhouettes do not.

Touch targets and type, on §7's factors:

| Element | ref | 7" tablet | Phone | Verdict |
|---|---|---|---|---|
| **Profile tile** | 432 x 296 | **203 x 139 dp** | 193 x 132 dp | the largest repeated target in the game |
| Gap between tiles | 16 | 7.5 dp | 7.2 dp | §1's in-card gap; see *playtest first* |
| Avatar on a tile | 192 | 90 dp (135 px) | 86 dp | over the 144 floor by 48 units |
| Avatar cell (card) | 180 | 84 dp | 80 dp | above 64 |
| Name field | 780 x 120 | 366 x 56 dp | 349 x 54 dp | above 48; adult |
| Save / Done / Keep | 560 x 140 | 262 x 66 | 250 x 63 | above 64 |
| Remove | 560 x 132 | 262 x 62 | 250 x 59 | above 48, smaller on purpose |
| Close disc | 120 | 56 dp | 54 dp | above 48 |
| Tile name, subtitle, help | 40 | **19 sp** | **18 sp** | Reading floor |
| Title | 56 | 26 sp | 25 sp | Display |
| Teacher subtitle, status, hint | 32 | 15 sp | 14 sp | Label — adult-facing only |

Every decorative child — `Avatar`, `Name`, `Tick`, cell badges — has
`raycastTarget` **off**; the tile, the cell and the buttons are the only things
that take a tap.

### Performance and cost

At eight profiles: 8 tiles x 4 graphics plus the card's chrome is about **40 UI
quads**, rebuilt on open, **no `Update`**. The eight avatars come from three
pack groups (Rewards, Tools, World), and the project has **no `SpriteAtlas`
yet** (none under `src/`, checked 2026-09-13), so today each distinct texture
is its own draw-call break — eight avatars can cost up to eight extra batches
on a static panel with nothing animating. That is not measurable at the i3 /
4 GB floor; if the Profiler ever says otherwise, the fix is §12's atlas
(`Art/Pack/UI`, `Rewards`, `Hints`) with `Art/Pack/Tools` and `butterfly` added
to it, not smaller tiles. The directory scan reads at most
eight small JSON files once per cold start.

| Item | Size |
|---|---|
| `GameState.ProfilePicker`, `ProfilePickerScreen` child mode, the tile | `[S]` |
| Teacher mode: add tile, status, Done | `[S]` |
| The gardener card, `TMP_InputField`, avatar cells | `[S-M]` — the variance is the Android keyboard, **test on the real tablet, not the Device Simulator** |
| Remove confirmation (§6.9's card, new strings) | `[XS]` |
| `SelectProfile`, `ProfileChanged`, `GardenScreen` rebind, toast flush | `[S]` |
| `BuildProfilePickerPanel` in the builder, after `BuildSettingsPanel`, before `BuildToast` | `[S]` |
| Core rules and tests (table above) | `[S]`, **in v3-A** |
| **New art** | **none** |
| **New colours** | **none** — `palette.mjs` untouched |

### The argument for the panel — ISO/IEC 25010

- **Operability.** One tap on a 203 x 139 dp tile whose position never changes
  between launches finds a child's garden, with no reading and no keyboard. The
  one surface that needs a keyboard is top-anchored so the keyboard cannot cover
  it, and it is only ever operated by an adult.
- **User-error protection.** A child's only possible mistake is the wrong tile,
  and it is non-destructive and undone by Switch gardener. Every destructive act
  — remove — is behind a 2000 ms hold *and* a confirmation that puts the safe
  answer first, larger and a type step bigger. The last gardener cannot be
  removed, a double tap cannot pick twice, an empty name cannot be saved, and an
  unreadable save is shown, not deleted.
- **Learnability.** The picture carries identity for a child who cannot read;
  the name carries it for one who can. The add tile appears where the new tile
  will go, so the order rule teaches itself.
- **Accessibility.** Measured above; every state pair has at least two channels
  and greyscale was checked by looking.
- **User interface aesthetics.** No new sprite, colour, type step or row shape.
  The tile is new; everything in and around it is the size ladder's.
- **Performance efficiency.** ~40 static quads, no `Update`, one scan.
- **Functional appropriateness.** Per-child data is what makes 25 named
  respondents measurable (PROFILES.md §9); this is the screen that makes it true
  on a shared tablet.

**How to measure it, with 25 students and 5 teachers.** From observation:
**mis-pick rate** (a child taps a tile that is not theirs; the Settings *Switch
gardener* count is a proxy the save can carry), and **time from the picker
appearing to the tap** on day 1 versus day 5 — a falling time is the stable
position doing its job. From the teacher questionnaire: time to enter five names
on setup day, and whether any teacher needed help to find the keyboard field.

### Requires manuscript revision

**Nothing new.** Offline, standalone, one JSON file per profile, no network.
Three existing entries this screen touches:

| # | What this section adds | Cost |
|---|---|---|
| R10 | The teacher's roster entry on the "Installation and Setup" day now has a concrete screen — teacher mode, reached from Settings. The one sentence PROFILES.md §10 asks for should name it | `[S]` |
| R11 | Unchanged by this section | — |
| PROFILES.md §10 "who enters the name" | Still a check, not a known conflict. If an IPO or use-case diagram shows the child typing a name, this screen has the teacher doing it | `[S]` if it conflicts |

**One wording check, not a conflict:** if Ch. I's limitations say "no user
accounts", a panel may read "profiles" as accounts. They are not — no password,
no server, nothing leaves the tablet. If the manuscript lists them anywhere,
call them *per-child saves*.

### Open questions — for Tala to number as decisions

1. **Remove: delete or archive?** PROFILES.md §3's "no unrecoverable loss"
   argues for **archive** — move `<id>.json` and `.bak.json` into
   `profiles/removed/`, which the scan ignores. `[XS]` in v3-A. The confirmation
   strings above are true either way. Recommended: archive.
2. **Avatar at 8 of 8.** A full tablet cannot change anybody's avatar without a
   removal. Cheap alternative, `[XS]`: tapping a taken cell **swaps** the two
   gardeners' avatars. Not recommended before the beta — a child whose picture
   silently changed is exactly the confusion the avatar exists to prevent.
3. **The garden still has no way back to the menu** (§6, *Getting back to it*),
   so Switch gardener is reachable only from the menu. A tablet handed over
   **mid-garden** without a cold start stays on the first child's garden until
   the app is restarted. PROFILES.md §4 assumed Switch gardener closes that gap;
   it closes it only at the menu. §6's two costed options (`btn_home` in the HUD,
   or Android Back → menu) **stop being optional polish with v3** — decide one
   before v3-B.

### Playtest first

Three children at the bottom of the band, one tablet, five profiles, on two
days. Day 1: the teacher says "yours is the heart"; day 2: nobody says anything.
Watch for a child tapping a neighbour's tile — **if that happens more than once
in fifteen picks, widen the tile gap to 32** (tile 424 wide, name well 376, still
fits 14 characters) before touching anything else.

---

## 7. Touch targets and text, in dp

A reference unit is not a dp. `dp = ref x scale / density`, and the density is
the device's, not ours.

| Device | scale | density | ref → dp |
|---|---|---|---|
| 10-inch tablet, 800x1280 @ ~150 dpi | 0.7027 | 1.0 | x 0.703 |
| **7-inch tablet, 800x1280 @ ~216 dpi** | 0.7027 | 1.5 | **x 0.469** |
| **Tall phone, 1080x2400 @ ~400 dpi** | 1.1180 | 2.5 | **x 0.447** |

**The floor device is the 7-inch 800x1280 tablet** — the cheap school tablet
the budget assumes. The phone is checked as a secondary target and is 4% tighter
still, so anything that passes on the phone passes everywhere.

| Element | ref | 10" tablet | 7" tablet | Phone | Verdict |
|---|---|---|---|---|---|
| Garden plot (whole button) | 320 | 225 dp | 150 dp | 143 dp | far above any minimum |
| Seed packet | 180 x 200 | 127 x 141 | 84 x 94 | 80 x 89 | above 64 dp |
| **Play (menu)** | **560 x 200** | 394 x 141 | **262 x 94** | **250 x 89** | the largest target in the game |
| Learn | 560 x 140 | 394 x 98 | 262 x 66 | 250 x 63 | above 64 dp |
| Badges / My Work | 272 x 132 | 191 x 93 | **128 x 62** | **122 x 59** | above 48 dp |
| Quiz choice | 800 x 132 | 562 x 93 | 375 x 62 | 358 x 59 | above 48, just under 64 |
| Panel close disc | **120** | 84 dp | 56 dp | **54 dp** | above 48 dp |
| HUD mute disc | **96** | 67 dp | 45 dp | **43 dp** | **under 48 dp** — see below |

**The mute button at 96 is 43 dp on a modern phone**, or 6.8 mm. That is under
Material's 48 dp minimum, and it is the reason the close button is specified at
120 rather than matched to it. Jerry has asked for the mute button to be left
alone, and the exception is defensible: muting is low-stakes, instantly
reversible, and self-evidently retryable — a mis-tap costs nothing and the
child can simply tap again. A **close** button is not in that category: a child
who cannot get out of the quiz panel is stuck, so it gets 120. If the beta is
run on phones rather than tablets, revisit the 96.

Text, as sp (`sp = ref x scale / density`, same factors):

| Step | ref | 10" tablet | 7" tablet | Phone |
|---|---|---|---|---|
| Display | 56 | 39 sp | 26 sp | 25 sp |
| Heading | 48 | 34 sp | 22 sp | 21 sp |
| **Reading** | **40** | 28 sp | **19 sp** | **18 sp** |
| Label | 32 | 22 sp | 15 sp | 14 sp |
| Micro | 28 | 20 sp | 13 sp | 13 sp |

This is where the current build's 24 and 26 px captions fail: 26 is **12 sp** on
the phone, which is Material's *smallest* body size, for adults. Everything a
child must read to act is now at Reading or above, which is 18 sp everywhere.

---

## 8. Contrast, colour-blindness, greyscale

Computed with the WCAG 2.1 relative-luminance formula. AA is 4.5:1 for text,
3:1 for large text and interface components.

### What was wrong

All "today" rows use the scene's own `Ink = (0.22, 0.28, 0.20)`.

| Pair | Measured | Verdict |
|---|---|---|
| Toast title — cream on `panel_wood` | **2.34 : 1** | fails, badly |
| Toast description — cream 80% on `panel_wood` | **2.01 : 1** | fails, badly |
| Locked badge detail — Ink 45% on a 55%-alpha cream cell | **2.27 : 1** | fails |
| HUD coins — `(0.72,0.55,0.10)` on the cream HUD | **2.83 : 1** | fails |
| Weed count — `(0.36,0.52,0.16)` on `C.soil` | **1.28 : 1** | effectively invisible |
| Quiz progress / badge summary — Ink 65% on cream | **3.58 : 1** | fails |
| Seed packet name on a green cell (if `Ink` is not fixed) | **3.98 : 1** | fails |

### What this pass gives instead

All "after" rows assume Ink is the pack's `#3A3226` (§1).

| Pair | Measured | Verdict |
|---|---|---|
| Ink on `panel_cream` | **11.72 : 1** | AAA |
| Ink on `button_green` | **5.09 : 1** | AA |
| Ink on `button_orange` | **5.93 : 1** | AA |
| Ink on `button_blue` | **4.87 : 1** | AA |
| Ink on `panel_wood` | 5.00 : 1 | AA (if wood is ever used for text again) |
| Ink on `C.sky` (the picker caption) | **7.93 : 1** | AAA |
| Ink 80% on cream (all "muted" text) | **6.40 : 1** | AA |
| Ink on `mark_correct`-tinted cream answer | **8.32 : 1** | AAA |
| Ink on `mark_wrong`-tinted cream answer | **7.26 : 1** | AAA |
| Weed count — Ink on its cream chip | **11.72 : 1** | AAA |

**Do not put body text on `button_red`.** Ink on `C.wrong` is 3.15:1 — fine for
an icon, not for a sentence.

### Colour is never the only channel

| State pair | Colour | Second channel | Third |
|---|---|---|---|
| Seed packet chosen / not | cream → green | scale 1.0 → 1.12 | tick appears |
| Sound on / off | blue → grey | speaker glyph gains a cross | — |
| Badge earned / locked | cream → green | `reward_*` → `btn_locked` | `(3 / 10)` progress text |
| Answer right / wrong | green → orange tint | `mark_correct` tick → `mark_wrong` cross | explanation text |
| Plot watered / dry | — | cracked `soil_dry` overlay fades in | the meter's fill length |
| Plot needs X | — | four distinct hint glyphs | — |
| Menu chip, one need vs another | — | the same four hint glyphs | the count, and the caption naming the first |

**Deuteranopia:** the only genuinely converging pair in the build is
green-vs-orange — Learn vs Badges, and `mark_correct` vs `mark_wrong`. Both
carry a distinct glyph and distinct words, so neither depends on the hue. Water
blue survives deuteranopia intact, which is why the water meter is safe as a
single-hue magnitude bar.

**The main menu adds no pair at all.** Its chips are magnitudes, not states, and
they are told apart by glyph; its one button is told apart from the card by
size, position and a play triangle. `btn_play` is `C.action` orange on
`button_green`, which is the same green/orange convergence §8 names elsewhere —
and as elsewhere the triangle and the word "Play" carry it without the hue.
Checked at `node preview-ui.mjs menu 0.703 grey`: everything on the card stays
legible and the four hint glyphs stay distinct from one another.

**Greyscale** (`node preview-ui.mjs 0.703 grey`): the chosen packet stays
obvious (darker fill, tick, larger). The four hint glyphs stay distinct. The
water meter's fill and track are only **1.86:1** apart in luminance — but the
meter is a magnitude display, not a state pair, and `meter_frame`'s Ink outline
sits between them at 5.0:1 against both, which is what actually draws the
boundary. Learn and Badges collapse to nearly the same grey (1.15:1) and are
told apart entirely by their glyph and their label, which is the intended
behaviour.

---

## 9. New art

> **§6.6 adds two more** — `kid_helper_girl` and `kid_helper_boy`, and with
> them the first three named colours this document has ever had to add to
> `palette.mjs`. The sentence below was written before them and is left as it
> was.

**One new sprite.** Everything else in this document uses art that has been
sitting in the pack unused: `meter_frame`, `meter_fill_water`, `panel_cream` as
a HUD and message surface, `reward_star`, `reward_coin`, `reward_badge`,
`button_green` as a selected state.

| Sprite | Group | Size | Where |
|---|---|---|---|
| `icon_book` | UI | 256 px, authored at 512 | the Learn and Play button, at 84 units |

An open book with a shoot rising out of the spine — three big shapes and
nothing else. The first draft had ruled text lines on the pages; at 84 units,
which is 59 real pixels on the floor tablet, they disappeared completely. That
is the same lesson `docs/ART.md` records about the sowing hint, and it is why
`preview-ui.mjs` exists.

Source: `tools/art/sprites/ui.mjs`. Rebuild with `node build-art.mjs icon_book`
from `tools/art`.

**No new colours.** `palette.mjs` is untouched.

**No new sliced sprites**, so `ArtImportSettings.SliceBorders` needs no new row.
`icon_book` is a disc-style glyph and is Simple, like `icon_water_drop`.

> **Import note.** A new PNG has no `.meta` until Unity imports it, and
> `ArtImportSettings.OnPreprocessTexture` only fires on that first import. If
> `icon_book.png` is already in the project when you pull, run
> **Little Garden Helpers > Apply Art Import Settings** once.

---

## 10. States, not just the happy screen

| Screen | State | What it shows |
|---|---|---|
| Menu | **First run** | Wordmark, "Welcome! Let's plant a seed.", one `hint_plant` chip reading 4, and Play. Nothing to dismiss, nothing to close, one green button. |
| Menu | **Returning, work waiting** | Up to four chips in need order, the caption naming the first. This is the only place in the build that shows what the closed app did. |
| Menu | **Returning, all growing** | No chips; the caption re-centres over the whole band and reads "Everything is growing well." Growing is silent here for the same reason it is silent on a plot. |
| Menu | **Longest string** | "Welcome! Let's plant a seed." — 28 characters, ~538 units at TMP 40 against 800. |
| Menu | **Resume from background** | **Not shown.** Android keeps the app in memory for hours; `OnApplicationPause(false)` catches the plants up and the child lands back in whatever they were doing. The menu is a *launch* screen and a resume is not a launch — so the chip row's "what your absence did" fires on a cold start, not on every return. |
| Menu | **Offline** | Identical. Nothing on this screen asks the network anything. |
| Menu | **Badge earned at boot** | `GardenScreen.Start` calls `CheckAchievements()` before leaving Boot, so the toast can drop in over the menu. It is built after the menu, so it does. |
| Menu | **No `MainMenuScreen` wired** | `GardenScreen.Start` goes straight to Garden, exactly as the other three panels' null checks do. A hand-built scene still plays. |
| Garden | **First run** | Four empty plots, each with `hint_plant` pulsing in its corner; Tomato pre-selected (`displayOrder 0`); no message. Nothing to dismiss and nothing to read before playing. |
| Garden | **Empty plot** | Soil + `soil_hole` + `hint_plant`. No water meter — an empty bar a child could try to fill would be a lie. |
| Garden | **Waiting (growing)** | No hint at all. This is the only silent state, and it is silent on purpose: "nothing to do here" must be legible without reading. The Learn button is the something-else-to-tap. |
| Garden | **Thirsty** | `soil_dry` fades in over the bed *and* the meter empties *and* `hint_water` appears — three channels for one condition. |
| Garden | **Neglected** | Weed sprite → weed patch at 3, plus the count chip. Growth stalls; nothing is lost. |
| Garden | **Nothing happened** | A tap that returns `StillGrowing` gets no pop, no sound, and the encouraging message. Silence is the feedback. |
| Garden | **Longest message** | "It is still growing. Come back soon!" — fits one line at TMP 40; the panel holds two. |
| Garden | **Offline** | Identical. The game is offline; there is no state to design. |
| Quiz | **Lesson** | Choices, stars and mark hidden; body + Next only. |
| Quiz | **Question** | Choices shown, Next hidden — there is nothing to advance to until the child chooses. |
| Quiz | **Wrong answer** | The chosen answer tints, **the correct one also tints**, `mark_wrong` (an orange cross, not a red one), and the explanation. No score penalty, no lockout. |
| Quiz | **Results** | Stars, no choices. |
| Badges | **All locked** | Ten cream rows, each with `btn_locked` and what to do. A locked badge nobody can see is not a goal. |
| Badges | **Longest string** | Titles and details use `TextOverflowModes.Ellipsis` at 860 wide; the longest today is "Harvest every kind of vegetable at least once. (2 / 4)" and fits. |
| Toast | **Two at once** | Already queued by `AchievementToast`; unchanged. |

There is no error state and no failure screen anywhere in this document,
because there is no way to lose. Waiting is the only cost.

---

## 11. Motion

Unchanged, and already correct. Recorded here so nobody adds to it.

| Motion | Duration | Curve | Job |
|---|---|---|---|
| Plot press | 120 ms | linear recover to 1.0 | confirms the tap landed |
| Plot success pop | 220 ms | half sine, 1 → 1.15 → 1 | says *your* tap did that |
| Hint pulse | 1.1 Hz, ±10% | sine, phase-staggered per plot | draws the eye to what needs doing |
| Toast slide | 350 ms | ease-out | arrives, does not snap |
| Toast hold | 2.5 s | — | readable, then gone |
| Message | 2.0 s | — | matches the toast's rhythm |

**The main menu adds none.** It appears with the app and leaves on a tap, and a
tween on either end would put 200 ms between a child and the first thing they
want. Panels in this game do not animate; the menu is a panel.

Everything is inside the 150-300 ms band except the deliberate holds, and all
of it is driven by `PlotManager`'s shared tick or a coroutine, so no view
registers its own `Update`. **Do not add idle animation to anything that is
also a target** — an animated thing competes with the hint for attention.

---

## 12. What it costs

| Item | Build cost | Runtime cost |
|---|---|---|
| HUD, seed picker, buttons, message, plot furniture | ~half a day in `SampleGardenBuilder.cs` | +8 quads for the sliced HUD, +2 icons, -2 labels. Nothing measurable. |
| `SeedPicker.selectedCellSprite` | 15 minutes | none |
| `GardenPlotView` weed badge toggle | 15 minutes | none |
| `GardenScreen` message panel toggle | 10 minutes | −1 always-drawn label |
| `AchievementsScreen` cell rewrite | 1 hour | none |
| `MakeButton` `leftInset` parameter | 10 minutes | none |
| `icon_book` | done | one more texture |

**No C# in `LGH.Core` changes anywhere in this document, so no EditMode test
changes.** Everything here is presentation. The one runtime rule anywhere near
it — that growth accrues only while a plant is watered and weeds are below the
stall threshold — is untouched; this pass makes that rule *more* visible, not
less, by making the water meter legible for the first time.

### The main menu, priced separately

| Item | Build cost | Runtime cost |
|---|---|---|
| `GameState.MainMenu` + 3 lines in `GardenScreen` (field, hide-on-leave, `case`) | 15 min | none |
| `MainMenuScreen.cs`, modelled on `AchievementsScreen` — `Open` counts `NextAction` over four plots and builds up to four chips | ~1.5 h | one loop of four on a screen that opens once per launch |
| `BuildMainMenuPanel` in `SampleGardenBuilder` | ~1 h | +1 backdrop quad, +1 card, +1 wood plate, +1 button, +1 glyph, ≤ 8 chip graphics, ≤ 2 labels — **about 15 quads, active only at launch** |
| Preview mode in `preview-ui.mjs` | done | none |
| New art | **none** — `panel_wood`, `btn_play` and the four `hint_*` are all in the pack already | none |

**No new helper in the builder.** `MakeImage`, `MakeLabel`, `MakeButton`,
`AddButtonGlyph` and `MakeGrid` cover every row of the table above;
`AddButtonGlyph`'s `glyphSize` and `glyphX` parameters — added for the split
badges row — are what make the 120 play disc a one-liner. Contrast this with
the `leftInset` parameter §6 previously had to ask for.

**The garden keeps drawing behind the menu**, exactly as it does behind the
other three panels. That is a full-screen alpha layer on a canvas this document
otherwise bans — but it is the same one, it is alive only while a panel is
open, and it is what stops a child hitting a plot through the menu.

**The menu is not an exception to that rule.** Its chip counts are
`GardenService.NextAction` called four times — a pure read of the profile
through a function `LGH.Core` already exposes and already has tests for. No new
rule, no new state, no schema change, no migration.

### One performance item worth doing at the same time

**There is no `SpriteAtlas` in this project.** Every sprite is its own texture,
so every distinct sprite on the canvas breaks uGUI's batching — the garden
screen is currently a dozen-plus draw calls where it should be two or three.
Adding one atlas over `Art/Pack/UI`, `Art/Pack/Rewards` and `Art/Pack/Hints`
is an hour's work, makes the two new HUD icons free rather than +2 draw calls,
and produces exactly the kind of measured before/after number that
[NEXT_TASKS.md](NEXT_TASKS.md) §6 says the *performance efficiency* claim
currently lacks.

---

## 13. The argument for the panel — ISO/IEC 25010

Stated in the sub-characteristic's own words, because that is the rubric.

**Learnability.** The first run needs no manual: four plots each show the icon
for the one action they will accept, the fast crop is pre-selected, and there is
nothing to dismiss. Every button that a non-reader must use now carries a glyph
as well as a word, and the same glyph means the same thing everywhere — the
star in the HUD is the star that flies into it from a harvest.

**Operability.** Touch targets are measured in dp against a named floor device
(§7), not assumed. The primary target is the plot itself at 143 dp on the
tightest device. The panel escape route is 120 units — 54 dp — rather than
inheriting the HUD's 96. The layout is verified against a stated aspect
envelope of 0.45 to 0.625 with the arithmetic shown, and the bottom-anchored
buttons stay in thumb reach on a tablet held in two hands.

**User-error protection.** There is nothing destructive to protect against, so
there are no confirmations to slow a child down. A wrong quiz answer explains
itself, shows the right answer, and invites a retry; it never scores against the
child or locks the panel. A tap on a growing plot does nothing, silently, so
"nothing happened" is distinguishable from "something happened" without reading.
The quiz backdrop absorbs taps so a child cannot plant a seed through an open
lesson.

**User interface aesthetics.** One type scale of five steps replaces eleven ad
hoc sizes. One spacing step. One button shape language, taken from a control the
team already judged good. One palette file, unchanged by this pass. Corner radii
come from the art rather than from each screen's opinion.

**Accessibility.** Every text/background pair in this document is computed
against WCAG AA and listed in §8, including six pairs in the current build that
fail — one of them at 1.28:1. No state is signalled by colour alone; each pair
carries shape, icon, size or position as well, and the greyscale render is a
committed, re-runnable check rather than a claim. Nothing is signalled by audio
alone, and the game is fully playable muted — which it will be, in a classroom.

**Performance efficiency.** Every addition is priced against the i3 / 4 GB
floor in §12. No full-screen translucent layer is introduced; the one that
exists is justified and scoped to an open panel. No new per-frame work, no new
`Update`, no particle systems. The sprite atlas item turns a design change into
a measurable improvement.

**Functional appropriateness.** The water meter becoming legible is not
cosmetic: growth in this game accrues only while a plant is watered, so a
3.1 mm bar was hiding the mechanic the manuscript's central claim rests on.

### What the main menu adds to each claim

**Learnability.** The app now opens on a screen with exactly one action on it,
and the four glyphs a child will spend the whole game tapping are introduced
there with a sentence next to them — before they have to recognise one on a
plot. One route to each panel, not two.

**Operability.** Play is 560 x 200, the largest target in the game: **94 dp on
the floor device** against Material's 48 (§7), and it sits at the bottom of the
card, in the thumb zone of a tablet held in two hands.

**User-error protection.** There is nothing on the menu that can lose anything,
and no close button whose only honest behaviour would duplicate Play. The
backdrop absorbs taps, so the menu cannot be played through. When the Settings
panel lands, its reset is the one destructive control in the game and the one
place a confirmation is owed.

**User interface aesthetics.** No new colours, no sixth type step for the
title, the same card sprite, the same spacing step, and one addition to the size
ladder that is stated as a role rather than smuggled in as a number.

**Accessibility.** Ink on `panel_wood` 5.00:1 for the wordmark, Ink on
`panel_cream` 11.72:1 for the caption and the counts, Ink on `button_green`
5.09:1 for "Play" (§8). No state on the screen is carried by colour, and the
greyscale render is committed and re-runnable.

**Performance efficiency.** ~15 quads, built once at scene-build time, shown
once per launch, with no `Update` and no tween. A second scene would have cost
a scene load on the i3 / 4 GB floor for a garden that is already loaded.

**Functional appropriateness.** This is the important one. The manuscript's
central claim is time-based growth that continues while the app is closed, and
until now **nothing in the build ever said so out loud** — the catch-up ran in
`Awake` and the child saw a garden that had silently changed. The chip row is
the game telling a child what their absence did, on the first screen, in the
same glyphs the plots use. It is also why [NEXT_TASKS.md](NEXT_TASKS.md) §2's
growth re-tune matters more now, not less: this screen reports whatever the
crop numbers make true.

### What the credits panel and the loading screen add to each claim

| Sub-characteristic | §6.1 DevelopersPanel | §6.2 Loading scene + §6.3 tip board |
|---|---|---|
| **Learnability** | Nothing new to learn: the card, the title, the close disc and the row are the Badges panel's, so a child who has opened Badges has already been taught this screen. One route in, from the menu; both routes out go back to the menu they came from. | The loading scene's scenery **is** the garden's scenery at the same horizon, so the app opens on the place it is about to play in rather than on an unrelated splash. The tip board teaches the game's subject matter on the one screen with nothing else to do. |
| **Operability** | Two exits, sized for the case: the learned 56 dp disc *and* a 66 dp word-and-picture button, because this is the only panel whose content a child cannot read. Rows respond to a tap (200 ms bounce + `UiTap`) so no target on screen is dead. | The loading scene has **no touch targets at all** — nothing to mis-tap while the game is loading. The tip board on the menu is 94 dp, tied with Play for the largest target in the game. |
| **User-error protection** | No destructive action exists on this screen, so no confirmation is needed and none is offered. `GoTo` ignores a request for the current state, so double-tapping either exit is harmless. | The bar is mapped through `progress / 0.9`, so it never stalls at 90% — the failure a child reads as "it broke". A load that cannot be cancelled has nothing to protect against; the 600 ms floor is an animation, not a gate. |
| **User interface aesthetics** | Zero new sprites, one type scale, the 4/8 spacing step, the badge row reused verbatim. Consistency as a feature rather than a novel per-screen layout. | The wordmark on wood is the game's identity where the icon could not carry lettering; the tip card is the same cream surface as every other card in the build. |
| **Accessibility** | 11.72:1 and 6.42:1 on cream, 5.09:1 on green. Nothing is colour-coded, so the greyscale and deuteranopia passes are trivially clean. Every string is Reading 40 or above (19 sp on the floor device). | Ink on wood 5.00:1, on grass 5.94:1; the walkway at 2.26:1 is *why* nothing sits below -280. Every tip carries a glyph with the same meaning, so a pre-reader is not excluded. Tip glyphs are specified at 160 because 120 fails at true size on a 7-inch tablet. |
| **Performance efficiency** | One inactive `GameObject`; ~14 quads while open. | The one real cost in this document: a second scene. It **moves** startup work off the Android splash rather than adding it, adds no textures and so no atlas change, and is unloaded the frame Garden activates. |
| **Functional appropriateness** | Answers the panel's own "who built this and what did each of them do", inside the artefact rather than only in the manuscript. | Twenty teacher-checkable facts about real Philippine home-garden crops, shown on a screen that previously showed nothing — the *"teaches actual gardening"* claim, in the one place the game was silent. |

**One open question this raises, and it is a number not a taste.** A cold start
is now Unity logo + a 4 s two-logo splash (`studio_mark`, then `app_mark`,
2 s each) + the loading screen (0.6–2 s) + a Play tap — roughly **seven to
eight seconds before a child can do anything**. That may be fine and it may
not; it has never been measured on the floor device. **The knobs are
`PlayerSettingsSetup.SplashLogoSeconds` (2 s, and Unity's floor is 2 per
logo), how many logos are in `ApplySplash`, and the 600 ms fill floor.** The
publisher mark added the largest single slice of that budget, and dropping back
to one logo is deleting one array entry. The loading screen did not
create this budget — it made it visible, and it is the first screen in it that
does something useful with the time. Measure before tuning either.

**One measure worth adding to the beta for these two**: count, per child,
**how many distinct tips they can recall unprompted at the end of the two
weeks**. Twenty tips, a shuffle bag, and roughly one launch a day is a
measurable learning claim that costs nothing to instrument — the tip ids are
already in `PlayerPrefs`.

### How to measure it, with 25 students and 5 teachers

- **Task completion and time on task**, observed: *plant a seed*, *water a
  thirsty plant*, *pull a weed*, *harvest*, *find your badges*, *finish a
  lesson*. Record success/fail and seconds, not opinions.
- **Time to first harvest**, unprompted, from a fresh profile.
- **Taps on the wrong thing** — particularly taps on a growing plot, which
  measure whether "nothing to do here" reads.
- **A five-face smiley scale** for the children (a SUS is not readable at Grade
  3), one item per usability sub-characteristic, read aloud.
- **A short teacher questionnaire** on the same six sub-characteristics, plus
  one free-text question about what the children asked them to explain — the
  single most useful learnability signal you will get.
- **The think-aloud must not be a critique.** Ask a child to *teach the puppet*
  how to grow a tomato. Children will not tell you your interface is bad; they
  will show you by teaching it wrong.

---

## 14. Requires manuscript revision

### For §6.1 and §6.2 (credits and boot), added in this pass

**Nothing is broken, but two things need a footnote or a check.**

1. **The scene count goes from one to two.** Ch. III's architecture narrative
   and any Functional Decomposition Diagram that enumerates screens currently
   describe a single-scene game. `Loading.unity` at build index 0 is a real
   structural fact and should be named. It breaks no locked constraint — still
   Unity + C#, still offline, still no new dependency — and §6.2 states why
   this is the one screen a panel cannot serve. **Cost of the footnote: one
   sentence. Cost of not doing it: a panel member who reads the code finds a
   scene the manuscript does not mention.**
2. **"Who made this?" may need to appear in the menu's item list.** If Ch. III
   enumerates the main menu's options, this button belongs there. Likewise, if
   there is a Screen Flow or a use-case diagram, `MainMenu ↔ Developers` is a
   new edge — and it is the first edge in the whole game that returns *to* the
   menu.

**Neither could be verified from this machine.** The manuscript is
`E:\Capstone - Miles.zip`; the drive is mounted but reading inside the archive
was not permitted in this session. **Jerry: check both against Ch. III before
this ships.** If the FDD does list menu items, the two candidates are adding
"Developers" to it, or renaming the button to whatever the manuscript already
calls it — the string is one line in the builder either way.

Three content decisions are **Jerry's, not a designer's**, and the panel is
blocked on them rather than on any layout:

- **The other three names and the adviser's**, spelled as they want them
  spelled. §6.1's row is designed for up to ~30 characters.
- **Whether AI assistance is credited**, and if so how. It is a row like any
  other if the answer is yes; the design does not assume either way.
- **Whether the school is named** on the `Note` block.

`TextMeshPro` and `DOTween` licences are an appendix question, not a
child-facing row — [ART.md](ART.md) already records that the sprite pack itself
needs no attribution.

### For the rest of this document

**None.** Everything here is Unity + C# + uGUI + TextMeshPro, art generated by
the project's own tool from SVG, one screen, offline, no new dependency, no
change to the growth model, no change to the crops, and no third-party asset.
Canva remains the sanctioned tool for anyone who wants to redraw a sprite by
hand — `ArtImportSettings` already imports a Canva export correctly.

**The main menu is a revision that goes the other way.** Alpha Testing row 1
("The application should start successfully and display the main menu") is
currently false and is written past-tense as Passed. Building this screen makes
the sentence true and removes the need to edit it — which is the cheapest
outcome available on [NEXT_TASKS.md](NEXT_TASKS.md) §4's list of
manuscript-versus-code gaps.

> **One check this document could not make.** The manuscript is at
> `E:\Capstone - Miles\Documentation\...`, which is not present on the machine
> this pass was written on. If the **Functional Decomposition Diagram or any
> screen list in Ch. III enumerates main-menu items** — Start / Learn /
> Achievements / Exit, or similar — then the "no duplication" decision above
> has to be checked against it before the panel. Adding the duplicate buttons
> later is a `[S]`; the geometry is the same 272 x 132 split row §2 already
> uses. **A Quit button is a separate question** and belongs to §4's
> "computers" decision, not to this design: Android does not want one and
> Google Play Families discourages it, a Windows standalone does.

Two things worth telling the panel anyway, because they are honest and they help:

1. **The supported orientation is portrait only, aspect 0.45-0.625.** Chapter I
   also claims "computers"; a Windows standalone at 16:9 landscape would need a
   different layout, which is the decision already sitting in
   [NEXT_TASKS.md](NEXT_TASKS.md) §4.
2. **The audience band in §0** is an assumption this document had to make. If
   Chapter III pins an age range, the type scale should be re-checked against it
   once — that is a paragraph, not a redesign.

---

## 15. Found on the way in

None of these was caused by this pass. The first two are worth fixing before
the next rebuild; the rest are notes.

1. **`Garden.unity` in the working tree does not match `SampleGardenBuilder`.**
   Four HUD `anchoredPosition` values differ from both HEAD and the builder
   (`Title` 28 → 222, `MuteButton` 440 → 1106, `Points` -300 → -782, `Coins`
   -103 → -513). The mute value puts the disc outside a 1040-wide HUD. **Cause
   unknown** — these are not values the current builder can produce, and
   re-serialising a scene preserves values rather than inventing them. The
   scene is generated, so the fix is to re-run **Build Sample Garden Scene**
   rather than to reason about it. Note that doing so **reproduces the clipped
   title** (§3) until the builder carries this spec's `198`.

2. **`.gitattributes` has no rule for `*.svg`.** With `core.autocrlf=true`, the
   art tool writes LF and git checks out CRLF, so **every full
   `node build-art.mjs` marks all 73 SVG sources as modified** with no content
   change at all. `git diff --ignore-cr-at-eol` confirms it is pure line-ending
   churn. One line fixes it — `*.svg text eol=lf` — followed by
   `git add --renormalize art/svg`.

3. **The hint disc pulses off its own corner.** `TickHintPulse` scales the
   `Hint` rect, and this spec gives it pivot (1,0) — so it breathes out of the
   bottom-right corner rather than about its centre, which reads as a wobble.
   Pivot **(0.5,0.5)** with `anchoredPosition (-62, 62)` puts the disc in
   exactly the same place and pulses from the middle. Same slip exists today at
   pivot (1,1).

4. **The toast could keep `panel_wood` instead.** Ink on wood is **5.00 : 1**,
   which passes AA, and wood keeps the banner distinct from the cream panels it
   drops over — including the cream seed cells directly beneath it. `panel_cream`
   is specified above for consistency and 11.72 : 1, but wood-plus-Ink is the
   defensible alternative if the toast stops reading as a separate thing.

5. **The quiz, badge and progress cards are nearly full-bleed on a tall
   phone.** At 940 and 960 wide on a 966-unit canvas they leave 13 and 3 units
   of margin. This is pre-existing and nothing overflows, but if it looks wrong
   on a device, all three can drop to 900 without touching any of the vertical
   arithmetic.

6. **The stale-comment note at the top of §2 has itself gone stale.** It warns
   that `SampleGardenBuilder`'s band map "predates `BadgesButton`" and gives
   figures that are no longer in the file — the builder has carried a correct,
   maintained map since `5e64774`, and it now covers the split row too. Delete
   that blockquote.

7. **`preview-ui.mjs` had gone stale and has been fixed in this pass.** It still
   drew the pre-split badges row — one 560 x 132 `button_orange` reading "My
   Badges" at Heading 48 — so `docs/art/ui-preview.png` had been showing a
   layout the builder stopped producing at `5e64774`. It now draws the two
   272 x 132 halves. **This is the failure mode [ART.md](ART.md) warns about:**
   a preview that copies its geometry from the spec silently lies the moment
   the spec moves, and nothing fails when it does. When you change a band in
   §2, change it there in the same sitting.

8. **There is a raw hex code outside `palette.mjs`.**
   `tools/art/sprites/ui.mjs:192` builds `btn_settings` from
   `discButton(C.metalDark, '#6E7B84', gearGlyph())`. [ART.md](ART.md)'s first
   style rule is that `palette.mjs` is the only file allowed to hold a hex, and
   a sprite needing a new colour gets a *named* one there first. One line to
   fix, and worth fixing before `btn_settings` is used for real by the Settings
   row above. Every other sprite in the file takes named colours.

9. **The five cards are worth deciding together, not one at a time.** Note 5
   above wants quiz / badges / progress dropped from 940-960 to 900 on a tall
   phone; the menu card is 960 and inherits exactly the same 3 units of margin.
   If that change is ever made, make it to all four — a menu 60 units narrower
   than the panel it hands over to would be more obviously wrong than either
   width is on its own.

10. **`preview-ui.mjs` went stale again, the same way, and is fixed in this
    pass (2026-09-16).** Its `mainMenu()` hard-coded `CARD_H = market ? 1408 :
    1244` and drew the split row at card-local 1072, so
    `docs/art/menu-tip-preview.png` and `docs/art/shop-menu-preview.png` had
    been showing a menu card the build no longer has — no Today's Jobs row, and
    in the economy-off variant **no Settings button at all**, which was wrong
    independently of the height. Both PNGs are re-rendered. Note 7 said "when
    you change a band, change it there in the same sitting"; it happened twice,
    so the durable fix is different: **the card heights and row `y` values now
    live once, as constants on `MainMenuScreen`, with `MenuLayoutTests` holding
    them to the budget.** The preview still copies them by hand — it is a Node
    script and cannot read C# — so the rule that survives is *copy from
    `MainMenuScreen.cs`, never from this document.*

11. **Two cream previews are now stale on purpose.** `mainMenu()` is the
    backdrop for `settings-*-preview.png` and `mainMenu(true)` for every
    `shop-*-preview.png`, so those files show the old card behind a (correct)
    dimmer. They were not re-rendered in this pass because the pass was about
    the menu card, and re-rendering eight binaries to change 55%-dimmed pixels
    is churn in Git LFS. Re-render them with the next change that touches
    either panel.

---

See also: [ART.md](ART.md) for how a sprite is made,
[ARCHITECTURE.md](ARCHITECTURE.md) §3 for the scene hierarchy and why panels are
built last, and [NEXT_TASKS.md](NEXT_TASKS.md) for what is still owed. The Main
Menu that footer used to point forward to is specified in §6.
