# Hand-off guide — for the next developer

Read this first. It is the one document that tells you **where the real code
is, who decides what, and what is half-finished** — the things the other docs
assume you already know. It does not repeat them; it tells you which to read,
and in what order.

**Snapshot taken 2026-09-15**, at `2516632` on `feature-lgh-12-level-previews`.
Sections 1, 2 and 6 are a point-in-time picture: re-check them with the
commands given before you act on them. Everything else should stay true.

---

## 1. Where the real code is — read this before you clone

> ⚠️ **`main` is not the current game.** It stops at `ecf26b8`
> (2026-09-06, "Add badges and achievements") and is **45 commits behind**.
> A fresh clone opens on `main` by default and you get a game with no loading
> scene, no main menu, no credits, no second or third lesson, no re-tuned crop
> growth and no economy or XP rules. It looks finished enough to fool you.

| Branch | What it is | Use it? |
|---|---|---|
| **`feature-lesson-picker`** | **The de facto integration branch.** Every merged PR ended up here: #13, #14 and #22–#25 targeted it directly; #15–#21 were stacked onto sibling feature branches and swept in by the "catch-up" PRs #22–#25. Head `3fb871e`. | **Yes — base all work here.** |
| `main` | GitHub's default branch, stale since 2026-09-06. Fully contained in `feature-lesson-picker`. | Not until it is fast-forwarded (see below). |
| `develop` | Older integration attempt, head `72d7539` (2026-09-09), with 6 commits not in `feature-lesson-picker` — an earlier crop re-tune that appears to be superseded by `63c263a`. | **No.** Do not base work on it or merge it. |

So:

```powershell
git fetch origin
git switch feature-lesson-picker
git pull
```

Re-check the picture any time with:

```powershell
git rev-list --left-right --count origin/main...origin/feature-lesson-picker   # "0 N" = main is N behind
git branch -r --no-merged origin/feature-lesson-picker                          # work that has not landed
```

**Recommended for the outgoing owner (Jerry), before the hand-off is final:**
merge `feature-lesson-picker` into `main` (it is a pure fast-forward — `main`
has nothing of its own) so that a clone, the GitHub web view and every new PR
default to the real game. Until that happens, open PRs against
`feature-lesson-picker`, not `main`.

---

## 2. Unfinished work you inherit

### Branches with real work that has not landed

| Branch | Head | What is on it | State |
|---|---|---|---|
| `feature-settings-panel` | `f4ff3cd` (2026-09-13) | The two-row pre-v3 Settings panel (`SettingsScreen.cs`, 357 lines), the Main Menu Settings button, mute wiring, tests in `GardenServiceTests.cs`, a scene rebuild. Spec: [UI.md](UI.md) §6.9. | **No PR.** Branched before the economy merges, so it is 27 commits behind and **both scenes will conflict** — rebase it, then re-run *Build Sample Garden Scene* rather than merging `.unity` files by hand. Needs an in-editor Play check. |
| `feature-profile-picker-spec` | `c34bfcb` (2026-09-14) | Docs only: the profile picker spec (UI.md §6.11 `ProfilePickerPanel`) and the lesson-row sound ratification. The v3-B screen is built from it. | **No PR.** Docs-only, so a rebase onto `feature-lesson-picker` should be a small `docs/` conflict at most. |
| `feature-lgh-12-level-previews` | `2516632` (2026-09-15) | True-size PNG previews of the level row and level-up toast (LGH-12). | **PR #26 open** into `feature-lesson-picker`. Safe to merge. |

### Uncommitted changes in the outgoing machine's working tree

`Garden.unity` and `Loading.unity` are modified but not committed — a scene
regeneration (≈6,400 lines changed each way). Most of it is fresh fileIDs, but
it may **not be pure churn**: object names differ (the committed
`Loading.unity` has a `HelperFx`, the regenerated one a `WorldFx`). If you inherit that machine, do not commit it blind. Either discard
it (`git restore` both files) and regenerate on the branch you are actually
working on, or diff the object names first.

### Sibling worktrees (only if you inherit the machine)

