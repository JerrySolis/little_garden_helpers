# Tools v1: three tools, tiers as the upgrades

What each garden tool does at each tier, what the child sees when it acts, and
the two sprites it needs. Answers GitHub issue #3 (LGH-3,
`docs/FEATURE_ISSUES.md` §LGH-3). Unblocks LGH-6 (Core tool effects), LGH-10
(tool feedback) and LGH-12 (art pass).

**Why a new file.** `ECONOMY.md` scopes tool effects out of itself (lines 9-10,
"no tool effects beyond the one number the economy needs"), `GROWTH.md` is the
growth rule that tools are forbidden to touch, and this spec spans a Core rule,
the feedback layer and sprites — the same footprint as `LESSONS.md` and
`PROFILES.md`. **Prices are not repeated as authority here**: they are copied
from `ECONOMY.md` §1.2 (S1-S4) for convenience, and if the two ever disagree,
`ECONOMY.md` wins.

**Ground truth.** Tree `feature-lgh-3-tools-spec`, created from
`feature-lgh-1-economy-design` @ `2f53037`. Paths are relative to
`src/LittleGardenHelpers/Assets/_Project/`. Audience ages 6-12, Grade 3 reading
level (D0, fixed 2026-09-13). Pending decisions D14-D17 read as recommended in
issue #1 (build after the defence; NPC market; seeds free; upgrades are tool
tiers).

---

## 0. The one sentence

> **A tool makes one tap do the work of several taps the child could already
> make. It never does work the child did not tap for, and it never changes how
> a plant grows.**

Loop position: *plant → water → weed → wait → harvest → sell → **buy a tool** →
the same chores take fewer taps → plant again.* Tools shorten the child's
hands' part of the loop; the *wait* is untouchable (locked constraint 5).

---

## 1. The table Kai builds LGH-6 from

Tier is an `int` per tool, starting at 1. Every profile owns all three tools at
T1 from the start (`ECONOMY.md` S0), so "not owned" only ever means "a higher
tier not bought yet".

