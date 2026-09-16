# Feature issues — Economy and Progression

Draft GitHub issues for Jerry's four requested features (2026-09-13):
in-game shop, garden marketplace, in-game upgrades, garden level-up system.
**Status 2026-09-13: Jerry created issues #1-#12 on GitHub
(JerrySolis/little_garden_helpers) on 2026-09-12, with the labels below.**
GitHub is now the system of record for LGH-1..12; this file remains the
design rationale (ground rules, alignment matrix, D14-D17 arguments). If an
issue and this file disagree, the issue wins. LGH-1 (#1) was started
2026-09-13 on branches `feature-lgh-1-economy-design` (Nico, worktree
`../lgh-1-nico`) and `feature-lgh-1-economy-impl` (Kai, worktree
`../lgh-1-kai`), both from `feature-lesson-picker` @ 51f55ac.

> **Status 2026-09-17 (Tala), verified with `gh issue list --state all` and
> `gh pr list --state all`: LGH-1 through LGH-12 are all delivered.** Every
> spec issue has merged docs and every build issue has merged code on
> `feature-lesson-picker`, across **eighteen pull requests** (#13-#26 and
> #30-#33) between 2026-09-15 09:36 and 19:30 (+08:00). **Ten of the twelve
> issues are closed on GitHub;
> issues #9 and #11 are still OPEN although their code merged** - see §9.
> This file is therefore no longer a queue. What is still load-bearing in it
> is §2's ground rules (the tool law, the child-safety block, no content
> gating, seeds free), which every future change is still held to, and §7's
> decision list, where **D14 and D18-D22 are still unanswered**. §6's
> ordering and its "all of it after the current queue" line are history.

Written by Tala after verifying the economy's earn side against the tree:
wallet at `SaveData.cs:28-29`, applied at `GardenService.cs:115-116`, all earn
rules centralised in `RewardCalculator.cs` (`CoinsPerHarvest = 5` at `:23`,
first-time quiz coins = correct count at `:46`, repeats pay zero at `:59` —
the `:52` comment says why: *"otherwise the shortest quiz becomes a coin farm
and the garden, which is the point, loses"*). **There is no spend path
anywhere in the code**, and planting is free (`GardenActions.Plant:18` has no
cost). The art pack already holds five tool sprites
(`Art/Pack/Tools/`: basket, glove, seed_packet, trowel, watering_can) and
`reward_coin`; shop chrome (`panel_cream`, `panel_wood`, buttons) exists.

---

## 1. The four features are two systems

| Jerry's feature | What it maps to |
|---|---|
| Shopping system (seeds, tools) | **Economy** — the shop's *buy* tab |
| Garden Market Place (buy and sell) | **Economy** — the shop's *sell* tab: an **NPC market** that buys the child's harvest. *Not* player-to-player — see DECISION D15 |
| In-game upgrades | **Economy** — tool *tiers* bought in the same shop. *Not* extra plots, *not* faster growth — see DECISION D17 |
| Garden Level-up system | **Progression** — XP from garden work, levels as recognition (no unlocks; O1, 2026-09-15) |

Collapsing four labels into two systems is what makes this buildable by three
students: one shop screen with two tabs, one tool system with tiers, one
XP rule. The issues below are grouped that way.

## 2. Ground rules — carried into every issue

**The tool law (protects locked constraint 5 and the headline claim).**
Tools act on **action economy**, never on **growth time**: a tool may water
several plots in one tap, pull two weeds per tap, or add a harvest bonus. No
tool, tier or upgrade may modify `GrowthSimulator` inputs,
`PlantDefinition` stage/dry-out/weed values, or otherwise reduce the
effective growth seconds a crop needs. `CropAssetTests`' G > max(D, S)
invariant must hold with every tool owned, and that is a **named Core test**
in LGH-6, not a convention. Design lineage: `RewardCalculator.cs:52` — the
earn side was built so the garden stays primary; the spend side inherits
that. A "fasten farming" tool speeds up *the child's hands*, never the plant.

**Child-safety block (D0: ages 6-12, Grade 3; Google Play Families is the
floor even though the APK is side-loaded).** Every coin is earned in play.
There is no real money anywhere, no way to add any, and nothing priced in it.
Ruled out by name: **timers-to-skip** (paying to skip growth would also
breach the growth claim), **random or loot purchases** (a purchase always
shows exactly what it buys), **scarcity and urgency** (no limited-time
offers, no countdowns, no "only 2 left"), **confirmation-shaming or nagging**.
Prices visible before any tap; one plain confirmation per purchase; refunds
not needed because nothing is consumable except seeds if D16 ever changes.

**Levels never gate content the manuscript claims.** All four crops and all
four plots stay available at level 0 forever — otherwise a beta child who
never levels never tests tomato, and the four-crops claim is hollow for that
child. Levels v1 are recognition (a title on the Progress panel, a top-tier
badge that also serves DECISION D4's "trophy"). *Amended 2026-09-15 (O1,
LEVELS.md §4): levels gate no tool tier either; every tier unlocks at Level 1.*

**Seeds stay free** for all four crops (recommendation — DECISION D16).
Charging for seeds gives a fresh profile 0 coins and no way to plant: a
first-run lockout that breaks the Pechay demo loop and changes the core loop
Ch. I describes.

**Everything is per-profile (D9).** Wallet, inventory, owned tools, XP and
level all live in the child's own `SaveData` under `profiles/<id>.json`.

## 3. System-alignment matrix

| Touches → | `LGH.Core` rules | `SaveData` / schema | `ResourceSystem` | `SampleGardenBuilder` / scene | `tools/art` | `tools/audio` | Achievements | Quiz rewards | Main Menu | Profiles |
|---|---|---|---|---|---|---|---|---|---|---|
| **Shop (buy)** | Wallet spend rule, catalogue | v4: owned tools | ShopCatalog asset | shop panel + menu button | little/none (chrome + tool sprites exist) | 1 purchase chime (or reuse) | "first purchase" candidate | prices vs the 24-coin quiz payout (LGH-1) | entry button | per-profile wallet |
| **Market (sell, NPC)** | **Inventory** (new concept), sell rule, harvest payout moves | v4: inventory | price table in catalogue | sell tab in same panel | none | reuse | "first sale" candidate | — | same entry | per-profile |
| **Upgrades (tool tiers)** | tool-effect rules + tool-law test | v4: tier per tool | tiers in catalogue | none beyond shop | tier variant marks `[S]` | reuse | tier milestones | — | — | per-profile |
| **Levels** | XP rule, level curve | v4: XP + level | LevelTable asset | Progress panel row + toast | none (reward sprites exist) | reuse existing toast sound | trophy tie-in (D4) | XP from quizzes uses existing events | — | per-profile |

Shared spine: **LGH-1 (economy table) → Core rules (LGH-5/6/7) → v3 schema (was v4; D23)
(LGH-8) → UI (LGH-9/10/11)**. One schema change carries all four features.

## 4. Labels and milestone (proposed — created with the issues, not before)

- Labels: `design` / `build` · `core` / `ui` / `schema` / `content` ·
  `economy` / `progression` · `manuscript` · `size:S` / `size:M` ·
  `blocked` (has an unresolved "blocked by")
- **All twelve issues carry `manuscript`**: none of this scope is claimed by
  the approved document (per the backlog's manuscript quotes and the
  register - the manuscript itself is not readable from this machine, so
  **the student team confirms against Ch. I before D14 is answered**).
  Registers R15-R16.
- Milestone: **`Post-Defence: Economy & Progression`** for the build issues
  (LGH-5..12). The spec issues (LGH-1..4) are gated **`[DEFENCE]`** - if D14
  is accepted they are written before the panel as Recommendations-chapter
  evidence, while the students' between-beta-and-defence time stays on
  Ch. IV-V and the evidence pack. Existing gates stay as the other
  milestones if Jerry creates them: `Beta (25 students + 5 teachers)`,
  `Defence`.

---

## 5. The issues

### LGH-1 — Economy table v1: every source, every sink, every price
**Owner:** Nico · **Labels:** design, economy, content, manuscript, size:M ·
**Gate:** `[DEFENCE]` (Recommendations evidence) · **Blocked by:** — *(blocks LGH-2..11)*
**Outcome:** One table the whole economy is built from, so no price is ever
invented inside a code change.
**AC:**
- Given the earn side as shipped (`RewardCalculator.cs`: 5 coins/harvest,
  first-time quiz coins = correct count — up to 24 across the three lessons,
  repeats zero; challenge payouts per GROWTH.md §7), when the table is
  written, then every source and sink is listed with its value, and the
  first affordable purchase arrives inside a child's first two sessions.
- Given the **harvest double-pay conflict** — harvest currently pays coins
  directly at `GardenService.cs:116` *and* the market would pay for the same
  crop — when the table is written, then it resolves it explicitly
  (recommended: harvest yields an **inventory item**, the direct
  `CoinsPerHarvest` payout is retired or reduced to a token, the market pays
  per-crop prices scaled to cycle length: slow crops worth more).
- The 24-coin quiz total is repriced or defended in one paragraph.
- Starting balance, price floors/ceilings, and the answer to "can a child
  ever be unable to progress with 0 coins" (must be **no** — seeds free).
**Files/systems:** a new `docs/ECONOMY.md`; no code.
**Evidence to return:** the table; a worked week-one simulation for one
diligent and one sporadic child; ISO/IEC 25010 mapping (usability -
appropriateness recognisability); "Requires manuscript revision" section.
**Out of scope:** screen layouts (LGH-2), real-money anything (banned above).

### LGH-2 — Shop & Market screen spec (one panel, two tabs)
**Owner:** Nico · **Labels:** design, economy, ui, manuscript, size:M ·
**Gate:** `[DEFENCE]` (spec) · **Blocked by:** LGH-1
**Outcome:** A child can see what a thing costs, buy it with one plain
confirmation, and sell harvest to the market — with zero dark patterns.
**AC:** Given the spec lands, when Kai opens LGH-9, then every rect, state,
string and price he needs is present without a follow-up question.
Contents: spec in numbers (px at 1080x1920 + dp on the floor device, 4/8
spacing, palette names); every state (empty inventory, can't afford,
already-owned, sell-tab-empty), not just the happy screen; the child-safety
block satisfied line by line; entry point specced — **the Main Menu card,
beside Settings** (UI.md §2-3: the HUD has 24 units of slack and the garden
column no vertical room; the menu is where panel entries live); contrast,
greyscale and touch-target checks; true-size preview looked at.
One reconciliation is mandatory: UI.md §6.9 is titled around **"the one
confirmation"** as a design stance — purchases add a second confirmation
type, so either the same dialog pattern is reused or the spec says why not.
**Files/systems:** `docs/UI.md` new §; previews via `tools/art`.
**Evidence:** her standard report format. **Out of scope:** tool effects
(LGH-3), level display (LGH-4).

### LGH-3 — Tool effects spec: three tools, tiers as the upgrades
**Owner:** Nico · **Labels:** design, economy, manuscript, size:S ·
**Gate:** `[DEFENCE]` (spec) · **Blocked by:** LGH-1
**Outcome:** "Garden tools to fasten farming" that speed up the child, never
the plant.
**AC:** Given the spec lands, when Kai opens LGH-6, then every tool, tier,
effect and price is a number, and each tool carries its tool-law statement.
Contents: each tool defined by the action it changes — starting set to cost
from: watering can tiers (water 1 → 2 → all 4 plots per tap), glove tiers
(1 → 2 weeds per tap), basket tiers (harvest coin/XP bonus) — with tier
prices from LGH-1; an explicit statement per tool that it satisfies the tool
law; what the child sees when a tool acts (feedback, reusing
`FeedbackLayer`); sprite plan — the five `Art/Pack/Tools/` sprites reused,
tier marks (e.g. a star pip) as an `[S]` `tools/art` addition, no drawn text.
**Out of scope:** anything touching `GrowthSimulator` (banned), new crops.

### LGH-4 — Level system spec: XP, curve, recognition
**Owner:** Nico · **Labels:** design, progression, manuscript, size:M ·
**Gate:** `[DEFENCE]` (spec) · **Blocked by:** LGH-1
**Outcome:** Garden work visibly accumulates into levels a child is proud of.
**AC:** Given the spec lands, when Kai opens LGH-7 and LGH-11, then the XP
values, the curve, and every level reward are numbers with no gaps.
Contents: XP sources and values (aligned with `PlayerStats` counters that
already exist: Planted / Watered / Weeded / Harvested / Quizzes); a curve
with the first level-up inside session one and no level gating any crop or
plot (the ground rule, restated as an AC); level rewards = title strings
(Grade 3 budget), a trophy-tier badge (ties into DECISION D4), and tool-tier
unlock levels (*amended 2026-09-15, O1: all Level 1, no gating*); where it renders — the existing Progress panel plus the
existing toast, no new screen.
**Out of scope:** prestige/reset systems, leaderboards (multi-child
comparison surfaces need a D9-aware design pass of their own).

### LGH-5 — Core: Wallet spend, Inventory, buy/sell transactions
**Owner:** Kai · **Labels:** build, core, economy, manuscript, size:M ·
**Gate:** Post-Defence · **Blocked by:** LGH-1
**Outcome:** The economy's rules exist as tested `LGH.Core` code before any
button does.
**AC:**
- Given a wallet with N coins, when a purchase costing more than N is
  attempted, then it is refused and nothing changes (and the refusal is a
  return value, not an exception).
- Given LGH-1 retires the direct harvest payout, when a crop is harvested,
  then it lands in `Inventory` as an item and `RewardCalculator` pays per the
  new table — **Inventory is a new Core concept**: items that exist between
  harvest and sale, per-profile.
- Given an inventory item and the market's price table, when sold, then
  coins increase by the listed price and the item is gone.
- Buy/sell/refuse paths unit-tested; catalogue read through an
  `IPlantCatalogue`-style interface so Core stays engine-free.
**Files:** `Scripts/Core/` (new `Shop.cs`/`Inventory.cs` or similar),
`Tests/EditMode/`. **Evidence:** dotnet + EditMode counts; no UI.
**Out of scope:** persistence (LGH-8), UI (LGH-9).

### LGH-6 — Core: tool effects, and the tool-law test
**Owner:** Kai · **Labels:** build, core, economy, manuscript, size:M ·
**Gate:** Post-Defence · **Blocked by:** LGH-3, LGH-5
**Outcome:** Owned tools change what a tap does, provably without touching
growth.
**AC:** Given a tool at any tier, when its action fires, then the effect
matches LGH-3, implemented in `GardenActions` composition (never in
`GrowthSimulator`). Given every tool at max tier, when
`GrowthSimulator.EffectiveGrowthSeconds` runs on identical inputs, then its
outputs equal the no-tools outputs — **the tool-law test, by name** — and
`CropAssetTests`' G > max(D, S) passes untouched. Refused-tap semantics
unchanged (`WaterTopUpThreshold` still governs).
**Files/systems:** `Scripts/Core/GardenActions.cs` + a new tool-effects
rule, `Tests/EditMode/`.
**Evidence:** dotnet + EditMode counts including the tool-law test by name.
**Out of scope:** feedback visuals (LGH-10), tool art (LGH-12).

### LGH-7 — Core: XP and level rule
**Owner:** Kai · **Labels:** build, core, progression, manuscript, size:S ·
**Gate:** Post-Defence · **Blocked by:** LGH-4
**Outcome:** Levels exist as a tested pure rule before anything renders them.
**AC:** Given a garden or quiz event that updates `PlayerStats`, when it is
applied at the existing choke-point (`GardenService`, `:115` region), then
XP accrues per LGH-4's values. Given any XP total, when the level is asked
for, then it is a pure function of XP (curve from LGH-4), boundary-tested.
Given any crop or plot listing, when queried at any level, then level is
never consulted — **no-crop-gating asserted as a test**.
**Files/systems:** `Scripts/Core/` (new rule), `Tests/EditMode/`.
**Evidence:** dotnet + EditMode counts; the no-gating test by name.
**Out of scope:** rendering (LGH-11), persistence (LGH-8), badge art.

### LGH-8 — SaveData v3: basket, owned tools, XP, one migration *(was v4; reordered by D23)*
**Owner:** Kai · **Labels:** build, schema, manuscript, size:M ·
**Gate:** Post-Defence · **Blocked by:** LGH-5, LGH-6, LGH-7 shapes; **v3 shipped first**
**Outcome:** Inventory, owned tool tiers, XP and level persist per profile,
migrating v3 saves in one step.
**AC:** `schemaVersion` 3 → 4; every new field per-profile under
`profiles/<id>.json` (D9); a migration test loading a **captured real v3
fixture** (produced the same way v3-A's v2 fixture is — from a device after
v3 ships, not hand-written); v2 → v3 → v4 chain-load test passes.
**Why v4 and not more v3 passengers:** v3's three passengers are designed
and beta-critical; these fields are undesigned until LGH-1/3/4 land. Holding
v3 for them delays the beta. Because these features are post-beta (D14), v4
migrates only post-beta saves — the two-migrations cost is real but cheap,
and it is the price of not risking the beta date.

### LGH-9 — Shop & Market UI build
**Owner:** Kai · **Labels:** build, ui, economy, manuscript, size:M ·
**Gate:** Post-Defence · **Blocked by:** LGH-2, LGH-5, LGH-8
**Outcome:** The shop LGH-2 specifies exists on screen, wired to LGH-5's
rules.
**AC:** panel per LGH-2's numbers via `SampleGardenBuilder` (one new
`BuildShopPanel`, the established pattern: new `GameState`, screen class
modelled on `AchievementsScreen`); every LGH-2 state reachable; scene
regenerated via the menu item and declared; purchase chime = existing
confirm sound or one new `tools/audio` chime per LGH-2's call.
**Evidence:** EditMode counts, play-through description
(open shop → can't afford state → earn → buy glove → sell a tomato →
wallet updates), or the unverified-in-editor line with Jerry's steps.
**Out of scope:** tool feedback (LGH-10), level row (LGH-11), any new
GameState beyond the one shop state.

### LGH-10 — Tool feedback wiring
**Owner:** Kai · **Labels:** build, ui, economy, manuscript, size:S ·
**Gate:** Post-Defence · **Blocked by:** LGH-6, LGH-9
**Outcome:** A child sees their tool work — the multi-plot splash, the double
weed-pull — without being told.
**AC:** Given an owned tool, when its action fires, then the feedback LGH-3
specifies plays via the existing `FeedbackLayer`; given the feedback plays,
when profiled, then ms/frame and GC allocations stay inside the current
budget (numbers quoted: 16 ms mid tablet / 33 ms floor).
**Files/systems:** `Scripts/Runtime/Views/FeedbackLayer.cs`,
`GardenPlotView`. **Evidence:** play-through description + the perf numbers,
or the unverified-in-editor line. **Out of scope:** new particle systems,
sounds beyond LGH-2/12's call.

### LGH-11 — Level display: Progress panel row and level-up toast
**Owner:** Kai · **Labels:** build, ui, progression, manuscript, size:S ·
**Gate:** Post-Defence · **Blocked by:** LGH-7, LGH-8
**Outcome:** A child sees their gardener level grow where they already look
for their progress.
**AC:** Given a profile with XP, when the Progress panel opens, then level
and an XP bar render as one new row per LGH-4 (no new screen); given a
level-up, when it happens, then the existing toast fires with LGH-4's title
string; given the trophy-tier level, when reached, then its badge appears on
the badges screen per LGH-4/D4.
**Files/systems:** `ProgressScreen.cs`, `SampleGardenBuilder`
(`BuildProgressPanel`), `AchievementContent.cs`; scene regenerated via the
menu item and declared. **Evidence:** EditMode counts + play-through or the
unverified-in-editor line. **Out of scope:** any HUD change (the HUD has 24
units of slack — nothing fits there).

### LGH-12 — Art & audio additions pass (deliberately minimal)
**Owner:** Nico · **Labels:** design, content, manuscript, size:S ·
**Gate:** Post-Defence · **Blocked by:** LGH-2, LGH-3
**Outcome:** The shop and tools ship on the existing pack plus the smallest
possible additions, keeping the "everything generated, byte-reproducible"
provenance claim intact.
**AC:** Given LGH-2 and LGH-3 are final, when this pass lands, then the
complete list of new sprites (expected: tier pips, at most a shop signboard
variant) and any new chime exist in `tools/art` / `tools/audio` source,
regenerate byte-identically, and contain no drawn text (the `letters.mjs`
rationale); anything beyond `[S]` goes back to Jerry as scope, not built.
**Files/systems:** `tools/art/sprites/`, `art/asset-pack.json`,
`tools/audio/` if a chime; PNGs/WAVs through Git LFS.
**Evidence:** contact-sheet delta + true-size previews; the regenerated pack
manifest count. **Out of scope:** reworking any existing sprite.

---

## 6. Blocked-by graph and recommended order

```
LGH-1 (economy table, Nico)
  ├─→ LGH-2 (shop spec, Nico) ──┐
  ├─→ LGH-3 (tools spec, Nico) ─┼─→ LGH-12 (art pass, Nico)
  ├─→ LGH-4 (levels spec, Nico) │
  └─→ LGH-5 (Core wallet/inventory, Kai)
         ├─→ LGH-6 (Core tools, Kai; also needs LGH-3)
         └─→ LGH-7 (Core XP, Kai; also needs LGH-4)
                └─→ LGH-8 (v3 schema since D23, Kai)
                       ├─→ LGH-9 (shop UI; needs LGH-2)
                       ├─→ LGH-10 (tool feedback; needs LGH-6)
                       └─→ LGH-11 (level UI; needs LGH-7)
```

Order: **1 → (2,3,4 in parallel) → 5 → (6,7) → 8 → (9,10,11) → 12 trailing.**
~~All of it **after** the current queue: Jerry's D1 run, the three-commit tree,
Kai's two-fix brief, the Settings panel, v3-A, v3-B, the beta build.~~
*Overtaken, 2026-09-17: the planned order was followed, but **not** the
sequencing against the rest of the project. All twelve landed between
2026-09-15 and 2026-09-16, ahead of Jerry's D1 run (still open) and ahead of
the beta build. The estimate below was not wrong about the work; it was wrong
about when it would be done. That is what risk **RK4** in
`docs/NEXT_TASKS.md` §8 now records.*
Honest total: roughly **five to seven person-weeks** for a team whose
capacity also has to cover the beta deployment, the ISO instrument, and the
defence pack. That arithmetic is what drives D14.

## 7. Decisions only Jerry can make

**D14 — Gate placement.** *Recommend: build issues (LGH-5..12)
**post-defence**; spec issues (LGH-1..4) written **pre-defence** as
Recommendations-chapter evidence ("designed, costed, deliberately not built
before evaluation").* Two arguments, one per gate: the ISO evaluation runs
on the beta build — a later build containing a shop is not the build 25
children rated, and a panelist can ask which one the evaluation describes;
and between beta and defence the three students are analysing data and
writing Ch. IV-V — 5-7 person-weeks of build does not fit there, so
"post-beta" honestly means post-defence. If Jerry wants one feature built
pre-defence anyway, the least-risk candidate is **Levels v1** (LGH-4/7/11
only, no economy) — but it still costs v4 before the beta build and is not
recommended.

**D15 — What "Market Place for users" means.** *Recommend: an NPC market —
the game buys the child's harvest at listed prices (the sell tab, LGH-2/5).*
Player-to-player trading between devices requires networking and accounts —
locked constraint 4 (offline, standalone) and a manuscript revision.
Profile-to-profile trading on one tablet is technically possible after D9
but not recommended: it lets one child drain a sibling's wallet, has no
educational payload, and needs its own safety design. If Jerry means real
multiplayer, that is a **post-defence, manuscript-revising** project — cost
it then, not now.

**D16 — Do seeds cost coins?** *Recommend: no — all four crops stay free.*
Charging creates a first-run lockout (0 coins, cannot plant) and changes the
core loop Ch. I describes. If Jerry wants seed prices anyway: Pechay must
stay free as the always-available crop, the fresh-profile balance must cover
one slow-crop seed, and R2's manuscript sentence gains a clause.

**D17 — What "upgrades" means.** *Recommend: tool tiers (LGH-3/6), nothing
else.* Rejected readings, with costs: *more plots* — the 4-plot layout is
`SampleGardenBuilder` geometry and UI.md §2 shows no room; a garden-layout
redesign, `[L]`, its own decision if ever wanted. *Faster growth* — banned
by the tool law; it would un-land `63c263a` and the headline claim.

**D14 status: NOT ANSWERED, and overtaken by action (Tala, 2026-09-17).**
Every build issue LGH-5..12 merged pre-defence between 2026-09-15 and
2026-09-16. D14's recommendation - build issues post-defence, spec issues
pre-defence - was therefore not taken, and it was never formally declined
either. What is left of the decision is retrospective and still worth one
sentence from Jerry, because the manuscript answer depends on it: either
"we built it pre-defence deliberately, and Ch. I Scope gains the sentences
R15-R16 name", or "it is built but switched off for the evaluated build"
(D22 + `EconomyEnabled`, risk RK2). The one thing that cannot stand is
leaving it unsaid, because the difference is visible in the APK.

**D14 status note (2026-09-13).** Jerry directed the LGH-1 scaffolding
(committed 7eea0fc: Wallet, Inventory, IShopCatalogue + tests, no behaviour
change) and the start of LGH-5. Core economy is therefore **building
pre-defence**; D14's recommendation now applies to the UI-facing tail
(LGH-9..12) and to the release question in D22. The §8 risk "evaluated-build
vs defence-build mismatch" is live the moment any of this merges into the
beta build.

**D18 — Session-length assumption for the first-purchase claim.**
ECONOMY.md's AC "first affordable purchase inside two sessions" holds with a
1-coin margin at **15-minute sessions** and **fails at 10-minute sessions**.
*Recommend: state 15 minutes as the assumed session in ECONOMY.md and the
beta play-test plan, and schedule beta sessions at >= 15 minutes.* The
alternative is repricing the cheapest item below glove T2's 10 coins.

**D19 — Quiz payout: flat 8 vs options B/C.** ECONOMY.md prices every quiz
at a flat 8 coins on first completion (24 total), with options B and C
documented in the doc. *Recommend: flat 8* — it decouples coins from
correctness (a struggling reader is not poorer), keeps the 24 total, and
shrinks R17 to the harvest clause. **Until answered, no code touches
`RewardCalculator.ForQuiz`** (excluded from LGH-5's scope).

**D20 — Uncapped Pechay grinding.** Pechay sells at 1 coin on a 3-minute
demo cycle: a determined child can farm it indefinitely. *Recommend: leave
it uncapped* — at 1 coin per 3 minutes of real attention the price *is* the
cap, and a cap would need UI, strings and a rule for "why won't it sell".
Revisit only if beta observation shows children grinding Pechay instead of
playing.

**D21 — Clock tampering / network time.** Growth and therefore the economy
run on the offline wall clock (locked constraints 4 and 5): setting the
device clock forward matures crops and, once selling exists, mints coins.
*Recommend: accept for the beta and document as a known limitation* —
sessions are supervised, the APK is side-loaded, and checking network time
contradicts the offline claim. A clamp ("ignore backwards jumps, cap a
single forward jump") is a post-defence hardening task if ever wanted.

**D22 — What the beta build contains.** Nico's table rules that harvest
pays 0 coins **only in the same release as selling**. So: does the beta
build (the one 25 children and 5 teachers evaluate) contain the economy, or
does the economy stay unmerged/inert until after the evaluation?
*Recommend: the beta build ships without the economy's behaviour changes* —
LGH-5 lands as Core rules + tests with the `GardenService` wiring left
behaviour-preserving, so the evaluated build matches the manuscript's
described game and R15-R17 stay Recommendations-sized. If Jerry wants the
economy in the beta instead, R15-R17 become pre-beta manuscript edits and
LGH-2/8/9 join the beta-critical path.

**D23 — Build the Market now; reorder the save bumps (ANSWERED, Jerry,
2026-09-16).** Jerry chose to build the Market panel (LGH-9) before the
tablet verification run, so three things changed:

1. **Save order is reversed.** Schema **v3 carries the economy**: the basket
   (`Inventory`), `OwnedTools`, `Xp`, `LevelAnnounced` and
   `Stats.CoinsEarned`, with LEVELS.md §7.3's back-fill and
   `LevelAnnounced = 1` rules applied at this step. Per-child profiles, daily
   challenges and the `CropDefaults` move become the **next** bump (v4).
   `CropDefaults` stays out of v3 because D1 is still not confirmed. Issue #8
   is amended to match.
2. **Fixture provenance.** v3's migration test loads a real v2 `profile.json`
   written by the shipped v2 code in **editor Play mode** on the owner's
   machine (2026-09-15 23:57 +0800), not one taken from a tablet. It meets
   ARCHITECTURE.md's "captured, real, not hand-written" rule. The v4
   (profiles) migration test will still need a captured v3 save.
3. **D22 becomes one switch.** `EconomyEnabled` in `LGH.Core` gates every
   economy behaviour change: harvest into the basket for 0 coins, taps using
   owned tools, and XP accrual. It is **on** while the Market is built and
   tested. **Turning it off is a required step before the evaluated beta
   build** if D22's recommendation still stands; off must equal today's
   behaviour, and a test asserts that. With it on in a beta, R15-R17 become
   pre-beta manuscript edits.

The Market is one panel with Sell and Buy tabs, exactly UI.md §6.10 (Jerry
confirmed; two separate screens were declined).

**D24 — v4 profiles and daily jobs: three rulings (ANSWERED, Jerry accepted
the recommendations, 2026-09-16).**

1. **Daily-job rewards are not gated by `EconomyEnabled`.** A job pays 15
   points + 1 coin and all three pay 25 points + 2 coins (GROWTH.md §7.4
   points, ECONOMY.md E15-E16 coins), with the economy on or off. Daily
   challenges are a manuscript feature (FR #9, objective 1(d)), and coins
   were earned before the economy existed, so this is the game D22 protects,
   not an economy behaviour change. D19 reads quiz coins the same way.
2. **Removing a gardener moves the file; it never deletes it.** Teacher mode's
   remove moves `profiles/<id>.json` (and its `.bak`) to `profiles/removed/`,
   answering UI.md §6.11 open question 1. A teacher can recover a mis-tap,
   and nothing a child earned is destroyed. Removed files are not scanned and
   do not count toward the eight.
3. **Startup order and the legacy file name stand as built in v4-A.** With no
   picker, the game opens the first profile in PROFILES.md §4 order, not the
   most recently played one, which §4 calls the shared-tablet bug. The
   imported pre-v4 save is kept as `profile.legacy.json` rather than
   `profile.v2.json`, because it may be any version from v0 to v3.

## 8. Register and risk

- **R15 (new):** shop / market / upgrades are not claimed by the manuscript.
- **R16 (new):** XP / levels are not claimed; the five reward types are
  points, badges, trophies, coins, achievements — "levels" is a sixth.
- Cheapest honest fix for both: if unbuilt at the panel, one paragraph in
  Recommendations ("designed, not built; here is the spec and the reason");
  if built, one Ch. I Scope sentence each plus the Ch. III feature list.
- Risk changes: **new** — pre-beta/pre-defence scope expansion (5-7
  person-weeks against a fixed date; mitigated by D14 = build post-defence);
  **new** — evaluated-build vs defence-build mismatch if any build issue
  lands pre-defence; **upgraded** — the 24-coin quiz payout stops being a
  watch item and becomes LGH-1's first row the moment any economy work
  starts.
- *Both "new" risks fired (2026-09-17).* Everything landed pre-defence, so
  neither is a forecast any more. They are carried as **RK4** in
  `docs/NEXT_TASKS.md` §8, and the mismatch risk is now concentrated in the
  single `EconomyEnabled` switch (**RK2**, same section).

---

## 9. Delivery record — LGH-1 to LGH-12

*Written 2026-09-17 (Tala) from `gh issue list --state all` and
`gh pr list --state all`, not from memory. Merge times are +08:00.*

**All twelve are delivered.** Ten issues are closed. **Two are not:**

| Issue | Title | Code merged in | Merged | Issue state |
|---|---|---|---|---|
| #1 LGH-1 | Economy table v1 | PR #13 (+ #14 scaffolding, catch-up #24) | 2026-09-15 09:36 | CLOSED |
| #2 LGH-2 | Shop & Market screen spec | PR #18 (catch-up #24) | 2026-09-15 09:38 | CLOSED |
| #3 LGH-3 | Tool effects spec | PR #19 (catch-up #24) | 2026-09-15 09:38 | CLOSED |
| #4 LGH-4 | Level system spec | PR #20 (catch-up #24) | 2026-09-15 09:39 | CLOSED |
| #5 LGH-5 | Core: wallet, inventory, buy/sell | PR #15 (catch-up #22) | 2026-09-15 09:37 | CLOSED |
| #6 LGH-6 | Core: tool effects + tool-law test | PR #16 (catch-up #22) | 2026-09-15 09:37 | CLOSED |
| #7 LGH-7 | Core: XP and level rule | PR #17 (catch-up #23) | 2026-09-15 09:37 | CLOSED |
| #8 LGH-8 | SaveData v3 (economy), one migration | PR #30 | 2026-09-15 17:49 | CLOSED |
| **#9 LGH-9** | **Shop & Market UI build** | **PR #31** | **2026-09-15 17:50** | **OPEN — needs closing** |
| #10 LGH-10 | Tool feedback wiring | PR #32 | 2026-09-15 19:30 | CLOSED |
| **#11 LGH-11** | **Level display: Progress row + toast** | **PR #33** | **2026-09-15 19:29** | **OPEN — needs closing** |
| #12 LGH-12 | Art & audio additions pass | PRs #21 and #26 (catch-up #25) | 2026-09-15 15:41 | CLOSED |

**Action for Jerry: close #9 and #11.** Their code is merged, their sibling
issues are closed, and an open issue with merged code is the same class of
drift this file exists to prevent. Closing an issue is an outward action, so
it is drafted here and not done:

```
gh issue close 9  --comment "Delivered in PR #31 (merged 2026-09-15). Market panel with Sell and Buy tabs and the shared ConfirmDialog."
gh issue close 11 --comment "Delivered in PR #33 (merged 2026-09-15). Gardener level row on the Progress panel and the level-up toast."
```

**What delivery does *not* mean here.** Three things are merged but not yet
evidenced, and none of them is closed by closing an issue:

1. **No editor Play verification is recorded anywhere in the repo** for the
   Market panel (#9), the tool feedback (#10) or the level row (#11). Checked
   against each PR body: **#31** says *"Not yet checked: Play mode (look and
   feel, motion) and Android Back on a device. Draw calls with the panel open
   were not measured (§6.10 expects about 20)"*; **#33** says *"Not yet
   checked: Play mode and how it feels on a device"*; **#32** carries a
   play-test and a profiler procedure (GC Alloc 0 B, ≤ 16 ms mid tablet /
   ≤ 33 ms floor) but **no measured numbers**. All three are instructions to
   Jerry, not results.
   PR #31 also says in its own words: *"Close #9 by hand after merging and the
   play-test"* - so #9 being open is a step that was written down and then
   missed, not an oversight nobody planned for.
2. **No *recorded* APK contains any of it.** No build is referenced in any of
   these PRs and `Builds/` is not visible from the `v4b-kai` worktree, so this
   is stated as "not recorded" rather than "does not exist". If Jerry has built
   one, the commit hash it was built from is the thing worth writing down.
3. **`EconomyEnabled` is on.** Risk RK2 in `docs/NEXT_TASKS.md` §8.