The outgoing machine has twelve `git worktree`s beside the repo
(`..\lgh-1-kai`, `..\lgh-5-kai`, `..\settings-kai`, `..\picker-nico`, …). Run
`git worktree list`. Every one is on a branch already merged into
`feature-lesson-picker` **except** `..\settings-kai` and `..\picker-nico`,
which hold the two unlanded branches above. The merged ones can be removed
with `git worktree remove <path>` once you have confirmed they are clean.

### The backlog

Everything open, in priority order, is in [NEXT_TASKS.md](NEXT_TASKS.md) —
start at **"Suggested order of attack"** at the bottom, then jump to the
section it names. The shortest honest summary of what is next:

1. **The D1 verification run** (Jerry, ~40 min): wipe the dev profile, build a
   fresh APK, drive the Pechay loop and a skip-ahead stall on a tablet. It
   closes D1 **and** produces the captured v2 save file that the v3 migration
   test needs. Everything schema-shaped waits on it.
2. **Land the Settings panel** (above).
3. **Small code fixes:** `case GameState.Garden` in
   `GardenScreen.OnStateChanged`; the badge-row 9-slice clamping fix.
4. **The v3 `SaveData` bump** — per-child profiles + daily challenges +
   `CropDefaults` move, one migration. Spec: [PROFILES.md](PROFILES.md),
   [GROWTH.md](GROWTH.md) §7–§8.
5. **Economy & progression tail** — GitHub issues #8–#12 (below). Blocked on v3
   shipping first.

---

## 3. Who is who

| Name in the docs | Who or what | What they own |
|---|---|---|
| **Jerry** (Jerry Solis, git user `JerrySolis`) | Repository owner, technical lead and decision-maker. The team's academic adviser is a separate person (name and spelling for the credits still open — D11). | **Every DECISION** (D0–D22), every merge, every commit. |
| **Jessica Mae A. Dolenzo, Miles G. Gonzales, Kim Britney J. Surigao** | The BSIT capstone student team ([README](../README.md)). | The manuscript and its edits, the beta deployment, the defence. |
| **Kai** | ⚠️ **Not a person.** A Claude Code subagent — "Senior Game Developer". | Implementation briefs: Core rule + test → Runtime → scene generator. |
| **Nico** | ⚠️ **Not a person.** A Claude Code subagent — "Game Designer". | Design specs: GROWTH, LESSONS, PROFILES, ECONOMY, TOOLS, LEVELS, most of UI.md. |
| **Tala** | ⚠️ **Not a person.** A Claude Code subagent — "Project Manager". | NEXT_TASKS.md, MANUSCRIPT_REVISIONS.md, FEATURE_ISSUES.md. |

**Why this matters:** the backlog is full of lines like *"Owner: Kai"*,
*"Nico disagrees"* and *"her document — not edited by anyone else"*. Those are
role assignments to AI agents, not teammates you need to go and ask. Read
"Owner: Kai" as **"the developer"** — which is now you — and "Nico's document"
as **"the design spec of record"**: change it deliberately, in its own commit,
not in passing.

**The agent definitions are not in this repository.** They live in the
outgoing owner's user profile at `%USERPROFILE%\.claude\agents\`
(`Kai-Game-Developer.md`, `Nico-Game-Designer.md`,
`Tala-Game-Project-Manager.md`). If you want to keep working the same way, ask
for copies. Two things in the Kai definition have drifted from the project and
should be corrected when copied: it says **min API 23** (the project builds
26 — [TECH_STACK.md](TECH_STACK.md) #6) and that a Windows standalone "must
stay buildable" (no Windows target exists, and the backlog recommends dropping
the claim — register R9).

---

## 4. Day one — in this order

[SETUP.md](SETUP.md) has the detail for each step. This is the order that
avoids the traps.

1. **Get GitHub access.** The repository is **private**
   (`JerrySolis/little_garden_helpers`). Ask for collaborator access.
2. **Install Git and Git LFS, and run `git lfs install` *before* you clone.**
   Every PNG, WAV and TTF is in LFS. Clone without it and you get tiny pointer
   files: the game runs **silent** (by design, with no warnings — see
   [ARCHITECTURE.md](ARCHITECTURE.md) §2.3) and the sprites are missing. If you
   already cloned: `git lfs pull`.
3. **Clone, then check out `feature-lesson-picker`** (§1). Do not open Unity
   yet — `.meta` files must be on disk first.
