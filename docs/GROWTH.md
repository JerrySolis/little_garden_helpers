# Growth, care and daily jobs

What a real growth cycle is, in numbers a developer can type in; the daily
challenges that hang off it; and a one-page sheet for the five decisions in
[NEXT_TASKS.md](NEXT_TASKS.md) §4 plus the profiles question in §5.

This document answers [NEXT_TASKS.md](NEXT_TASKS.md) §2 and the third item of
§3. It takes option **(c)** — Pechay stays a fast demo crop, the other three
move to hours-to-a-day — as given, and supplies the arithmetic, not the choice.

**Three assumptions, stated so they can be corrected**

1. **The manuscript could not be read from the machine this was written on.**
   `E:\Capstone - Miles\Documentation` was not mounted on 2026-09-10. Every
   manuscript quote below is taken from [NEXT_TASKS.md](NEXT_TASKS.md), which
   quotes the rows verbatim. Check §7 of this document against the real Ch. I
   and Ch. III before any of it is treated as settled.
2. **Audience is roughly ages 6-12, Grade 3 reading level.** Every challenge
   sentence below is 12 to 17 characters and uses words a seven-year-old owns.
   A narrower band (Grade 4-6 only) would allow longer strings and a harder
   quiz challenge; ask Jerry to confirm once and then treat it as fixed.
3. **The visit model in §2** is the load-bearing assumption of this whole
   document. If the deployment schedule differs, §2 is the section to redo.

---

## 1. The rule the numbers have to satisfy

Growth is *effective growth*: it accrues only while the plant is watered and
below the weed stall threshold (`GrowthSimulator.EffectiveGrowthSeconds`,
`Core/GrowthSimulator.cs:48`). Water drains and weeds sprout whether the plant
is growing or not.

Three quantities decide everything. For one crop:

| | Meaning | Where it lives |
|---|---|---|
| **G** | total effective growth seconds the crop needs | `stageDurationsSeconds`, summed |
| **D** | real seconds from a full meter to bone dry | `secondsToDryOut` |
| **S** | real seconds from a clean bed to a stalled one | `weedSpawnIntervalSeconds` x `maxWeedsBeforeStall` |

A plant left alone from the moment it is planted accrues effective growth for
exactly **min(D, S)** seconds and then stops for ever, because nothing in the
model refills water or pulls weeds.

[NEXT_TASKS.md](NEXT_TASKS.md) §2 asks that on a plant left alone,
`WaterLevel01` reach zero **and** `WeedCount` reach `maxWeedsBeforeStall`
before maturity. Written as arithmetic that is:

> ### **G > max(D, S)**

That is *stronger* than the literal wording, and deliberately so. It says
**watering alone cannot save the plant and weeding alone cannot save it** —
each mechanic is independently load-bearing. If only `G > min(D, S)` held, one
of the two would still be decorative, and the Alpha table's "Watering" and
"Weed Removal" rows would still test nothing.

Today no crop satisfies it. Eggplant, the slowest, is G 240 s against
max(300, 360) = 360 s, so it ripens untouched. Every crop below satisfies it,
including Pechay.

---

## 2. The constraint that actually binds: visit cadence

Botany is not the limit here. The limit is **how often a child in a Philippine
primary school opens the app**, and it is much tighter than a hobby gardener's
schedule.

### The visit model designed against

| | Assumption | Conservative reading taken where the brief is silent |
|---|---|---|
| V1 | 25 students, 5 teachers, two calendar weeks | **10 sessions**, one per weekday |
| V2 | Sessions happen in school hours | **no evening and no weekend play at all** |
| V3 | Roughly the same slot each weekday | gap **24 h, +/- 1 h** for timetable drift |
| V4 | Friday to Monday is the long gap | gap **72 h, +/- 1 h** |
| V5 | The child tends every plot at every session | waters all four, pulls every weed |

**V2 is the conservative one.** If children take tablets home, or a teacher
opens the app at the weekend, every plant does *better* than the tables below,
never worse. So the pacing is tuned for the worst realistic case and is safe
under a more generous one. If the deployment turns out to be two sessions a day
(morning and afternoon), redo §3's cumulative table with 6 h and 18 h gaps —
nothing else in this document changes.

### What the model forces

- **D must be comfortably above 25 h.** If a plant dries out overnight it
  stalls before the child can possibly return, growth becomes "D per visit",
  and a child who did everything right is punished by the timetable. The
  roadmap's own warning — *"a tomato that dries out in six hours stalls every
  night and never ripens"* — is this constraint.
- **D must be below 72 h.** If the meter survives an entire weekend, watering
  never has a consequence the beta can observe, and the acceptance rule fails
  outright on any crop short enough to harvest twice.
- **So D lands between 30 and 40 h**, i.e. "a day and a half". That gives the
  brief's target behaviour exactly: **watered Friday, a plant keeps growing
  well into the weekend; not watered by Tuesday, it is dry and stalled.**
- **S must be above 25 h too**, for the same reason: a diligent daily child
  must never be stalled by weeds, only slowed by them. With
  `maxWeedsBeforeStall = 3`, that means a weed interval of 12 h — two weeds
  waiting at each daily visit, three only if the child skips one.

---

## 3. The crop table

### 3.1 The values to type in

Replace the `Crops` tuple at `Scripts/Editor/SampleGardenBuilder.cs:79-87` and
the hard-coded `300 / 120 / 3` in `CreateCrop` (`:307-324`) with these. §3.4
says where the table should actually live. *(Line refs corrected 2026-09-12
against the tree at `ea31306` - Tala. Re-checked 2026-09-17 against
`06c0216`: §3.1 has since shipped — `Crops` already holds this table, and
`CreateCrop` reads `spec.DryOut` / `spec.WeedInterval` / `spec.MaxWeeds`
rather than hard-coding them. - Nico.)*

| Crop | order | G (cycle) | stage seconds | `secondsToDryOut` | `weedSpawnIntervalSeconds` | `maxWeedsBeforeStall` |
|---|---|---|---|---|---|---|
| **Pechay** | 0 | **3 min** | `40, 60, 80` | `120` | `50` | `3` |
| **Okra** | 1 | **44 h** | `32400, 54000, 72000` | `122400` | `43200` | `3` |
| **Tomato** | 2 | **68 h** | `50400, 82800, 111600` | `136800` | `43200` | `3` |
| **Eggplant** | 3 | **92 h** | `68400, 111600, 151200` | `108000` | `43200` | `3` |

The same table in hours, which is the form to argue from:

| Crop | stages (h) | G | D | S | max(D, S) | G > max? | margin |
|---|---|---|---|---|---|---|---|
| Pechay | 40 / 60 / 80 **s** | 180 s | 120 s | 150 s | 150 s | **yes** | 30 s |
| Okra | 9 / 15 / 20 | 44 h | 34 h | 36 h | 36 h | **yes** | 8 h |
| Tomato | 14 / 23 / 31 | 68 h | 38 h | 36 h | 38 h | **yes** | 30 h |
| Eggplant | 19 / 31 / 42 | 92 h | 30 h | 36 h | 36 h | **yes** | 56 h |

**The stage split is one shape, not three.** Every crop is roughly
**20% / 34% / 46%** of its cycle — a short germination, a longer vegetative
stretch, a longest fruiting stretch, which is the order a real crop grows in.
The percentages are approximate on purpose: each cycle is then rounded to whole
hours (whole 20-second steps for Pechay) so that it lands **4 h short of a
whole number of visits**, per §3.3. Do not try to regenerate the stage numbers
from a ratio — the four rows above are the values, and §3.4 puts them where the
tests can read them.

**`displayOrder` changes.** Pechay becomes 0, so a fresh profile opens on the
crop that can show a whole plant-water-weed-harvest loop inside one session.
The other three follow in real-world speed order. This also fixes the drift
[NEXT_TASKS.md](NEXT_TASKS.md) §2 flags: the comment at
`SampleGardenBuilder.cs:68-69` claimed "Tomato is first because it is the fast
crop", which was never true, and the tooltip at
`Scripts/Runtime/Data/PlantDefinitionAsset.cs:18-22` said "Tomato is 0 because
it grows fastest". **Both strings must change with the numbers.**
*(Done — both strings now name Pechay, at the lines cited above.)*

### 3.2 The arithmetic, per crop

Each block is the same four lines: does an untended plant fail, where does it
stop, and how much of the crop is visibly unfinished when it does.

