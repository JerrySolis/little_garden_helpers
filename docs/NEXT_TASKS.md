# Next Tasks - Little Garden Helpers

The development backlog for the next phase, ordered by dependency and urgency.
Written after verifying the working tree against `docs/ARCHITECTURE.md`,
`docs/TECH_STACK.md`, `docs/SETUP.md`, `docs/ART.md`, `docs/AUDIO.md`, and the
approved manuscript (`E:\Capstone - Miles\Documentation\Chap 1-3 Manuscript REVISED`).

**How to read this file**

| Tag | Meaning |
|---|---|
| `[S]` `[M]` `[L]` | Under a day / a few days / a week or more, for one person |
| `[ALPHA]` | Must be done before Alpha Testing can honestly be recorded |
| `[BETA]` | Must be done before the 25 students + 5 teachers get the app |
| `[DEFENCE]` | Needed for the panel, not for the app to work |
| **DECISION** | Not an implementation - someone must choose. Options and cost are stated. |
| **MANUSCRIPT** | Doing this - or *not* doing it - requires revising the manuscript before the panel |

Three people, one i3 / 4 GB machine, defending in 2026. This list is sized for
that. Nothing here is a stretch goal.

---

## 0. Unbreak the working tree - do this before any other work

Nothing below can be committed safely until this group is done. The sprite pack
has been moved in the working tree to a path that **no code and no document
references**, and 190 files are sitting uncommitted in one undifferentiated blob.

- [x] **Move the sprite pack back to `Assets/_Project/Art/Pack/`.** `[S]` `[ALPHA]`
  In the Unity **Project window** (not Explorer - Unity must move the `.meta`
  files with the PNGs), drag `Assets/_Project/Scenes/Art/Pack/` back to
  `Assets/_Project/Art/Pack/`, then delete the now-empty
  `Assets/_Project/Scenes/Art/` folder.
  *Why this and not "update the constant": five separate places encode the old
  path and zero encode the new one -* `ArtPack.Folder` *(`Scripts/Editor/ArtPack.cs:25`),*
  `ArtImportSettings.ArtRoot` *(`Scripts/Editor/ArtImportSettings.cs:23`),*
  `build-art.mjs:81`*,* `art/asset-pack.json` *(72 entries), and the layout trees in*
  `docs/ART.md`*,* `docs/ARCHITECTURE.md` *section 5,* `docs/SETUP.md` *and* `README.md`.
  *Also,* `Assets/_Project/Scenes/Art/` *is not a sensible home for an art pack.*
- [x] **Verify the move fixed both breakages.** `[S]` `[ALPHA]`
  1. `git status` shows **no** `D` lines under `Assets/_Project/Art/Pack/`.
  2. Run `Little Garden Helpers -> Build Sample Garden Scene` and confirm the
     rebuilt scene has sprites. *(Before the move it would have produced a scene
     with none -* `ArtPack.Load` *resolves by path, not GUID; the existing scene
     only still renders because the GUIDs survived.)*
  3. Run `Little Garden Helpers -> Apply Art Import Settings` and confirm a
     `.meta` carries the pack's settings (pixels-per-unit, `Repeat` wrap on the
     tiled sprites, 9-slice borders). *Use the menu item, not a right-click
     Reimport:* `ArtImportSettings.OnPreprocessTexture` *guards on*
     `importSettingsMissing` *(`:63`), so the automatic pass only fires on an
     asset's very first import - reimporting a PNG that already has a `.meta`
     will not fire it, by design. The menu item is the escape hatch.*
- [x] **Confirm `git lfs status` shows the 20 WAVs staged through LFS, not as raw binaries.** `[S]`
  `*.wav` is already under the LFS filter in `.gitattributes`; verify before
  committing rather than after, because un-LFS'd binaries are painful to undo.