4. **Install Unity 6000.6.0f1 exactly**, with Android Build Support + OpenJDK +
   Android SDK & NDK Tools. A different version rewrites `ProjectVersion.txt`
   for everyone.
5. **Fix the machine-specific paths.** Three places assume the outgoing
   machine's layout:
   - `Open Little Garden Helpers.bat` hard-codes
     `C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe`. Edit the
     `UNITY=` line locally if yours differs (don't commit that edit).
   - `tools/setup-git.ps1` looks for `UnityYAMLMerge.exe` under
     `E:\Unity\Hub\Editor`, `C:\Program Files\Unity\Hub\Editor` and
     `D:\Unity\Hub\Editor` only.
   - SETUP.md says Unity Hub lives at `E:\Unity Hub` — that is one machine,
     not a requirement.
6. **Run `tools\setup-git.ps1`** — after Unity is installed, because the merge
   tool ships inside the editor.
7. **Open the project with the `.bat`.** Never double-click a `.unity` file in
   Explorer; never point Hub at a subfolder (SETUP.md §2 explains the silent
   nested-project failure).
8. **Do not rebuild anything yet.** A current clone already has the scenes,
   `.meta` files and import settings committed. Only if sprites or the scene
   look broken: **Little Garden Helpers → Apply Art Import Settings**, **Apply
   Audio Import Settings**, then **Build Sample Garden Scene** (twice if
   TextMeshPro imports its resources on the first pass). Expect both `.unity`
   files to show as modified afterwards — `git restore` them unless you meant
   to rebuild (§7 rule 2).
9. **Window → General → Test Runner → EditMode → Run All.** Everything should
   pass. Note the number you get.
10. **Press Play.** Loading → Main Menu → Play → tap a plot. Pechay ripens in
    about three minutes of watered growth; use **Little Garden Helpers → Debug
    → Skip Ahead** for the slow crops.

**A good first commit:** regenerate `docs/test-results/editmode-results.xml`
with the headless command in SETUP.md §3. The committed file still says
**95/95 (2026-09-11)**; the suite has grown well past that (130 by `e1cbbc1`,
more with the economy and XP tests). The manuscript cites this file, so it
should match the code. This is already a backlog item (NEXT_TASKS §6).

---

## 5. What to read, and when

| Priority | Document | Why |
|---|---|---|
| **Must read, day one** | [README](../README.md) | One page: what the game is, layout. |
| | [SETUP.md](SETUP.md) | Install, open, test, build; the working agreement; the traps. |
| | [ARCHITECTURE.md](ARCHITECTURE.md) | The three assemblies, the state machine, **§6 "Where do I put a new X?"** and **§7 the non-negotiable rules**. |
| | [TECH_STACK.md](TECH_STACK.md) | What is locked by the manuscript and why. |
| **Before touching that area** | [GROWTH.md](GROWTH.md) | Crops, timings, the G > max(D, S) rule, daily challenges (unbuilt). |
| | [LESSONS.md](LESSONS.md) | Quiz content, string budgets, the three-lesson ceiling. |
| | [PROFILES.md](PROFILES.md) | The v3 per-child profile contract. |
| | [ECONOMY.md](ECONOMY.md), [TOOLS.md](TOOLS.md), [LEVELS.md](LEVELS.md) | Specs for LGH-1…12. |
| | [ART.md](ART.md), [AUDIO.md](AUDIO.md) | The Node generators; never hand-edit a generated PNG or WAV. |
| **Reference — search, don't read** | [UI.md](UI.md) | ~5,000 lines. Use its headings: §2 layout, §6 menu, §6.1 credits, §6.2 loading, §6.8 lessons, §6.9 Settings, §6.10 Market, §6.11 profile picker (on its unmerged branch). |
| **Tracking** | [NEXT_TASKS.md](NEXT_TASKS.md) | The backlog. |
| | [FEATURE_ISSUES.md](FEATURE_ISSUES.md) | Rationale for GitHub issues #1–#12 and decisions D14–D22. |
| | [MANUSCRIPT_REVISIONS.md](MANUSCRIPT_REVISIONS.md) | Every place the code and the approved manuscript disagree (R1–R17). |

**Known doc rot** — trust the code where these disagree
([ARCHITECTURE.md](ARCHITECTURE.md) says so itself):

- The file trees in SETUP.md and ARCHITECTURE.md §5 predate the economy work.
  They omit `Wallet`, `Inventory`, `Shop`, `EconomyTable`, `ToolTable`,
  `OwnedTools`, `Levels`, `TipBag`, `LoadProgress` in Core;
  `LoadingScreen`, `DevelopersScreen`, `FeedbackLayer`, `ButterflyDrift`,
  `TipStore`, `HelperStore`, `TipsAsset` in Runtime; and `BuildAndroid`,
  `DebugTimeSkip`, `PlayerSettingsSetup`, `TipContent` in Editor.
- TECH_STACK.md still credits Kenney / OpenGameArt for assets (they are all
  generated in `tools/`) and lists DOTween, which was never added.
- NEXT_TASKS §7 lists the rest.

---

## 6. Where work and decisions are tracked

| What | Where | State on 2026-09-15 |
|---|---|---|
| Beta / defence backlog | [NEXT_TASKS.md](NEXT_TASKS.md) | Sections 2–7 have open items; see "Suggested order of attack". |
| Economy & progression | **GitHub issues** (`gh issue list`) — the system of record | **#1–#7 closed** (specs LGH-1…4, Core rules LGH-5…7 merged). **#8–#12 open**: SaveData v3 (reordered by D23), Shop UI, tool feedback, level display, art/audio pass. |
| Decisions | NEXT_TASKS §4–5 (D0–D13), FEATURE_ISSUES §7 (D14–D22) | **Answered:** D0 (ages 6–12, Grade 3), D9 (per-child profiles), the Mono-now / IL2CPP-for-beta split, debug signing, O1 (levels gate no tool tier). **Open:** D1, D2, D5, D8, D10, D11, D13, D14–D22, plus the storytelling / mini-games / trophies / characters / "computers" decisions. All are the owner's to answer — the options and a recommendation are already written beside each. |
| Manuscript mismatches | [MANUSCRIPT_REVISIONS.md](MANUSCRIPT_REVISIONS.md) | R1 (pre-filled Alpha/Beta tables marked "Passed") is the highest risk. |

**D22 in one line, because it constrains your code:** the evaluated beta build
is meant to ship **without** the economy's behaviour changes. The economy Core
rules are merged, but `GardenService` wiring stays behaviour-preserving — do
not switch harvest to "0 coins + inventory item" or reprice quizzes
(`RewardCalculator.ForQuiz`, frozen by D19) until those decisions are taken.

---

## 7. How work is done here

**Branches and PRs.** One branch per issue, named `feature-<slug>` or
`feature-lgh-<n>-<slug>`, PR'd into `feature-lesson-picker` (§1). The owner
merges. Design and build for the same issue have gone on separate branches.
PRs have also been **stacked** onto another feature branch (#15–#21); if you
stack, the follow-up PR into `feature-lesson-picker` is a separate step that
nobody does for you — otherwise the work is "merged" but not in the game.

**Commits.** Conventional Commits with the issue in the subject:
`feat(core): add tool effects and the tool-law test (LGH-6)`,
`docs(levels): …`, `test(core): …`. Commits made with Claude Code carry a
`Co-Authored-By: Claude …` trailer.

**The rules that bite** (full list: [ARCHITECTURE.md](ARCHITECTURE.md) §7):

1. `LGH.Core` never references `UnityEngine` — the asmdef makes it a compile
   error. Every Core rule lands with an EditMode test.
2. **Scenes are generated.** Change `Scripts/Editor/SampleGardenBuilder.cs`
   and re-run the menu item; a hand edit to `Garden.unity` or `Loading.unity`
   is deleted on the next rebuild. A rebuild rewrites nearly every line of
   both scenes, so **commit a rebuild on its own and say so in the PR**, and
   never have two branches rebuilding at once.
3. Crop numbers live in the `Crops` table in `SampleGardenBuilder.cs`, not in
   the Inspector. Starter quizzes, badges, tips and sounds are likewise
   generated from `QuizContent.cs`, `AchievementContent.cs`, `TipContent.cs`,
   `SoundContent.cs`.
4. A save-shape change bumps `SaveData.CurrentSchemaVersion` (**3** since D23; v4 is profiles) and
   ships a migration with a test that loads the **old** shape. Never change
   `productName` — it decides where saves live (`profile.json` under
   `Application.persistentDataPath`).
5. **The tool law:** no tool, tier or upgrade may shorten growth. Tools change
   what a tap does, never `GrowthSimulator` inputs. It is a named test in
   `ToolEffectsTests.cs`.
6. Switching the build target to Android dirties `UniversalRP.asset` and
   `UniversalRenderPipelineGlobalSettings.asset`. Keep those out of feature
   commits (SETUP.md §3).

**The Core-only fast loop.** Because `LGH.Core` is engine-free, you can
compile `Scripts/Core/*.cs` + `Tests/EditMode/*.cs` into a throwaway `net8.0`
NUnit project **outside the repo** and `dotnet test` it in seconds. It does
not cover `LGH.Tests.Content`, which needs Unity; always finish with the
in-editor Test Runner.

### The editor menu — `Little Garden Helpers`

| Item | Use |
|---|---|
| Build Sample Garden Scene | Regenerates both scenes, the plot prefab and starter content. |
| Rebuild Crop Assets | Rewrites the four `Plant_*.asset` from the `Crops` table, scene untouched. |
| Create Sound Library | Rebuilds `Sounds.asset` from the clip list. |
| Apply Art Import Settings / Apply Audio Import Settings | Force pack import settings (run after pulling new art or audio). |
| Apply Player Settings | Icons, splash, SDK levels. ⚠️ Writes **two** splash logos; `ProjectSettings.asset` was hand-edited to one — decision D10. |
| Log Loaded Resources / Log Audio Memory | Diagnostics. |
| Build Android APK | Debug-signed Mono/ARMv7 APK into `Builds/`. |
| Debug → Skip Ahead 1 Hour / 6 Hours / 1 Day | Ages the live or saved profile. There is **no reset** — delete `profile.json` to start over. |

---

## 8. Traps nobody wrote down elsewhere

- **The manuscript is not in the repo.** It lives on the outgoing owner's
  drive (`E:\Capstone - Miles\Documentation\Chap 1-3 Manuscript REVISED`).
  Several specs were written without being able to open it and say so. Ask
  the student team for a copy before you touch anything tagged
  **MANUSCRIPT**.
- **No APK comes with a clone.** `Builds/` is gitignored. The last one on the
  outgoing machine (`Little-Garden-Helpers-1.0.apk`, 2026-09-11) predates the
  growth re-tune, the lessons and the economy; build a fresh one before any
  demo.
- **A stale save shows stale plants.** After changing crop numbers, delete the
  dev `profile.json` or Play mode keeps showing the old plants.
- **Tools need Node.** `tools/art` (depends on `@resvg/resvg-js`; run
  `npm install` there) and `tools/audio` (no dependencies). Built with Node 24
  on the outgoing machine. Committed PNGs and WAVs mean you only need Node to
  *change* art or sound.
- **The three-lesson ceiling is real.** A fourth quiz asset loads and is
  unreachable; `QuizScreen` logs an error. It needs a `ScrollRect` first.

---

## 9. Hand-off checklist

For the outgoing owner, before calling the hand-off done:

- [ ] Fast-forward `main` to `feature-lesson-picker` (§1), or tell the new
      developer in writing that it is the base branch.
- [ ] Merge PR #26; decide the fate of `feature-settings-panel` and
      `feature-profile-picker-spec` (open PRs or hand them over as-is).
- [ ] Commit or discard the uncommitted scene regeneration (§2).
- [ ] Add the new developer as a GitHub collaborator; confirm they can
      `git lfs pull`.
- [ ] Share the manuscript and, if wanted, the three agent definition files
      (§3).
- [ ] Hand over the test tablets and record their models and Android versions
      (still missing from NEXT_TASKS §1).
- [ ] Walk through the open decisions in §6 once, together — or state which
      of them the new developer may now answer.

For the new developer, by the end of week one:

- [ ] Day-one steps in §4 done; tests green; Play-through done on a tablet.
- [ ] Committed a regenerated `editmode-results.xml`.
- [ ] Read the must-reads in §5, and ARCHITECTURE.md §6–§7 twice.
- [ ] Picked the next item from NEXT_TASKS "Suggested order of attack", on a
      branch off `feature-lesson-picker`.