**Pechay** — G 180 s, D 120 s, S 3 x 50 = 150 s.
- max(D, S) = 150 s. G = 180 s > 150 s. **Criterion met**, margin 30 s.
- Untended, growth stops at min(120, 150) = **120 s** — water first.
- 120 of 180 banked = 67%. Stage 0 (40) and stage 1 (60) are done, 20 s into
  an 80 s stage 2, so the plot shows `pechay_2_leafy` a quarter grown. Nobody
  can mistake it for ripe.
- Weeds still reach 3 at 150 s whether or not growth stalled — `DrainWater`
  and `AccrueWeeds` are unconditional (`GrowthSimulator.cs:83-102`).

**Okra** — G 44 h, D 34 h, S 3 x 12 = 36 h.
- max = 36 h. 44 > 36. **Criterion met**, margin 8 h (18% of the cycle).
- Untended, growth stops at min(34, 36) = **34 h** — water first.
- 34 of 44 = 77%. Stages 0 and 1 (9 + 15 = 24 h) are done, 10 h into a 20 h
  stage 2, so `okra_2_leafy` at half. This is the thinnest margin of the four
  and it is still unambiguous on screen.

**Tomato** — G 68 h, D 38 h, S 36 h.
- max = 38 h. 68 > 38. **Criterion met**, margin 30 h.
- Untended, growth stops at min(38, 36) = **36 h** — weeds first, the only
  crop where they are.
- 36 of 68 = 53%. Stage 0 (14 h) done, 22 h into a 23 h stage 1 —
  `tomato_1_sprout`, barely half a plant.

**Eggplant** — G 92 h, D 30 h, S 36 h.
- max = 36 h. 92 > 36. **Criterion met**, margin 56 h.
- Untended, growth stops at min(30, 36) = **30 h** — water first, and soonest
  of any crop, which is correct: eggplant is the crop that wants steady
  moisture.
- 30 of 92 = 33%. 11 h into a 31 h stage 1 — `eggplant_1_sprout`.

**Why D differs and S does not.** Weeds grow in soil, not in a particular
crop, so one weed clock for the whole garden is both simpler and truer; 12 h is
one number for the team to hold. Thirst genuinely differs by species, and the
order 30 / 34 / 38 is the order a teacher will expect: eggplant wants constant
moisture, young okra is shallow-rooted until it establishes, tomato is the
deepest-rooted and most forgiving.

### 3.3 What the beta calendar actually produces

Effective growth banked in each gap, under §2's model, for a child who waters
and weeds at every session:

| Gap | Real hours | Okra | Tomato | Eggplant |
|---|---|---|---|---|
| weekday | 24 | 24 (no stall: D 34 and S 36 both exceed 24) | 24 | 24 |
| weekend | 72 | **34** (dry at 34) | **36** (stalled by weeds at 36) | **30** (dry at 30) |

Cumulative, planting at session 1 (Monday of week 1):

| | Okra | Tomato | Eggplant |
|---|---|---|---|
| session 2 (Tue) | 24 | 24 | 24 |
| session 3 (Wed) | 48 | 48 | 48 |
| session 4 (Thu) | 72 | 72 | 72 |
| session 5 (Fri) | 96 | 96 | 96 |
| session 6 (Mon) | 130 | 132 | 126 |
| session 7 | 154 | 156 | 150 |
| session 8 | 178 | 180 | 174 |
| session 9 | 202 | 204 | 198 |
| session 10 (Fri) | 226 | 228 | 222 |

**First harvest, and the four hours of slack that make it safe.**

| Crop | ripe at | i.e. | found on |
|---|---|---|---|
| Okra | 44 h | 20 h into the Tue-Wed gap | **Wednesday, 4 h before the session** |
| Tomato | 68 h | 20 h into the Wed-Thu gap | **Thursday, 4 h before the session** |
| Eggplant | 92 h | 20 h into the Thu-Fri gap | **Friday, 4 h before the session** |

Each cycle is deliberately **4 h short of a whole number of visits**. A session
that runs up to four hours early still finds the crop ripe. That slack is why
the cycles are 44 / 68 / 92 and not the rounder 48 / 72 / 96 — at exactly
24N the promise "plant Monday, pick Wednesday" is a knife-edge that a
timetable change breaks.

**Harvests over the whole beta**, replanting the same plot each time: Okra 4,
Tomato 3, Eggplant 2, Pechay unlimited. One plot of each crop yields nine
long-crop harvests over ten sessions — ample data for the Beta table's "Plant
Growth" and "Harvesting" rows.

**The brief's two sentences, made concrete.**
- *"Survives a weekend if watered Friday."* A crop planted Thursday and watered
  at Friday's session banks 24 h (Thu-Fri) + 34/36/30 h (the weekend) = 58 / 60
  / 54 h by Monday. Okra is ripe; the other two are well past half.
- *"Fails if not watered."* The same plant with Friday skipped runs only its
  Thursday dry-out: 34 / 38 / 30 h total, then stops. Okra is 10 h short of
  ripe, and it is still 10 h short on Monday, and on Tuesday, until somebody
  waters it.
- *Mid-week neglect.* Watered Monday, Tuesday skipped, back Wednesday after
  48 h: only 34 / 36 / 30 of those 48 hours counted. **12 to 18 hours of
  growth were lost to one missed visit** — visible on the plot as a stage that
  did not advance, and the exact lesson objective 1(d) asks for.

**One behaviour that is not a bug.** `SecondsTowardNextWeed` carries across a
weed being pulled (`GrowthSimulator.cs:87-91`), so after one long gap a daily
child can find the third weed arriving at 28 h into the next gap rather than
36. The plant stalls for a few hours and the next tap clears it. Nothing is
lost — please do not file it.

### 3.4 Where the table lives, so the test and the builder cannot drift

The `Crops` table is in `LGH.Editor`. `LGH.Tests` cannot reference
`LGH.Editor`, so a test written against these numbers would have to duplicate
them — which is exactly the failure mode that produced today's problem, where
the values in `Resources/Content/` said one thing and every document said
another.

**Move the table into `LGH.Core` as data.** It is a data move, not a rule
change; nothing in `GrowthSimulator` is touched.

`Scripts/Core/CropDefaults.cs` (new):

```csharp
[Serializable]
public sealed class CropSpec
{
    public string Id = "";
    public string DisplayName = "";
    public int DisplayOrder;
    public int[] StageDurationsSeconds = new int[0];
    public int SecondsToDryOut;
    public int WeedSpawnIntervalSeconds;
    public int MaxWeedsBeforeStall = 3;

    public int TotalGrowthSeconds { get; }          // sums StageDurationsSeconds
    public PlantDefinition ToDefinition();          // same conversion as PlantDefinitionAsset
}

public static class CropDefaults
{
    public static readonly CropSpec[] All = { /* the four rows of §3.1 */ };
}
```

- `SampleGardenBuilder` loops `CropDefaults.All` instead of its own tuple
  array, and `CreateCrop(CropSpec spec, ...)` copies every field instead of
  hard-coding `300 / 120 / 3`. Sprite lookup is unchanged: `$"{spec.Id}_0_seed"`
  and so on.
- The tests in §5 parameterise over `CropDefaults.All`, so **the shipped
  numbers are the tested numbers, by construction.**
- `CropSpec.ToDefinition()` duplicates
  `PlantDefinitionAsset.ToDefinition()` (`Scripts/Runtime/Data/PlantDefinitionAsset.cs:58-66`).
  **Make the asset's version delegate to the spec's**, or the two conversions
  will drift the way the numbers just did.

**One housekeeping step nobody should discover in the field.** Running
`Little Garden Helpers > Rebuild Crop Assets` leaves every existing dev save
holding, say, a tomato with 40 s banked against a stage that now needs 82,800.
Nothing crashes and nothing is corrupt — the garden simply looks reset. **Wipe
the profile after the re-tune**, before recording anything for the Alpha table
and before the tablets are handed out.

---

## 4. Pechay: exempt, or compliant?

**Compliant. It meets the criterion, and it has to.**

The tension is real and worth stating plainly. A three-minute crop that
satisfies `G > max(D, S)` must dry out and grow weeds inside three minutes,
which sounds frantic and sounds like the wrong first impression for a
six-year-old.

But **the model leaves no third option.** Growth stops the instant
`WaterLevel01` hits zero — there is no "getting thirsty but still growing"
band. So the only way to exempt Pechay is `D >= G`: a meter that cannot empty
inside the plant's whole life. That does not make watering gentle on the demo
crop; it makes watering **impossible to need**, on the first crop a child ever
touches, in the first three minutes of the game. The first thing the game would
teach is that care does not matter. That is a *functional appropriateness*
failure, and it is worse than a busy tutorial.

So Pechay is tuned to be **just compliant, and no more**: margin 30 s out of
180, the thinnest of the four.