- [x] **Fix `ClearNormalize` in `AudioImportSettings.cs` - it silently does nothing.** *(`cbf1712`: the 20 `.meta` files set directly, and the check now reads disk)* `[S]` `[ALPHA]`
  Verified after running the menu item: all **20 of 20** `.wav.meta` files still read
  `normalize: 1`. Every other setting applied correctly (`loadType: 2` on the
  music beds, `loadType: 0` + `compressionFormat: 2` on the one-shots,
  `forceToMono: 1` throughout) - only the normalize flag failed.
  *Cause:* `ApplyToAll` calls `ClearNormalize(importer)` and then
  `importer.SaveAndReimport()`. `SaveAndReimport` re-serialises from the
  importer's own native state and discards the `SerializedObject` write. Swap
  the order - `SaveAndReimport()` first, then `ClearNormalize` followed by
  `AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate)`.
  *Why it matters:* Normalize peak-normalises each clip on import, which flattens
  every level relationship the pack sets deliberately - the ambience bed is
  11 dB under the music **because it is meant to sit under it**. This is the
  exact failure `docs/AUDIO.md` warns about, and it is currently live.
  Re-run **Apply Audio Import Settings** after the fix and confirm
  `normalize: 0` on all 20.
- [x] **Commit the pending work as four reviewable commits, not one.** `[M]`
  *Landed as* `8c58058` *(art import fixes),* `01c1625` *(the sound pack),*
  `bbdfaa2` *(scene and view wiring) and* `9f4d1cb` *(docs), plus* `ae5c387` *for this
  file. Not pushed. The twenty audio* `.meta` *files in* `01c1625` *still carry*
  `normalize: 1` *- see the task above; fixing that is a small follow-up commit.*
  190 files in one commit is unreviewable by two teammates.
  1. **Audio pack** - `tools/audio/`, `audio/sound-pack.json`, `docs/AUDIO.md`,
     the 20 WAVs + `.meta`s, `Scripts/Editor/AudioImportSettings.cs`,
     `Scripts/Editor/SoundContent.cs`, `Scripts/Runtime/Data/SoundLibrary.cs`,
     `Scripts/Runtime/Managers/AudioManager.cs`,
     `Resources/Content/Sounds.asset`.
  2. **Scene feel and audio wiring** - the untracked views
     `ButterflyDrift.cs`, `FeedbackLayer.cs`, `MuteToggle.cs`; the
     `SampleGardenBuilder.cs` `AudioListener` patch; `Garden.unity`;
     `GardenPlot.prefab`; the modified `GardenScreen`, `GardenPlotView`,
     `PlotManager`, `SeedPicker`, `QuizScreen`, `AchievementsScreen`,
     `GameManager`.
  3. **Art import fixes** - `Scripts/Editor/ArtImportSettings.cs` (tiled
     sprites now get `FullRect` mesh + `Repeat` wrap; `fence` added to the
     tiled set).
  4. **Docs** - `README.md`, `docs/ARCHITECTURE.md`, `docs/SETUP.md`.
- [x] **Add `tools/audio/node_modules/` to `.gitignore`.** `[S]`
  `tools/art/node_modules/` is ignored; its sibling is not. `tools/audio` is
  dependency-free today, which is exactly when to add the line.

> **Already fixed in the working tree - do not re-do, just commit:**
> `Resources/Content/Sounds.asset` now has all 20 rows with clips assigned (was
> 7 rows, all `fileID: 0`); every `.wav.meta` carries the intended import
> settings (music `loadType: 2` Streaming + Vorbis, SFX `loadType: 0`
> DecompressOnLoad + ADPCM, all `forceToMono: 1`); and `Garden.unity` now has an
> `AudioListener`.

---

## 1. Ship an APK - the real Alpha gate

**No APK has ever been produced.** Every row of the manuscript's Alpha Testing
table is written past-tense as "Passed", and none of them can be honestly
recorded from the Editor alone. Android Build Support **is** installed
(`AndroidPlayer` is present in `Editor/Data/PlaybackEngines/`), so this group is
mostly settings.

