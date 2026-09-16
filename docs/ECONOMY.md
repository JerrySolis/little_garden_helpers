# Economy table v1

Every coin source, every coin sink, every price. This file is where the
economy's numbers come from: **no price may be invented inside a code
change.** If code and this table disagree, the code is wrong or this table
gets a dated revision first.

Answers GitHub issue #1 (LGH-1, `docs/FEATURE_ISSUES.md` §5). Blocks LGH-2 to
LGH-11. No code, no screen layouts (LGH-2), no tool effects beyond the one
number the economy needs (LGH-3), no level curve (LGH-4).

**Ground truth and assumptions, stated so they can be corrected**

1. **Tree:** `feature-lesson-picker` @ `51f55ac`. Earn side **verified by Kai,
   2026-09-13, @ 51f55ac** (audit sheet in the session scratchpad), and
   independently re-read for this document. Paths below are relative to
   `src/LittleGardenHelpers/Assets/_Project/`. The `develop` branch carries an
   older, different crop pacing (`72d7539`, Okra 12 h / Tomato 8 h / Eggplant
   16 h) that is **not** an ancestor of this tree; every crop price here is keyed
   to GROWTH.md §3.1 as shipped in `63c263a`. If `develop`'s pacing ever wins,
   re-derive §4 with its rule, do not keep these numbers.
2. **Pending decisions, read as recommended in issue #1:** D14 specs before
   the defence, builds after; D15 an NPC market that buys the child's harvest;
   **D16 seeds free for all four crops**; D17 upgrades are tool tiers. D0 is
   answered (ages 6-12, Grade 3 reading level, fixed 2026-09-13).