**What that costs the child, counted honestly.** With the water threshold of
§6, one Pechay plot over its 3-minute life asks for:

| t | what happens | taps |
|---|---|---|
| 12 s | meter drops below 0.9, `hint_water` appears | |
| ~15 s | child waters | 1 |
| 50 s | first weed | 1 |
| 100 s | second weed | 1 |
| ~135 s | meter empties again (120 s after the first watering) | 1 |
| 150 s | third weed | 1 |
| 180 s | ripe, `hint_harvest` | 1 |

**Six taps over three minutes, one every 30 seconds, on one plot.** Four Pechay
plots is roughly 24 taps over the same three minutes — one tap every 8 seconds
across the whole garden. Six is the number *required*; the 0.9 threshold makes
the meter re-waterable every 12 s, so a child who taps at every prompt will
water more often than that. That is harmless — it costs them nothing and earns
2 points a time — but it is why §7.1 caps the water challenge at 4 rather than
letting it scale. For this age group that is *busy*, which is what a
tutorial wants, not frantic. And nothing is lost by missing any of it: growth
pauses, the plot shows what it needs, and the next tap fixes it.

**What Pechay is for.** Learnability, not simulation. It exists so that a child
in their first session — and a panelist in a five-minute demo — sees all four
verbs and a complete loop with their own hands, before ever planting something
that takes three days. It is the tutorial crop that happens to also be a real
Philippine home-garden vegetable.

**It is still a lie about pechay, and the manuscript must say so.** Real pechay
is 30 to 45 days. Three minutes is not a compression of that, it is a demo
mode. See §7.1.

**The compression ratio for the other three**, which *is* defensible: real
days-to-first-harvest of about 50 (okra), 70 (tomato) and 80 (eggplant) map to
44, 68 and 92 hours of watered growth — **about one hour of in-game watered
growth per real growing day.** A teacher can check that and it holds, and the
relative order of the three crops is the real one.

---

## 5. The tests, and the debug time-skip

### 5.1 The acceptance test

`Tests/EditMode/GrowthSimulatorTests.cs`, in the existing pattern (`T0`,
`GardenActions.Plant`, `GrowthSimulator.Advance`). This is the manuscript's
central claim written as an assertion, and it is better defence evidence than
any of the current 12 growth tests.

```csharp
private static IEnumerable<CropSpec> EveryCrop() => CropDefaults.All;

[Test, TestCaseSource(nameof(EveryCrop))]
public void Advance_LeftAloneForItsWholeCycle_IsNotHarvestable(CropSpec spec)
{
    PlantDefinition def = spec.ToDefinition();
    PlantState plant = GardenActions.Plant(0, def, T0);
    long cycle = spec.TotalGrowthSeconds;

    // Exactly its own cycle of real time, with nobody touching it.
    GrowthSimulator.Advance(plant, def, T0 + cycle);
    Assert.IsFalse(plant.IsHarvestable, spec.Id + " ripened untouched");

    // And ten times over, because "not yet" must not mean "not quite".
    GrowthSimulator.Advance(plant, def, T0 + cycle * 10);
    Assert.IsFalse(plant.IsHarvestable, spec.Id + " ripened untouched, eventually");

    // The two halves of the acceptance rule, asserted separately.
    Assert.AreEqual(0f, plant.WaterLevel01, 0.0001f, spec.Id + ": water never ran out");
    Assert.GreaterOrEqual(plant.WeedCount, def.MaxWeedsBeforeStall,
                          spec.Id + ": weeds never reached the stall threshold");
}
```

### 5.2 The test that stops the fix from going too far

A crop that can never ripen also passes the test above. Pair it:

```csharp
[TestCase("pechay",   3, 60)]      // 3 tending visits, 60 s apart
[TestCase("okra",     2, 86400)]   // 2 daily visits
[TestCase("tomato",   3, 86400)]
[TestCase("eggplant", 4, 86400)]
public void TendedEveryVisit_RipensOnSchedule(string id, int visits, int gapSeconds)
```

Loop `visits` times: advance by `gapSeconds`, then `GardenActions.Water` and
`GardenActions.RemoveWeed` until it returns false. Assert **not** harvestable
after `visits - 1` loops and **harvestable** after `visits`. Those four numbers
are §3.3's promise — "plant Monday, pick Wednesday" — held to account.

### 5.3 The migration test

`Migrate_V2Save_GainsAnEmptyChallengeDay`: build a `SaveData` with
`SchemaVersion = 2` and `Challenges = null`, run `SaveMigrator.Migrate`, assert
version 3 and a non-null `ChallengeDay` with an empty `Slots` list. Matches the
existing v1 -> v2 pattern in `Core/SaveData.cs:206-211`.

### 5.4 The debug time-skip

`Scripts/Editor/DebugTimeSkip.cs` (new). `LGH.Editor` is already
`"includePlatforms": ["Editor"]`, so it cannot ship.

Menu items under `Little Garden Helpers/Debug/`:

| Item | priority | Effect |
|---|---|---|
| Skip 1 Hour | 40 | `Shift(3600)` |
| Skip 6 Hours | 41 | `Shift(21600)` |
| Skip 1 Day | 42 | `Shift(86400)` |
| **Tend to Ripe** | 43 | loop: `Shift(86400)`, then water every plant and pull every weed, until all are harvestable |
| Next Day's Jobs | 44 | rolls the challenge day forward by one without moving plants |

> **Not "Skip to Ripe".** Shifting a fresh Okra forward by its 44 h cycle
> leaves it stalled at 34 h with an empty meter — this document's own rule.
> A menu item that appears to disprove the model in front of a panel is worse
> than no menu item. **Tend to Ripe** skips a day, tends, and repeats, so the
> tool is itself a second demonstration that care is what ripens a crop. Ten
> lines, and it makes the point twice.

**Mechanism.** The system clock must not be touched, so `Shift(seconds)`
**subtracts** `seconds` from every `PlantState.LastTickUnix` and from
`SaveData.LastSavedAtUnix`, then re-runs the catch-up. A skip of N whole days
also **decrements `SaveData.Challenges.DayIndex` by N**, because the day index
is derived from the real clock and rewinding `LastTickUnix` would not otherwise
roll the jobs over.

Two branches, both needed — the second is the one used at the defence:

- **Not playing:** read the JSON at `Application.persistentDataPath`, mutate,
  write back, log the new state.
- **Playing:** call an editor-only `GameManager.DebugSkip(long seconds)`
  wrapped in `#if UNITY_EDITOR` — it mutates the in-memory profile, calls
  `CatchUpAllPlants()`, `Challenges.RollOver(...)`, saves, and refreshes the
  views. Skipping only on disk while the game is running would be overwritten
  by the next save.

### 5.5 The defence script for the Alpha table

The two rows that have never been testable, written out as observable steps.
Run it in the Editor with the Game view visible.

**"Watering"** — 90 seconds:
1. Plant Okra in plot 0. Point out the full meter.
2. `Skip 1 Day`. Meter is at 1 - 24/34 = **0.29**; two weeds are waiting.
3. `Skip 6 Hours` twice. Meter reads **0**, the plot shows `soil_dry`, and the
   growth stage has not advanced since hour 34.
4. `Skip 1 Day` again. **Nothing changes** — that is the point.
5. Tap to water. `Skip 6 Hours`. The stage has moved. Watering caused it.

**"Weed Removal"** — same shape on Tomato, whose first wall is weeds at 36 h:
plant, `Skip 1 Day` (2 weeds, still growing), `Skip 6 Hours` twice (3 weeds,
stalled), `Skip 1 Day` (no change), pull three weeds, `Skip 6 Hours` (growing
again).

Both scripts produce an honest "Actual Result" for a table that currently has
one written in advance.

---

## 6. One prerequisite: the water top-up threshold

**Required before the challenges of §7, and it fixes two live problems at
once.**

Before this section shipped, `GardenActions.Water` refilled whenever
`WaterLevel01 < 1f` (then `Core/GardenActions.cs:30`, now `:40-47`) and
`GardenService.NextAction` showed the water hint on the same test (then
`Core/GardenService.cs:106`, now `:248-258`). Since the meter starts falling
immediately, both were true within one second of planting. That means:

- The hint cries wolf. [UI.md](UI.md) §6 names this: *"until the growth cycle
  is re-tuned this row will read '3 plants are thirsty' on nearly every
  launch."*
- Watering is farmable: tap, tap, tap, +2 points each, once per second. A
  "water 3 plants" challenge would sit directly on top of that.

Add **one constant in `LGH.Core`**, read by both call sites, so the plot hint
and the main menu can still never disagree:

```csharp
// GardenActions.cs
public const float WaterTopUpThreshold = 0.9f;
```

