# Manuscript-revision register

Every place the approved manuscript and the software disagree, what was (or
must be) decided, and whether the manuscript text has been edited. Owned by
Tala (PM); the student team makes the actual edits; Jerry answers the open
DECISIONs. Companion documents: `docs/NEXT_TASKS.md` (the backlog),
`docs/GROWTH.md` §11-§12 (the prepared decision sheet this register absorbs).

Started 2026-09-12. **The panel date is in 2026 and not yet fixed** - every
deadline below is relative to a gate (Alpha table run / Beta deployment /
manuscript final). Convert them to absolute dates the day the panel date is
set.

Status legend: **OPEN** (no decision) - **DECIDED** (decision taken, edit not
yet made) - **EDITED** (manuscript text updated) - **N/A** (decision removed
the need for an edit).

| # | Manuscript claim (where) | What the code does today | Cheapest honest fix | Cost | Status | Deadline |
|---|---|---|---|---|---|---|
| R1 | Alpha & Beta testing tables pre-filled past-tense, every row "Passed" (Ch. III) | The rows were written before the software existed; several are only now becoming deliverable | Blank the Actual Result / Status columns now; refill each row from a real, dated run on hardware | `[S]` edit + the runs themselves | **OPEN** - highest-risk item in the manuscript | Before any manuscript version is shown to anyone outside the team |
| R2 | "Simulate real-world plant growth cycles"; Ch. I objective 1(d) | All four crops mature in 2-4 min on one watering; neglect has no consequence (`SampleGardenBuilder.cs:66-69`, `:299-301`) | Implement `docs/GROWTH.md` §3.1 (Pechay fast demo crop, others 44-92 h); add the compression sentence GROWTH.md §12.1 supplies | `[S]` code + `[S]` edit | **OPEN** - awaiting Jerry's ratification of GROWTH.md (c) | Before the Alpha table's Watering / Weed Removal rows are run |
| R3 | Pechay's realism (implied by R2) | Pechay stays a 3-minute demo crop under GROWTH.md (c) | One footnote: Pechay is a deliberately accelerated tutorial crop; the other three carry the realism claim (GROWTH.md §12.2) | `[S]` | **OPEN** (falls out of R2) | With R2 |
| R4 | Min API 23 (Ch. III / TECH_STACK history) | Project builds min API 26; 23-25 devices cannot install | Revise the manuscript to API 26 (recommended), or deliberately lower `AndroidMinSdkVersion` and re-test - below 26 the legacy square icon returns, which the pack does not generate | `[S]` edit or `[S-M]` code+art | **OPEN** - the doc was fixed (`docs/TECH_STACK.md` #6), the manuscript question was not | Before manuscript final, and before beta if any borrowed device runs Android 6-7 |
| R5 | FR #17 "interactive storytelling" (Ch. I) | Lesson pages exist (`QuizAsset.lessonPages`); no narrator | Name a narrator (the `kid_helper_*` characters now exist) and present lesson pages in `speech_bubble`; else revise to "guided lessons" (GROWTH.md §11.1) | `[S]` build or `[S]` edit | **OPEN** | Before Ch. I is final |
| R6 | FR #9 "interactive mini-games and gardening challenges"; objective 1(b) | Neither exists in code; challenges fully designed in GROWTH.md §7-§8 | Build daily challenges; revise FR #9 so mini-games and challenges read as one feature (GROWTH.md §11.2, §12.3) | `[M]` build + `[S]` edit | **OPEN** | Wording: before Ch. I Scope final. Build: before Beta |
| R7 | Five reward types: "points, badges, trophies, virtual coins, and achievements" (Ch. I) | Points, coins, one badge system where badge = achievement | Label top-tier achievements "Trophy" via existing `BadgeStyle` + `reward_star` (GROWTH.md §11.3); no edit needed if built | `[S]` | **OPEN** | Before Ch. I final |
| R8 | "Interactive characters" (Ch. I Capabilities) | Two character sprites now exist and greet the child on the loading screen (`4beec88`); no named/speaking character | Same decision as R5 - a named narrator satisfies both; decide together (GROWTH.md §11.4) | Zero beyond R5 | **OPEN** | With R5 |
| R9 | "Accessible through mobile devices and computers" (Ch. I Scope) vs "requires a supported Android smartphone or tablet" (Ch. III) | Android only; portrait-locked 1080x1920 UI; no Windows build target | Revise Ch. I to Android-only, matching Ch. III (GROWTH.md §11.5). An internal contradiction - some edit is required either way | `[S]` edit (vs `[M]` for a Windows build + landscape UI) | **OPEN** | Before Ch. I final |
| R10 | IPO model lists "User Information" as input; per-child evaluation implied by 25 named respondents | One `SaveData` per device; `PlayerName` never asked (`GameManager.cs:137` defaults "Gardener") | Profiles decision (GROWTH.md §11.6 recommends (b): name entry + profiles in the v3 schema bump). If (a), Ch. III must state one device per child and drop per-child streak measures | `[M]` build or `[S]` edit | **OPEN** | Before Ch. III "Installation and Setup" week and before the v3 schema bump |
| R11 | Save file shape, if Ch. III documents it | v3 bump will add `ChallengeDay` fields and two `PlayerStats` counters (GROWTH.md §12.4) | Update the diagram/table when the bump lands | `[S]` | **OPEN** (contingent on R6/R10) | With the v3 bump |
| R12 | Debug signing / distribution (Ch. III, if stated) | Debug-signed APK, side-loaded, deliberately (decided 2026-09-12) | One sentence recording the choice and its two consequences (no in-place update by a release build; never Play Store) | `[S]` | **DECIDED** - edit not made | Before manuscript final |
| R13 | Named supporting tools (Ch. III) | `tools/art` + `tools/audio` (Node.js, resvg) generate all assets - stronger provenance than the manuscript's implied stock assets, but Node is not a named tool | Footnote the asset pipeline as "not named in the manuscript"; also fix `docs/TECH_STACK.md:23` which still credits Kenney/OpenGameArt | `[S]` | **OPEN** | Before manuscript final |

## How to use this file

- When Jerry answers a DECISION, change its Status to DECIDED here **and**
  record the answer in `docs/NEXT_TASKS.md` under the matching item.
- When a student edits the manuscript, change Status to EDITED and note the
  chapter/section touched.
- Kai and Nico end reports with a "Requires manuscript revision" section; new
  entries from those reports get the next R-number here.