- [x] **Lock screen orientation to Portrait.** `[S]` `[ALPHA]`
  `ProjectSettings/ProjectSettings.asset` has `defaultScreenOrientation: 4`
  (AutoRotation) with all four `allowedAutorotateTo*` set to `1`, but the UI
  canvas built by `SampleGardenBuilder` is **1080x1920 portrait**. On a tablet
  held sideways the garden is unusable. Set Player Settings -> Resolution and
  Presentation -> Default Orientation to **Portrait**.
- [ ] **Add an app icon.** `[S]` `[ALPHA]`
  `m_BuildTargetIcons: []` and the Android icon slots are all
  `m_Textures: []` - 30 tablets would show the default Unity logo during a
  school deployment. Use `reward_badge` or a purpose-drawn sprite from the pack.
- [ ] **Set the splash screen (or disable it if the licence allows).** `[S]` `[ALPHA]`
  `m_SplashScreenLogos: []`. Even a single static logo is better than the
  default "Made with Unity" for a school demo.
- [ ] **Produce the first APK and install it on two real Android devices.** `[M]` `[ALPHA]`
  *Expect friction:* `docs/TECH_STACK.md` "Known doc inconsistencies" #3 warns
  that the repo path contains a space (`E:\Capstone - Miles\...`), which has
  historically broken Gradle/NDK. If the first build fails on a path error,
  moving the repo to a space-free path is a two-minute fix - try that before
  anything else.
- [ ] **DECISION: scripting backend and target architecture for the beta build.** `[M]` `[BETA]`
  Current: `scriptingBackend Android: 0` (**Mono**) and
  `AndroidTargetArchitectures: 1` (**ARMv7 only**).
  - **(a) Keep Mono + ARMv7.** Cost: nothing. Risk: 32-bit-only binary. Some
    2023+ Android SoCs have dropped 32-bit support entirely, so the APK may
    simply refuse to install on a borrowed device during beta, and it can never
    go on Google Play.
  - **(b) Switch to IL2CPP + ARM64 (or ARMv7|ARM64).** Cost: needs the NDK,
    builds go from about a minute to 10-20 minutes on a 4 GB i3, and every build
    cycle slows. Benefit: installs everywhere, Play-Store-eligible, and IL2CPP
    is measurably faster at runtime - which is the *performance efficiency* claim.
  - **Recommended:** (a) for internal Alpha iteration, (b) as a one-off for the
    build actually handed to the 30 beta participants. Decide *before* you
    borrow the devices, not on the morning.
- [ ] **Set up a release keystore, or accept debug-signed APKs and write that down.** `[S]` `[BETA]`
  `androidUseCustomKeystore: 0`, `AndroidKeystoreName:` empty. Fine for a
  side-loaded capstone; record the choice so the panel is not surprised.
- [ ] **Set `AndroidTargetSdkVersion` explicitly.** `[S]` `[BETA]`
  Currently `0` (Automatic / highest installed), which means the APK behaves
  differently depending on whose machine built it. Pin it.
- [ ] **Reconcile min SDK: code says 26, `docs/TECH_STACK.md` says 23.** `[S]`
  `AndroidMinSdkVersion: 26` (Android 8.0). Pick one and make the doc match.
  26 is the safer choice; just fix the doc.

---

## 2. Make growth actually time-based - the manuscript's central claim

**The most serious gameplay gap found.** The growth *engine* is excellent:
wall-clock integration from `LastTickUnix`, piecewise over the whole absence,
backwards clocks re-anchor without rewinding, 12 EditMode tests. The *content
values* make all of it invisible.

Every crop in `Resources/Content/` matures in **2-4 minutes**:

| Crop | Stages (s) | Full cycle |
|---|---|---|
| Pechay | 20 / 45 / 70 | 2 min 15 s |
| Tomato | 30 / 60 / 90 | 3 min |
| Okra | 40 / 70 / 100 | 3 min 30 s |
| Eggplant | 45 / 75 / 120 | 4 min |