- `Water` returns false unless `state.WaterLevel01 < WaterTopUpThreshold`.
- `NextAction` returns `Watered` on the same test.

[UI.md](UI.md) §6 forbids a **menu-only** threshold, because that would make
the menu and the plots tell a child two different stories. One shared constant
is the opposite of that, and it is what the note asks for.

**What 0.9 means per crop** — the time from a full meter to the hint appearing:
Pechay 12 s, Eggplant 3 h, Okra 3.4 h, Tomato 3.8 h. A child who waters at
every visit still finds something to water at every visit, and the hint now
means "this plant genuinely wants water".

**Cost: no existing test breaks.** All three tests that water do so at half a
meter — `GrowthSimulatorTests.Water_RefillsMeter_AndLetsGrowthResume:148`,
`GardenServiceTests.Tap_ThirstyPlant_WatersItAndPays:70` and
`NextAction_PredictsWhatTheTapWillDo:152` all use
`WaterDecayPerSecond = 1/1000` and act at `T0 + 500`, giving 0.5. Two lines of
production code, no test edits. Add one test that a freshly planted plot
reports `StillGrowing`, not `Watered`.

> ### Erratum — one test did break, and the audit above missed it
>
> **The sentence in bold is wrong as written and is left standing so the
> correction has something to correct.** The audit swept the three tests that
> *name* watering and did not sweep the ones that water in passing.
> `AchievementServiceTests.Tap_RecordsWhatTheChildActuallyDid`
> (`Tests/EditMode/AchievementServiceTests.cs:215`) is the fourth. It taps at
> `T0 + 50` on a crop that decayed at `1/1000`, which is a meter at **0.95** —
> comfortably above the new 0.9, so `NextAction` returned `StillGrowing`, the
> tap watered nothing, and `Stats.Watered` stayed at 0 against an asserted 1.
>
> **The fix was to the test crop's data, not to production**, and that is the
> right fix: `WaterDecayPerSecond` on that file's `"quick"` catalogue went
> `1/1000` → **`1/250`**, so the same tap at `T0 + 50` now reads 0.80 and the
> test asserts what its name says it asserts. `WaterTopUpThreshold` is 0.9 in
> `Core/GardenActions.cs:16` exactly as specified, both call sites read it, and
> nothing in §6's reasoning or its per-crop numbers changes.
>
> **What does change is how the next threshold is audited.** "Which tests
> water?" is the wrong query and it is the one that missed this. The right one
> is **"which tests construct a `WaterDecayPerSecond` and then advance the
> clock?"** — a test can cross a water threshold while proving something about
> badges, and this one did.
>
> Recorded rather than silently edited because §6 is the spec of record for a
> constant that is now in `LGH.Core`, and a spec that quietly repairs its own
> cost estimate is a spec nobody can check the next one against.

---

## 7. Daily gardening challenges

Functional Requirement #9 and objective 1(d), *"time-based gardening
challenges, missions, and tasks that encourage responsibility and consistent
participation"*. Not in the code at all today.

### 7.1 The shape

**Three jobs a day, one from each of three fixed slots, the same for every
child on every tablet that day.** No randomness: the set is a function of the
day index, so a teacher can say "today everybody has to pull five weeds" and be
right, and two tablets never disagree.

| Slot | Role | Pool | picked by |
|---|---|---|---|
| A | Water | `water_2`, `water_3`, `water_4` | `dayIndex % 3` |
| B | Weed | `weed_3`, `weed_5`, `weed_4`, `weed_6` | `dayIndex % 4` |
| C | Grow or learn | `quiz_1`, `plant_2`, `harvest_1` | `dayIndex % 3` |

Pool sizes 3, 4 and 3 give a repeat period of **12 days** — longer than the ten
sessions of the beta, so no child sees the same three jobs twice.

| Id | Sentence | Target | Icon | Counter |
|---|---|---|---|---|
| `water_2` | Water 2 plants | 2 | `hint_water` | `Stats.Watered` |
| `water_3` | Water 3 plants | 3 | `hint_water` | `Stats.Watered` |
| `water_4` | Water 4 plants | 4 | `hint_water` | `Stats.Watered` |
| `weed_3` | Pull 3 weeds | 3 | `hint_weed` | `Stats.Weeded` |
| `weed_4` | Pull 4 weeds | 4 | `hint_weed` | `Stats.Weeded` |
| `weed_5` | Pull 5 weeds | 5 | `hint_weed` | `Stats.Weeded` |
| `weed_6` | Pull 6 weeds | 6 | `hint_weed` | `Stats.Weeded` |
| `quiz_1` | Finish a quiz | 1 | `icon_book` | `Stats.QuizzesCompleted` |
| `plant_2` | Plant 2 seeds | 2 | `hint_plant` | `Stats.Planted` |
| `harvest_1` | Pick a ripe plant | 1 | `hint_harvest` | `Stats.Harvested` |

Longest string is **"Pick a ripe plant", 17 characters**, which at Reading 40
uses about 340 of the 516 available units in a row. Every icon is one the child
already knows from a plot hint or the Learn button.

**Deliberately not in the pool: a perfect-quiz challenge.** It is the one job a
struggling child can fail repeatedly through no fault of effort, and principle
3 of this project is that a wrong answer explains and invites a retry rather
than costing anything. It was also the longest string and it collided visually
with the star used as the "not yet" marker.

**Targets are capped by the garden.** `PlotCount` is 4
(`SampleGardenBuilder.cs:41`), so no water target exceeds 4 and no weed target
exceeds 6 (four plots produce eight weeds a day at the 12 h interval).

### 7.2 No dead ends

A job a child cannot possibly do is the one thing this design must not ship.
Checked at rollover, in one place:

| Verb | Feasible when | Why |
|---|---|---|
| Water | **always** | the child can plant, and any plant is waterable 0.1 x D later |
| Weed | **always** | weeds appear on any planted plot |
| Quiz | **always** | quizzes are retakeable; `ForQuizRepeat` already pays for practice |
| Plant | free plots >= target | four plots of long crops is a real state |
| Harvest | a plant is already ripe **or** a plot is free | a free plot means a Pechay, ripe in 3 minutes |

`Pick(pool, dayIndex, profile, plotCount)` starts at `dayIndex % pool.Length`,
walks forward, and returns the first feasible entry; if none qualifies it
returns `quiz_1`, which never fails.

**One hidden dependency, stated so nobody trips on it later.** Water and weed
are "always feasible" only because **Pechay exists and is fast**: a fresh
tomato has no weeds for twelve hours and cannot be watered for nearly four. If
Pechay is ever slowed down or removed, `weed_N` dead-ends on a fresh garden on
day one, and this table has to be redone.

### 7.3 The day, the streak, and a tampered clock

```csharp
public static int DayIndex(long nowUnix, int utcOffsetSeconds)
    => (int)((nowUnix + utcOffsetSeconds) / 86400L);
```

`LGH.Core` stays engine-free, so the offset is injected rather than read.
`LGH.Runtime` supplies
`TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalSeconds`, with
`Challenges.PhilippinesUtcOffsetSeconds = 28800` as the fallback. The
Philippines has no daylight saving, so this is one fixed number in practice.

**Rollover.** `RollOver` fires only when the computed index is **greater** than
the stored one. A clock moved backwards does nothing at all — no new set, no
second payout — which mirrors `GrowthSimulator.Advance`'s
*"a clock that jumped backwards must never rewind progress"*
(`GrowthSimulator.cs:26-30`). The known consequence is the same as the
simulator's: a child who sets the tablet clock far forward and back is stuck
until real time catches up, and the cure is the Settings panel's reset. State
it in the beta orientation script; do not add a special case.

**Streak.** `StreakDays` increments when the **third** job of a day is
completed:

```csharp
ch.StreakDays = (ch.LastCompletedDayIndex > 0 &&
                 ch.DayIndex - ch.LastCompletedDayIndex <= StreakGraceDays)
              ? ch.StreakDays + 1 : 1;
```

`StreakGraceDays = 4`. Three would carry Friday to Monday but break on a
Monday public holiday, and the Philippine school calendar has several in any
two-week window. Four carries Friday to Tuesday. A broken streak reads *"Start
a new streak!"*, never a loss, and `Stats.BestStreakDays` never decreases —
that is the number the Progress panel shows.

### 7.4 Rewards

`Core/RewardCalculator.cs`, in the existing style:

```csharp
public const int PointsPerChallenge       = 15;
public const int CoinsPerChallenge        =  2;
public const int AllChallengesBonusPoints = 25;
public const int AllChallengesBonusCoins  =  4;

public static Reward ForChallenge()     => new Reward { Points = 15, Coins = 2 };
public static Reward ForAllChallenges() => new Reward { Points = 25, Coins = 4 };
```

