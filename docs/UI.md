# The interface

How the garden screen is laid out, why, and the numbers to build it with.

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
> reference size, `node preview-ui.mjs 0.703 grey` for the colour-blind check.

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
| **Icon-only where the icon is unambiguous; icon *and* word where it is not** | A six-year-old reads a speaker instantly and "My Badges" slowly | HUD, buttons, plot hints |
| **The control owns nothing** | `MuteToggle` asks `AudioManager` for state instead of caching it, so `GardenScreen` never has to know it exists | every new control below |
| **One size for one role** | 96 means "secondary, always there"; there is no third disc size | see the size ladder |

### The size ladder

| Role | Size (reference units) | Type | Examples |
|---|---|---|---|
| Primary disc | **120 x 120** | Simple | panel close buttons |
| Secondary disc | **96 x 96** | Simple | HUD mute, plot hint |
| In-button glyph | **84 x 84** | Simple | `icon_book`, `reward_badge` |
| Chip icon | **64 x 64** | Simple | HUD points and coins |
| Primary wide button | **560 x 140** | Sliced | Learn and Play, Next |
| Secondary wide button | **560 x 132** | Sliced | My Badges |
| List / answer row | **800-860 x 120-132** | Sliced | quiz choices, badge rows |
| Cell | **180 x 200** | Sliced | seed packets |
| Unit | **320 x 320** | Simple | a garden plot |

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
| `BadgesButton` | (0.5,0) | (0.5,0.5) | (0, 278) | (560, 132) | **-748 .. -616** |
| `MessagePanel` | (0.5,0) | (0.5,0.5) | (0, 110) | (760, 140) | **-920 .. -780** |

`PlotFx`, `QuizPanel`, `BadgesPanel` and `AchievementToast` are full-screen
stretches and take no position. **Build order is unchanged and is load-bearing**
(ARCHITECTURE.md §3): HUD, SeedPicker, GardenGrid, MessagePanel, LearnButton,
BadgesButton, PlotFx, QuizPanel, BadgesPanel, AchievementToast.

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
| Learn → Badges | 32 | 32 | 32 |
| Badges → Message | 32 | 32 | 32 |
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

### LearnButton and BadgesButton

Text-only buttons for children who are still learning to read. Both get a
glyph. `reward_badge` already exists; `icon_book` is new (§9).

| | LearnButton | BadgesButton |
|---|---|---|
| sprite | `button_green`, Sliced | `button_orange`, Sliced |
| anchor / pivot | (0.5,0) / (0.5,0.5) | (0.5,0) / (0.5,0.5) |
| anchoredPosition | (0, 446) | (0, 278) |
| sizeDelta | (560, 140) | (560, 132) |
| icon | `icon_book`, anchor (0,0.5), pos (86,0), size (84,84), Simple, `preserveAspect`, raycast off | `reward_badge`, same geometry |
| label rect | offsetMin (148, 16), offsetMax (-32, -16) | offsetMin (148, 14), offsetMax (-32, -14) |
| label | TMP **48**, Center, Ink, **"Learn and Play"** | TMP **48**, Center, Ink, "My Badges" |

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

No change. It must stay between `BadgesButton` and `QuizPanel` in sibling order
so drops and coins fly over the garden and under an open panel.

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
| Learn / Badges | 560 x 140 | 394 x 98 | 262 x 66 | 250 x 63 | above 64 dp |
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

**Deuteranopia:** the only genuinely converging pair in the build is
green-vs-orange — Learn vs Badges, and `mark_correct` vs `mark_wrong`. Both
carry a distinct glyph and distinct words, so neither depends on the hue. Water
blue survives deuteranopia intact, which is why the water meter is safe as a
single-hue magnitude bar.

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

**No C# in `LGH.Core` changes, so no EditMode test changes.** Everything here is
presentation. The one runtime rule anywhere near it — that growth accrues only
while a plant is watered and weeds are below the stall threshold — is untouched;
this pass makes that rule *more* visible, not less, by making the water meter
legible for the first time.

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

5. **The quiz and badge cards are nearly full-bleed on a tall phone.** At 940
   and 960 wide on a 966-unit canvas they leave 13 and 3 units of margin. This
   is pre-existing and nothing overflows, but if it looks wrong on a device,
   both cards can drop to 900 without touching any of the vertical arithmetic.

---

See also: [ART.md](ART.md) for how a sprite is made,
[ARCHITECTURE.md](ARCHITECTURE.md) §3 for the scene hierarchy and why panels are
built last, and [NEXT_TASKS.md](NEXT_TASKS.md) for the Progress panel and Main
Menu this document's language should be extended to when they are built.
