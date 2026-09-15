# Levels v1: XP, the curve, and how a child sees it

Where garden work turns into a gardener level, in numbers Kai can build LGH-7
(Core XP and level rule) and LGH-11 (Progress panel row and level-up toast)
from. Answers GitHub issue #4 (LGH-4, `docs/FEATURE_ISSUES.md` §LGH-4).

**Why a new file.** `ECONOMY.md` scopes levels out of itself (line 10), and
this spec spans a Core rule, a save field, a panel row, a toast and two sprites,
the same footprint as `TOOLS.md`. Coin numbers are quoted from `ECONOMY.md` for
comparison only; if they disagree, `ECONOMY.md` wins on coins and this file
wins on XP.

**Ground truth.** Tree `feature-lgh-4-level-spec`, created from
`feature-lgh-1-economy-design` @ `2f53037`. Paths are relative to
`src/LittleGardenHelpers/Assets/_Project/`. Also read: `TOOLS.md` @ `0ee3850`
(LGH-3), `UI.md` §6.10 @ `46a22d4` (LGH-2, the Market panel), Kai's LGH-5
(`fd65587`) and LGH-6 (since committed as `eb6946f` on
`feature-lgh-6-tool-effects`), and D18-D22 as recorded in `FEATURE_ISSUES.md`
§7 on `feature-lesson-picker` @ `0911753` (this branch's base predates
them). Shipped `SaveData` was **v2** when this was written; *D23 (2026-09-16) made
v3 the economy bump (these XP fields) and moved profiles to v4.* Audience ages 6-12, Grade 3
reading level (D0, fixed). None of these files is edited by this spec.

**Acceptance criteria of issue #4, and where each is answered**

| # | Criterion | Section |
|---|---|---|
| AC1 | XP values, curve and every level reward are numbers with no gaps | §1.1, §2, §4.4 (the ledger), §7.1 |
| AC2 | XP sources align with `PlayerStats` Planted / Watered / Weeded / Harvested / Quizzes | §1.1, §1.4 |
| AC3 | First level-up inside session one | §2, §5.4 |
| AC4 | No level gates any crop or plot | §0, §4.1, §7.4 `Levels_NeverGateCropsOrPlots`, §12 |
| AC5 | Rewards: titles (Grade 3), a trophy-tier badge (D4), tool-tier unlock levels | §2 titles, §4.2 trophy, §4.3 unlock levels (**every tier unlocks at Level 1**; the non-binding contingency numbers are there too) |
| AC6 | Renders in the existing Progress panel plus the existing toast; no new screen | §6 |

**Decisions this spec is written under** (unanswered ones at their recommended
reading; each row says what moves here if the answer differs)

| Decision | Reading used | If answered differently |
|---|---|---|
| D0 audience | ages 6-12, Grade 3 (fixed 2026-09-13) | — |
| D4 trophies distinct from badges (GROWTH.md §11.3, **open**) | build: label top-tier `BadgeStyle 0` badges "Trophy" | if "revise the manuscript", `garden-trophy` (§4.2) stays as an ordinary badge row; only the word "Trophy" in its label goes. No number moves |
| D9 per-child profiles (answered (b), 2026-09-12) | `Xp` and `LevelAnnounced` live in `profiles/<id>.json` | — |
| D14 when to build (**open**) | specs before the defence, builds (LGH-7, LGH-11) after | if built before, R16 becomes a pre-defence Scope edit (§13) |
| D15 market (**open**) | NPC market buys harvest | none: selling pays 0 XP (§1.2) |
| D16 seed prices (**open**) | seeds free | none: planting pays 0 XP either way (X8) |
| D17 upgrades (**open**) | tool tiers | §4.3's unlock table covers exactly the four tiers of `ECONOMY.md` S1-S4 |
| D18 session length (**open**) | 15 min recommended; §5 models 20 (daily) and 15 (twice a week) like `ECONOMY.md` §9 | none: §5.4 shows 10, 15 and 20 minutes land on the same levels |
| D19 quiz coins flat 8 (**open**) | flat 8 | none: quiz XP is its own flat 20 (X9), independent of coins |
| D20 pechay uncapped (**open**) | uncapped | none: §3 is the same call for XP |
| D21 clock tampering (**open**) | accepted limitation | a forwarded clock ripens crops, so it mints harvest XP exactly as it mints coins; no extra rule here (§3) |
| D22 beta build content (**open**) | the beta ships without the economy | levels are post-beta too; §7.3's back-fill reads real beta saves |
| Jerry, 2026-09-14 | Android Back on Garden goes to the main menu (LGH-9); a resume from background does not show the menu | covered in §6.3 |

**Assumptions, stated so they can be corrected**

1. **Session length (D18 open):** 20 minutes for a daily child, 15 for a
   twice-a-week child, 5 minutes a quiz, exactly as `ECONOMY.md` §9. §5.4 shows
   every landing level is the same at 15 and at 20 minutes.
2. **The fresh profile's level is shown as "Level 1".** The issue's "level 0"
   is read as *the starting state*. A six-year-old reads "Level 0" as
   "nothing"; every game they know starts at 1. Core stores XP, never a level,
   so this is one constant (§2).
3. **Challenges (GROWTH.md §7) and the streak stay unbuilt** for this spec. They
   are given an explicit XP value of 0 (§1.2) so LGH-7 is not reopened later.
4. **Save order (amended by D23, 2026-09-16): LGH-8 is the v3 bump** and runs
   §7.3's back-fill on v2 saves; profiles follow in v4. Every field it reads
   already exists in v2.

---

## 0. The one sentence

> **XP counts the care a child's plants received over real time. A level is a
> name for how much of that care there has been. A level never unlocks,
> changes or speeds up anything in the garden.**

Loop position: *plant → water → weed → wait → harvest → **XP** → (a level-up,
sometimes) → plant again.* XP rides on the same events that already feed
`PlayerStats`; it adds no action, no screen and no timer.

---

## 1. XP sources and values (LGH-7)

### 1.1 The table