**Calibration.** A full day is 3 x 15 + 25 = **70 points** and 3 x 2 + 4 =
**10 coins**. Against the existing economy — harvest 20 + 5, a first perfect
**eight-question** quiz **50 + 8** (`RewardCalculator.cs:24-25,60-68`: 8 x 5
points + 10 bonus, coins = correct answers; the quizzes ship 8 questions
each since `e1cbbc1`, not the 5 this section was first written against),
watering 2, a weed 3 — the day's jobs pay roughly what the underlying
activity pays, so **finishing all three about doubles the day's earnings**.

*Erratum 2026-09-13 (LGH-1).* "Coins buy nothing yet" is now true of the
**build of 2026-09-13 only** (`Coins` displayed but not yet spendable,
`GardenScreen.RefreshHud`, `GardenScreen.cs:663`). **The spend side has
since shipped** — `Shop.Buy` calls `Wallet.TrySpend` (`Core/Shop.cs:55`)
from `MarketScreen.ConfirmBuy` (`MarketScreen.cs:336`). `docs/ECONOMY.md`
(LGH-1, commit 2f53037) defines the shop and **supersedes the coin numbers
in this section** — daily jobs repriced to **1 coin per job + 2 bonus**
(5/day, points unchanged), quiz coins to a **flat 8 on first completion**
(D19 pending). Rebase the constants above on ECONOMY.md before building
§7.5; the points values stand.

**Shipped (2026-09-16), for anyone reading the block above as a spec.**
`RewardCalculator.cs` holds `PointsPerChallenge = 15`, **`CoinsPerChallenge =
1`**, `AllChallengesBonusPoints = 25`, **`AllChallengesBonusCoins = 2`** — a
full day is **70 points and 5 coins**, not 10. `ChallengeCopy` reads these
rather than repeating them, so no string in the game can disagree with them.
§8.1's BonusRow line was corrected to match.

### 7.5 The `LGH.Core` rule

`Scripts/Core/Challenges.cs` (new). Roughly 120 lines, no engine reference.

```csharp
public enum ChallengeVerb { Water, Weed, Plant, Harvest, Quiz }

public sealed class ChallengeSpec
{
    public string Id; public ChallengeVerb Verb; public int Target;
    public string Text; public string IconName;
}

public static class Challenges
{
    public const int SlotCount = 3;
    public const int StreakGraceDays = 4;
    public const int PhilippinesUtcOffsetSeconds = 28800;

    public static readonly ChallengeSpec[] WaterPool;   // 3, per 7.1
    public static readonly ChallengeSpec[] WeedPool;    // 4
    public static readonly ChallengeSpec[] GrowPool;    // 3

    public static int  DayIndex(long nowUnix, int utcOffsetSeconds);
    public static bool RollOver(SaveData profile, int plotCount,
                                long nowUnix, int utcOffsetSeconds);
    public static ChallengeSpec SpecOf(string id);
    public static int  Progress(SaveData profile, int slotIndex);   // 0..Target
    public static bool IsDone(SaveData profile, int slotIndex);
    public static Reward Evaluate(SaveData profile);                // newly earned
}
```

- `Progress` is `CurrentStat(verb) - slot.BaseCount`, clamped to `[0, Target]`.
- `Evaluate` marks newly finished slots `Claimed`, awards
  `RewardCalculator.ForChallenge()` for each, awards `ForAllChallenges()` once
  when the third lands, updates `Stats.ChallengesCompleted`, the streak and
  `Stats.BestStreakDays`, and returns the total so the UI can show it. It
  returns `Reward.None` when nothing changed, so calling it after every tap is
  safe — the same contract `AchievementService.Evaluate` already has.
- **Call sites:** `GardenService.Tap` and `GardenService.CompleteQuiz`, right
  where `AchievementService.Evaluate` is already called from, plus
  `RollOver` once in `GameManager.Awake` after the profile loads and again on
  entering `GameState.MainMenu`.

**Tests** (`Tests/EditMode/ChallengeTests.cs`, new): rollover only moves
forward; a backwards clock changes nothing; each verb's counter drives its
slot; the bonus pays exactly once; the streak survives a 4-day gap and resets
on a 5-day one; `plant_2` is not picked when the garden is full;
`harvest_1` is not picked when the garden is full and nothing is ripe.

### 7.6 The save schema, v2 -> v3

`Core/SaveData.cs`. Everything is additive, so an existing beta save keeps its
garden and simply starts counting.

```csharp
public const int CurrentSchemaVersion = 4; // D23: v3 became the economy bump

public ChallengeDay Challenges = new ChallengeDay();

[Serializable]
public class ChallengeSlot
{
    public string Id = "";
    public int Target;
    public int BaseCount;   // the lifetime stat when this day started
    public bool Claimed;
}

[Serializable]
public class ChallengeDay
{
    public int DayIndex;                 // 0 means no day has rolled yet
    public List<ChallengeSlot> Slots = new List<ChallengeSlot>();
    public bool BonusClaimed;
    public int StreakDays;
    public int LastCompletedDayIndex;
}
```

`PlayerStats` gains two lifetime counters, in keeping with its own comment
(*"Never reset, including on harvest"*):

```csharp
public int ChallengesCompleted;
public int BestStreakDays;
```

`SaveMigrator.Migrate` gains one `if` and two null guards:

```csharp
if (data.SchemaVersion < 3) data.SchemaVersion = 3;
...
if (data.Challenges == null) data.Challenges = new ChallengeDay();
if (data.Challenges.Slots == null) data.Challenges.Slots = new List<ChallengeSlot>();
```

**A `List` of a `[Serializable]` class, not a `List<bool>`** — the same shape
`List<PlantState>` already proves JsonUtility round-trips.

> **This is the schema bump.** [NEXT_TASKS.md](NEXT_TASKS.md) says schema work
> must land in one change. If §5's per-child profiles decision (see §8) goes to
> "(b) multiple profiles", **that field belongs in this same v3 bump**, not in
> a v4.

### 7.7 Badges for it

`AchievementCondition` is serialised as an int in `Resources/Content/`, so new
values must be **appended, never inserted**:

```csharp
ChallengesCompleted,   // Stats.ChallengesCompleted
StreakReached          // Stats.BestStreakDays
```

Three rows in `Scripts/Editor/AchievementContent.cs`:

| Id | Title | Description | Condition | Threshold | Style |
|---|---|---|---|---|---|
| `challenge_first` | First Job Done | Finish one of today's jobs | ChallengesCompleted | 1 | 1 badge |
| `challenge_ten` | Busy Helper | Finish ten jobs | ChallengesCompleted | 10 | 1 badge |
| `streak_three` | Three Days Running | Finish all your jobs three days in a row | StreakReached | 3 | 0 star |

`streak_three` is the natural candidate for the "trophy" tier of §8's decision 3.

---

## 8. The Challenge panel

Everything below reuses the existing card, type scale, spacing steps, and
sprite set. **Zero new art.**

### 8.1 ChallengePanel

A cabinet of the same kind as Badges and Progress, sized from its content the
way the main menu card is — 960 x 908, not 1540, because it has 908 units of
content and the difference would be empty cream.

```
   0 …  40   card margin
  40 … 120   Title                 80
 120 … 136   gap                   16
 136 … 184   StreakLine            48
 184 … 224   gap                   40
 224 … 356   Row 1                132
 356 … 372   gap                   16
 372 … 504   Row 2                132
 504 … 520   gap                   16
 520 … 652   Row 3                132
 652 … 692   gap                   40
 692 … 852   BonusRow             160
 852 … 908   card margin           56
```

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `ChallengePanel` | stretch | offsets 0 | — | `white`, colour (0.10, 0.16, 0.12, 0.55), `raycastTarget = true`, starts inactive |
| `Card` | centre | (0, 0) | **(960, 908)** | `panel_cream`, Sliced |
| `Title` | (0.5,1) | (0, -80) | (620, 80) | TMP **56**, Center, Ink, **"Today's Jobs"** |
| `StreakLine` | (0.5,1) | (0, -160) | (860, 48) | TMP **32**, Center, Ink 0.80 |
| `CloseButton` | (1,1) | (-72, -72) | (120, 120) | `btn_close`, Simple |
| `ChallengeList` | (0.5,1), pivot (0.5,1) | (0, -224) | (860, 428) | cell **(860, 132)**, spacing (0, 16), **1 column** |
| `BonusRow` | (0.5,1) | (0, -772) | (860, 160) | `button_cream`, Sliced |