3. **Session length is not designed anywhere in the repo** (Kai's audit §0.6).
   The simulation assumes **20 minutes** for a daily child and **15 minutes**
   for a twice-a-week child, **5 minutes** per quiz (lesson pages plus 8
   questions), and a **typical Pechay cycle of 240 s** (180 s growth plus about
   a minute of a child's attention being elsewhere). Every guarantee in §5 is
   also restated in *garden minutes*, so it holds whatever a session turns out
   to be.

---

## 0. The loop this table serves

> **Plant (free) → water → weed → wait → harvest an item → sell it → buy a tool
> that makes the chores lighter → plant again.** Lessons and quizzes pay once,
> to fund the first tool.

Coins exist to reward **care over real time**. The single test every number
below was held to: *does the child who looks after a slow crop earn more for it
than the child who ignores it, without the fast crop becoming the better
job?*

---

## 1. The table

`Status`: **shipped** (in code at `51f55ac`), **change** (shipped value moves),
**new** (does not exist yet), **designed** (specified in a doc, not coded),
**built, unmerged** (coded and committed on a branch, not on `main`, not in
any APK - added 2026-09-17 for E15-E17, see the note under §1.1).

### 1.1 Sources

| # | Source | Coins | Points | Limit | Status | Rule lives in |
|---|---|---|---|---|---|---|
| E1 | Plant a seed (any of 4) | 0 | 0 | none | shipped | `GardenService.cs:57-59` |
| E2 | Water a plant | 0 | 2 | top-up below 0.9 only | shipped | `RewardCalculator.cs:20` |
| E3 | Pull a weed | 0 | 3 | one per tap | shipped | `RewardCalculator.cs:21` |
| E4 | Harvest a ripe plant | **5 → 0** | 20 | none | **change** | `RewardCalculator.cs:23` |
| E5 | Harvest puts **1 crop item** in the basket | (item) | — | no cap | **new** | Core `Inventory` (LGH-5) |
| E6 | Sell 1 pechay | **1** | 0 | none | **new** | Core `EconomyTable` |
| E7 | Sell 1 okra | **15** | 0 | none | **new** | Core `EconomyTable` |
| E8 | Sell 1 tomato | **20** | 0 | none | **new** | Core `EconomyTable` |
| E9 | Sell 1 eggplant (talong) | **30** | 0 | none | **new** | Core `EconomyTable` |
| E10 | Basket T2 bonus, per okra / tomato / eggplant sold | **+5** | 0 | 0 on pechay | **new** | Core `EconomyTable` |
| E11 | Finish a quiz, **first time** | **correct count → 8 flat** | 5 per correct + 10 perfect | once per quiz, 3 quizzes | **change** | `RewardCalculator.cs:46` |
| E12 | Finish a quiz, repeat | 0 | 1 per correct | none | shipped | `RewardCalculator.cs:59` |
| E13 | Read a lesson | 0 | 0 | — | shipped | `GardenService.cs:163-171` |
| E14 | Unlock a badge | 0 | 0 | — | shipped | `Achievements.cs` |
| E15 | Finish one daily job | **2 → 1** | 15 | 3 a day | **built, unmerged** | `RewardCalculator.cs:29-30` |
| E16 | Finish all three jobs | **4 → 2** | 25 | once a day | **built, unmerged** | `RewardCalculator.cs:31-32` |
| E17 | Streak | 0 | 0 | — | **built, unmerged** | `Core/Challenges.cs:101`, `:305` |
| E18 | Debug time-skip | 0 | 0 | Editor only, in no build | shipped | `Editor/DebugTimeSkip.cs`, `LGH.Editor.asmdef` |

Lifetime quiz coins: **24, exactly** (3 quizzes x 8 questions; the flat 8 is
set equal to the old ceiling on purpose, §3). Challenge coins, now that
GROWTH.md §7 **is** built (see the note below): **5 a day** - three jobs at 1
plus the 2-coin all-three bonus.

> **On "built, unmerged" (E15-E17), status as of 2026-09-17.** This is a
> status ruling by Tala, not a design change: no price, limit or point value
> in this table moved. Nico raised it because the ledger is a status document
> and the status word was wrong in both directions.
>
> The daily jobs are **implemented and committed** on branch
> `feature-v4b2-challenge-panel` (`f3c3efb`..`636bd4e`, v4-B2), at exactly
> the repriced values in this table: **1 coin a job, 2 for the all-three
> bonus**, paid **ungated by `EconomyEnabled`** per decision **D24.1**
> (`docs/FEATURE_ISSUES.md` §7). The points are GROWTH.md §7.4's 15 and 25.
> The four constants sit in `RewardCalculator` beside every other earn rule -
> `PointsPerChallenge = 15`, `CoinsPerChallenge = 1`,
> `AllChallengesBonusPoints = 25`, `AllChallengesBonusCoins = 2` at
> `RewardCalculator.cs:29-32`, paid out through
> `ForChallenge()` / `ForAllChallenges()` and applied by
> `Challenges.cs:252-258`. That is the same shape as E2-E4, so the "no price
> is ever invented inside a code change" rule held here.
> Kai reports 474/474 scratch `dotnet test` and 569/569 Unity EditMode at
> `636bd4e`.
>
> They are **not on `main`, not in any APK, and the branch has no pull
> request open**. So "shipped" would be false - no child can earn these coins
> today - and "designed, not shipped" is now equally false, because the code
> exists and its tests pass. "Built, unmerged" is the only word that is true
> in both directions, and it is deliberately uncomfortable: it should make
> someone merge the branch rather than let the ledger drift again.
>
> **It becomes `shipped` the day `feature-v4b2-challenge-panel` merges**, and
> that edit is three cells. Nothing else in this table changes with it.
>
> **E17 pays nothing and never did.** It is carried here because the streak it
> counts feeds the `streak_three` badge, not the wallet - `StreakGraceDays = 4`
> at `Challenges.cs:101`, the roll-over at `:305`. Its coin and point columns
> are correct at 0 whether it is merged or not.

### 1.2 Sinks

| # | Item | Price | Requires | What it buys (effect owned by LGH-3) | Status |
|---|---|---|---|---|---|
| S0 | Seeds, all four crops | **0** | — | planting | shipped (free) |
| S0 | Watering can T1, glove T1, basket T1 | **0**, owned from the start | — | today's one-plot, one-weed, no-bonus behaviour | shipped |
| S1 | **Glove T2** | **10** | — | 2 weeds per tap | new |
| S2 | **Watering can T2** | **30** | — | 2 plots per tap | new |
| S3 | **Basket T2** | **60** | — | +5 coins per long-crop item sold (E10) | new |
| S4 | **Watering can T3** | **100** | S2 owned | all 4 plots per tap | new |

**Total sink: 200 coins.** There is no other sink: nothing consumable, no
cosmetic shop, no plot purchase (D17), no growth purchase (the tool law). After
S4, coins are a score the child can see grow.

**Basket T2 is the only tool that is a coin source**, which is why its value
sits here and not in LGH-3. LGH-3 designs what the child sees; it may not change
the +5 or extend it to pechay without re-running §9.

---

## 2. The harvest double-pay, resolved

Today a harvest pays 5 coins at `GardenService.cs:73` → `:116`. A market that
also pays for the crop would pay twice for one act. Worse, the flat 5 is the
same for a 3-minute pechay and a 92-hour eggplant: at perfect care, Kai's
harness measures **120 coins from pechay in a 20-minute session** against a
**24-coin** lifetime quiz ceiling, and long crops paying **0 coins until
session 3**. The garden's slow crops, the ones that carry the growth claim, are
economically invisible.

**Resolution (recommended reading of issue #1, adopted):**

| | Before | v1 |
|---|---|---|
| Harvest tap | +20 points, **+5 coins** | +20 points, **+1 item** of that crop, **0 coins** |
| `CoinsPerHarvest` | 5 | **0** (retired, not a token) |
| Where crop coins come from | the harvest | **the market, once, at the listed price** |
| Unsold items | — | kept for ever, **no spoilage**, no cap |
| Market price | — | **fixed**; never changes by day, stock, or amount sold |

**Why 0 and not a 1-coin token.** A token keeps the coin-fly animation, but it
is still a double-pay, and it doubles pechay's rate (1 on harvest + 1 on sale),
which is the one number §4 has to keep small. The feedback moves instead: the
item flies to the basket within 100 ms (LGH-10), and the coin moment happens at
the sale.

**Why no spoilage.** Rotting stock is a loss and a "sell now" push, both banned
by the child-safety block. **Why fixed prices.** A price that moves teaches
"wait for the good day", which is urgency with extra steps.

**Shipping rule.** `CoinsPerHarvest` goes to 0 **in the same release** as the
sell path (LGH-5 + LGH-9). Retiring it before the market exists would leave a
child harvesting for nothing.

---

## 3. The 24 quiz coins: kept at 24, repriced to flat

**Recommendation (A): a first completion pays 8 coins whatever the score;
points keep rewarding accuracy.** Today coins equal the first-try score, and the
first try locks the coins for ever (`GardenService.cs:141-156`; Kai measured
5/8 then 8/8 on a retake = 5 coins total). In a game for 6-12-year-olds read at
a Grade 3 level, that turns **reading ability into purchasing power**: the
strong reader buys the glove first, and the child who most needs the easier
chores waits longest. It also contradicts this project's own rule that a wrong
answer explains and never costs anything. Paying the finish, not the score,
keeps the total at the audited 24 (the number the price floor was built on),
makes the first purchase arrive at the same time for every reader, and leaves
accuracy its reward where it belongs: 5 points a correct answer plus the
10-point perfect bonus, untouched. The one exploit, tapping through a quiz
unread for 8 coins, is bounded at 24 coins once in a lifetime, less than one
eggplant; watch for it in the playtest (§12) rather than design against it.

| Option | Coins | For | Against |
|---|---|---|---|
| **A. 8 flat per first completion** (recommended) | 24 for everyone | fair to weaker readers; predictable pacing | rushing earns the same (bounded) |
| B. Keep correct count | 0-24 | no code change | readers buy first; wrong answers cost coins |
| C. 4 flat + 0.5 per correct, rounded down | 12-24 | softer version of B | fractions to explain to nobody; still penalises |

---

## 4. Crop prices: the rule, and the pechay ceiling

### 4.1 The rule

**Each long crop earns the same 60 coins per plot over the ten-session beta
calendar**, so no crop is the wrong choice and a child picks by curiosity, not
by maths. Per item, slower is worth more.

| Crop | G | harvests in 10 daily sessions (GROWTH.md §3.3) | price | per plot, 10 sessions |
|---|---|---|---|---|
| Okra | 44 h | 4 | **15** | 60 |
| Tomato | 68 h | 3 | **20** | 60 |
| Eggplant (talong) | 92 h | 2 | **30** | 60 |
| Pechay | 180 s | many | **1** | see 4.2 |

All multiples of 5, so a Grade 3 child can count them. These are **game
prices, not market prices**: nothing in the game claims a real peso value, and
no string may say one does (a teacher will check).

### 4.2 The pechay-farm ceiling, published so nobody rediscovers it

Pechay's rate is set by its growth time, which **no tool may shorten** (the
tool law), so the ceiling is the same with every tool owned:

| | Formula | 20 garden minutes |
|---|---|---|
| Perfect care, 4 plots | 4 x floor(T / 180 s) | **24 coins** (Kai measured 24 harvests) |
| Typical child, 4 plots | 4 x floor(T / 240 s) | **20 coins** |
| As shipped today (5 a harvest) | 20 x floor(T / 180 s) | 120 coins |

24 coins a session is about what a daily child's three long plots pay (§9:
week two averages 29 a session). **Defended, not capped**, for three reasons:

1. **It costs about 20 taps a coin** (Kai: 480 taps for 24 harvests), against
   one sell tap for 15 to 30 coins plus a few care taps a day. A child who
   grinds pechay is working much harder for the same coins.
2. **It is still the lesson.** Every pechay coin needed a plant, water and
   weeds under the real growth rule. It is not a coin farm in the
   `RewardCalculator.cs:52` sense, where coins came without gardening.
3. **A cap would be a scarcity mechanic** ("the market is full today, come back
   tomorrow"), which the child-safety block bans.

**The dial if the playtest shows children abandoning long crops for pechay:**
pechay's sell price 1 → 0 ("pechay goes to your family's kitchen"). One
constant, no other number moves, §5 still holds on quiz coins plus long crops
by session 3.

---

## 5. Shop prices: what they are paced against

| Target | Diligent child (5 x 20 min / week) | Sporadic child (Mon + Thu, 15 min) | Holds without quizzes? |
|---|---|---|---|
| **First purchase inside two sessions** (issue #1 AC) | session 1 | session 1 | **yes**: diligent session 1, sporadic session 2 (11 coins vs 10, margin 1) |
| Second purchase | session 3 (week 1) | session 3 (week 2) | yes, session 4 / session 3 |
| All four tools | session 9 (end of week 2) | about session 9 (week 5) | yes, session 9 / later |

In garden minutes, session length aside: **the glove costs about 10 minutes of
four-plot pechay, or one quiz and 2 minutes.** The price floor (10) was set by
the worst case that still counts as playing: two short sessions, no quizzes,
typical pechay.

**Ordering, and why.** The glove is cheapest because weeds are the most
frequent chore (two waiting on every long plot each day, GROWTH.md §2). The can
T2 comes next because watering is the second. The basket is priced above both
because it adds coins rather than removing chores. The can T3 is the ceiling
because a one-tap garden is the finish line.

---

## 6. Starting balance, floors, ceilings, and the zero-coin question

| | Value | Why |
|---|---|---|
| **Starting balance** | **0** | Every coin is earned in play; seeds are free so 0 blocks nothing |
| Balance floor | **0**, never negative | A purchase over the balance is refused as a return value, not an exception; no debt, no credit, no "borrow" |
| Sell price floor / ceiling | **1** (pechay) / **30** (eggplant) | |
| Buy price floor / ceiling | **10** / **100** | No future item above 100 without re-running §9 |
| Total sink | **200** | |
| Wallet cap in Core | **99,999** | Integer safety only; a sale at the cap still succeeds and clamps. Unreachable in practice |
| HUD display | coins rect holds **3 digits** (`UI.md:363-366`, 92 units at TMP 48) | Diligent child reaches 999 around week eight of continued play (about 145 a week once the shop is bought out), a pechay grinder sooner. **LGH-2 owns the fix** UI.md already names: widen to 116 and drop the chip gap 16 → 8 |
| Inventory | **no cap**; count per crop | LGH-2 decides how a count over 99 draws |

**Can a child ever be unable to progress with 0 coins? No.** At 0 coins, and
at every balance, a child can: plant all four crops in all four plots, water,
weed, harvest into the basket, read every lesson, take every quiz, earn every
badge, and use the three T1 tools they own from the start. Coins buy only
chores made lighter. Nothing is consumed on use, nothing wears out, nothing
expires. This holds **only while D16 = seeds free**; if D16 changes, this
section is the first thing to redo.

---

## 7. Rules that are not numbers

1. **Prices are visible before any tap**: on the shop row and on the market
   row. (No tool is locked behind a level: LEVELS.md §4, decision O1.)
2. **Buying: one plain confirmation** ("Buy the glove for 10?" / Yes / No). No
   countdown, no "are you sure you want to miss out". The reconciliation with
   UI.md §6.9's "one confirmation" stance is LGH-2's job.
3. **Selling: no confirmation.** Nothing is lost: an item has no other use, and
   badges count `Stats.Harvested`, not the basket. "Sell all", if LGH-2 adds it,
   pays exactly count x price, no bulk bonus.
4. **No refunds.** Every purchase is permanent, has no downside, and ends up
   owned by every child who keeps playing, so a wrong-order purchase loses
   nothing but order.
5. **No random or hidden contents.** Every row names exactly what it gives.
6. **No time in the economy.** No daily market, no sales, no price that changes
   with the clock, so a tampered clock cannot buy anything the economy controls
   (see §14 for what it can do through growth).
7. **Everything per profile** (D9): balance, lifetime coins, basket and tool
   tiers live in `profiles/<id>.json`. Deleting a profile deletes its wallet;
   nothing transfers between profiles.
8. **Levels (LGH-4) gate nothing: no tool tier, crop or plot.** LEVELS.md §4
   (decision O1) unlocks every tier at Level 1, so §9's purchase pacing is
   governed by coins alone.
9. **No tool may change growth** (the tool law). This is also what keeps §4.2's
   ceiling a ceiling.

---

## 8. Every economy state

| State | Balance | Basket | Tools | What the child can do | What they see (LGH-2 designs how) |
|---|---|---|---|---|---|
| **Fresh profile** | 0 | empty | T1 x 3 | everything in §6 | shop rows with prices, all "not yet"; market rows at 0 |
| **First harvest** | unchanged | 1 item | T1 x 3 | sell it | item flies to the basket; the market row now has a count |
| **First sale** | +price | -1 | — | buy the glove at 10 or more | coin flies to the HUD counter |
| **Can't afford anything** | 0-9 | any | — | everything in §6 | price and the shortfall as a number, not colour alone |
| **Can afford one** | ≥ 10 | any | — | buy it, one confirmation | row enabled, same shape language as any button |
| **Just spent to 0** | 0 | any | +1 tier | everything in §6 | the new tool in use on the next tap |
| **Unsold items across days** | — | kept | — | sell any time | same count as when they left |
| **All tools owned** | grows | any | T2, T2, T2, T3 | sell, earn, see the number grow | every shop row "owned" |
| **Migrated v3 profile** | kept as is | empty | T1 x 3 | buy with coins earned under the old rules | nothing special |
| **Wallet at cap** | 99,999 | — | — | everything; sales still go through | — |

**The migrated profile, stated plainly.** A beta child played under 5 coins a
harvest and may hold anything from tens of coins to over a thousand on update
(Kai: up to 260 from pechay in two 20-minute sessions), enough to buy every tool at
once. **Keep them.** Taking back coins a child earned is the one thing this
economy must never do; the windfall is one-time, and D14 puts the build after
the defence, so it touches no evaluated data. `Stats.CoinsEarned` migrates as
`= Coins`, which is exact because nothing could be spent before v3 (the economy bump, reordered by D23).

---

## 9. Week-one simulation

**Model.** A child who tends fully at each visit banks min(gap, D, S) effective
hours per crop (GROWTH.md §3.3). Session 1: all four plots on pechay until 3
minutes before the end, then okra, tomato and eggplant are planted and replanted
on every harvest; one plot stays on pechay. One quiz a session until all three
are done. Items are sold in the session they are harvested. Tools are bought in
S1 → S4 order as soon as affordable. No challenges (uncoded); the challenge
variants are in 9.3.

### 9.1 Diligent child: every weekday, 20 minutes

| Session | Quiz | Pechay | Long crops sold | Earned | Bought | Balance after |
|---|---|---|---|---|---|---|
| 1 Mon | 8 | 8 | — | 16 | **Glove T2 (10)** | 6 |
| 2 Tue | 8 | 3 | — | 11 | — | 17 |
| 3 Wed | 8 | 3 | okra 15 | 26 | **Watering can T2 (30)** | 13 |
| 4 Thu | 0 | 4 | tomato 20 | 24 | — | 37 |
| 5 Fri | 0 | 4 | okra 15 + eggplant 30 | 49 | **Basket T2 (60)** | 26 |
| **Week 1** | **24** | **22** | **80** | **126** | 3 tools, 100 | **26** |

Week two, for the finish line: sessions 6-10 earn 4, 49, 4, 59, 29 (basket
bonus included); **Watering can T3 (100) is bought in session 9**; 271 earned
over ten sessions.

**The same child under today's code** would have earned 22 x 5 = 110 from
pechay, 4 x 5 = 20 from long crops and up to 24 from quizzes: **long crops 13%
of the coins. Under v1: 63%.** That swing is the point of this document.

### 9.2 Sporadic child: Monday and Thursday, 15 minutes

| Session | Quiz | Pechay | Long crops sold | Earned | Bought | Balance after |
|---|---|---|---|---|---|---|
| 1 Mon | 8 | 4 | — | 12 | **Glove T2 (10)** | 2 |
| 2 Thu | 8 | 2 | — (okra at 34 of 44 h, tomato 36 of 68, eggplant 30 of 92) | 10 | — | 12 |
| **Week 1** | **16** | **6** | **0** | **22** | 1 tool, 10 | **12** |

Then: session 3 (Mon, week 2) sells okra + tomato (35) and buys the can T2;
session 5 (week 3) sells all three and buys the basket; 192 earned by session
8, can T3 around session 9 (week 5).

**What neglect costs, in coins.** Unwatered for 72 or 96 hours, a plant banks
only its dry-out or stall window, so the sporadic child needs **2 visits for
okra and tomato, 4 for eggplant** (30 h a visit against 92 h: three visits bank
90, two hours short). Once crops are cycling, the daily child earns 2 to 3
times as much per week (week two: 145 against 50 to 70). Per *visit* they earn
about the same (29 against 28). Coins follow care over real time, which is
exactly what objective 1(d) asks the game to teach.

### 9.3 Variants

| Variant | Diligent: 1st / 2nd / last purchase | Sporadic: 1st / last | Verdict |
|---|---|---|---|
| **Base (above)** | S1 / S3 / S9 | S1 / ~S9 | targets met |
| No quizzes at all | S1 / S4 / S9 | **S2** / ~S9 | AC still met, margin 1 coin |
| Challenges at **5 a day** (recommended E15-E16) | S1 / S3 / S7 | S1 / S7 | acceptable |
| Challenges at **10 a day** (GROWTH.md §7.4 as written) | S1 / **S2** / **S6** | S1 / **S5** | too fast: the whole shop is gone in six days, and jobs pay about half as much as the whole garden in week one (50 against about 100) |
| Perfect-care pechay (180 s) | S1 / S3 / S9 | S1 / ~S9 | pechay is not the lever |

This is why E15-E16 are **repriced to 1 a job + 2 bonus**, and why GROWTH.md
§7.4 itself asked for it: *"If a shop is ever added, revisit the coin numbers
before the points."* Challenge points (15 / 25) are unchanged.

---

## 10. The child-safety block, line by line

| Rule (issue #1) | How this table meets it |
|---|---|
| Every coin is earned in play | E1-E18 are all play actions; starting balance 0 |
| No real money, no way to add any, nothing priced in it | no row has a currency, no purchase surface, no "get more coins" |
| No timers-to-skip | nothing buys time; the tool law forbids growth effects |
| No random or loot purchases | S1-S4 each name exactly one effect |
| No scarcity or urgency | fixed prices, no stock, no daily market, no spoilage, no pechay cap |
| No confirmation-shaming or nagging | one plain Yes / No to buy; no prompt to buy, ever, outside the shop |
| Prices visible before any tap | §7.1, including level-locked tiers |
| One plain confirmation per purchase | §7.2; selling needs none because nothing is lost |
| Levels never gate crops or plots | §6, §7.8 |
| Everything per profile | §7.7 |
| Seeds free | S0; §6 depends on it |

---

## 11. What this changes in `LGH.Core` (spec for LGH-5 and LGH-8, not code)

| Change | Where | Test |
|---|---|---|
| `CoinsPerHarvest` 5 → 0; harvest adds 1 item | `RewardCalculator.cs:23`, `GardenService.cs:73` | harvest leaves coins unchanged, basket +1 |
| `QuizFirstCompletionCoins = 8`; `ForQuiz` pays it when `questionCount > 0` | `RewardCalculator.cs:38-47` | 0/8, 5/8, 8/8 first completions all pay 8; points unchanged |
| `EconomyTable`: sell prices by crop id, shop items {id, price, requires}, `BasketBonus = 5`, `WalletCap = 99999` | new, `Scripts/Core/` (engine-free, so tests read it; GROWTH.md §3.4's lesson) | the invariants below |
| `Sell`, `Buy` return a result, never throw | new | refuse over balance; balance never negative |
| All coin grants through one choke-point that also adds to `Stats.CoinsEarned` | `GardenService.Award`, `:113-117` | earned counter equals the sum of grants |
| `CoinsReached` reads `Stats.CoinsEarned`, not `profile.Coins` | `Achievements.cs:122` | buying the glove never re-locks or delays "Rich Gardener" (50, `AchievementContent.cs:64-65`), which today would reward hoarding |
| v3 (D23): `Basket` (`Inventory`), `OwnedTools`, `Stats.CoinsEarned` (= `Coins` on migration) | `SaveData.cs`, LGH-8 | captured v2 fixture loads with coins kept |
| If §7 is built: `CoinsPerChallenge = 1`, `AllChallengesBonusCoins = 2` | GROWTH.md §7.4 constants | — |

**`EconomyTableTests` invariants**, so a future price edit that breaks the
design fails a test rather than a playtest:

1. Sell price strictly increases with crop G.
2. For okra, tomato, eggplant: price x (harvests in GROWTH.md §3.3's ten
   sessions: 4, 3, 2) = 60 each.
3. Pechay sell price ≤ 1.
4. Cheapest shop price ≤ 10: about ten garden minutes of four-plot pechay
   (§5). Raising it breaks "first purchase inside two sessions" for a child who
   skips the quizzes (§9.3, margin 1 coin at 15-minute sessions).
5. Most expensive shop price ≤ 100; shop total = 200.
6. No shop item carries a growth effect (the full tool-law test is LGH-6's).

---

## 12. ISO/IEC 25010

| Sub-characteristic | Decision that carries it |
|---|---|
| **Appropriateness recognisability** | A child can tell before tapping whether an item fits their need: every row shows its price, its icon and the one chore it lightens (§7.1, S1-S4 each change exactly one verb). The market shows each crop's price where the crop is, so "slow crops are worth more" is recognisable without being explained |
| **Learnability** | One currency, one direction of flow (grow → sell → buy); four purchases total; multiples of 5 |
| **User-error protection** | One confirmation where coins leave; none where nothing is lost (selling); balance can never go negative; nothing is ever taken back, including migrated coins |
| **Operability** | the economy adds two taps to the loop (sell, buy) and removes many (T2 / T3 tools) |
| **Accessibility** | affordability carried by a number and the shortfall, not colour alone (requirement handed to LGH-2) |
| **Functional appropriateness** | coins follow effective growth, so the economy reinforces the watering-and-weeding rule it sits on (§9.2's "what neglect costs") |
| **Performance efficiency** | integer arithmetic on tap; no timers, no background ticks |
| Quality in use: **satisfaction (trust)** | fixed prices and no confiscation, so what the child learns about prices stays true |

**Measures for the playtest** (the build is post-defence under D14, so these
are for the first economy playtest, and for the Recommendations chapter as the
planned evaluation):

- Task completion, observed: *"Sell your tomato and buy the glove."* Target 4 of
  5 children unaided.
- Time to first purchase, from profile creation, read from the save's own
  timestamps: target inside two sessions for every child.
- Quiz rushing: seconds per question on first completions, before and after
  option A. Under about 3 s a question means the flat pay is being farmed.
- Crop mix at the end of week one: share of plots on long crops. Under half
  means pull §4.2's dial.
- Smiley-face item, children: *"Was it easy to buy a tool?"* Teacher item,
  mapped to appropriateness recognisability: *"The game makes clear what each
  purchase does before the child buys it."*

---

## 13. Requires manuscript revision

- **R15 / R16 (existing, context).** The approved manuscript claims no shop,
  market, upgrades or levels. This table is part of the Recommendations-chapter
  evidence under D14 ("designed, costed, deliberately not built before the
  evaluation"). If built, one Ch. I Scope sentence and the Ch. III feature
  list. `[S]` edit either way.
- **R17 (new candidate).** *If* Ch. I, Ch. III or the Alpha / Beta tables say
  that **harvesting earns coins**, or that **quiz coins depend on correct
  answers**, v1 changes both: harvest earns an item that sells for coins, and a
  first quiz pays a flat 8. The manuscript could not be read from this machine,
  so the student team checks. Cost: `[S]` wording, only if built. Nothing in
  this table touches locked constraints 1-7: seeds stay free, growth is
  untouched, everything is offline, no real money exists.

---

## 14. Open questions, and what to playtest first

1. **Session length** (for Tala / Jerry): 20 and 15 minutes are assumptions.
   §5's guarantees are also given in garden minutes, so a different answer
   changes the session numbers in §9, not the prices.
2. **Clock tampering now pays more.** Moving the tablet clock forward banks up
   to min(D, S) growth per jump (Kai's audit §4); under v1 a ripe eggplant is 30
   coins, not 5. No economy rule can see it without reading the clock, and
   policing children is not this game's job. Recommend the beta orientation
   script keeps tablets on network time, and a teacher-facing note says why.
3. **Stale lines elsewhere, not edited here:** GROWTH.md §7.4's "first perfect
   five-question quiz 35 + 5" (quizzes are 8 questions: 50 + 8) and its
   `GardenScreen.cs:348` reference (now `:395`); FEATURE_ISSUES.md LGH-1's
   `GardenService.cs:115` (points; coins are `:116`, the harvest call `:73`).
4. **Should the seed picker show a crop's sell price?** It would make §4's rule
   recognisable at the moment of choice, at the cost of a number on a
   6-year-old's packet. LGH-2's call.

**Playtest first:** give five children a fresh profile and one instruction,
*"grow something and see what you can buy"*. Watch for whether they find the
market without being told, whether they understand that the harvest went into
the basket rather than vanished, and whether anyone still has three long crops
planted at the end of day two.