| # | Event | XP | Limit | Aligned counter | Why this value |
|---|---|---|---|---|---|
| X1 | Harvest a **pechay** | **1** | none | `Stats.Harvested` | the 3-minute demo crop; see §3 |
| X2 | Harvest an **okra** (44 h) | **30** | none | `Stats.Harvested` | 4 harvests in the beta = 120 per plot |
| X3 | Harvest a **tomato** (68 h) | **40** | none | `Stats.Harvested` | 3 harvests = 120 per plot |
| X4 | Harvest an **eggplant / talong** (92 h) | **60** | none | `Stats.Harvested` | 2 harvests = 120 per plot |
| X5 | Water an **okra, tomato or eggplant** | **2** per plant watered | the 0.9 top-up rule | `Stats.Watered` | a visit with no harvest still moves the bar |
| X6 | Pull a weed from an **okra, tomato or eggplant** | **2** per weed pulled | one weed sprouts per 12 h, cap 5 | `Stats.Weeded` | same |
| X7 | Water or weed a **pechay** | **0** | — | `Stats.Watered` / `Weeded` | pechay water can be re-tapped every 12 s (§3) |
| X8 | Plant a seed (any crop) | **0** | — | `Stats.Planted` | free and instant; the harvest pays for it |
| X9 | Finish a quiz, **first time**, any score | **20** | once per quiz id (3 quizzes) | `Stats.QuizzesCompleted` | flat, so a weaker reader does not level slower (`ECONOMY.md` §3's argument) |
| X10 | Finish a quiz again | **0** | — | `Stats.QuizzesCompleted` | practice pays points, not levels |

**Lifetime quiz XP: 60, exactly.** Harvest XP is keyed by crop id; an unknown
crop id (a crop removed from the catalogue) pays 0, as the tool and growth
rules already treat it.

Care XP is **per plant, not per tap**, the same rule `TOOLS.md` §2.5 set for
points and stats: a can T3 tap that waters three long crops and a pechay pays
2 + 2 + 2 + 0 = 6 XP, exactly what four T1 taps would. **No tool changes XP per
hour**, because how often a plant needs water or weeding comes from
`PlantDefinition`, which no tool touches.

### 1.2 Everything else pays 0 XP, by name

Reading a lesson (its pages are the start of the quiz flow, `QuizScreen.cs:249`;
X9 covers it) · unlocking a badge · a perfect quiz (`Stats.PerfectQuizzes`;
correctness never changes XP) · selling · the basket T2 bonus, at harvest or at
sale (`TOOLS.md` §8 conflict 1 already removed issue #3's "XP bonus") · buying ·
owning any tool tier · daily jobs and all-jobs bonus (GROWTH.md §7.4) · the
streak · the debug time-skip · time passing while the app is closed (XP is paid
by taps, never by the clock) · opening or resuming the app.
Daily jobs would pay twice for care X5-X6 already pay, and a daily XP bonus
would put a calendar pull on levels, which is streak pressure under another
name.

### 1.3 XP is its own counter, not points

| | Points (today) | XP (this spec) |
|---|---|---|
| Pechay, 4 plots, 20 min, a child who taps every prompt | about **1,496** (480 harvest + 216 weeds + 800 water re-taps every 12 s) | **24** |
| A first quiz, 0/8 vs 8/8 | 0 vs 50 | 20 vs 20 |
| A can T3 tap on 4 thirsty plants | 8 (per tap rises with tools) | per plant, unchanged per hour |
| Where it shows | HUD star, on every tap | Progress panel + level-up toast only |

If XP were points, one 20-minute session of re-tapping pechay water would carry
a child past the top level (1,496 against 1,200), a quiz would level strong readers
faster, and buying a tool would speed up levels. Points stay what they are:
fast, per-tap feedback that is allowed to be spammy. XP is slow and bounded by
real time. **Nothing about points changes.**

### 1.4 Alignment with the `PlayerStats` counters

Every XP grant sits on the **same code path, in the same call, as the counter
increment it is aligned with** (`Scripts/Core/SaveData.cs:64-68`). XP adds no
event of its own, so a counter and its XP can never disagree about whether
something happened.

| Counter | Incremented today by | XP paid at that increment | Zero, and why |
|---|---|---|---|
| `Planted` | a plant tap on an empty plot | **0** (X8) | seeds are free (D16) and planting is instant; paying for it would reward re-planting over tending |
| `Watered` | each plot a water tap tops up (per plant, `TOOLS.md` §2.5) | **2** long crop, **0** pechay (X5, X7) | pechay re-waters every 12 s |
| `Weeded` | each weed pulled (per weed) | **2** long crop, **0** pechay (X6, X7) | same |
| `Harvested` (`RecordHarvest(cropId)`) | a harvest tap | **1 / 30 / 40 / 60** by crop (X1-X4) | — |
| `QuizzesCompleted` | `GardenService.CompleteQuiz` | **20** on first completion of a quiz id, else **0** (X9, X10) | repeats are practice |
| `PerfectQuizzes` | a full-marks completion | **0** | a weaker reader must not level slower |

**Invariant** (tested, §7.4 `Xp_BoundedByCounters`): for any profile built by
play from zero, `Xp <= 60 * Stats.Harvested + 2 * (Stats.Watered + Stats.Weeded)
+ 20 * (distinct quiz ids in QuizHistory)`. XP can only be as large as the
counters allow, which is the practical meaning of "aligned".

---

## 2. The curve (LGH-7)

Level is a pure function of XP. Ten levels. `XpToReach[level - 1]`:

| Level | XP to reach | Gap from previous | Title (≤ 13 chars) | In garden terms |
|---|---|---|---|---|
| **1** | **0** | — | New Gardener | a fresh profile |
| **2** | **3** | 3 | Seed Planter | any 3 pechay, or any 1 quiz |
| **3** | **35** | 32 | Water Helper | |
| **4** | **75** | 40 | Weed Puller | |
| **5** | **130** | 55 | Sprout Helper | |
| **6** | **210** | 80 | Plant Keeper | |
| **7** | **340** | 130 | Green Grower | |
| **8** | **520** | 180 | Crop Farmer | |
| **9** | **800** | 280 | Harvest Hero | |
| **10** | **1200** | 400 | Garden Master | the top level |

Rules:

- Gaps never shrink (3 ≤ 32 ≤ 40 ≤ … ≤ 400).
- **First level-up inside session one, whatever the session:** Level 2 is 3 XP,
  which is three pechay harvests (the first round of four pechay plots, about
  4 garden minutes) or any one quiz. It holds for a 10-minute session, a child
  who skips quizzes, and a child who skips pechay.
- **Max is 10.** XP keeps counting past 1,200 (the Progress panel shows
  "Top level!"). No prestige, no reset (out of scope, issue #4).
- XP is clamped to **0 … 999,999** (integer safety, same idea as
  `ECONOMY.md`'s wallet cap). **XP never decreases.** No rule subtracts it.
- Every title starts with a consonant, so "You are a ___ now." is correct for
  all ten. No title repeats a badge title (`AchievementContent.cs`).

---

## 3. Pechay cannot farm the curve into meaninglessness

Pechay's XP is set by its growth time, which no tool may shorten (the tool
law), so this ceiling holds with every tool owned. Pechay's water and weeds pay
0 XP, so the 12-second water re-tap channel that makes points farmable does
nothing here.

| | XP per 20-min session | XP per garden minute | Level after 10 weekday sessions | Level 10 reached |
|---|---|---|---|---|
| **Diligent child** (3 long crops + 1 pechay, §5) | 22 to 100 (avg 59) | **2.9** (steady) | **8** | session **21** (week 5) |
| Pechay only, perfect 180 s, 20 min a day | 24 | 1.2 | 6 | session **50** (week 10) |
| Pechay only, typical 240 s, 20 min a day | 20 | 1.0 | 5 | session **60** |
| Pechay only, perfect, **60 min a day** | 80 | 1.2 | 9 | session 15 |

**Per garden minute, tending long crops levels about 2.5 times faster than
pechay.** The only way pechay catches up is by playing much longer, at about 7
taps per XP (plant, 2 waters, 3 weeds, harvest) against about 0.5 taps per XP
for a long-crop plot. Every one of those XP still needed a real plant grown
under the watering and weeding rule. **Defended, not capped**, for the reason
`ECONOMY.md` §4.2 gives: a cap ("no more XP today") is a come-back-tomorrow
mechanic the child-safety block bans. This is the same call D20 recommends for
pechay coins.

**The clock (D21).** Setting the device clock forward ripens long crops, so it
pays harvest XP the way it pays coins. No rule is added here: under D21's
recommended reading this is a documented limitation of an offline game, the
beta sessions are supervised, and a clamp would belong to growth, not to XP. XP
never reads the clock itself, so a backward jump cannot take any away.

**The dial if the playtest shows children abandoning long crops for levels:**
X1 pechay harvest XP 1 → 0. One constant. **It trades away the session-one
guarantee for a child who skips the quiz:** long crops planted at the end of
session one need no care until day two (okra drops below 0.9 water after
3.4 h, the first weed comes at 12 h), so that child levels up in session two.
If the dial is pulled, either accept that or lower Level 2 to what one quiz or
one day-two care visit pays.

---

## 4. Rewards of a level

### 4.1 What a level gives

| Reward | Detail |
|---|---|
| **A title** | §2, shown on the Progress row and in the level-up toast |
| **A level-up moment** | one toast (§6.2) |
| **A trophy at Level 10** | one badge row, `garden-trophy` (§4.2) |
| **Tool-tier unlock levels** | **Level 1 for all four tiers**: every tier is buyable from a fresh profile, limited only by coins (§4.3) |
| Crops, plots, lessons, quizzes, badges, prices, growth | **never touched by level** |

The full level-by-level ledger is §4.4.

### 4.2 The trophy (ties into D4)

| Id | Title | Description | Condition | Threshold | BadgeStyle |
|---|---|---|---|---|---|
| `garden-trophy` | Garden Trophy | Reach Level 10. | `LevelReached` (**append** to `AchievementCondition`, never insert; it is serialised as an int. GROWTH.md §7.7 also appends two values; the int is assigned by merge order, never by either document) | 10 | 0 (star) |

`AchievementService.Progress` returns `LevelCurve.LevelFor(profile.Xp)` for it,
so the badges screen shows "(6 / 10)". Style 0 with a threshold of 10 is
exactly the rule GROWTH.md §11.3 recommends for labelling a badge a
**Trophy**, so the level system supplies the manuscript's "trophies" one honest
example.

**D4 dependency.** D4 is open. Under its recommended answer (build the trophy
tier) this row is labelled Trophy with the other `BadgeStyle 0`, threshold ≥ 10
badges. If D4 is answered "revise the manuscript", the row still ships as an
ordinary badge with the same id, condition, threshold and style; only the label
changes, and the title "Garden Trophy" becomes **"Top Gardener"** (12
characters, not a badge or level title already in use).

**Blocker for this row:** `BadgesPanel` holds **exactly 10 rows and has no
ScrollRect** (`UI.md` §BadgesPanel: an eleventh badge is invisible). GROWTH.md
§7.7 already queues three more. A ScrollRect on `BadgeGrid` is a `[S]` item
that must land **before** LGH-11 adds this row. If it does not, LGH-11 ships
the level row and toast and leaves the trophy row out; nothing else depends on
it.

### 4.3 Levels do not gate tool tiers (conflict with issue #4's text, resolved)

Issue #4 lists "tool-tier unlock levels" as a level reward; `ECONOMY.md` §7.1,
§7.8 and its §8 row "Tool locked by level" leave room for one. **Resolved: no
tier is gated by level.** Three reasons, each sufficient:

1. **A binding gate is a second wait on top of coins.** A child who earned 30
   coins and is told "not yet, you need Level 4" has been refused something
   they earned, for a reason unrelated to their garden. That is a dead end in
   the shape principle 4 forbids.
2. **A non-binding gate is theatre.** Checked against both simulated children:
   they reach the level that affords each tool before or in the session they
   afford it (§5), so a gate placed there never fires, while still costing a
   shop state, strings, a `RequiresLevel` field on Kai's `ShopItem`, and a test.
   The only children it would ever stop are migrated beta profiles holding
   coins earned under 5-a-harvest (`ECONOMY.md` §8), which is confiscation by
   another route.
3. **It could never be announced.** "Level 4! The big can is in the shop" is a
   prompt to buy outside the shop, which `ECONOMY.md` §10 bans.

**The unlock levels, as numbers** (AC5 asks for them; this is the answer, not
a gap):

| Tier | Shop id (`EconomyTable`, LGH-5) | Price (`ECONOMY.md` §1.2) | **Unlock level (v1)** | Contingency level if O1 flips | Level each simulated child is at when the session they can afford it **starts** |
|---|---|---|---|---|---|
| Glove T2 | `glove_t2` | 10 | **1** | 1 | L1-L3 |
| Watering can T2 | `watering_can_t2` | 30 | **1** | 3 | L3-L4 |
| Basket T2 | `basket_t2` | 60 | **1** | 5 | L5-L6 |
| Watering can T3 | `watering_can_t3` | 100 (needs T2) | **1** | 7 | L7-L8 |

The last column comes from `ECONOMY.md` §9's purchase order crossed with §5's
XP, over eight variants (diligent 20 / 15 / no quiz; sporadic 15 / 20 / no
quiz / 10 / 10 with no quiz; script `sim-gates.mjs`, scratch). It reproduces
`ECONOMY.md` §9.1's S1 / S3 / S5 / S9 exactly. The contingency column is the
**lowest** of those levels, so even if O1 flips, no simulated child is ever
refused, which is reason 2 above in numbers: a gate set where it cannot bind is
cost with no effect, and a gate set any higher refuses coins a child earned.
LGH-7 therefore implements **no unlock rule at all**; the v1 column is a
statement of what "no rule" means, and `Levels_NeverGateShop` (§7.4) tests it.

**Loud consistency note.** This keeps the rule the Market spec was built on:
`UI.md` §6.10 @ `46a22d4` (LGH-2) reads "Levels do not gate tiers (LEVELS.md
§4.3)" and shows no level on the panel. **Nothing in LGH-2 changes.** Its
"If a level ever gates a tier" contingency ("At level {n}.") would use the
contingency column above, verbatim.

So Kai's `ShopItem` (LGH-5) gains **no** level field, and `Shop.Buy` never reads
XP. **Tala: when these branches are merged, strike the text that still promises
level gates on tools:** `ECONOMY.md` §7.1's "and for a tool locked behind a
level, the price and the level both show", §7.8, and §8's "Tool locked by
level" row; `FEATURE_ISSUES.md:63` ("plus tool-tier unlock gating") and `:180`;
the R16 row of `MANUSCRIPT_REVISIONS.md` ("recognition + tool-tier unlocks
only" becomes "recognition only"); and issue #4's own AC5 wording (not edited
here, to keep each PR to its own file). **O1 is decided (Jerry, 2026-09-14): no
level gates a tool tier, for now.** If that is ever revisited, the contingency
column is the whole of what it needs.

### 4.4 The reward ledger, level by level (what LGH-7 and LGH-11 build)

| Level | XP to reach | Title | Toast title / line | Badge | Tool tiers unlocked | Anything else |
|---|---|---|---|---|---|---|
| 1 | 0 | New Gardener | none (never toasted) | — | all four (glove T2, can T2, basket T2, can T3), coins permitting | nothing |
| 2 | 3 | Seed Planter | "Level 2!" / "You are a Seed Planter now." | — | — (already unlocked) | nothing |
| 3 | 35 | Water Helper | "Level 3!" / "You are a Water Helper now." | — | — | nothing |
| 4 | 75 | Weed Puller | "Level 4!" / "You are a Weed Puller now." | — | — | nothing |
| 5 | 130 | Sprout Helper | "Level 5!" / "You are a Sprout Helper now." | — | — | nothing |
| 6 | 210 | Plant Keeper | "Level 6!" / "You are a Plant Keeper now." | — | — | nothing |
| 7 | 340 | Green Grower | "Level 7!" / "You are a Green Grower now." | — | — | nothing |
| 8 | 520 | Crop Farmer | "Level 8!" / "You are a Crop Farmer now." | — | — | nothing |
| 9 | 800 | Harvest Hero | "Level 9!" / "You are a Harvest Hero now." | — | — | nothing |
| 10 | 1200 | Garden Master | "Level 10!" / "You are a Garden Master now." | **`garden-trophy`** (§4.2), toasted right after | — | "Top level!" on the row; XP keeps counting |

"Nothing" is deliberate: no coins, points, seeds, plots, crops, lessons or
growth change at any level. Every cell is final; there is no "TBD".

---

## 5. Simulation: where both children land

### 5.1 Model

Identical to `ECONOMY.md` §9 so the two documents describe the same child.
Session 1: all four plots on pechay, long crops planted in three plots at the
end, one plot stays pechay. One quiz a session until the three are done. Each
visit a long plot banks min(gap, D, S) effective hours (GROWTH.md §3.3); if
ripe it is harvested and replanted (no care that visit), otherwise the child
waters it once (X5) and pulls every weed that sprouted, min(5, gap / 12 h)
(X6). Pechay counts are `ECONOMY.md` §9's published counts where it gives them,
otherwise floor((garden minutes − 3) / 4) on one plot. Scripts:
`sim-levels-final.mjs` (every table in §3 and §5) and `sim-gates.mjs` (§4.3's
purchase-session levels), in the session scratchpad, not committed. Re-run on
2026-09-14 against this text: every figure in §3, §5 and §7.3 reproduced.

The long-crop harvest sessions it produces match `ECONOMY.md` §9 exactly
(diligent: okra S3, S5, S7, S9; tomato S4, S7, S10; eggplant S5, S9;
sporadic: okra + tomato S3, all three S5).

### 5.2 Diligent child: every weekday, 20 minutes

| S | Day | Quiz | Pechay | Harvest XP | Care XP | Earned | Total | Level |
|---|---|---|---|---|---|---|---|---|
| 1 | Mon | 20 | 8 | — | 0 | 28 | 28 | **2** |
| 2 | Tue | 20 | 3 | — | 18 | 41 | 69 | **3** |
| 3 | Wed | 20 | 3 | 30 okra | 12 | 65 | 134 | **5** |
| 4 | Thu | 0 | 4 | 40 tomato | 12 | 56 | 190 | 5 |
| 5 | Fri | 0 | 4 | 90 okra + eggplant | 6 | 100 | **290** | **6** |
| 6 | Mon | 0 | 4 | — | 36 | 40 | 330 | 6 |
| 7 | Tue | 0 | 4 | 70 okra + tomato | 6 | 80 | 410 | **7** |
| 8 | Wed | 0 | 4 | — | 18 | 22 | 432 | 7 |
| 9 | Thu | 0 | 4 | 90 okra + eggplant | 6 | 100 | 532 | **8** |
| 10 | Fri | 0 | 4 | 40 tomato | 12 | 56 | **588** | 8 |

**End of week one: Level 6 (290 XP). End of the ten-session beta: Level 8
(588 XP).** Then about 287 XP a week: Level 9 in week 3, **Level 10 in
session 21** (week 5). Six level-ups in the beta; never two sessions in a row
without one.

### 5.3 Sporadic child: Monday and Thursday, 15 minutes

| S | Day | Quiz | Pechay | Harvest XP | Care XP | Earned | Total | Level |
|---|---|---|---|---|---|---|---|---|
| 1 | Mon | 20 | 4 | — | 0 | 24 | 24 | **2** |
| 2 | Thu | 20 | 2 | — | 36 | 58 | **82** | **4** |
| 3 | Mon | 20 | 1 | 70 okra + tomato | 12 | 103 | 185 | **5** |
| 4 | Thu | 0 | 3 | — | 36 | 39 | **224** | **6** |
| 5 | Mon | 0 | 3 | 130 all three | 0 | 133 | 357 | **7** |
| 6-10 | | | | | | | 692 | 8 |

**End of week one (2 sessions): Level 4 (82 XP). End of the two-week beta
(4 sessions): Level 6 (224 XP).** Then about 148 XP a week, **Level 10 in
session 17** (week 9).

**What neglect costs, in levels.** Per *week*, the daily child earns about
twice the XP (287 against 148) and reaches the top level in 5 weeks against 9.
Per *visit* the sporadic child earns a little more, because each visit finds
more weeds and banks a longer gap; the work per visit is genuinely larger, and
it is the calendar, not the visit, that the lesson is about.

### 5.4 Robustness: session length, quizzes, pechay

| Variant | Session 1 | End week 1 | End of beta | Level 10 |
|---|---|---|---|---|
| Diligent 20 min (base) | L2 (28) | L6 (290) | L8 (588) | S21 |
| Diligent **15 min** | L2 (24) | L6 (280) | L8 (573) | S21 |
| Diligent, pechay by formula instead of §9's counts | L2 (32) | L6 (294) | L8 (592) | S21 |
| Diligent, **no quizzes** | L2 (16) | L6 (240) | L8 (538) | S21 |
| Diligent, **no pechay after session 1** | L2 (28) | L6 (276) | L8 (554) | S22 |
| Sporadic 15 min (base) | L2 (24) | L4 (82) | L6 (224) | S17 |
| Sporadic **20 min** | L2 (32) | L4 (91) | L6 (236) | S17 |
| Sporadic, **no quizzes** | **L2 (4)**, margin 1 | L3 (42) | L5 (166) | S18 |
| Sporadic **10 min** (D18's failing case for coins) | L2 (20) | L4 (76) | L6 (215) | S17 |

**15 against 20 minutes moves no landing level for either child**, because
pechay (the only session-length-sensitive source) pays 1 XP. Thresholds were
placed away from the landing clusters: Level 3 at 35 sits above every
session-one total (max 32), Level 4 at 75 below both sporadic week-one totals
(82 and 91; the 10-minute variant is 76, margin 1), Level 6 at 210 below both sporadic beta totals (215-236).

---

## 6. Recognition: what the child sees (LGH-11)

No new screen, no HUD change (the HUD has 24 units of slack). XP is **never
shown per tap**: the harvest already pops points, and a third number on the
plot is noise for a six-year-old. The cause-and-effect moment is the toast,
which starts in the same frame as the tap or quiz result that caused it.

### 6.1 Progress panel: one new row

**Layout A (recommended): a full 132-tall row under the summary; the quiz list
drops from 3 rows to 2.** Card-local budget, down from the card's top edge, in
the builder comment's own form (`SampleGardenBuilder.cs`, above
`BuildProgressPanel`):

```
  Title            74 .. 114     (Display 56)                 unchanged
  Summary         156 .. 180     (Label 32)                   unchanged
  Level row       228 .. 360     860 x 132                    NEW
  Stat grid       380 .. 664     3 x 2 of 280 x 132           was 228
  Crop meter cap  712 .. 752     (Label 32)                   was 560
  Crop meter      768 .. 888     480 x 120                    was 616
  Crop shelf      912 .. 1112    4 of 208 x 200               was 760
  Quiz caption   1160 .. 1200    (Label 32)                   was 1008
  Quiz list      1216 .. 1492    2 of 860 x 132, spacing 12   was 1064, 3 rows
  card bottom    1540            -> 48 of margin (panel edge minimum is 40)
```

`anchoredPosition` y values for `BuildProgressPanel`: `StatGrid` −380,
`CropMeterLabel` −732, `CropMeter` −828, `CropShelf` −912, `QuizCaption` −1180,
`QuizList` −1216 with sizeDelta (860, **276**). `ProgressScreen.MaxQuizRows`
3 → **2**. Nothing else on the panel changes.

Why A: the level is the headline of "My Work", so it gets a full row in the
list-row role (860 x 132) rather than a squeezed line, and the only cost is the
oldest quiz attempt, which the "Quizzes" and "Perfect" counters still count.
**Layout B (fallback, not recommended):** replace the Summary line with a
96-tall row, keep 3 quiz rows; badge 84, title 40, meter 192 x 48 crammed under
it. It avoids moving six y-values but breaks the one-size-per-role ladder.

**Inside the row** (`LevelRow`, anchor (0.5, 1), pivot (0.5, 1), pos (0, −228),
size (860, 132)):

| Element | anchor / pivot | position / offsets | size | Spec |
|---|---|---|---|---|
| background | stretch | — | — | `button_cream`, Sliced, white, **`pixelsPerUnitMultiplier = 2`** (the 64-border fix `UI.md` §BadgesPanel gives every 120-132 row), raycast off |
| `LevelBadge` | (0, 0.5) / (0, 0.5) | (16, 0) | **120 x 120** | `level_badge`, Simple, `preserveAspect` |
| `LevelNumber` (child of badge) | centre | (0, **−11**) | (96, 64) | TMP **48**, Center, Ink, NoWrap. −11 = the disc sits 46/512 below the sprite centre |
| `LevelTitle` | (0, 0.5)-(1, 0.5) | offsetMin (152, 4), offsetMax (−24, 60) | — | TMP **40**, Left, Ink, NoWrap, Ellipsis: `"Level {n}: {Title}"` |
| `LevelMeter` | (0, 0.5) / (0, 0.5) | (152, −30) | **192 x 48** (4:1, the plot meter's size) | `meter_frame` Simple + child `Fill` `meter_fill_level`, Filled, Horizontal, from Left |
| `LevelCaption` | (0, 0.5)-(1, 0.5) | offsetMin (360, −58), offsetMax (−24, −2) | — | TMP **32**, Left, Ink, NoWrap |

Runtime (`ProgressScreen.BuildLevel`, called first in `Rebuild`):

| Field | Value |
|---|---|
| `LevelNumber.text` | `LevelFor(xp)` |
| `LevelTitle.text` | `$"Level {n}: {LevelCurve.Title(n)}"` (longest: "Level 10: Garden Master", 23 chars, about 440 of 684 units) |
| `Fill.fillAmount` | `LevelCurve.Progress01(xp)`: (xp − reach(n)) / (reach(n+1) − reach(n)); **1 at Level 10** |
| `LevelCaption.text` | `$"{reach(n+1) - xp} more to Level {n+1}"`; at Level 10 **"Top level!"** |
| On `Open` | the fill tweens 0 → value over **300 ms**, ease-out, unscaled time; skipped if the panel closes. No sound |

### 6.2 The level-up toast

Reuses `AchievementToast` and its queue unchanged in position, timing and
sound (`AchievementToast.cs`: slide 350 ms ease-out, hold 2.5 s,
`SoundId.BadgeUnlocked`), so a level-up and a badge feel like one family.

| Element | Badge toast (today) | Level-up toast |
|---|---|---|
| Icon, 120 x 120 at (44, 0) | `reward_*` by `BadgeStyle` 0-3 | `level_badge` = **`BadgeStyle` 4** (append `"level_badge"` to `FillBadgeSprites`) |
| New `LevelNumber` child on the icon | hidden | shown: TMP **48**, Center, Ink, pos (0, −11), size (96, 64) |
| Title, TMP 48 | badge title | **`"Level {n}!"`** (9 chars max) |
| Description, TMP 32, Ink 0.80 | badge description | **`"You are a {Title} now."`** (longest 28 chars, well inside the 652-unit well) |

It is delivered as a synthetic `AchievementDefinition` so the queue and
`Announce` need only the style-4 branch: `Id = "level-" + n`, `Title`,
`Description` as above, `BadgeStyle = 4`, `Threshold = n` (the number drawn on
the badge). It is never added to the catalogue or to `UnlockedAchievementIds`.

**When it fires** (`GameManager`, no new call sites): at the **top** of
`CheckAchievements()` (`Scripts/Runtime/Managers/GameManager.cs:220`), which
already runs at garden start (`Scripts/Runtime/Views/GardenScreen.cs:151`),
after every tap (`:216`) and after a quiz (`Scripts/Runtime/Views/QuizScreen.cs:282`).

**Watch the early return.** Today's method returns before `SaveNow()` when no
badge unlocked (`GameManager.cs:224-225`). The level check must not be put
behind that return, and a level-up with no badge must still save. The whole
method becomes:

```csharp
public void CheckAchievements()
{
    if (Profile == null) return;
    bool changed = false;

    int level = LevelCurve.LevelFor(Profile.Xp);
    if (level > Profile.LevelAnnounced)
    {
        Profile.LevelAnnounced = level;                        // highest level only
        AchievementUnlocked?.Invoke(LevelToast.For(level));    // queued before badges
        changed = true;
    }

    if (_achievements != null)
    {
        List<string> newlyUnlocked = AchievementService.Evaluate(Profile, Achievements, CropIds);
        foreach (string id in newlyUnlocked)
        {
            AchievementDefinition definition = _achievements.Find(id);
            if (definition != null) AchievementUnlocked?.Invoke(definition);
        }
        if (newlyUnlocked.Count > 0) changed = true;
    }

    if (changed) SaveNow();
}
```

This is specification, not a patch: LGH-11 owns the edit. `LevelToast.For` and
`LevelToast.ShouldAnnounce` are engine-free helpers in `Scripts/Core/Levels.cs`
so the toast rule is testable (§7.4).

One rule covers every case: **one toast, for the highest level reached, never
one per level crossed**, and it is queued **before** the badges that the same
event earned. Order after the tenth-level harvest: "Level 10!" → "Garden
Trophy" → any other badge.

### 6.3 Every state

| State | XP / `LevelAnnounced` | Progress row | Toast |
|---|---|---|---|
| **Fresh profile** | 0 / 1 | badge "1", "Level 1: New Gardener", empty bar, "3 more to Level 2" | none |
| **First level-up** (3rd pechay or 1st quiz) | 3+ / 2 | "Level 2: Seed Planter" | "Level 2!" in the tap's frame |
| **Level-up on a harvest** | | | toast drops over the garden while the harvest pop plays; neither waits for the other |
| **Level-up at the end of a quiz** | | results stay on screen | the toast is the last sibling (`Scripts/Editor/SampleGardenBuilder.cs:845`), so it draws **over** the quiz panel; it occupies the top 370 units of the canvas for 3.2 s and never takes a tap (raycast off). LGH-11 checks the results line is not under it |
| **Two levels in one event** (e.g. sporadic S2, an eggplant harvest) | jumps / highest | highest level | **one** toast, highest level |
| **Level-up and a badge on the same tap** | | | level first, then badge, queued |
| **Mid level** | e.g. 58 / 3 | bar 23/40 filled, "17 more to Level 4" | — |
| **Exactly on a threshold** | 75 / 4 | "Level 4", empty bar, "55 more to Level 5" | — |
| **Max level** | ≥ 1200 / 10 | badge "10", "Level 10: Garden Master", **full bar**, "Top level!" | the Level 10 toast once, then the trophy; XP keeps counting silently |
| **Migrated profile** (§7.3) | back-filled / 1 | its back-filled level | **one** "Level n!" at the first garden open if n ≥ 2 ("your old work counted"); none at Level 1 |
| **App killed during a toast** | saved / saved | correct | not replayed (`LevelAnnounced` was saved); the row still shows it |
| **Android Back on Garden during a level toast** (Jerry, 2026-09-14: Back goes to the main menu, LGH-9) | unchanged | — | the toast finishes its 3.2 s over the main menu (it is the canvas's last sibling and raycast off, so it blocks no menu tap); it is never re-queued, because `LevelAnnounced` was saved in the same `CheckAchievements` call |
| **Back, then straight back into the garden** | unchanged | — | no second toast: garden start calls `CheckAchievements`, which finds `level == LevelAnnounced` |
| **Resume from background** (no menu shown on resume, 2026-09-14) | unchanged by the resume | unchanged if the panel was open | none. `CatchUpAllPlants` advances growth but grants no XP (XP is paid by taps); the next harvest tap pays and toasts as usual |
| **Corrupt save** (Xp < 0, or > cap) | clamped 0 … 999,999 on load | correct | none for a downward clamp |
| **Profile switch** (D9) | the other child's own | theirs | only for their own unannounced level |
| **Offline** | — | — | nothing here needs a network |
| **Crop removed from catalogue** | harvest pays 0 XP | — | — |

---

## 7. The `LGH.Core` rule (spec for LGH-7 and LGH-8, not code)

### 7.1 Shape

Engine-free static tables in `Scripts/Core/` (a new `Levels.cs`), the precedent
of GROWTH.md §3.4 and Kai's `EconomyTable`: numbers tests cannot read drift.
(`FEATURE_ISSUES.md` says "LevelTable asset"; superseded for the same reason.)

```csharp
public static class XpTable
{
    public const int QuizFirstCompletionXp = 20;
    public const int LongCropCareXp = 2;          // per plant watered, per weed pulled
    public const int XpCap = 999_999;
    public static int HarvestXp(string cropId);   // pechay 1, okra 30, tomato 40, eggplant 60, else 0
    public static int CareXp(string cropId);      // okra, tomato, eggplant 2; pechay 0; else 0
}

public static class LevelCurve
{
    public const int MaxLevel = 10;
    // index = level - 1
    public static readonly int[] XpToReach = { 0, 3, 35, 75, 130, 210, 340, 520, 800, 1200 };
    public static readonly string[] Titles = { "New Gardener", "Seed Planter", "Water Helper",
        "Weed Puller", "Sprout Helper", "Plant Keeper", "Green Grower", "Crop Farmer",
        "Harvest Hero", "Garden Master" };
    public static int LevelFor(int xp);        // 1..10; xp < 0 reads as 0
    public static int XpToNext(int xp);        // 0 at max
    public static float Progress01(int xp);    // 1 at max
    public static string Title(int level);     // clamps 1..10
}
```

Crop ids are Kai's `EconomyTable.Pechay / Okra / Tomato / Eggplant` constants;
read them, never retype them.

### 7.2 Where XP is granted

| Event | Where | Change |
|---|---|---|
| Harvest | `GardenService.TapWithTools`, harvest branch | `AddXp(profile, XpTable.HarvestXp(plant.DefinitionId))` |
| Water, per plot in `WateredMask` | same, can branch | `AddXp(profile, XpTable.CareXp(plantOnThatPlot.DefinitionId))` each; the *watered plant's* crop, not the tapped one |
| Weed | same, glove branch | `AddXp(profile, pulled * XpTable.CareXp(plant.DefinitionId))` |
| Quiz, first completion | `GardenService.CompleteQuiz` | `if (!isRepeat && questionCount > 0) AddXp(profile, QuizFirstCompletionXp)` |
| — | new private `GardenService.AddXp` beside `Award` (the choke-point LGH-7 names) | clamps to `[0, XpCap]`; ignores `amount <= 0` |

`TapWithTools(profile, plotIndex, catalogue, seedId, nowUnix, Inventory basket,
OwnedTools owned)` is LGH-6's, confirmed in `lgh-6-kai`
(`Scripts/Core/GardenService.cs:85-86`, uncommitted). If LGH-7 lands before
LGH-6 merges, the same three grants go in today's `GardenService.Tap`
(`Scripts/Core/GardenService.cs:43`) with one plot watered and one weed pulled
per tap; the per-plant rule makes the two versions pay identical XP per hour.

`Reward` is **not** extended: XP is not displayed per event, and leaving the
struct alone keeps every existing `RewardCalculator` test untouched. Nothing in
`Shop`, `Wallet`, `Inventory`, `GrowthSimulator`, `GardenActions`,
`PlantDefinition` or the seed picker reads `Xp`.

### 7.3 Save v3 (LGH-8; was v4 before D23)

**Sequence (superseded by D23: LGH-8 is now v2 → v3 and profiles are v4;
read "v3 → v4" below as "v2 → v3". `SaveData.Xp` is stored as the
`PlayerXp` object, `{"Xp": n}`).** Shipped code is v2 (`SaveData.CurrentSchemaVersion = 2`,
`Scripts/Core/SaveData.cs:17`). v3 is the profiles bump (D9, `PROFILES.md` §8),
not built yet. LGH-8's v4 assumes v3 is in; if the two ship as one bump, the
two fields and the back-fill below go in that single migration step. Every
input the back-fill reads (`Stats.Harvested`, `Stats.HarvestedCropIds`,
`QuizHistory`) already exists in v2 (`SaveData.cs:39-44, 62-83`). Under D9 the
migration runs per profile file; under v3's own migration the old single save
becomes profile #1 and keeps its stats, so its back-fill is real.

**Tool ownership for the same bump is §10: store `OwnedTools`** (the owned shop
ids), not tiers. `UI.md` §6.10 @ `46a22d4` cites this decision as "LEVELS.md
§7"; the content is §10, and that one-word fix belongs to whoever merges
`UI.md`. It matches the code: `OwnedTools` is a Core class in LGH-5
(`Scripts/Core/OwnedTools.cs:14`) and LGH-6's tap takes it.

| Field | Type | New profile | v3 → v4 migration |
|---|---|---|---|
| `SaveData.Xp` | int | 0 | **back-fill**, below |
| `SaveData.LevelAnnounced` | int | **1, set explicitly in `SaveData.NewProfile`** | **1, set explicitly in the v4 step of `SaveMigrator.Migrate`** (so a back-filled level ≥ 2 is announced once) |

**Both sites must set 1.** A missing int deserialises as 0 and `new SaveData()` gives 0, and at 0 every fresh profile would toast "Level 1!" over the main menu at first boot. Also clamp `LevelAnnounced` to 1..10 in the migrator tail block, beside the existing null checks.

No stored level: level is derived, so it cannot disagree with XP.

**Back-fill** (exact inputs `v3` already holds; conservative on purpose):

```
Xp = 20 × (distinct QuizHistory.QuizId with QuestionCount > 0)
   +  1 × Stats.Harvested
   +  Σ over HarvestedCropIds that are okra / tomato / eggplant of (HarvestXp(id) − 1)
   clamped to [0, XpCap]
```

`Stats.Harvested` does not say which crop, so every harvest counts as pechay
except one of each long crop the child has ever picked. Care is not
back-filled, because pechay care cannot be separated from long-crop care.
Result: **never over-credits; a migrated child is never at Level 1 if they did
real work.** Examples: a diligent beta child after ten sessions (57 harvests,
all four crops, 3 quizzes) back-fills **244 XP, Level 6** (their true v4 total
would be 588, Level 8); a pechay-only child with 80 harvests and one quiz,
**100 XP, Level 4**. Taking nothing away is the one rule; under-crediting past
work that had no XP at the time is not a loss.

### 7.4 EditMode tests for LGH-7 (named)

| Test | Asserts |
|---|---|
| **`Levels_NeverGateCropsOrPlots`** (the named no-gating test) | for profiles at XP 0, 3, 1200 and 999,999: planting each of the four crops in each of the four plots returns `Planted`; a scripted plant → water → weed → advance → harvest sequence yields identical `PlantState`s, stats, points and coins at every XP |
| `Levels_NeverGateShop` | `Shop.Buy` of each item returns the same outcome at XP 0 and 1200 with the same coins; `ShopItem` has no member whose name contains "Level" or "Xp" (reflection) |
| `Levels_NeverChangeGrowth` | reflection: no `GrowthSimulator` method parameter or `PlantDefinition` field is named or typed after `Xp`/`Level` |
| `LevelFor_Boundaries` | −5→1, 0→1, 2→1, 3→2, 34→2, 35→3, 1199→9, 1200→10, `int.MaxValue`→10 |
| `LevelCurve_StrictlyIncreasing_GapsNeverShrink` | table shape; `MaxLevel == XpToReach.Length == Titles.Length` |
| `LevelCurve_FirstLevelUpInsideOneRoundOfPechay` | `XpToReach[1] <= 4 * HarvestXp(Pechay)` and `<= QuizFirstCompletionXp` |
| `LevelCurve_Progress01_AndXpToNext` | 58 → 23/40 and 17; 1200 → 1.0 and 0 |
| `Titles_AllPresent_AtMost13Chars_StartWithConsonant` | Grade 3 string budget and the "a ___" grammar |
| `XpTable_HarvestXpIncreasesWithGrowthTime` | pechay < okra < tomato < eggplant, reading GROWTH's G values |
| `XpTable_LongCropsEqualPerPlotOverBeta` | 30×4 = 40×3 = 60×2 = 120 (GROWTH.md §3.3 harvest counts) |
| `XpTable_PechayCareIsZero_HarvestAtMostOne` | the §3 ceiling |
| `Harvest_AddsCropXp_UnknownCropZero` | per X1-X4 |
| `Water_LongCropTwo_PechayZero_PerPlantWithCanT3` | a can T3 tap on okra, tomato, eggplant, pechay adds 6 |
| `Weed_GloveT2_PaysPerWeed` | 2 weeds from a tomato add 4 |
| `Quiz_FirstCompletionPays20_AnyScore_RepeatPaysZero` | 0/8, 5/8, 8/8 each +20 once; a repeat +0 |
| `Xp_NeverDecreases_AcrossBuySellAndTaps` | Xp after any sequence ≥ Xp before |
| `Xp_ClampsAtCap` | 999,990 + 60 = 999,999 |
| `Xp_BoundedByCounters` | after a scripted mixed session (all four crops, can T3 and glove T2 owned, two quizzes, one repeat), the §1.4 inequality holds, and `Xp` equals the §1.1 sum exactly |
| `Xp_ToolTiersDoNotChangeXpPerPlant` | the same three thirsty long crops watered by three T1 taps and by one T3 tap give equal `Xp` |
| `Xp_ClockAdvanceAloneGrantsNothing` | `GrowthSimulator` advance of 200 h with no tap leaves `Xp` unchanged |
| `Migration_V2ToV3_CapturedFixture_EngineFree`, `BackfillXp_LevelsSpecWorkedExamples` (LGH-8, D23) | the two §7.3 examples exactly; `LevelAnnounced == 1`; a v3 with no stats → 0 |
| `LevelAnnounce_OneToastForHighestLevel` (Runtime-free helper) | `LevelToast.ShouldAnnounce(xp 82, announced 2)` → 4 once, then nothing |
| `LevelShop_UnlockLevelIsOneForEveryTier` | for each of the four shop ids, `Shop.Buy` with exactly the price in coins returns `Bought` on a profile with `Xp = 0` (can T3 with can T2 already owned; the §4.3 v1 column) |
| `LevelAnnounce_FreshProfileNeverToasts` | `SaveData.NewProfile` and a migrated v3 with 0 harvests both have `LevelAnnounced == 1` and `ShouldAnnounce` returns nothing |

---

## 8. Art (LGH-12): two sprites, not in the pack yet

This spec adds **no sprite entry, builds nothing into the pack and generates no
committed PNG**. LGH-12 pastes the code below, runs an unfiltered
`node build-art.mjs --sheet`, updates `ART.md`'s counts, and the PNGs go
through Git LFS. No new palette colours.

| Sprite | Group | Authoring | Export | Used at |
|---|---|---|---|---|
| `level_badge` | Rewards | 512 x 512 | 256 px | 120 units: Progress row and toast |
| `meter_fill_level` | UI | 512 x 128 | 512 px | 192 x 48 inside `meter_frame` |

Paste-ready. `level_badge` for `tools/art/sprites/icons.mjs` (`iconSprites()`,
already imports `at`, `circle`, `leaf`, `line`, `stack`, `OUTLINE`);
`meter_fill_level` for `tools/art/sprites/ui.mjs` next to the other meters
(already imports `rect`, `stack`):

```js
// Gold disc with a sprout: "a reward that grows". The centre is left empty
// cream so TextMeshPro draws the level number on it; no digits are baked in.
{ name: 'level_badge', group: 'Rewards', note: 'Gardener level - number drawn by TMP', w: S, h: S, out: 256,
  body: stack(
    line(M, M - 150, M, M - 192, { stroke: C.stem, sw: OUTLINE * 2.6 }),
    at(M, M - 188, -144, 1, leaf(96, 42, { fill: C.leaf, sw: OUTLINE * 1.3 })),
    at(M, M - 188, -36, 1, leaf(96, 42, { fill: C.leafDark, sw: OUTLINE * 1.3 })),
    circle(M, M + 46, 200, { fill: C.gold, sw: OUTLINE * 1.4 }),
    circle(M, M + 66, 170, { fill: C.goldDark, stroke: null, opacity: 0.35 }),
    circle(M, M + 46, 164, { fill: C.cream, sw: OUTLINE * 1.2 }),
  ) },

// Outlined, unlike the water and growth fills: gold on the creamDark track is
// 1.12:1 and vanishes in greyscale. The INK edge is what shows how far it fills.
{ name: 'meter_fill_level', group: 'UI', note: 'Gardener level progress fill', w: S, h: 128, out: 512,
  body: stack(
    rect(22, 22, S - 44, 84, 42, { fill: C.gold, sw: OUTLINE * 1.2 }),
    rect(40, 34, S - 80, 20, 10, { fill: C.goldLight, stroke: null, opacity: 0.8 }),
  ) },
```

**Zero-art fallback** if LGH-12 is dropped: `reward_badge` in both places with
the number moved into the title only ("Level 3: Water Helper"), and
`meter_fill_growth` for the bar. It works; it reads as "another badge" and puts
two identical green bars on one panel, which is why it is not the
recommendation.

### 8.1 Verified at true size

Rendered with the worktree's real `palette.mjs`, `svg.mjs`, `ui.mjs` and
`icons.mjs` bodies and `preview-ui.mjs`'s own slice and fit helpers, at 1.0 and
**0.703** (an 800 x 1280 tablet's real pixels: badge 84 px, number about 34 px,
meter 135 x 34 px), in colour and greyscale; three row states (0, 58, 1250 XP)
and two toasts (Level 4, Level 10). **Re-rendered and re-inspected on
2026-09-14** (`preview-levels.mjs`): the row at 0.703 in colour and greyscale
and the toasts at 0.703 in colour and greyscale; the findings below still hold.

**Committed previews (LGH-12, 2026-09-15).** Both sprites are now in the pack,
so the real previews are committed, rendered from the pack by
`tools/art/preview-ui.mjs` at 0.703, colour and greyscale:

| State | Colour | Greyscale |
|---|---|---|
| Row, fresh (0 XP) | ![](art/level-row-xp0-preview.png) | ![](art/level-row-xp0-grey-preview.png) |
| Row, mid (58 XP) | ![](art/level-row-xp58-preview.png) | ![](art/level-row-xp58-grey-preview.png) |
| Row, top (1250 XP) | ![](art/level-row-xp1250-preview.png) | ![](art/level-row-xp1250-grey-preview.png) |
| Toast, Level 4 | ![](art/level-toast-4-preview.png) | ![](art/level-toast-4-grey-preview.png) |
| Toast, Level 10 | ![](art/level-toast-10-preview.png) | ![](art/level-toast-10-grey-preview.png) |

Regenerate with `node preview-ui.mjs level xp=58 0.703 [grey]` and
`node preview-ui.mjs level-toast n=10 0.703 [grey]`. What the committed
renders show, beyond the findings below:

- **Greyscale, full vs empty bar:** the mid state's fill edge is clear, but a
  full bar and an empty one differ only by the fill's inner outline, which is
  faint at 0.703. The caption ("Top level!" / "3 more to Level 2") is what
  separates them, as the last finding already relies on; LGH-11 must not drop
  the caption.
- **The sprout** reaches the row's top outline at 0.703 (badge top at row y 6).
  The 120 badge is centred in the 132 row with 6 either side, so this is the
  spec as written, and it reads as the sprout growing past the edge rather
  than a clip. No change recommended.

- **At 84 px** the number is the dominant shape; "10" fits the cream centre with
  about 11 units either side. A first version with a smaller disc crowded "10"
  against the ring at 0.703 and was enlarged (disc r 184 → 200, centre r 146 →
  164, sprout shortened).
- The sprout reads as a sprout at 84 px, and the gold ring separates the level
  badge from `reward_badge`'s ribboned medal.
- **Greyscale, first version:** the un-outlined gold fill disappeared into the
  track (1.12:1), so "Top level!" and "empty" looked the same. **Fixed** by the
  INK outline on the fill; in greyscale the filled span now shows as an outlined
  inner bar, and the caption ("17 more to Level 4" / "Top level!") carries the
  value as text regardless.
- The row's title at TMP 40 and caption at 32 hold at 0.703; the longest title
  line uses about 65% of its well.

---

## 9. Checks

### 9.1 Contrast (WCAG 2.x, computed from `palette.mjs`)

| Pair | Ratio | Target | Pass |
|---|---|---|---|
| Level number, INK on `cream` badge centre | **11.72:1** | 4.5:1 | yes |
| Row title and caption, INK on `button_cream` | **11.72:1** | 4.5:1 | yes |
| Toast description, INK 0.80 on `panel_cream` | **6.42:1** | 4.5:1 | yes |
| Badge outline INK on `gold` ring | **8.04:1** | 3:1 | yes |
| Meter fill edge, INK on `creamDark` track | **9.03:1** | 3:1 | yes |
| `gold` fill on `creamDark` track (fill only) | 1.12:1 | — | not relied on; the edge and the caption carry it |

### 9.2 Colour is never the only channel

| State pair | Channel besides colour |
|---|---|
| level n / n+1 | the number, the word "Level n", the title |
| progress into a level | outlined fill length **and** "N more to Level n+1" |
| max / not max | "Top level!" vs a count; full outlined bar |
| level toast / badge toast | numbered gold sprout disc vs star, medal, heart or coin; "Level n!" |

Deuteranopia: gold shifts to yellow-olive and the leaves to olive; every pair
above survives because none depends on hue.

### 9.3 Touch targets

Nothing new is tappable. The row and toast are raycast-off display. The
close disc stays 120 units.

### 9.4 Performance (i3 / 4 GB; 16 ms mid tablet, 33 ms floor)

| Cost | Size |
|---|---|
| Core per tap | at most 5 integer additions and 4 dictionary-free string compares; 0 GC |
| `CheckAchievements` | one `LevelFor` over a 10-int array before the existing `Evaluate` |
| Progress row | 6 UI objects built on `Open`, like the existing cells; one 300 ms fill tween |
| Toast | the existing object; one extra TMP child |
| Sprites | 256 px + 512 x 128 px, put in the UI atlas with `reward_*` and `meter_*` so they add no draw call |
| Save | two ints |

---

## 10. Tool ids and what LGH-8 should store (answer to the coordinator)

**Confirmed, no renames, for the persisted layer:** Kai's shop item ids
`glove_t2`, `watering_can_t2`, `basket_t2`, `watering_can_t3`
(`EconomyTable.cs`, LGH-5). They match the sprite vocabulary
(`tool_watering_can`, `tool_glove`, `tool_basket`), the crop ids' lowercase
style, and `EconomyTableTests` already pins them. Once LGH-8 ships they are
save keys and are **never renamed**; a future tier is a new id
(`watering_can_t4`), never a changed one.

**Store `OwnedTools` (the list of shop ids bought), not `ToolTiers`.**

1. A purchase is the event; a list of what was bought is the truthful record,
   the same shape as `UnlockedAchievementIds` and `CompletedLessonIds`.
2. It is already what `Shop.Buy` checks (`AlreadyOwned`, `RequiresMissing`), so
   storing tiers would mean two records that can disagree.
3. `List<string>` is `JsonUtility`-safe with no schema change when a tool or
   tier is added; per-tool ints would need a new field per tool.
4. Tier stays derived in one place, `ToolTable.TierOf`, which already treats
   T3 as implying T2, so a hand-edited save cannot produce an impossible tier.

`TOOLS.md` §2.6's `profile.ToolTiers` becomes `ToolTable.TierOf(profile.OwnedTools, id)`
when LGH-8 lands (a one-line doc fix for whoever merges `TOOLS.md`).

**The in-code enum `ToolId { Can, Glove, Basket }` is not persisted**, so its
names carry no save risk. Recommended, optional, before LGH-6 merges: rename
`Can` → `WateringCan` so code, shop ids and sprites share one word. Cost: a
rename in `ToolTable.cs`, `GardenService.cs` and `ToolEffectsTests.cs`.

---

## 11. ISO/IEC 25010

| Sub-characteristic | Decision that carries it |
|---|---|
| **Learnability** | A level is a number, a name and a bar, three things children already know from games; first level-up within about 4 garden minutes (§2) teaches that levels exist before the child could wonder |
| **Operability** | No new control, no new screen, no tap target (§9.3) |
| **User-error protection** | XP never decreases, nothing can be lost, no level gates anything, a migrated child keeps credit (§7.3) |
| **User interface aesthetics** | Reuses the list-row, toast and meter roles at their existing sizes; one new badge in the pack's palette and line weight |
| **Accessibility** | Every level state carried by number and words as well as fill; contrast AA throughout; greyscale failure found and fixed (§8.1, §9) |
| **Functional appropriateness** | XP is earned by long-crop care over real time and barely at all by pechay or re-tapping, so levels teach the same watering-and-weeding lesson growth does (§3, §5.3) |
| **Performance efficiency** | Integer arithmetic, no timers, two ints saved (§9.4) |
| **Maintainability: testability** | The no-gating rule is a named test, not a promise (§7.4) |
| Quality in use: **satisfaction** | Titles give a child a word to say about themselves; levels are never compared between children |

**Measures for the first levels playtest** (post-defence under D14):

- Recognisability: open the Progress panel and ask *"What level are you? What
  do you need to do to get the next one?"* Target 4 of 5 children answer the
  first; 3 of 5 point at the bar or read the caption for the second.
- Unprompted notice: does the child react to the Level 2 toast in session one
  (say it, point, or open the panel)? Target 4 of 5.
- Crop mix at the end of week one, as `ECONOMY.md` §12: under half of plots on
  long crops means pull §3's dial.
- Smiley-face item: *"I like getting a new level."* Teacher item, mapped to
  functional appropriateness: *"The level goes up when the child looks after
  their plants over several days."*

---

## 12. Child-safety block, line by line

| Rule | How this spec meets it |
|---|---|
| No streak pressure | no daily XP, no streak XP, no "come back" copy (§1.2) |
| No loss of XP or level | nothing subtracts; clamps only protect against corrupt data (§2, §7.2) |
| No scarcity or urgency | no caps, no timers, no limited titles, levels never expire |
| No comparison between children | per profile only; no list of profiles' levels anywhere (leaderboards out of scope) |
| No timers to skip | levels buy nothing and change no growth (`Levels_NeverChangeGrowth`) |
| Levels never gate crops or plots | `Levels_NeverGateCropsOrPlots` (§7.4); nor tool tiers, `LevelShop_UnlockLevelIsOneForEveryTier` |
| No purchase prompt outside the shop | the level-up toast and row never mention a tool, a price or the Market (§4.3 reason 3) |
| Nothing is lost on Back or resume | §6.3: a toast is never replayed or dropped into a state the row does not show |
| Everything per profile (D9) | `Xp`, `LevelAnnounced` in `profiles/<id>.json` |

---

## 13. Requires manuscript revision

- **R16 (existing).** The manuscript's five reward types are points, badges,
  trophies, coins and achievements; levels are a sixth. Unchanged cost: if
  unbuilt at the panel, one Recommendations paragraph ("designed, costed,
  deliberately not built before the evaluation", this file is the evidence); if
  built, one Ch. I Scope sentence and the Ch. III feature list. `[S]`.
  **The register row itself needs one correction:** R16's "Proposed" column
  says levels are "recognition + tool-tier unlocks only"; under §4.3 it is
  "recognition only (titles, one trophy badge); no level gates any crop, plot
  or tool". A register edit, not a manuscript edit; cost nil. Whatever sentence
  the manuscript eventually gets must not promise tool unlocks.
- **R17 (context).** Untouched: XP is not coins, and quiz XP ignores
  correctness, so nothing here depends on how the manuscript words coin rewards.
- **Helps R7 / D4.** `garden-trophy` is a real Trophy under GROWTH.md §11.3's
  rule, but only once levels are built; it must not be the manuscript's only
  trophy while D14 keeps levels post-defence.
- Nothing here touches locked constraints 1-7: growth is untouched, nothing
  runs while the app is closed, everything is offline, no crop or plot is
  gated.

---

## 14. Open decisions for Tala to number, and what to playtest first

| # | Decision | Recommendation | Alternative and its cost |
|---|---|---|---|
| O1 | Do levels gate tool tiers? | **Decided No (Jerry, 2026-09-14, "for now")**: unlock level 1 for every tier (§4.3). `UI.md` §6.10 (LGH-2) is built on this | Gates at glove 1, can T2 3, basket 5, can T3 7 (§4.3's contingency column, never binding for any simulated child): `RequiresLevel` on `ShopItem`, LGH-2's "At level {n}." row state, a test, and strings; and a refusal a child with enough coins cannot understand if the numbers are ever raised |
| O2 | XP its own counter or equal to points? | **Own counter** (§1.3) | XP = points: zero new rules, but pechay water re-taps max the curve in one session |
| O3 | Fresh profile shows Level 1 or Level 0? | **Level 1** | Level 0: one constant; "Level 0" reads as "nothing" to a six-year-old |
| O4 | Progress panel: Layout A (quiz list 3 → 2) or B (replace summary)? | **A** (§6.1) | B keeps three quiz rows, breaks the size ladder |
| O5 | Trophy row before or after a BadgesPanel ScrollRect? | **ScrollRect first**, `[S]` | Ship LGH-11 without the trophy row |
| O6 | Two new sprites (LGH-12) or zero-art fallback? | **Two sprites** (§8) | Fallback: `reward_badge` + `meter_fill_growth` |
| O7 | Migrated back-fill, or everyone starts at Level 1? | **Back-fill** (§7.3) | Start at 1: simpler, but a beta child with Busy Farmer lands at "New Gardener" |
| O8 | Pechay harvest XP 1 or 0? | **1**, with 0 as the playtest dial (§3) | 0 from the start: pechay-only play never levels past what quizzes give |
| O9 | If GROWTH.md §7 is built and puts `BestStreakDays` on the Progress panel (GROWTH.md:671 says it does, with no layout yet) | Re-derive §6.1's budget with the level row already in it; the level row keeps its 228 slot | Replacing the level row: not acceptable, it is the only place a level is shown |

**Still waiting on Jerry for this spec:** D4 (only a label moves, §4.2), D14
(when LGH-7 and LGH-11 are built). O1 is decided: no gates. D15-D22 move no
number here.

**Playtest first:** a fresh profile, four pechay plots and one instruction,
*"grow something"*. Watch the Level 2 toast land, then ask the child to show a
puppet where to see their level and what the bar means. Then a Level 5 profile
with three long crops mid-cycle: does the child understand that coming back
tomorrow and weeding moves the bar, without being told?