`ChallengeList` holds exactly three rows and always will —
`Challenges.SlotCount` is 3 — so, as on Badges and Progress, there is **no
ScrollRect** and none is needed. 3 x 132 + 2 x 16 = 428 exactly.

A row, built at runtime by `ChallengeScreen` (modelled on
`ProgressScreen.BuildStatCell`), 860 x 132:

| Element | Spec |
|---|---|
| background | `button_cream`, Sliced, white |
| `Glyph` | anchor (0,0.5), pos (76, 0), size (84, 84), Simple, `preserveAspect`, raycast off |
| `Text` | stretch, offsetMin (136, 56), offsetMax (-208, -14); TMP **40**, Left, Ink |
| `Progress` | stretch, offsetMin (136, 14), offsetMax (-208, -76); TMP **32**, Left, Ink 0.80, `"2 / 3"` |
| `Tick` | anchor (1,0.5), pos (-76, 0), size (84, 84), Simple, `preserveAspect`, raycast off |

`BonusRow` children: `Glyph` at anchor (0,0.5), pos (76, 0), size (120, 120);
`Text` stretch, offsetMin (168, 16) / offsetMax (-32, -16), TMP **40**, Left,
Ink, wrapping, **`"All three done:\n+25 points and 2 coins"`**.

> **Corrected 2026-09-16.** This line read *"4 coins"*, which was §7.4's
> pre-ECONOMY number and was never what shipped: `AllChallengesBonusCoins` is
> **2** ([ECONOMY.md](ECONOMY.md) E15-E16). **Do not type the number into the
> string.** `ChallengeCopy.BonusRow()` builds it from
> `RewardCalculator.ForAllChallenges()`, and
> `ChallengeCopyTests.BonusRow_FollowsTheConstants_NotGrowth81sFourCoins` pins
> it there, so the panel follows the code and this document cannot make it lie
> again. A repricing in ECONOMY.md changes one constant and the panel follows.

**Done is a sprite swap, never a tint** — rule 2 of [UI.md](UI.md) §1.
`Tick` is `mark_correct` when the slot is claimed and `star_empty` when it is
not; `BonusRow.Glyph` is `reward_badge` when the bonus is claimed and
`star_empty` when it is not. A tick inside a disc against a five-pointed
outline is a different silhouette, so it survives greyscale and every form of
colour blindness.

### 8.2 Getting to it

`ChallengeButton` on the main menu card, one row below Play. The main menu is
the screen a returning child sees first, which is precisely what daily jobs are
for.

| Child | anchor | anchoredPosition | sizeDelta | Spec |
|---|---|---|---|---|
| `ChallengeButton` | (0.5,1) | **(0, -1138)** | **(560, 132)** | `button_orange`, Sliced; glyph `reward_badge` **84 at x 86**; label offsetMin (148,16) / offsetMax (-32,-16), TMP **48**, Center, Ink, **"Today's Jobs"** (`ChallengeCopy.Title`) |

`Card.sizeDelta` becomes **(960, 1580)** with the economy on and **(960, 1416)**
with it off — one 132 row and its 40 gap added to [UI.md](UI.md) §6.10's card.

#### Why -1138 and not -902, which this section first wrote

`(0, -902)` no longer exists as a free slot and has not since §6.3. At 140 tall
with a centred pivot it named card-local band **832..972** — which §6.3 handed
to the tip board's gap and then to **`PlayButton` itself** (832..1032).
[UI.md](UI.md) §6.10 then filled the card out to 1408 with **zero free units**:
every band from the top margin to the bottom margin is spoken for. A row cannot
be inserted there without moving something.

Three placements were measured. The one built — **append below Play and grow the
card** — was chosen because it is the only one that moves nothing else:

```
 832 …1032   PlayButton              200   (unchanged)
1032 …1072   gap                      40
1072 …1204   ChallengeButton         132   ← "Today's Jobs", 560 wide, button_orange
1204 …1244   gap                      40
1244 …1376   Market | Settings       132     (Makers | Settings, economy off)
           ┌──────────────────────────────────────────────────────────────┐
           │ economy OFF ends here: 1376 + 40 card margin = card 1416      │
           └──────────────────────────────────────────────────────────────┘
1376 …1408   gap                      32   (a button row and the next, §1)
1408 …1540   MakersButton            132   ("Who made this?", 560 wide)
1540 …1580   card margin              40   ← economy ON: card 1580
```

**It sits under Play and above the Market row on purpose.** The child's daily
control belongs nearer Play than the teacher's Settings does — that ordering is
this section's, and it is the one thing from the original `(0, -902)` plan that
survived. It is **560 wide at Heading 48**, not one of the 272 halves at Reading
40, so it does not read as a fourth utility button.

**The vertical budget it spends.** Half-heights **790** (economy on) and **708**
(off) against §2's floor device budget of **910.8** — clearances of **120.8**
and **202.8**. The teacher profile picker already ships a 1736 card, so this is
not the tallest card in the game.

**The numbers live once.** `MainMenuScreen.CardHeight`,
`CardHeightNoMarket`, `PlayY`, `ChallengeY`, `UtilityRowY` and `MakersWideY` are
the single copy; `SampleGardenBuilder` reads them and
`MenuLayoutTests` asserts the budget above against them. **The constants are the
source of truth** — if this table disagrees with them, this table is wrong.
[UI.md](UI.md) §6.3 "The shipped card" carries the same table for the interface
document.

> **Collision with the Settings button — resolved, and then moot.** This section
> and [UI.md](UI.md) §6 both claimed `(0, -902)`, with a rule that whichever
> shipped second took `(0, -1082)`. Neither happened: §6.3 spent the slot on the
> tip board before either was built, Settings went to the split row, and Today's
> Jobs went below Play. **No button in the shipped build is at -902 or -1082.**

The button's glyph is `reward_badge` normally and `mark_correct` once all three
jobs are done — the same swap-not-tint rule, so a child can see from the menu
whether there is anything left to do.

**Mid-session feedback, without a second route to the panel.** The panel is
launch-only, like the menu it hangs off. That is acceptable only because the
child does not have to open it to be told what happened: each completed job
already writes to `MessagePanel` (*"Job done! +15 points and 1 coin"*), and the
third one fires the existing `AchievementToast` (*"All three jobs done!"*). Both
systems exist; neither costs new art or a new state.

#### The gap that argument has, measured — and the fix

**A job finished inside an open panel writes its message to a bar the child
cannot attend to, and the bar times out before the panel closes.** `Finish a
quiz` is a challenge slot (`quiz_1`), and `QuizScreen.AwardResults` calls
`CheckAchievements` on the *see-your-score* tap, so `ChallengeCompleted` fires
while the quiz card is open. `GardenScreen.OnChallengeCompleted` calls
`ShowMessage` regardless of `CurrentState`, and `_messageTimer` (2 s) runs in
`GardenScreen.Update`, which the open panel does not stop. `MarketScreen` calls
`CheckAchievements` the same way.

Looked at rather than assumed: `MessagePanel` is bottom-anchored, band
**1740..1880** in canvas units, and the tall quiz card is **190..1730**, so the
bar is **not** underneath the card. It is underneath the panel's own dimmer —
`white` at (0.10, 0.16, 0.12, **0.55**). Composited, Ink on `panel_cream` falls
from **11.7 : 1 to 3.73 : 1**. At TMP 40 (≈18.8 sp, bold) that still clears AA's
3:1 for large text, so the honest complaint is not "unreadable". It is that
**dimmed cream is the universal idiom for "not for you right now"**, the child's
eye is on a score 900 units higher up, and the line is gone before they can look
down.

**The case that decides it is not the third job.** When the quiz is the third,
the bonus toast fires *over* the panel and carries the bigger news, so only the
smaller line is lost. When the quiz is the **first or second** job finished,
`BonusClaimed` is false, **no toast fires at all**, and the child is paid 15
points and a coin with no feedback they can see. That is a silent reward, and it
breaks [UI.md](UI.md)'s rule that a child must always know *that it was their
doing*.

How often: `quiz_1` is in `GrowPool`, picked by `dayIndex % 3`, so the quiz is a
job roughly **one school day in three**. On those days the order is the child's,
and only one of the three orders puts the quiz last. The quiz is also the **only**
job that can complete inside a panel — every other verb is a garden tap, and the
garden is not tappable while a panel is open — so this is one bug in one place,
not a class of them.

**The fix: defer the line, do not re-route it.** Promoting job completion to a
toast would make three toasts a day compete with badges and level-ups, and this
section chose the message line over the toast deliberately. Deferring keeps that
choice and costs one field.

In `GardenScreen`:

- `OnChallengeCompleted(outcome)` — if `_game.CurrentState != GameState.Garden`,
  store `ChallengeCopy.JobDone(outcome)` in a `string _pendingJobMessage` and
  return **without** calling `ShowMessage` or starting the timer. Latest wins:
  `JobDone` already pluralises a multi-slot claim ("2 jobs done!"), so one
  pending string is never lossy. `RefreshHud()` still runs, so the HUD counters
  are correct the moment the panel closes.
- In `OnStateChanged`'s existing `case GameState.Garden:` — the branch that
  already calls `RefreshAll()` — after the refresh: if `_pendingJobMessage` is
  not null, `ShowMessage(_pendingJobMessage)` and clear it. The 2 s starts when
  the bar is shown, so the child gets the whole 2 s. No new branch is needed.
- `OnGardenReset` and profile switching clear the pending string, for the same
  reason they clear the bar.

**Cost `[S]`.** One field, two branches, no `LGH.Core` change, no new rule, no
new art, no schema bump. An EditMode test is not possible without a scene, so
the check is a PlayMode or manual one: finish a quiz as job 1 of 3 and confirm
the line appears once, on the garden, after the panel closes. The `MarketScreen`
path gets the same guard for free.

**ISO/IEC 25010.** *User-error protection* — a reward that is paid silently is
indistinguishable from one that was not paid, and a child cannot report a bug
they have no evidence of. *Learnability* — the message line is where this game
has taught, from the first tap, that an action had a result; a job completed
inside a panel should teach from the same place, not a different one.

### 8.3 States, not just the happy screen

| State | What the panel shows |
|---|---|
| First launch ever | `RollOver` runs in `GameManager.Awake`, so there is always a set of three. **There is no empty state.** |
| Nothing done yet | three `star_empty` ticks, `"0 / 3"` style progress, `StreakLine` reads "Do today's jobs to start a streak!" |
| Partly done | claimed rows show `mark_correct` and their full count; unclaimed show live progress |
| All three done | three ticks, `BonusRow` glyph `reward_badge`, `StreakLine` reads the new streak; menu button glyph is `mark_correct` |
| Streak broken | `"Start a new streak! Best: 5"` — never a penalty, never a lost-streak animation |
| Day rolls over mid-session | Cannot happen under §2's model (school hours only), and is not designed for. `RollOver` runs in `GameManager.Awake` and on entering `MainMenu` — **not on every tap**, because `GardenService.Tap` has no `utcOffsetSeconds` to pass. A session that genuinely spans local midnight keeps yesterday's jobs until the next launch. |
| A job finishes while a panel is open | Only the quiz can. The "Job done!" line is **held** until the child is back on the garden, then shown for its full 2 s — see "The gap that argument has" in §8.2. The all-three toast is unaffected: it draws over every panel, because `AchievementToast` is the canvas's last sibling |
| Clock moved backwards | nothing changes: no new set, no second payout (§7.3) |
| Offline | everything is local; the panel does not know the network exists |
| Longest string | "Pick a ripe plant", 17 characters, about 340 of 516 available units |

---

## 9. Checks

### 9.1 Contrast

Computed from `tools/art/lib/palette.mjs` with the `INK = #3A3226` fix
[UI.md](UI.md) §1 requires. WCAG AA is 4.5:1 for text, 3:1 for UI.

| Pair | Ratio | Verdict |
|---|---|---|
| Ink on `panel_cream` `#FFF6E0` (title, streak line) | **11.73 : 1** | AAA |
| Ink on `button_cream` face `#FFF6E0` (row text) | **11.73 : 1** | AAA |
| Ink on `button_cream` shade `#E8D9B5` (worst case if text overlaps the lip) | **9.03 : 1** | AAA |
| Ink on `button_orange` `#F2A03D` (menu button label) | **5.93 : 1** | AA |
| Ink 0.80 on cream (progress line, streak line) | **6.40 : 1** | AA |

### 9.2 Colour-blindness and greyscale

Rendered the panel in greyscale at the floor device's scale and read it. Done
versus not-done is `mark_correct` (a tick inside a filled disc) against
`star_empty` (an unfilled five-point star): different silhouette, different
fill, different corner count. Both are still unambiguous with all colour
removed, which covers deuteranopia, protanopia and tritanopia at once.

No state in this design is signalled by hue alone. The row's background never
changes colour; only the marker sprite changes.

### 9.3 Touch targets, in dp

Using [UI.md](UI.md) §7's factors — 10-inch tablet x 0.703, **7-inch floor
device x 0.469**, tall phone x 0.447.

| Element | ref | 10" | **7" (floor)** | Phone | Verdict |
|---|---|---|---|---|---|
| `ChallengeButton` | **560 x 132** | 394 x 93 | **262 x 62** | 250 x 59 | above 48, just under 64 |
| `CloseButton` | 120 | 84 | **56** | 54 | above 48 dp |
| Challenge row | 860 x 132 | 605 x 93 | 403 x 62 | 384 x 59 | **not a control** — read-only, no minimum applies |

**The button shipped 132 tall, not this section's 140, and the 4 dp it costs is
worth naming.** 132 is the size ladder's *secondary wide button*
([UI.md](UI.md) §1), which is what every other row on the menu card is, and a
lone 140 among 132s is the per-screen inconsistency §1 exists to prevent. At
262 x 62 dp it is in the same class as the quiz choices, Badges, My Work,
Market and Settings — **above Material's 48 dp floor, under our own 64 dp aim**,
and it is 560 units wide, so the miss is on the axis with the most slack. The
target to watch in beta is the 120 close disc at 56 dp, not this.

Text: Title 56 = **26 sp** on the floor device, row text 40 = **19 sp**,
progress and streak 32 = **15 sp**. Everything a child must read in order to
act is at Reading (40) or above, per [UI.md](UI.md) §1. The 32s are captions
whose meaning the tick and the sentence already carry.

### 9.4 Performance, against the i3 / 4 GB floor

- **Longer cycles are cheaper, not dearer.** `GrowthSimulator.Advance` does
  the same work regardless of the numbers, and `ApplyGrowth`'s `while` loop now
  runs fewer iterations per call, not more.
- `Challenges.Evaluate` is O(3) over a list of three, called where
  `AchievementService.Evaluate` already is. Immeasurable.
- The panel is one `SetActive` over roughly 30 GameObjects, all drawn from
  sprites already in the atlas. **No new texture, no new atlas page, no new
  material, no extra draw call** beyond the existing cream/orange batch.
- The schema bump adds about 400 bytes to the save file.

---

## 10. ISO/IEC 25010

| Sub-characteristic | The decision that carries it |
|---|---|
| **Functional appropriateness** | The headline claim — *"simulate real-world plant growth cycles"* — becomes true and testable. 44 / 68 / 92 watered hours against real 50 / 70 / 80 growing days is about **one hour per day**, in the real relative order, and §5.1's test asserts that an untended crop cannot ripen. This is the single strongest item in this document for the panel. |
| **Learnability** | Pechay's 3-minute cycle teaches all four verbs and a whole loop inside one session, before a child plants anything slow; it is `displayOrder 0` so a fresh profile opens on it. Challenge sentences are 12-17 characters at Reading 40 with an icon carrying the same meaning. |
| **Operability** | `ChallengeButton` is 262 x 62 dp on the floor device — above the 48 dp floor, in the same class as every other menu row; the close disc is 56 dp; the challenge rows are read-only and carry no target minimum. The menu card that carries it is 790 half-units against the floor device's 910.8, pinned by `MenuLayoutTests`. Portrait only, matching the lock in `ed46880`. |
| **User-error protection** | Neglect **pauses** growth and never reverses it — nothing is ever lost, only delayed. The 0.9 water threshold stops the hint crying wolf. A broken streak reads "start a new one". The clock-tamper rule refuses to pay twice rather than punishing. |
| **User interface aesthetics** | The panel adds no colour, no type step, no spacing value and no sprite. One button shape language, one card, one size ladder. |
| **Accessibility** | Contrast 5.93 : 1 at worst, 11.73 : 1 for body text; done/not-done verified in greyscale as a shape difference; nothing depends on audio. |
| **Performance efficiency** | Longer cycles reduce work per `Advance`; the challenge rule is O(3); the panel adds no draw call. |
| **Reliability** | Backwards clocks are handled identically in the growth simulator and the challenge day, and both are unit-tested. |

**How to measure it, with 25 students and 5 teachers**