Every crop also has `secondsToDryOut: 300` (5 min) and
`weedSpawnIntervalSeconds: 120` with `maxWeedsBeforeStall: 3` (6 min to stall),
and `GardenActions.Plant` starts a new plant at `WaterLevel01 = 1f` ("planting
counts as the first watering").

Work the arithmetic through and the consequence is stark: **every crop matures
with zero interaction.** Take Eggplant, the slowest, at its 240 s cycle - water
has decayed to 0.2 (still above zero, so growth never pauses) and 2 weeds have
sprouted (still below the stall threshold of 3). `GrowthSimulator` correctly
grants the full window, so the plant ripens untouched.

So, precisely:

- **Watering is always offered and never needed.** `WaterLevel01` drops below
  `1f` within a second of planting, so `GardenService.NextAction` shows the
  water hint almost immediately - but the meter cannot reach zero before the
  plant is ripe on any of the four crops.
- **Weeds appear but never stall anything.** The first weed sprouts at 120 s and
  the hint flips to Weeded, so a child does see and pull weeds. Three weeds -
  the point at which growth actually stops - takes 360 s, longer than every
  crop's whole life.
- **Neglect therefore has no consequence**, growth-while-the-app-is-closed is
  never observed because nothing takes long enough, and nothing about patience,
  responsibility or consistency is taught - which is what Ch. I, objective 1(d),
  and the Beta table's "Plant Growth" row all claim.

- [x] **DECISION: what a real growth cycle is for a two-week beta.** *(option (c), the spread; `7a804a7`)* `[S]` `[BETA]` **MANUSCRIPT**
  Edit the `Crops` table at `Scripts/Editor/SampleGardenBuilder.cs:57-63`, then
  run `Little Garden Helpers -> Rebuild Crop Assets` (it rewrites the four assets
  without touching the scene).
  - **(a) Leave as-is.** Cost: the manuscript's "simulate real-world plant
    growth cycles" is not demonstrated by the product. A panelist who plays for
    five minutes will see it.
  - **(b) All crops on real cycles** (hours to days). Cost: you can no longer
    demo a full loop in a defence. Needs a debug time-skip.
  - **(c) Recommended - a spread.** Keep Pechay as the fast crop (a "quick
    leafy green", which is also true to life) at about two minutes for demos,
    and put Tomato / Okra / Eggplant on hours-to-a-day. The seed picker already
    sorts by `displayOrder`, so the fast crop stays first for a fresh profile.
    This is the only option that makes the two-week beta a genuine test of the
    mechanic.
- [x] **Re-tune `secondsToDryOut` and `weedSpawnIntervalSeconds` relative to the new cycle.** *(now per-crop in the table; `7a804a7`)* `[S]` `[BETA]`
  Both live in `SampleGardenBuilder.CreateCrop` (around line 206). The
  acceptance criterion is not "a weed appears" - one already does. It is that,
  on a plant left alone, **`WaterLevel01` must reach zero at least once and
  `WeedCount` must reach `maxWeedsBeforeStall` at least once before maturity**,
  so an unattended crop visibly fails to ripen on time. Until that holds,
  watering and weeding are decoration and the Alpha table's "Watering" and
  "Weed Removal" rows test nothing.
- [x] **Add a Core test that a crop cannot mature without being re-watered.** *(`ShippedCropPacingTests`, 6 tests; `7a804a7`)* `[S]` `[DEFENCE]`
  In `Tests/EditMode/GrowthSimulatorTests.cs`. The rule "a plant left alone for
  its full cycle is *not* harvestable" is the manuscript's claim expressed as a
  test - better defence evidence than any of the current 12 growth tests.
- [ ] **Add a debug time-skip so long cycles stay demonstrable.** `[S]` `[DEFENCE]`
  An editor-only menu item in `Scripts/Editor/` that adds N hours to every
  plant's `LastTickUnix` in the loaded profile. Editor-only, so it cannot ship -
  `LGH.Editor` is already `"includePlatforms": ["Editor"]`.

---

## 3. Build the missing modules the manuscript commits to

Verified present and working: planting, watering, weeding, growth, monitoring,
harvesting, seed selection, lesson pages, quizzes with validation and
explanations, points, coins, badges, save/load with migration, achievement
toasts. That is most of the Functional Decomposition Diagram.

These are the gaps where **building is cheaper than revising the manuscript**.

- [ ] **Add a Main Menu.** `[M]` `[ALPHA]` **MANUSCRIPT**
  Alpha Testing table row 1 reads, verbatim: *"The application should start
  successfully and display the main menu."* There is no main menu.
  `GameManager.GameState` is `Boot / Garden / Quiz / Badges` and the game boots
  straight into the garden. Add `GameState.MainMenu`, build the panel in
  `SampleGardenBuilder`, and have `GardenScreen.OnStateChanged` show it -
  the existing pattern already forbids screens opening each other, so this is a
  new state plus a panel, not a refactor. **If this is not built, that row of
  the Alpha table must be rewritten before the panel.**
- [ ] **Add a Progress panel.** `[S]` `[BETA]` **MANUSCRIPT**
  Functional Requirements #14 and #16 and the whole "Progress Tracking Module"
  of the Functional Decomposition Diagram; the Beta table claims *"Participants
  were able to view their recorded progress."* Today the HUD shows only Points
  and Coins. `SaveData.PlayerStats` already holds Planted / Watered / Weeded /
  Harvested / QuizzesCompleted / PerfectQuizzes / HarvestedCropIds, and
  `QuizHistory` holds every attempt - **all of it is already saved and none of
  it is ever shown.** This is a read-only panel over data that exists, modelled
  on `AchievementsScreen.cs`. Highest value per hour on this list.
- [ ] **Add daily gardening challenges.** `[M]` `[BETA]` **MANUSCRIPT**
  Functional Requirement #9 ("interactive mini-games and gardening challenges"),
  objective 1(d) ("time-based gardening challenges, missions, and tasks that
  encourage responsibility and consistent participation"), and Ch. I Scope. Not
  in the code at all. Cheapest honest implementation: a `Challenges.cs` rule in
  `LGH.Core` that reads today's `PlayerStats` deltas against a stored
  `LastChallengeDayUnix` - "water 3 plants today", "pull 5 weeds", "finish a
  quiz" - paid out through the existing `RewardCalculator`. This needs a
  `SaveData` schema bump, so **land it in the same change as any other schema
  work**. It is also the single strongest reason for a child to reopen the app
  across a two-week deployment.
- [ ] **Author a second and third quiz asset.** `[S]` `[BETA]`
  One `Quiz_GardenBasics.asset` is the entire learning content for two weeks
  with 25 students. Add two more via `Scripts/Editor/QuizContent.cs` (per
  `docs/ARCHITECTURE.md` section 4, starter content is generated, not
  hand-authored), each with its own `lessonPages` -
  `AchievementCondition.LessonRead` already counts them and
  `GardenService.CompleteLesson` already records them.

---

## 4. Decide what to build and what to revise

Each of these is in the manuscript and **not** in the code. Building all of them
is not realistic for three students. Each needs an explicit decision, and every
"revise" answer is a manuscript edit that must land before the panel.

- [ ] **DECISION: Interactive storytelling.** `[S-M]` **MANUSCRIPT**
  Functional Requirement #17, plus Ch. I Purpose and Capabilities.
  - **(a) Reframe what exists.** `QuizAsset.lessonPages` already shows a lesson
    one page at a time before the questions. Give the pages a narrator
    character (the art pack has `speech_bubble`, and `ArtImportSettings` already
    9-slices it) and a name, and the claim is honestly met. `[S]`
  - **(b) Build a real story mode.** `[L]` - not recommended.
  - **(c) Revise the manuscript** to say "guided lessons" rather than
    "interactive storytelling".
- [ ] **DECISION: Mini-games.** `[M-L]` **MANUSCRIPT**
  Functional Requirement #9 and objective 1(b). Nothing in the code.
  - **(a) Build one small mini-game** (a sorting or matching game about plant
    parts, reusing the existing quiz panel chrome). `[M]`
  - **(b) Argue that the daily challenges of section 3 satisfy "mini-games and
    gardening challenges"** and revise the wording so the two are not listed as
    separate features. `[S]`
  - **(c) Revise the manuscript to drop mini-games.** Weakens objective 1(b).
- [ ] **DECISION: Trophies as distinct from badges.** `[S]` **MANUSCRIPT**
  The manuscript lists five reward types - "points, badges, trophies, virtual
  coins, and achievements". The code has points, coins, and one badge system
  where badge *is* achievement. Cheapest honest fix: `AchievementDefinition`
  already carries `BadgeStyle` (0 star, 1 badge, 2 heart, 3 coin) and the art
  pack has `reward_star`; define a top tier as "trophy" in the catalogue
  (`Scripts/Editor/AchievementContent.cs`) and on the badges screen. Otherwise
  revise the manuscript to stop listing trophies and achievements as separate
  things.
- [ ] **DECISION: "Interactive characters".** `[S]` **MANUSCRIPT**
  Ch. I Capabilities promises them. Nothing in the code; the art pack has no
  character sprites. Folds into the storytelling decision above - a narrator
  character satisfies both at once - or revise.
- [ ] **DECISION: "computers" as a target platform.** `[M]` **MANUSCRIPT**
  **This is an internal contradiction in the manuscript, not just a code gap.**
  Ch. I Scope: *"accessible through mobile devices and computers."* Ch. III
  Operational Requirements: *"requires a supported Android smartphone or
  tablet."* The code targets Android only, and `docs/TECH_STACK.md` promises a
  "Windows standalone for the 'computers' claim" that does not exist in
  `EditorBuildSettings.asset`.
  - **(a) Ship a Windows build.** Cheap in Unity - the Input System is already
    in and unifies touch and mouse - but the UI canvas is 1080x1920 portrait and
    would need a landscape or windowed layout to not look broken. `[M]`
  - **(b) Revise Ch. I to Android-only**, matching Ch. III. `[S]` **Recommended** -
    it removes a contradiction the panel can find without your help.
- [ ] **Reconcile the pre-filled Alpha and Beta testing tables with reality.** `[S]` `[DEFENCE]` **MANUSCRIPT**
  Both tables in Ch. III are already written in past tense with every row marked
  **Passed** - before the software could pass them. At minimum, row 1 ("display
  the main menu") cannot pass today. Either every row becomes deliverable, or
  the Actual Result / Status columns revert to blank until testing is genuinely
  performed. **A panelist who plays the build for five minutes can falsify this
  table.** Treat it as the highest-risk item in the manuscript.

---

## 5. Prerequisites for beta with 25 students and 5 teachers

- [ ] **DECISION: persist the mute setting.** `[S]` `[BETA]`
  Flagged as open in `docs/AUDIO.md` and `docs/ARCHITECTURE.md` section 8. Today
  `AudioManager` sets `_muted = false` in `Awake` and drives
  `AudioListener.volume`; nothing is stored, and the project has zero
  `PlayerPrefs` calls anywhere.
  - **(a) Leave session-only.** Cost: a teacher re-mutes thirty tablets every
    morning. That is precisely an ISO/IEC 25010 *usability* finding, arriving in
    your own evaluation data.
  - **(b) Add it to `SaveData`.** Cost: `schemaVersion` 2 -> 3, a migration step,
    and a test that loads the v2 shape. Correct only if mute is *profile* data.
  - **(c) Recommended - `PlayerPrefs`, about four lines in `AudioManager`.** Mute
    is a *device* preference, not a child's progress: if per-child profiles ever
    land, mute should stay with the tablet and not follow the child. No Core
    change, no schema bump, no migration. `docs/TECH_STACK.md`'s "Not
    PlayerPrefs" is a statement about the **Data Tier** (progress goes to JSON
    in `persistentDataPath`), not a ban on device settings - say so in one line
    in `docs/AUDIO.md` so the panel does not read it as a contradiction.
- [ ] **DECISION: one save per device, or per-child profiles.** `[M]` `[BETA]` **MANUSCRIPT**
  `FileSaveStore` writes one `SaveData` to `Application.persistentDataPath`, and
  `SaveData.PlayerName` is always `"Gardener"` - nothing ever asks the child
  their name, though the IPO model lists "User Information" as a system input.
  25 students will share perhaps 5-10 tablets, and today they would all share
  one garden and one set of badges.
  - **(a) Accept one profile per device**, and structure the beta so each child
    gets their own tablet for their session. Free, but constrains the
    deployment and makes per-child progress data impossible to collect.
  - **(b) Name entry + multiple profiles.** A schema bump plus a profile-picker
    screen. `[M]` Makes per-child evaluation data real, which is what an
    ISO 25010 evaluation with named respondents actually needs.
  - Decide **before** the deployment plan in Ch. III is executed - the
    Implementation Plan's "Installation and Setup" week is where this bites.
- [ ] **Add a Settings panel.** `[S]` `[BETA]`
  Today the only setting in the game is the HUD mute button. Even a small panel
  (mute, and a "start a new garden" reset) makes the app teacher-operable and
  gives the mute decision above somewhere to live.
- [ ] **Write the orientation script and consent/assent materials.** `[S]` `[BETA]`
  Ch. III Implementation Plan budgets one day for "Orientation" of 25 children.
  Minors in a school setting need teacher and parent permissions arranged well
  ahead of that day.
- [ ] **Prepare the ISO/IEC 25010 evaluation instrument.** `[M]` `[BETA]` `[DEFENCE]`
  The manuscript names eight characteristics (functionality, usability,
  reliability, performance efficiency, maintainability, compatibility,
  portability, user acceptance). A Likert instrument mapped one section per
  characteristic, with a child-readable version and a separate teacher /
  IT-expert version. **Children cannot meaningfully rate "maintainability"** -
  that section belongs to the IT experts, and the split must be justified in
  Ch. III.
- [ ] **Dry-run the whole beta on one device with one child before the real session.** `[S]` `[BETA]`
  Cheapest possible way to find out that the tablet auto-rotated, the APK would
  not install, or nobody could read the quiz text.

---

## 6. Evidence for the ISO/IEC 25010 claims

Right now the *maintainability* claim is well supported: 70 EditMode tests over
a `LGH.Core` that the asmdef's `"noEngineReferences": true` genuinely prevents
from touching `UnityEngine` - verified, and the reference graph
`Tests -> Core <- Runtime <- Editor` is exactly as `docs/ARCHITECTURE.md`
describes. *Performance efficiency* has no evidence at all.

- [ ] **Capture a test-run artifact for the manuscript.** `[S]` `[DEFENCE]`
  Run the editor headless with `-runTests -testPlatform EditMode -testResults`
  and keep the XML/HTML plus a Test Runner screenshot in `docs/`. Concrete
  evidence beats "the system was tested".
- [ ] **Measure and record performance on the lowest device you can borrow.** `[M]` `[DEFENCE]`
  Cold-start time to the garden, sustained FPS during play, memory, APK size,
  and battery over a 20-minute session. Record the device model and Android
  version. Without numbers, "performance efficiency" is an assertion.
  `GameManager` asks for `Application.targetFrameRate = 60`; find out what the
  floor device actually delivers.
- [ ] **Record editor performance on the i3 / 4 GB machine.** `[S]` `[DEFENCE]`
  Ch. III states i3 / 4 GB as the development minimum, against Unity's own
  8 GB recommendation. Time a domain reload, a scene build, and an APK build,
  and put the numbers in Ch. III rather than waiting for a panelist to raise it.
- [ ] **Prune unused packages from `Packages/manifest.json`.** `[S]` `[DEFENCE]`
  A 2D game is still shipping `modules.terrain`, `terrainphysics`, `vehicles`,
  `cloth`, `ai`, `xr`, `video`, `physics` (3D), `tetgen`, `umbra`, and
  `2d.aseprite` / `2d.psdimporter` / `2d.spriteshape` that nothing uses.
  Measurable APK-size and build-time evidence for the same claim, and
  `docs/SETUP.md` (Packages) already promised this pass.
- [ ] **Trim the six default quality levels to two.** `[S]` `[DEFENCE]`
  `QualitySettings.asset` still carries Unity's stock Very Low -> Ultra, with
  `vSyncCount: 1` on Medium and above - meaningless on Android and at odds with
  the 60 fps target set in `GameManager.Awake`. Two levels named for what they
  are ("Tablet", "Low-end") is defensible; six stock ones are not.
- [ ] **Test what happens on a device with the clock set forward and backward.** `[S]` `[DEFENCE]`
  `GrowthSimulator` handles this correctly and it is unit-tested - but a
  *reliability* claim wants it observed on hardware once, since children
  changing the tablet clock is not a hypothetical.

---

## 7. Documentation rot

Small, but `docs/ARCHITECTURE.md` states "if the code and this document
disagree, the code is right and this document is a bug". Several are bugs now.

- [ ] **`docs/TECH_STACK.md` - Known doc inconsistency #5 is stale.** `[S]`
  It says Android Build Support is not installed. It is -
  `Editor/Data/PlaybackEngines/AndroidPlayer` exists. Delete the item.
- [ ] **`docs/TECH_STACK.md` - the "Assets" row is wrong.** `[S]`
  It says "Kenney.nl / OpenGameArt (CC0) sprites and SFX". Both packs are now
  original, code-generated work (`tools/art/`, `tools/audio/`), which is a
  *stronger* provenance answer for the panel. Fix the row to say so - this is
  free credit currently being given away.
- [ ] **`docs/TECH_STACK.md` - Build row says "min API 23".** `[S]`
  The project is set to 26. See section 1.
- [ ] **`docs/TECH_STACK.md` - DOTween is listed as "free, not yet added".** `[S]`
  It is still not added and `FeedbackLayer.cs` now hand-rolls its feedback
  animation. Either drop DOTween from the stack table or add it; do not leave a
  third-party dependency listed in a manuscript-facing document unused.
- [ ] **`Scripts/Editor/ArtPack.cs` - the class doc references `PlaceholderArt`.** `[S]`
  That system was deleted in `5f238c8`. The `see cref` tag and the paragraph
  about it are dead references.
- [ ] **`docs/ARCHITECTURE.md` section 8 and `docs/AUDIO.md` - close the mute item once section 5 is decided.** `[S]`
  Both currently present it as open.
- [ ] **Add a manuscript-revision register to `docs/`.** `[S]` `[DEFENCE]`
  One table: every **MANUSCRIPT** item above, the decision taken, and whether
  the manuscript text has been updated. The panel will ask why the document and
  the software differ; a maintained list is a much better answer than being
  surprised.

---

## Suggested order of attack

1. **Section 0 in full** - nothing is safe to commit until the art pack is back
   and the 190-file blob is split. Half a day.
2. **Section 1 through "first APK on two devices"** - until an APK exists, the
   Alpha Testing table is fiction.
3. **Section 2** - the growth-cycle re-tune is one table edit plus one menu
   item, and it is what makes the project's headline claim true.
4. **Section 3: Progress panel, then Main Menu** - the two cheapest ways to
   close real Functional Requirements gaps.
5. **Section 4 decisions, as a team, in one sitting.** They are cheap to decide
   and expensive to defer, because each "revise" answer has a manuscript
   deadline.
6. **Sections 5 and 6 in parallel** with the beta scheduling.
7. **Section 7** whenever someone is blocked on something else.