| Tool id | Tier | Price (ECONOMY) | Requires | Effect constant | Value | What one tap does |
|---|---|---|---|---|---|---|
| `can` | 1 | 0, owned | — | `CanPlotsPerWaterTap` | **1** | waters the tapped plot (today's behaviour) |
| `can` | 2 | **30** (S2) | — | `CanPlotsPerWaterTap` | **2** | waters the tapped plot **+ 1** other thirsty plot (§2.1) |
| `can` | 3 | **100** (S4) | can T2 | `CanPlotsPerWaterTap` | **all plots (4)** | waters the tapped plot **+ every** other thirsty plot |
| `glove` | 1 | 0, owned | — | `GloveWeedsPerPull` | **1** | pulls 1 weed from the tapped plot (today) |
| `glove` | 2 | **10** (S1) | — | `GloveWeedsPerPull` | **2** | pulls up to 2 weeds from the tapped plot |
| `basket` | 1 | 0, owned | — | `BasketLongCropSellBonus` | **0** | nothing extra |
| `basket` | 2 | **60** (S3) | — | `BasketLongCropSellBonus` | **+5 coins** | each okra, tomato or eggplant **sold** pays +5; pechay +0 (E10) |

**Max tier:** can **3**, glove **2**, basket **2**. Four purchases, 200 coins,
exactly `ECONOMY.md`'s sink.

As engine-free data in `Scripts/Core/` (a new `ToolTable.cs`, next to LGH-5's
`EconomyTable`):

```csharp
public enum ToolId { Can, Glove, Basket }

public static class ToolTable
{
    public const int AllPlots = int.MaxValue;               // "every plot", not a magic 4
    public static readonly int[] CanPlotsPerWaterTap = { 1, 2, AllPlots }; // index = tier - 1
    public static readonly int[] GloveWeedsPerPull   = { 1, 2 };
    // Basket T2's +5 is EconomyTable.BasketBonus (ECONOMY.md E10). Read it, never copy it.
    public static int MaxTier(ToolId id) => id == ToolId.Can ? 3 : 2;
    public static int Clamp(ToolId id, int savedTier);      // <1 or missing -> 1; > max -> max
}
```

Tier storage is `OwnedTools` (the shop ids bought) in `SaveData` v3 (LGH-8, reordered by D23;
per profile); the tier is derived from it, per [LEVELS.md](LEVELS.md) §10 and
LGH-5's `Scripts/Core/OwnedTools.cs`. (An earlier draft stored `ToolTiers`.) `Clamp`
makes a hand-edited or corrupt save safe: tier 0 plays as T1, tier 9 as max. A
save with can T3 and no record of T2 plays as T3 (T3 implies T2; `Buy` already
refuses T3 without T2, `ECONOMY.md` S4).

"All plots" is 4 today and stays 4: plots are never bought or unlocked
(`ECONOMY.md` §1.2, D17), so the child-facing claim "waters all your plants"
is true without a number.

---

## 2. The rules, exactly

### 2.1 What triggers a tool

`GardenService.Tap` keeps its one-tap priority unchanged — **harvest, then
weed, then water** (`Scripts/Core/GardenService.cs:69-89`). There is still no
tool selection and no plot selection (`docs/UI.md:44`).

- The **can** acts only when the **tapped** plot resolves to `Watered`.
- The **glove** acts only when the tapped plot resolves to `Weeded`.
- The **basket** acts only at a **sale** (LGH-5's `Sell`), never at a harvest.
- A tap that resolves to `Planted`, `Harvested` or `StillGrowing` uses no tool
  and spills nowhere, whatever the tiers.

**Why the tapped plot must want water.** The hint icon promises what the tap
will do (`GardenService.NextAction`, `:98-111`). If a can T3 fired from a tap on
a wet plot, that plot would show no hint and still do something — the hint would
stop telling the truth. The child with a can T3 taps any plot showing the water
drop, and every thirsty plant is watered.

### 2.2 Watering can: which plots it reaches

On a tap that resolves to `Watered` on plot `p`:

1. Water plot `p` exactly as today (`GardenActions.Water`, `:40-47`).
2. Build the **candidate list**: every *other* plot that has a plant whose
   definition is known, after `GrowthSimulator.Advance(plant, def, nowUnix)`, with
   - `IsHarvestable == false`, and
   - `WaterLevel01 < GardenActions.WaterTopUpThreshold` (0.9, `:16`).
   Weeds are **not** checked: a weedy plant is a candidate.
3. **Order** candidates driest first (ascending `WaterLevel01`); ties go to the
   lower `PlotIndex`.
4. Take the first `CanPlotsPerWaterTap[tier-1] - 1` (T1 0, T2 1, T3 all) and
   call `GardenActions.Water` on each. Nothing else about those plots changes:
   **weeds stay, stage stays, nothing is planted, nothing is harvested.**

Driest first because the driest plant is the one closest to stalling; it is
also what a child would water first.

### 2.3 Glove: how many weeds

On a tap that resolves to `Weeded` on plot `p`:
`pulled = min(GloveWeedsPerPull[tier-1], WeedCount)`; `WeedCount -= pulled`.
Same plot only; never spills; never waters, even if the pull leaves 0 weeds on
a dry plant (the next tap waters — the hint will say so).

Weeds cap at `MaxWeedsBeforeStall + 2 = 5` (`GrowthSimulator.cs:94`), so a
neglected plot clears in **5 taps at T1, 3 at T2**.

### 2.4 Basket: the sale bonus

`coins = count x (price + (isLongCrop ? BasketLongCropSellBonus[tier-1] : 0))`,
where long crop = okra, tomato, eggplant. Decided here because `ECONOMY.md`
leaves it open:

- The bonus uses the basket tier **at the moment of sale**. An item harvested
  before the basket was bought still earns it. No per-item tag, no schema field.
- "Sell all" (if LGH-2 adds it) pays exactly `count x (price + 5)`.
- The bonus goes through the one coin choke-point, so `Stats.CoinsEarned`
  includes it (`ECONOMY.md` §11).
- The harvest tap is unchanged at every basket tier: +20 points, +1 item,
  0 coins (`ECONOMY.md` §2). **No XP or points bonus exists** (§8, conflict 1).

### 2.5 Points and stats: per plant, not per tap

| Event | Points | Stat |
|---|---|---|
| each plot a can tap actually waters | `PointsPerWatering` (2) **each** | `Stats.Watered++` each |
| each weed a glove tap pulls | `PointsPerWeedRemoved` (3) **each** | `Stats.Weeded++` each |
| basket bonus | 0 | coins only |

**Why per plant.** Badges count `Stats.Watered` and `Stats.Weeded`
(`Achievements.cs`). Counting per tap would make buying a tool *slow down* a
child's badges — a purchase that punishes. Per plant also keeps the rule "points
reward care": a can T3 tap on four thirsty plants earns 8 points, the same 8 as
four T1 taps. A can T3 tap can move `Stats.Watered` by 4 at once; badges
unlock on `Progress >= Target` (`Achievements.cs:90`), so 9 → 13 still unlocks
a 10-waterings badge. Points are not coins, so `ECONOMY.md` is untouched. Handed to
LGH-4: points per *tap* rise with tools (up to 8 for a can T3 tap, 6 for a glove
T2 tap), but points per *hour* do not, because how often a plant needs water or
weeding is set by `PlantDefinition`, which no tool touches.

### 2.6 The result the UI needs

Do **not** add members to `PlotAction`: `GardenPlotView.RefreshHint` indexes
`hintSprites[(int)nextAction]` (`GardenPlotView.cs:196`) and `MainMenuScreen`
maps it too (`:371-374`). Return a richer result instead, allocation-free:

```csharp
public struct TapResult
{
    public PlotAction Action;   // unchanged meaning, still drives hint + sound
    public int WateredMask;     // bit i set = plot i was watered this tap (includes the tapped plot)
    public int WateredCount;    // popcount of WateredMask, 0..4
    public int WeedsPulled;     // 0..2
}

// New: reads tiers from the owned shop ids (OwnedTools; persisted by LGH-8).
// As built in LGH-6 the tap takes `OwnedTools owned` rather than a SaveData profile.
public static TapResult TapWithTools(SaveData profile, int plotIndex,
    IPlantCatalogue catalogue, string seedId, long nowUnix);

// Kept: returns TapWithTools(...).Action with every tier treated as 1, so every
// existing GardenServiceTests case passes unchanged.
public static PlotAction Tap(...);
```

Plot count is 4, so an `int` mask is enough and costs nothing to copy.

---

## 3. Every state

### 3.1 Tier states (shop and pips; LGH-2 owns the row layout)

| Tool | T1 (start) | T2 owned | T3 owned (max) |
|---|---|---|---|
| Glove | 1 empty pip | **1 filled pip = max** | — |
| Can | 2 empty pips | 1 filled, 1 empty | **2 filled = max** |
| Basket | 1 empty pip | **1 filled pip = max** | — |

**Max tier is "every pip filled"**, the same reading for a 1-pip and a 2-pip
tool. No word "MAX" is drawn or needed. A tier not yet bought is always visible
as an empty pip, so the child can see there is more, without being pushed to it
(no badge, no glow, no nag — `ECONOMY.md` §10).

Can T3 locked behind T2: the second pip stays empty and the shop row shows its
price and the requirement (LGH-2 designs how; `ECONOMY.md` §7.1).

### 3.2 A can T3 tap, garden in mixed states

Tap on plot 0. Water levels are after `Advance` to `nowUnix`.

| Plot | State | Candidate? | After the tap | Points |
|---|---|---|---|---|
| **0 (tapped)** | dry 0.30, no weeds | — resolves `Watered` | water 1.0 | +2 |
| 1 | wet 0.95 | no, ≥ 0.9 | unchanged | 0 |
| 2 | empty soil | no, no plant | **still empty; never planted** | 0 |
| 3 | ripe, water 0.10 | no, harvestable | **still ripe; never harvested** | 0 |

Result: `WateredCount 1`, message "Nice watering!". The other cases, each
swapped into plot 1-3:

| Plot state | Candidate? | After the tap | Points |
|---|---|---|---|
| dry 0.20, **2 weeds** | yes | water 1.0, **weeds still 2**, weed hint still shows | +2 |
| dry 0.00, **3 weeds (stalled)** | yes | water 1.0, weeds 3 — **still stalled**; `EffectiveGrowthSeconds` stays 0 until the child weeds (`GrowthSimulator.cs:50`) | +2 |
| 0.89 | yes | water 1.0 | +2 |
| exactly 0.90 | no | unchanged (refused-tap threshold, unchanged) | 0 |
| plant whose crop was removed from the catalogue | no | unchanged | 0 |

The stalled row is the tool law made visible: the best can in the game cannot
rescue a weed-choked plant. Watering alone never saves it (`GROWTH.md` §1).

**The tap on plot 0 itself in other states, can T3 owned:**

| Tapped plot | Resolves | Can fires? |
|---|---|---|
| ripe | `Harvested` | no — harvest only |
| weedy (any water) | `Weeded` | no — the glove acts; the next tap waters |
| wet ≥ 0.9, no weeds | `StillGrowing` | no — nothing happens, as today |
| empty | `Planted` (planting sets water to 1) | no |
| dry, no weeds, **all four dry** | `Watered` | yes — `WateredCount 4` at T3, 2 at T2 |

**Can T2**, tapped plot 0 dry, plots 1/2/3 at 0.50 / 0.20 / 0.20: reaches
**plot 2** (driest, tie to the lower index). Plots 1 and 3 keep their hints.

### 3.3 Glove T2

| Weeds before | Taps to clear at T1 / T2 | T2 tap result | Sprite change |
|---|---|---|---|
| 1 | 1 / 1 | pulls 1 | weed → none |
| 2 | 2 / 1 | pulls 2 | weed → none |
| 3 | 3 / 2 | pulls 2, leaves 1 | patch → single weed |
| 5 (cap) | 5 / 3 | 2, 2, 1 | patch → patch → single → none |

### 3.4 The rest

| State | Behaviour |
|---|---|
| App closed, any tiers | **No tool acts while away.** There is no sprinkler, no auto-weeder, no "the can waters on its own". Tools act only inside a tap. |
| Child taps faster than the feedback | Rules resolve per tap; the pool steals the oldest particle (`FeedbackLayer.cs:171-186`), a tap is never lost |
| Migrated v3 profile | All tiers read as 1 (`Clamp`) until bought |
| Tool just bought, still 0 coins | The next tap uses the new tier; nothing else is required |
| Offline | Nothing here needs a network |

---

## 4. The tool law, per tool

The law (issue #1): tools act on action economy, never on growth time. No tool,
tier or upgrade may modify `GrowthSimulator` inputs or `PlantDefinition` stage,
dry-out or weed values, or reduce the effective growth seconds a crop needs.

**Watering can.** The can changes *which plots* `GardenActions.Water` is called
on in one tap. It calls the same method, with the same 0.9 threshold, setting
the same `WaterLevel01 = 1f` a T1 tap sets. It never reads or writes
`StageIndex`, `SecondsIntoStage`, `WeedCount`, `SecondsTowardNextWeed` or any
`PlantDefinition` field, and it passes nothing new to `GrowthSimulator`. A
watered plant drains at its crop's own `WaterDecayPerSecond`, and a stalled
plant stays stalled (§3.2). It speeds up the child's hands: two or four plants
watered for one tap.

**Glove.** The glove changes *how many times* `WeedCount--` happens in one tap,
at most 2, on the plot the child tapped. It does not change
`WeedSpawnIntervalSeconds`, `MaxWeedsBeforeStall`, the weed cap, or the stall
check at `GrowthSimulator.cs:50`. Weeds sprout at exactly the same rate with
every glove. It speeds up the child's hands: two weeds for one tap.

**Basket.** The basket changes the coins a sale pays. It is not called from
`GardenService.Tap` or anything that touches a `PlantState`; it cannot reach
growth at all. It speeds up the child's shopping, not the plant.

**None of the three** adds a parameter to `GrowthSimulator.Advance`, a field to
`PlantDefinition`, or a branch inside `GrowthSimulator`. Tool code lives in
`GardenService` / `GardenActions` composition (LGH-6 AC).

### 4.1 Tests that make the law a fact (LGH-6)

| Test | Asserts |
|---|---|
| **`ToolLaw_EffectiveGrowthUnchanged_AllToolsMax`** (the named test) | for identical `PlantState` + `PlantDefinition` + `nowUnix`, `Advance` output with every tool at max tier equals the output with every tool at T1 |
| `ToolLaw_GrowthSimulatorHasNoToolInput` | reflection: no `GrowthSimulator` method and no `PlantDefinition` field has a type or name from `ToolId` / `OwnedTools` |
| `CropAssetTests` G > max(D, S) | passes **untouched** (no tool data in crop assets) |
| `Can_Spill_NeverChangesStageWeedsOrPlanting` | after any can tap, every plot's `StageIndex`, `SecondsIntoStage`, `WeedCount`, `IsHarvestable` and plant presence equal the Advance-only control |
| `Can_T3_FourThirsty_WatersFour_Pays8` | 4 plots < 0.9: `WateredCount 4`, points +8, `Stats.Watered +4` |
| `Can_T3_StalledPlot_StaysStalled` | 3 weeds + dry: watered, and a further `Advance` of 1 h banks 0 growth seconds |
| `Can_Spill_SkipsWetEmptyRipe` | §3.2 first table exactly |
| `Can_T2_DriestFirst_TieLowerIndex` | §3.2 can T2 example reaches plot 2 |
| `Can_DoesNotFire_OnWeededHarvestedPlantedStillGrowing` | `WateredCount` 0 for those actions at T3 |
| `Glove_T2_PullsMinOf2AndCount` | §3.3 table; never waters |
| `Basket_T2_LongCropsPlus5_PechayZero_AtSaleTime` | okra 20, tomato 25, eggplant 35, pechay 1; item harvested before purchase earns it |
| `ToolTable_ClampsCorruptTiers` | 0 → 1, 9 → max |
| `Tap_LegacySignature_UnchangedAtT1` | every existing `GardenServiceTests` case passes |

---

## 5. What the child sees (LGH-10)

Principle: the **count is the channel**. One plant watered looks like one
splash; four watered looks like four. The child learns what the can does by
seeing it, not by being told (issue #3's "without being told").

All feedback starts **in the tap frame** (< 100 ms), reuses `FeedbackLayer`,
and adds no new particle system.

| Action | Plot(s) | FeedbackLayer | Message card (TMP 40, fits 36 chars, `UI.md:522`) | Sound |
|---|---|---|---|---|
| Can, 1 plot | tapped plot `PlayPop` | `PlayDrops` on it (3 drops) | "Nice watering!" (today) | `Water` once |
| Can, 2-4 plots | **every** watered plot `PlayPop`, same frame | `PlayDrops` on **every** watered plot | **"You watered 2 plants!"** / "…4 plants!" (21 chars) | `Water` **once** per tap |
| Glove, 1 weed | no pop (today's deliberate choice, `GardenScreen.cs:351`) | **new** `PlayWeedPull(from, 1)` | "Weed pulled!" (today) | `Weed` once |
| Glove, 2 weeds | no pop | `PlayWeedPull(from, 2)` | **"2 weeds pulled!"** (15 chars) | `Weed` once |
| Basket T2 sale | — (market row) | base sale coin **+ 1 extra coin** from the basket icon, same frame | row shows price and a "+5" beside `tool_basket` | sale sound once |

Sounds once per tap, not per plot: four overlapping splashes on a tablet
speaker is noise, and audio is never the only channel here.

### 5.1 `FeedbackLayer` changes, in numbers

| Change | Value | Why |
|---|---|---|
| `poolSize` (`FeedbackLayer.cs:41`) | **12 → 16** | a can T3 tap is 12 drops, exactly the old pool; a harvest in the same second would steal drops |
| new `[SerializeField] Sprite weedSprite` | `ArtPack.Load("weed")`, wired by `SampleGardenBuilder.BuildFeedbackLayer` (`:1261`) | the pulled weed is the thing the child just removed |
| new `PlayWeedPull(Vector2 from, int count)` | count 1: one particle at `from + (0, 40)`; count 2: two at `from + (±48, 40)`. Rise **150** units, life **0.45 s**, end scale **0.6**, no arc, existing ease-out and fade | the weeds visibly leave the plot; two weeds = two particles |
| can spill in `GardenScreen.PlayFeedback` | loop `WateredMask` bits: `PlotAt(i).PlayPop()` + `PlayDrops(ToLocal(plot i))` | reuses both existing calls; no new method |
| stagger between plots | **none** (recommended A) | all four plots splash at once; the layer has no delay mechanism and a stagger is not needed to read cause and effect |

**Variant B, not recommended:** a 60 ms stagger per extra plot in reach order.
Costs a `Delay` field on `Particle` and on the plot pop (about 15 lines), shows
"water travelling" to the driest plot. Build it only if the playtest shows
children not noticing the other plots were watered.

Basket feedback belongs to the market row (LGH-2 designs, LGH-9 builds). The
contract from this spec: **the bonus is seen as its own coin and its own "+5",
next to the basket, never folded silently into the price.** If the market panel
is not on the garden canvas, LGH-2 picks the coin target.

**Nothing in the garden HUD changes.** No tool icon, no tier display: the HUD
has 24 units of slack (`FEATURE_ISSUES.md` LGH-11). The splashes are the
reminder.

---

## 6. Sprite plan (LGH-12)

**Reused, unchanged:** `tool_watering_can`, `tool_glove`, `tool_basket`
(`Art/Pack/Tools/`), `weed` (for `PlayWeedPull`), `icon_water_drop`/drops and
`reward_coin` (already in `FeedbackLayer`). `tool_trowel` and `tool_seed_packet`
stay in the pack with no tier (planting is free and untiered).

**New, `[S]`: two sprites, composited in uGUI, not baked per tier.**
**Not in the pack yet:** this spec adds no sprite entry, builds nothing and
generates no PNG. LGH-12 pastes the code below, runs an unfiltered
`node build-art.mjs --sheet`, and updates `ART.md`'s counts (Tools 5 → 7,
80 → 82 sprites). The PNGs then go through Git LFS.

| Sprite | Group | Authoring | Export | Body |
|---|---|---|---|---|
| `tier_pip_on` | Tools | 512 x 512 | **128 px** | `cream` disc r 230, INK outline; `gold` star r 196, INK outline |
| `tier_pip_off` | Tools | 512 x 512 | **128 px** | same disc; `creamDark` star socket, **no** outline |

No new palette colours (`cream`, `creamDark`, `gold`, `INK` all exist). No
drawn text, no `<svg:text>`. Two sprites instead of seven tier variants keeps
the atlas small and means a future tier is a layout change, not new art.

Paste-ready for `tools/art/sprites/icons.mjs` (already imports `circle`, `star`,
`at`, `stack`, `OUTLINE`):

```js
// Tier pips sit at about a third of the tool icon's size, so they carry 2.4x
// OUTLINE to land at the same on-screen line weight as the icon beside them.
const pipDisc = circle(M, M, 230, { fill: C.cream, sw: OUTLINE * 2.4 });
{ name: 'tier_pip_on', group: 'Tools', note: 'Tool tier bought - filled star pip', w: S, h: S, out: 128,
  body: stack(pipDisc, at(M, M + 14, 0, 1, star(196, { fill: C.gold, sw: OUTLINE * 2.4 }))) },
{ name: 'tier_pip_off', group: 'Tools', note: 'Tool tier not bought yet - empty pip', w: S, h: S, out: 128,
  body: stack(pipDisc, at(M, M + 14, 0, 1, star(196, { fill: C.creamDark, stroke: null }))) },
```

**Why a thicker outline is not a break of the one-`OUTLINE` rule.** The rule
exists so sprites shown *together* carry the same on-screen line. A 120-unit
tool icon draws its line at 120 x 10/512 = 2.3 px; a 40-unit pip at `OUTLINE`
would draw 0.8 px and vanish. At 2.4x it draws 1.9 px. The hint discs already
set the precedent at 1.4x.

### 6.1 Layout contract (the numbers LGH-2 places)

**Superseded by LGH-2 (UI.md §6.10): the shop row icon is 160 x 160 units and
the pip 52 x 52.** The values below were written against an assumed 120 icon /
40 pip; apply icon / 3 and UI.md §6.10 wins on any number that differs.

| Element | Value |
|---|---|
| Pip | **40 x 40** units, `Image`, `preserveAspect`, raycast off |
| Pip row | anchored to the icon's **bottom-right**, overhanging by **8** units right and down |
| Gap between pips | **4** units |
| Slots per tool | can **2**, glove **1**, basket **1** (slots = max tier - 1) |
| Filled pips | tier - 1, filled from the left |

Pips are status, not buttons: the whole shop row is the touch target (LGH-2),
so the 40-unit pip never needs 48 dp.

### 6.2 Verified at true size

Rendered with the real `icons.mjs` tool bodies, the real palette and `svg.mjs`,
on `cream`, all seven states in a row (glove T1, T2; can T1, T2, T3; basket T1,
T2), at 1.0 (reference) and **0.703 (an 800 x 1280 tablet's real pixels: icon
84 px, pip 28 px)**, plus greyscale and a deuteranopia simulation (Machado 2009).
Preview script and PNGs are scratch, not committed.

- **At 28 px** the filled star reads as a star and the empty pip reads as an
  empty ring; T1 / T2 / T3 of the can are distinguishable at a glance.
- **A bare star without the disc (rejected variant B)** was bigger, but the
  empty `creamDark` star on a cream row nearly disappeared, so "there is another
  tier" was lost. The disc keeps the empty slot visible at 11.7:1.
- **Greyscale:** filled vs empty is carried by the **INK-outlined star shape**
  (present vs absent), not by gold vs cream (1.46:1). Holds.
- **Deuteranopia:** gold shifts to yellow-olive, still outlined; no state pair
  changes.

---

## 7. Checks

### 7.1 Contrast (WCAG 2.x relative luminance)

| Pair | Ratio | Target | Pass |
|---|---|---|---|
| pip disc outline INK on `cream` row | **11.72:1** | 3:1 UI | yes |
| filled star outline INK on `gold` fill | **8.04:1** | 3:1 UI | yes |
| `gold` star on `cream` disc (fill only) | 1.46:1 | — | not relied on; shape carries it |
| empty socket `creamDark` on `cream` | 1.30:1 | — | deliberately recessive; the ring carries the slot |
| message card text | unchanged (`UI.md` §4) | 4.5:1 | yes, no colour change |

### 7.2 Colour is never the only channel

| State pair | Channel besides colour |
|---|---|
| tier bought / not bought | outlined star present / absent |
| max / not max | every slot filled / an empty slot remains |
| 1 plot watered / 4 watered | number of splashes and pops; number in the message |
| 1 weed pulled / 2 | number of rising weeds; number in the message; weed chip count |
| basket bonus | a separate "+5" and a separate coin |

### 7.3 Touch targets

Nothing new is tappable in the garden. Plots are unchanged at 320 units
(`UI.md` §2). The pips are not targets. The shop row is LGH-2's and
inherits `UI.md`'s 64 dp primary floor.

### 7.4 Performance (i3 / 4 GB, 16 ms mid tablet, 33 ms floor)

| Cost | Size |
|---|---|
| Pool 12 → 16 | 4 more pooled `Image`s, created once in `Awake`, 0 GC per tap |
| Can T3 tap | 12 drops + 4 plot pops in one frame, on the nested FX canvas, no layout rebuild |
| Glove T2 | 2 particles |
| `weed` sprite on the FX canvas | +1 draw call unless it shares an atlas with `icon_water_drop` / `reward_coin`; put it in the same UI atlas |
| Core rule | one pass over 4 plots per water tap, no allocation (`WateredMask` is an int) |
| Pips | 2 sprites, 128 px each (~130 KB uncompressed together), static |

LGH-10 records ms/frame and GC allocations in the Profiler for a can T3 tap on
four thirsty plots with a harvest in the same second.

---

## 8. Conflicts with issue #3's text, and how they were resolved

1. **Basket.** Issue #3 says "Basket tiers: harvest coin/XP bonus". `ECONOMY.md`
   E10 and S3 (delivered later, PR #13) say **+5 coins per long crop sold, 0 on
   pechay, 0 points**, and `ECONOMY.md` lines 96-98 forbid LGH-3 changing that.
   **Resolved to `ECONOMY.md`:** the bonus is at the sale, coins only, and the
   harvest tap pays exactly the same at every basket tier. There is no XP bonus.
   Issue #3 should be edited to match (Tala).
2. **"Basket tiers" (plural).** Only one paid basket tier exists (T2). Max tier
   2. Not a design gap: a T3 basket would be a second coin source and would
   re-open `ECONOMY.md` §9.
3. **Watering can and glove.** 1 → 2 → all 4 and 1 → 2 match issue #3, the brief
   and `ECONOMY.md` S1, S2, S4. No conflict.
4. **"Tier prices from the economy table."** Copied from S1-S4 unchanged.

### 8.1 Did the spec prove a price wrong? No. One note.

- **Can T3's marginal value is small.** With 4 plots, T2 already waters the
  garden in 2 taps; T3 makes it 1. That is one tap saved per watering round, for
  100 coins, against T2's two taps for 30. `ECONOMY.md` §5 prices it as "the
  finish line", and nothing else competes for coins once the other three are
  bought, so it is **not wrong** — it is a trophy with a small real effect.
  Recorded so nobody "discovers" it later. **No change proposed.** If the
  playtest shows children who own T2 never saving for T3, that is acceptable:
  nothing is lost by not owning it.
- Glove T2 at 10 matches the most frequent chore (two weeds per long plot per
  day, `GROWTH.md` §2): clearing a 3-weed patch goes from 3 taps to 2.
- Basket T2 at 60: +5 per long crop, so it pays for itself after 12 long-crop
  sales, about a week and a half of daily play (`ECONOMY.md` §9.1 week two).

---

## 9. ISO/IEC 25010

| Sub-characteristic | Decision that carries it |
|---|---|
| **Learnability** | No tool selection is added; the one-tap rule and the hint icon keep their meaning at every tier (§2.1). A new tool is learned by seeing four splashes instead of one (§5), not from a text box |
| **Operability** | Watering a 4-plot garden goes from 4 taps to 2 (T2) to 1 (T3); a 5-weed patch from 5 taps to 3. Fewer repeated taps for small, sticky hands |
| **User-error protection** | A tool can never plant, harvest, or do anything the tapped plot's hint did not promise (§3.2). No tool effect can be lost, expire or be undone; nothing to confirm on use |
| **User interface aesthetics** | Two pip sprites in the pack's palette and line weight; one layout rule for all three tools; "every slot filled" means max everywhere |
| **Accessibility** | Tier carried by shape (outlined star vs empty ring), verified in greyscale and deuteranopia at 28 px; counts carried by number of splashes and by the message; sound never the only channel |
| **Functional appropriateness** | The can cannot rescue a weed-choked plant and the glove cannot water: the tools reinforce, rather than bypass, the rule that a plant needs *both* water and weeding (§3.2 stalled row) |
| **Appropriateness recognisability** | Each tool changes exactly one verb the child already knows (water, weed, sell) |
| **Performance efficiency** | 0 GC per tap, pool 16, one frame of extra particles; profiled in LGH-10 |
| **Maintainability: testability** | The tool law is 13 EditMode tests, one by name (§4.1), not a promise |

**Measures for the first tools playtest** (post-defence under D14):

- Unprompted discovery: after buying can T2, *does the child say or show that
  two plants got watered?* Target 4 of 5 children within three water taps.
- Pip reading: show the shop, ask *"Which tool can still get better?"* (point,
  don't read). Target 4 of 5 point at an empty pip.
- Tap count per session before and after can T3, from a debug counter: the drop
  should be visible, and harvests per session should **not** rise for the same
  care — if they do, something is touching growth.
- Teacher item, mapped to functional appropriateness: *"The tools make the work
  faster, but the plants still need proper care."*

---

## 10. Requires manuscript revision

- **None new.** Tools, tiers and a shop are already registered as R15 / R16
  (`ECONOMY.md` §13; nothing in the approved manuscript claims upgrades). This
  spec touches none of locked constraints 1-7: growth is untouched, nothing acts
  while the app is closed, everything is offline, no real money.
- **One check for the student team** (the manuscript could not be read from this
  machine): issue #3's outcome phrase is "garden tools to fasten farming". If
  that wording, or anything like "tools that speed up growth", is in Ch. I or
  Ch. III, it must be read as *the child's farming work*, not the plants'. Cost:
  `[S]` — a one-line clarification or footnote, only if the text implies faster
  growth. If it does and is not clarified, a panellist can set it against the
  growth claim.

---

## 11. Open questions, and what to playtest first

1. **Can T3 from a wet plot (for Jerry / playtest).** §2.1 fires the can only
   from a tap on a plot that wants water, to keep the hint honest. A child with
   can T3 who taps a *wet* plot while two others are dry gets nothing. Watch for
   it; the fallback (any tap on a planted plot waters every thirsty plot) is a
   one-line rule change plus a hint change, and is not recommended before the
   evidence.
2. **Star pips vs the points star.** `reward_star` means *points* in the HUD. A
   gold star on a tool could read as "this tool gives points". The disc and the
   small size separate them, and "stars as a rating" is familiar to children;
   the pip-reading measure in §9 checks it. Fallback: a filled gold dot pip,
   same layout, one sprite body change.
3. **LGH-2's icon size.** Settled: UI.md §6.10 uses a 160 icon with 52 pips (§6.1).
4. **`ECONOMY.md` §1.2's "effect owned by LGH-3" column** can link here once
   PR #13 is merged; not edited in this branch to avoid merge noise.

**Playtest first:** a profile with can T2 bought and all four plots thirsty,
and one instruction: *"Your plants are thirsty."* Count taps to water all four,
and ask the child to teach a puppet what the new can does.