| Measure | Instrument | Target |
|---|---|---|
| Time to first harvest | observed, per child | every child harvests one long crop by session 5 |
| Recovery from a stalled plant | task: *"make this plant grow again"* | >= 80% unaided, under 30 s |
| Daily challenge completion rate | `Stats.ChallengesCompleted` / sessions | this is objective 1(d)'s evidence — report the distribution, not the mean |
| Streak length | `Stats.BestStreakDays` across 25 children | the direct measure of "consistent participation" |
| Does the child know *why* a plant stopped? | think-aloud: *"teach the puppet why this one is small"* | qualitative; the honest test of whether the model taught anything |
| Perceived usability | smiley scale for children, SUS for the 5 teachers | mapped to the sub-characteristics above |

**The streak and completion-rate measures only work under §11's profiles
decision going to (b).** See §11.6.

---

## 11. The §4 decision sheet

One page for the sitting. **Prepared, not decided** — each row is a
recommendation with its cost and, where the answer is "revise", the edit and
the deadline.

### 11.1 Interactive storytelling — FR #17, Ch. I Purpose

| | |
|---|---|
| **Recommend** | **(a) Reframe what exists.** `QuizAsset.lessonPages` already shows a lesson one page at a time. Give the narrator a name and put the pages in `speech_bubble`, which `ArtImportSettings` already 9-slices. |
| **Cost** | `[S]`, under a day. **No new art if the narrator is a name and a bubble only.** A drawn portrait is a new sprite in `tools/art/sprites/`, roughly half a day more, and is the first character art in the pack. |
| **If "revise"** | Ch. I: "interactive storytelling" becomes "guided lessons". One phrase, two places. |
| **Note** | Decision 11.4 folds into this one. Do not decide them separately. |

### 11.2 Mini-games — FR #9, objective 1(b)

| | |
|---|---|
| **Recommend** | **(b) Argue that the daily challenges of §7 satisfy "gardening challenges", and revise FR #9 so mini-games and challenges are one item rather than two.** |
| **Cost** | `[S]`, one sentence, against `[M]` (about three days) to build a matching game. Three students, and §7 is being built anyway. |
| **If the panel wants a distinct mini-game** | The cheapest is a six-card "match the plant part" reusing the quiz panel chrome and the existing plant sprites. `[M]`. Do not start it before §7 ships. |
| **Deadline** | Before Ch. I Scope is final, because FR #9's wording is quoted there. |

### 11.3 Trophies as distinct from badges

| | |
|---|---|
| **Recommend** | **Build it — define a top tier.** `AchievementDefinition.BadgeStyle` already carries 0 star / 1 badge / 2 heart / 3 coin, and `reward_star` is in the pack. Label every `BadgeStyle 0` achievement with a threshold of 10 or more a **Trophy** on the badges screen and in `AchievementContent.cs`. |
| **Cost** | `[S]`, a label and a string. No new art, no schema change. |
| **Why not revise** | Revising costs the manuscript one of its five named reward types, which weakens a claim for no saving. `streak_three` from §7.7 is a natural first trophy. |

### 11.4 "Interactive characters" — Ch. I Capabilities

| | |
|---|---|
| **Recommend** | **The named narrator of 11.1 satisfies both.** Do not build a separate character system; the pack has no character sprites and this is not where three students' time should go. |
| **Cost** | Zero beyond 11.1. |
| **If "revise"** | It is **the same edit** as 11.1, not a second one. Decide them together or the manuscript will end up half-revised. |

### 11.5 "computers" as a target platform

| | |
|---|---|
| **Recommend** | **(b) Revise Ch. I to Android-only, matching Ch. III.** |
| **Cost** | `[S]`. Against `[M]` for (a): the canvas is 1080 x 1920 and `ed46880` just locked `defaultScreenOrientation: 0`, so a Windows build needs a landscape or windowed layout — a real UI job, not a build setting. |
| **The key point for the sitting** | **This is already a contradiction inside the manuscript** — Ch. I says "mobile devices and computers", Ch. III says "requires a supported Android smartphone or tablet". *Some* edit is required whichever way this goes. (b) is the cheaper one and it removes a finding a panelist can make unaided. |
| **Knock-on** | `docs/TECH_STACK.md` promises a "Windows standalone for the 'computers' claim" that does not exist. That line goes with the same decision. |

### 11.6 §5 — one save per device, or per-child profiles

**This is the row to spend the most time on, and the challenge feature is the
reason.**

| | |
|---|---|
| **Recommend** | **(b) Name entry plus multiple profiles — and land the field in the same v3 schema bump as §7.6.** |
| **The argument** | `FileSaveStore` writes one `SaveData` per device. Under (a), each `ChallengeSlot.BaseCount` is snapshotted **once per tablet per day**. With 25 students on 5-10 shared tablets, **the second child to pick up a tablet finds Today's Jobs already done by the first, and can never complete one.** The feature that [NEXT_TASKS.md](NEXT_TASKS.md) calls "the single strongest reason for a child to reopen the app" is not merely diluted under (a) — for most children it does not function. |
| **The same applies to the evaluation** | `Stats.BestStreakDays` and `Stats.ChallengesCompleted` would be *device* statistics, not child statistics. §10's two headline measures for objective 1(d) — completion rate and streak length across 25 children — cannot be collected at all. |
| **Cost of (b)** | `[M]`. The schema bump is happening anyway, so the marginal cost is a profile-picker screen and a `FileSaveStore` keyed by profile id. Doing it in a v4 later costs a second migration. |
| **If (a) is chosen anyway** | Then Ch. III's Implementation Plan **must** state one device per child for the full two weeks, and §10's streak measures must be dropped from the evaluation instrument rather than reported as if they meant something. Say so in the manuscript rather than discovering it in the data. |
| **Deadline** | Before Ch. III's "Installation and Setup" week, and before Kai starts the v3 bump. |

---

## 12. Requires manuscript revision

1. **The growth cycle numbers.** Any statement or table implying a crop matures
   in minutes must go, and Ch. III's Alpha table rows "Watering" and "Weed
   Removal" become genuinely testable for the first time — §5.5 is the script
   that produces their Actual Result. *Cost:* a table edit plus one sentence
   naming the compression: **"about one hour of watered in-game growth per real
   growing day."** **Needed before the Alpha table is run.**
2. **Pechay as a declared demo crop.** Real pechay is 30-45 days; the game's is
   three minutes. That is a demo mode, not a compression, and a panelist who
   checks one crop against a seed packet will check that one. *Cost:* one
   footnote saying Pechay is a deliberately accelerated tutorial crop and the
   other three carry the realism claim.
3. **Daily challenges and FR #9.** §7 meets FR #9 and objective 1(d), but FR #9
   currently pairs "interactive mini-games **and** gardening challenges" as two
   features. If §11.2 is accepted, the wording must be revised so they are one.
   *Cost:* one sentence.
4. **Save schema v3.** If Ch. III documents the save file's shape, the
   `ChallengeDay` fields and the two new `PlayerStats` counters must be added.
   *Cost:* a diagram or table edit.
5. **The five §4 decisions and §5's profiles question**, per §11 — each carries
   its own edit and deadline, listed there.

Nothing in this document changes the locked tools (Unity, C#, Visual Studio,
Android Studio, Canva), the offline-and-standalone rule, the Three-Tier
Architecture, the ISO/IEC 25010 framing, or the four crops. No new third-party
dependency. All art is generated by `tools/art/` as before, and this design
adds none.

---

## 13. Open questions

1. **Is the visit model right?** §2 assumes one session per weekday and no
   weekend play. If children take tablets home, everything below is safe but
   over-cautious; if sessions are twice a day, §3.3's table needs redoing with
   6 h and 18 h gaps. **This is the one number to confirm before Kai types
   anything.**
2. **Age band.** 6-12 at Grade 3 is assumed. A narrower Grade 4-6 band would
   allow longer challenge sentences and would reopen the perfect-quiz challenge
   that §7.1 deliberately cuts.
3. **Is Okra's 8-hour margin enough?** It is the thinnest of the three long
   crops. If a playtest shows children reaching okra at 77% and reading it as
   "nearly ripe, why can't I pick it", raise okra's G to 48 h and accept that
   the Wednesday promise loses its four hours of slack.

**What I would playtest first**, in order:

1. **The stall, with one child and the time-skip.** Show a plant that stopped.
   Ask them to teach a puppet why it is small. If they say "it was thirsty" or
   "the weeds", the model taught something. If they say "it's broken", the
   feedback on the plot is the problem, not the numbers.
2. **The Pechay first session.** Four Pechay plots, three minutes, one child,
   no instructions. Count taps and watch for frustration. This is the busiest
   the game ever gets, and §4's whole argument rests on it being busy rather
   than frantic.
3. **Day two of the challenges**, with the same child. Do they open the app
   wanting to know what today's jobs are? That is the only real test of whether
   §7 earns its place.
