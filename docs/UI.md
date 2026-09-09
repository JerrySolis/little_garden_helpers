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
> and `node preview-ui.mjs menu 0.703` for the main menu (§6).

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

`BuildMuteButton` (`SampleGardenBuilder.cs:1097`) is the quality bar. Five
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
| Secondary wide button | **560 x 132** | Sliced | *(unused since the badges row split)* |
| Split wide button | **272 x 132** | Sliced | Badges, My Work |
| List / answer row | **800-860 x 120-132** | Sliced | quiz choices, badge rows |
| Cell | **180 x 200** | Sliced | seed packets |
| Unit | **320 x 320** | Simple | a garden plot |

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
// SampleGardenBuilder.cs:83  — and the same literal in SeedPicker.cs
//                              and AchievementsScreen.cs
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

Card grows to **1540** so ten rows fit with readable type. 10 rows x 120 + 9
gaps of 10 = 1290, inside a 1300 grid. There are exactly ten badges today
(`Scripts/Editor/AchievementContent.cs`) and **there is no ScrollRect** — an
eleventh badge would be invisible, so add one to the backlog before adding one
to the catalogue.

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `Card` | centre | (0,0) | **(960, 1540)** | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -74) | (620, 80) | TMP **56**, Center, Ink |
| `Summary` | (0.5,1) | (0, -156) | (720, 48) | TMP 32, Center, **Ink 0.80** |
| `CloseButton` | (1,1) | (-72,-72) | **(120,120)** | `btn_close`, Simple |
| `BadgeGrid` | (0.5,1), pivot (0.5,1) | (0, -212) | **(880, 1300)** | cell **(860, 120)**, spacing (0, 10), 1 column |

Inside a cell (`AchievementsScreen.BuildCell`):

| Element | Change |
|---|---|
| background | earned → **`button_green`**; locked → `button_cream`; **colour stays white — drop the 0.55 alpha** |
| `Icon` | anchor (0,0.5), pivot (0,0.5), pos (24,0), size **(88,88)**; `reward_*` when earned, `btn_locked` when not |
| `Title` | offsetMin (132, 2), offsetMax (-24, 54); TMP **40**, Left, **Ink at full opacity** |
| `Detail` | offsetMin (132, -54), offsetMax (-24, -2); TMP **32**, Left, **Ink at full opacity** |

The `Muted` colour — Ink at 0.45 over a cell already at 0.55 alpha — measures
**2.27:1**, so a locked badge's "what to do next" text is currently unreadable,
which defeats the whole point of showing locked badges. Locked/earned is now
carried by the cell sprite, the icon, and the `(3 / 10)` progress: three
channels, no contrast risk.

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
As on BadgesPanel there is **no ScrollRect**: a fourth quiz row or a fifth crop
would be invisible rather than clipped, so both are a backlog item before they
are a content edit.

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

> `node preview-ui.mjs menu 0.703` in `tools/art`. Add `chips=` for the
> all-growing state, `chips=harvest:1,water:1,weed:1,plant:1` for the full row,
> `grey` for the colour-blind check.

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
| `Card` | centre | (0, 0) | **(960, 832)** | `panel_cream`, Sliced |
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
     `SampleGardenBuilder.cs:83` still says three, so fix it in the same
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

---

See also: [ART.md](ART.md) for how a sprite is made,
[ARCHITECTURE.md](ARCHITECTURE.md) §3 for the scene hierarchy and why panels are
built last, and [NEXT_TASKS.md](NEXT_TASKS.md) for what is still owed. The Main
Menu that footer used to point forward to is specified in §6.
