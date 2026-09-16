# Architecture — Little Garden Helpers

How the game is put together, and where a new piece of work belongs.

This document is the panel-facing answer to "what is the architecture?" and the
team-facing answer to "where do I put this?". If the code and this document
disagree, **the code is right and this document is a bug** — fix it here.

Everything described here is in the code today.

---

## 1. The three tiers, and where they actually live

Chapter III of the manuscript specifies a **three-tier architecture**. In this
project a tier is not a folder convention that we promise to respect — it is an
**assembly definition** (an `.asmdef` file: a Unity file that groups scripts into
a separately compiled DLL and declares exactly which other assemblies it may
reference). The compiler enforces the boundary, so the tiers cannot quietly rot.

| Tier (manuscript) | Assembly | Folder | What it holds |
|---|---|---|---|
| **Application Tier** | `LGH.Core` | `Assets/_Project/Scripts/Core/` | Growth simulation, quiz validation, reward calculation, achievement conditions, the save **schema**. Plain C#. |
| **Presentation Tier** | `LGH.Runtime` | `Assets/_Project/Scripts/Runtime/` | MonoBehaviours, ScriptableObjects, file I/O. Displays and persists; does not decide. |
| **Data Tier** | *split, deliberately* | see §1.1 | The save **shape** is in Core; the save **file** is written by Runtime. |
| — | `LGH.Editor` | `Assets/_Project/Scripts/Editor/` | Editor-only tooling. Never ships in a build. |
| — | `LGH.Tests.EditMode` | `Assets/_Project/Tests/EditMode/` | NUnit tests over `LGH.Core`. Engine-free, so it also compiles and runs outside Unity. |
| — | `LGH.Tests.Content` | `Assets/_Project/Tests/EditMode/Content/` | NUnit tests over the shipped **assets** in `Resources/Content/` — that the four crops really are tuned so neglect stalls them. Its own assembly because reading a ScriptableObject needs `LGH.Runtime`, and `LGH.Tests.EditMode` stays Core-only on purpose. |

References only ever point one way:

```
LGH.Tests.EditMode ──► LGH.Core ◄── LGH.Runtime ◄── LGH.Editor
                                         ▲
                       LGH.Tests.Content ─┘
```

`LGH.Core` references nothing. Its asmdef sets `"noEngineReferences": true`,
which means **a `using UnityEngine;` in Core is a compile error, not a style
complaint.** That single flag is what makes the rest of this document true.

Why it is worth the discipline: it lets the growth model — which runs on the
real-world clock and takes hours in the game — be tested in **milliseconds**,
because a test can hand it a fake clock. It is also the concrete evidence behind
the project's ISO/IEC 25010 *maintainability* claim: the rules are unit-tested,
and the tests do not need Unity to be open.

### 1.1 Where the Data Tier lives (a panel will ask)

The Data Tier is split across two assemblies **on purpose**:

- **The schema** — what a save file contains, its `schemaVersion`, and the
  migration from an older shape — is `Scripts/Core/SaveData.cs`. It is a rule,
  so it is testable and it lives in Core.
- **The file** — writing the JSON to `Application.persistentDataPath`, the
  atomic temp-file-then-replace, and the `.bak` backup — is
  `Scripts/Runtime/Systems/FileSaveStore.cs`. Touching the disk needs Unity, so
  it lives in Runtime.

The short answer for the defence: *"the Data Tier is JSON on the device;
its schema and migration are unit-tested in the Application Tier, and only the
file I/O sits in the Presentation Tier."*

---

## 2. The manager and system layer

Everything here is a MonoBehaviour in `LGH.Runtime`. They are the objects that
**own** things; views only draw.

| Object | Assembly / folder | Owns | Status |
|---|---|---|---|
| `GameManager` | `Runtime/Managers/` | The entry point and the state machine. Loads the profile, catches every plant up to the present wall-clock time, owns autosave, holds the plant and badge catalogues, raises `AchievementUnlocked`, and owns `CurrentState` + `GoTo` (§2.2). A singleton via `Instance`. | **Now** |
| `FileSaveStore` | `Runtime/Systems/` | Atomic JSON save + `.bak` backup. | **Now** |
| `SystemClock` | `Runtime/Systems/` | The real clock, behind `IClock` so tests can substitute a fake one. | **Now** |
| `AudioManager` | `Runtime/Managers/` | Three groups of `AudioSource` that never borrow from each other: one for music, one for ambience, and a pool of four for effects. `AudioManager.Play(SoundId.Water)` looks the id up in the `SoundLibrary` asset. Also owns the music shuffle and mute, which it restores from `PlayerPrefs` in `Awake` (§2.3). Every call no-ops silently when a clip is missing. | **Now** |
| `ResourceSystem` | `Runtime/Systems/` | Loads every ScriptableObject under `Assets/_Project/Resources/` into typed lookups — crops by id, quizzes by id, the badge catalogue, the sound library. **Not** an in-game currency system; points and coins are `LGH.Core`'s `RewardCalculator`. | **Now** |
| `PlotManager` | `Runtime/Managers/` | Owns the units: creates the plots, redraws them, runs the shared growth catch-up timer, and reports taps as an event. Lives on `GardenGrid`, so the plots are its children. | **Now** |

### 2.2 Game states

`GameManager` owns an explicit state, so there is always one answer to "what is
the child looking at?".

```
Boot ──► MainMenu ──► Garden ◄──► Quiz
            ▲            ▲
            │            ├──────► Badges
            │            ├──────► Progress
            │            │
            ├──────► Developers
            └──────► Settings ──(Start again)──► Garden
```

- **Boot** — from `Awake` until the garden has finished wiring itself up.
- **MainMenu** — the first thing the app shows. A panel over the already-built
  garden, not a scene: see [UI.md](UI.md) §6. It is entered from Boot, and
  **the only things that lead back to it are the Developers and Settings panels it opened** —
  Play is the only edge out to the garden, and there is **no route in from
  Garden**. That limit is deliberate and its cost is written down in UI.md; if
  the team ever wants it re-enterable from the garden, the two options are the
  Android hardware Back button or a HUD disc the HUD has no room for. The
  credits panel does not quietly become a hub.
- **Garden** — the normal state; the plots, the seed picker and the HUD.
- **Quiz** / **Badges** / **Progress** — panels laid *over* the garden in the
  same scene. The garden is never unloaded, so the profile and the growing
  plants survive. **Progress** is read-only: it draws `PlayerStats` and
  `QuizHistory` and writes nothing back, so it can be rebuilt from scratch on
  every open with no state to keep in step.
- **Developers** — the credits card, a panel like the other three, and the one
  panel opened from the **menu** rather than from the garden. **Both its exits
  call `GoTo(GameState.MainMenu)`, not `GoTo(GameState.Garden)`.** Every other
  panel's close goes to the garden, so pattern-matching gets this wrong, and
  the failure is invisible in code review and obvious to a child: they tap the
  credits from the menu and land in the garden having never pressed Play. See
  [UI.md](UI.md) §6.1.
- **Settings** — mute and "Start a new garden", opened from the menu. Its close
  disc and Back go to `MainMenu`, like Developers. It has the one extra edge in
  the diagram: confirming a new garden calls `GameManager.ResetGarden()` (which
  asks `GardenService.ResetGarden` and saves), then `GoTo(GameState.Garden)`,
  so the child lands on the empty plots. `GardenScreen` hears
  `GameManager.GardenReset` and redraws. The card is built from a list of rows
  and sizes itself from the count — two rows before profiles, four after. See
  [UI.md](UI.md) §6.9.

`GardenScreen.Start` ends in `GoTo(GameState.MainMenu)` — or
`GoTo(GameState.Garden)` if no `MainMenuScreen` is wired, the same null-check
the other three panels get, so a hand-built scene still plays.

`GameState` values are **appended, never reordered.** Nothing serializes one
today, but they appear in logs and in anything that reads them by number, and
renumbering silently rewrites that history.

`GameManager.GoTo(GameState.Quiz)` is the only way to move. It raises
`StateChanging(from, to)` **before** `CurrentState` changes and
`StateChanged(from, to)` **after**, so a listener can tear down on the first
and build on the second. Asking for the state the game is already in does
nothing and raises nothing, so a double tap is harmless.

**Screens never open or close each other.** A button calls `GoTo`;
`GardenScreen.OnStateChanged` is the single place that shows or hides a panel.
A panel's own close button also calls `GoTo(Garden)` rather than hiding
itself — otherwise `CurrentState` would claim the quiz was open after the child
had closed it, and every later decision built on that lie.

That is the whole state machine. It owns state and lifecycle, not rules: what a
tap *does* is still `GardenService` in `LGH.Core`.

### 2.3 The audio system is silent by default and correct anyway

`Assets/_Project/Audio/` now carries a generated sound pack — 20 clips in four
groups, synthesised from code in `tools/audio/` for the same provenance reason
the sprites are. See [AUDIO.md](AUDIO.md).

Nothing about the system depends on those clips being there. `AudioManager.Play`
still returns quietly when there is no manager, no library, no entry, or no
clip, and still logs **no** warning: a clone without `git lfs pull` gets a
silent game rather than a console full of noise on every tap.

Three pieces sit above `Play`:

- **A shuffle playlist.** Four music beds, picked at random, never repeating
  the track that just played. The next change is booked on
  `AudioSettings.dspTime` — the audio clock, which stops while Android has the
  app suspended — so nothing polls `isPlaying`. The per-frame cost is two
  comparisons, and `Update` disables itself if there is no audio at all.
- **An ambience source of its own.** The outdoor bed loops on it, with a bird
  or a breeze mixed over the top every 9–26 seconds. It is separate from the
  effects pool on purpose: a bird must never steal a voice from a tap.
- **Mute**, on the HUD speaker button (`MuteToggle`) and the Settings Sound
  row. It drives `AudioListener.volume`, so it silences everything at once.

Mute **is** saved, and deliberately not in `SaveData`: it goes to `PlayerPrefs`
under `lgh.audio.muted`, restored in `AudioManager.Awake` before the first
sound can play. Mute belongs to the tablet, not to the child — a profile switch
must not change it — so the Data Tier and its `schemaVersion` are untouched.
Volume is still session-only; nothing sets it. See [AUDIO.md](AUDIO.md).

### The "unit" in this game

Standard Unity architecture talks about a *unit manager* and a *unit hierarchy*.
This game has no soldiers or enemies, so:

> **A "unit" is one garden plot and the plant growing in it.**

- The unit's **view** is `GardenPlotView` (`Runtime/Views/`) — one plot's soil,
  plant sprite, water meter, weed icons and hint icon.
- The unit's **data** is `PlantDefinitionAsset` (`Runtime/Data/`) — a
  ScriptableObject per crop: id, display name, stage durations, sprites.
- The unit's **state** is `PlantState` in `LGH.Core` — what is planted, how wet,
  how weedy, `LastTickUnix`. It is saved; the view is not.
- The unit's **manager** is `PlotManager`.

The units live under one named parent, `GardenGrid`, which is also where
`PlotManager` sits:

```
GardenGrid            ← PlotManager, GridLayoutGroup
├── GardenPlot_0      ← GardenPlotView; index 0 in the save
├── GardenPlot_1
├── GardenPlot_2
└── GardenPlot_3
```

A plot's **index is its identity** — `GardenPlot_2` is plot 2 in the save file.
Reordering them in the Hierarchy would reassign which plant is drawn where, so
add plots at the end rather than inserting in the middle.

The scene builder creates the four plots at edit time, so the garden is visible
in the Scene view without pressing Play. `PlotManager` will spawn them from the
prefab instead if its `Plots` array is left empty, which is what makes a
different plot count possible without touching the builder.

---

## 3. Canonical scene hierarchy

The scene has three named, empty organiser roots. They hold no components and
cost nothing at runtime; they exist so the Hierarchy window reads as three
groups instead of one flat list.

```
Garden.unity
├── --- SYSTEMS ---
│   ├── EventSystem            input routing (Input System UI module)
│   ├── Game                   GameManager
│   ├── ResourceSystem         loads everything under Resources/
│   └── AudioManager           music source + 4 effect voices
├── --- WORLD ---
│   ├── Main Camera            orthographic, solid sky colour
│   └── WorldCanvas            the garden art, Overlay, sorting order -10
│       ├── Sky                bg_sky
│       ├── Hills              bg_hills
│       ├── Ground             tile_grass, tiled
│       ├── Path               tile_soil_path, tiled
│       ├── Fence              fence, tiled
│       ├── Tree / Bush / Sign set dressing on the horizon
│       └── WorldFx            nested canvas: Butterfly (ButterflyDrift)
└── --- UI ---
    └── Canvas                 GardenScreen, Screen Space - Overlay, 1080x1920
        ├── HUD                Title, Points, Coins
        ├── SeedPicker
        ├── GardenGrid         PlotManager — the unit parent
        │   ├── GardenPlot_0    one unit: soil, dry soil, hole, weeds, plant, frame
        │   ├── GardenPlot_1
        │   ├── GardenPlot_2
        │   └── GardenPlot_3
        ├── MessagePanel       cream card, shown with the text and hidden with it
        ├── LearnButton
        ├── BadgesButton       left half of the shared row
        ├── ProgressButton     right half of the shared row
        ├── PlotFx             nested canvas: pooled drops and rewards
        ├── QuizPanel
        ├── BadgesPanel
        ├── ProgressPanel
        ├── MainMenuPanel      the launch screen (UI.md §6)
        ├── DevelopersPanel    the credits card (UI.md §6.1)
        ├── SettingsPanel      mute and a new garden, with ConfirmPanel inside (UI.md §6.9)
        └── AchievementToast
```

There are **two** scenes, and `Loading.unity` is build index 0. It is the one
screen in the game that has to be a scene rather than a panel, because it is on
screen before the thing it is loading exists — see [UI.md](UI.md) §6.2. Its
scenery is the same `BuildWorld` call the garden makes, so the hand-off has no
visible cut.

```
Loading.unity                   build index 0
├── --- SYSTEMS ---
│   └── EventSystem            nothing here is tappable; the canvas wants one
├── --- WORLD ---
│   ├── Main Camera            orthographic, solid sky colour, AudioListener
│   └── WorldCanvas            BuildWorld again — identical to Garden's
└── --- UI ---
    └── Canvas                 LoadingScreen, Overlay, 1080x1920
        ├── TitlePlate         the wordmark
        ├── TipCard            Head, Glyph, Text
        ├── MeterFrame         MeterFill (Filled, horizontal, from the left)
        └── MeterLabel
```

**No `AudioManager`, so the loading scene is silent**, and that is correct: the
first sound in the game should be the child's own first tap. It loads Garden
with `LoadSceneMode.Single`, so there is never a frame with two
`AudioListener`s or two `EventSystem`s.

Two notes that are easy to trip over:

- **`Game` does not stay under SYSTEMS at runtime.** `GameManager.Awake`
  detaches it to the scene root before calling `DontDestroyOnLoad`, because that
  call silently does nothing for a non-root object. The parenting is an
  editor-time readability choice only.
- **Panels are built last** so they are the final siblings and therefore draw
  over the garden. Their backdrops also absorb taps, or a child could hit a plot
  through an open panel. If you reorder them, that is what you are changing.
  **`MainMenuPanel` goes after the other three, `DevelopersPanel` and
  `SettingsPanel` after the menu, and the toast after all six:**
  `GardenScreen.Start` calls `CheckAchievements()` before it leaves Boot, so a
  badge can be announced while the menu is on screen, and the toast has to
  outrank it. The credits and settings panels are opened from the menu, so
  they have to outrank the menu.

---

## 4. The scene is generated, not hand-assembled

> **Run `Little Garden Helpers → Build Sample Garden Scene`.
> Do not hand-edit `Garden.unity` or `Loading.unity` in the editor — the next
> rebuild deletes your work without asking.**

`Scripts/Editor/SampleGardenBuilder.cs` builds the crop assets, the starter
quiz, badges, sounds and tips, the `GardenPlot` prefab, **both scenes**, the
build-settings order, and every reference between them. To change a scene,
**change that file, re-run the menu item, then check the result in Play mode.**

The same applies to starter content: a new starter question is an edit to
`Scripts/Editor/QuizContent.cs`, and a twenty-first tip is an edit to
`Scripts/Editor/TipContent.cs` — not a hand-made asset committed by one person.

**The build-settings order is stated, not accumulated.** `SetBuildSettings`
writes `Loading` at index 0 and `Garden` at index 1 outright. The function it
replaced inserted each scene at index 0 as it was built, which made the *last*
scene built the one the APK opened on — and an APK that opens on the garden
looks exactly like a loading screen that did not work.

Why generate it: anyone can rebuild the scene identically, three people are not
merging a 180 KB YAML file, and a broken scene is a re-run rather than an
archaeology exercise.

---

## 5. Folder structure

Everything this team writes lives under `Assets/_Project/`. The folders beside
it (`Settings/`, `TextMesh Pro/`) come from Unity and its packages — leave them
alone.

```
Assets/_Project/
├── Scripts/
│   ├── Core/          LGH.Core    — engine-free rules. Every file here has a test.
│   ├── Runtime/       LGH.Runtime — one asmdef, covering all four subfolders
│   │   ├── Managers/  objects that own and coordinate     (GameManager, PlotManager,
│   │   │              AudioManager)
│   │   ├── Systems/   services with no scene presence     (ResourceSystem, FileSaveStore,
│   │   │              SystemClock)
│   │   ├── Views/     one class per screen or per unit    (GardenScreen, GardenPlotView,
│   │   │              SeedPicker, QuizScreen, AchievementsScreen,
│   │              ProgressScreen, MainMenuScreen, AchievementToast,
│   │              MuteToggle)
│   │   └── Data/      ScriptableObject authoring types    (PlantDefinitionAsset, QuizAsset,
│   │                  AchievementCatalogueAsset, SoundLibrary)
│   └── Editor/        LGH.Editor  — tooling; never ships in a build
├── Tests/EditMode/    LGH.Tests.EditMode
│   └── Content/       LGH.Tests.Content — holds the shipped crop assets to GROWTH.md's rule
├── Resources/         everything ResourceSystem loads at boot
│   └── Content/       crops, quiz, badges, sound library
├── Art/Pack/          the 2D sprite pack (Git LFS)
├── Audio/             the generated sound pack (Git LFS)
├── Prefabs/           GardenPlot
└── Scenes/            Garden.unity  (generated — see §4)
```

[SETUP.md](SETUP.md#repository-layout) carries the same tree file by file.
This one groups by responsibility; if they ever disagree, SETUP.md is the
inventory and this is the intent.

**The four Runtime subfolders share one asmdef.** An asmdef applies to its own
folder *and every subfolder beneath it*, so `Scripts/Runtime/LGH.Runtime.asmdef`
already covers `Managers/`, `Systems/`, `Views/` and `Data/`. Do not add another
one — a second asmdef would create a real compile boundary between folders that
are meant to see each other.

**Namespaces do not follow folders.** Everything under `Scripts/Runtime/` is
`namespace LGH.Runtime`, whichever subfolder it sits in. The folders are for
humans; splitting the namespace would mean editing every `using` in the project
for no benefit.

---

## 6. Where do I put a new X?

| I want to add… | Put it in | And also |
|---|---|---|
| **A rule** (growth, scoring, a badge condition, save shape) | `Scripts/Core/` | **Write the EditMode test first.** A rule without a test is not done. Never `using UnityEngine` here. |
| **A screen** (a new panel or menu) | `Scripts/Runtime/Views/` | Build it in `SampleGardenBuilder.cs`, not by hand in the scene. |
| **A crop** | **Assets → Create → Little Garden Helpers → Plant Definition**, saved under `Resources/Content/` | Nothing else. No code, no scene edit, no list to drag it into — see §6.1. |
| **A quiz question** | one of the three `Content/Quiz_*.asset`, in the Inspector | Give it an explanation, and move the correct answer around between questions. Starter content is generated from `Scripts/Editor/QuizContent.cs`, so a rebuild overwrites an Inspector edit. |
| **A whole lesson** | `Scripts/Editor/QuizContent.cs`, then rebuild | **Three is the ceiling** — the picker is the panel's three answer rows. A fourth needs a `ScrollRect` first, see [LESSONS.md](LESSONS.md) §1. |
| **A badge** | `Content/Achievements.asset`, in the Inspector | If the condition is new, that condition is a *rule* — see row 1. |
| **A sound** | a clip module in `tools/audio/clips/`, then **Apply Audio Import Settings** → **Create Sound Library** | Play it with `AudioManager.Play(SoundId.X)`, never a raw `AudioSource` on a view. A *new* sound also needs a constant in `SoundId` and a line in `SoundContent.ClipPaths` — see [AUDIO.md](AUDIO.md). Dropping your own recording beside the id in `Sounds.asset` also works, and is never overwritten. |
| **A number that matters to gameplay** | `Scripts/Core/` or a ScriptableObject | Never as a literal in a MonoBehaviour. A designer must be able to change it without a programmer. |
| **An editor tool** | `Scripts/Editor/` | It cannot ship, so it can be as blunt as it needs to be. |
| **A thing that owns other things** | `Scripts/Runtime/Managers/` | If it has no scene presence and just answers questions, it is a `Systems/` service instead. |

---

### 6.1 Adding a crop

1. Draw or generate the four stage sprites into `Art/Pack/Plants/`.
2. **Assets → Create → Little Garden Helpers → Plant Definition**, saved
   anywhere under `Assets/_Project/Resources/` (`Resources/Content/` is where
   the others live).
3. Fill in the id, display name, stage durations and the four sprites.

That is all. No code, no scene edit, no list to drag it into: `ResourceSystem`
finds every `PlantDefinitionAsset` under `Resources/` at startup, and the seed
picker and plot grid are built from what it found.

**The asset must be under `Resources/`.** A Plant Definition saved anywhere
else is invisible to the game — that is the one rule this convenience costs you.

**Crops are ordered by the `Display Order` field on the asset**, lowest first,
with display name breaking ties. `Resources.LoadAll` promises no ordering of
its own, and packets that swap places between two machines look like a bug
during a demo, so the order is pinned in content rather than left to chance.

Pechay is `0`, so a fresh profile opens on it — it is the deliberately fast demo
crop (40s / 60s / 80s stages), which is what makes a full plant-water-weed-
harvest loop demonstrable inside one session. Okra, Tomato and Eggplant follow
at `1`, `2`, `3` and run in hours, not minutes — see
[GROWTH.md](GROWTH.md) §3.1. Give a new crop the next number, or leave it at `0`
and it sorts among the others by name.

`GameManager` still has a **Plant Catalogue** field. It is an override for
testing with a deliberately shorter crop list; **leave it empty** and every crop
is used. `SampleGardenBuilder` no longer fills it, so the default path is the
one everyone actually gets.

---

## 7. Rules that are not negotiable

1. **`LGH.Core` never references `UnityEngine`.** The asmdef enforces it.
2. **Every rule in Core lands with an EditMode test.** When fixing a bug, write
   the failing test first.
3. **`LGH.Runtime` is thin.** Views display and persist; they do not decide.
4. **`LGH.Editor` never ships.** Its asmdef is `"includePlatforms": ["Editor"]`.
5. **The scene is generated.** Change `SampleGardenBuilder.cs`, re-run the menu
   item. See §4.
6. **A save-schema change bumps `schemaVersion` and ships a migration**, with a
   test that loads the *old* shape. `productName` is never changed — it decides
   where saves live, so changing it orphans every existing save.
7. **Growth runs on the wall clock**, integrated from the stored `LastTickUnix`,
   and accrues only while the plant is watered and weeds are below the stall
   threshold. Never a frame-time or naive elapsed-time model. See
   [TECH_STACK.md](TECH_STACK.md#growth-model-decided-not-deferred).

---

## 8. Known follow-ups

- ~~**Mute and volume are not saved.**~~ **Closed 2026-09-17.** Mute is now
  remembered in `PlayerPrefs` (`lgh.audio.muted`, default off), restored in
  `AudioManager.Awake`. It is stored on the device rather than in `SaveData` on
  purpose — mute belongs to the tablet, not to the child, so a profile switch
  must not carry it — which is why the save schema is still untouched and there
  was no migration to write. **Volume** remains unsaved and stays on this list,
  for the honest reason that nothing sets it: there is no volume slider. See
  [AUDIO.md](AUDIO.md) for the decision in full.
- **Everything in `Resources/` loads at startup, always.** Unity offers no way
  to exclude part of a `Resources` folder from a build. With eight small assets
  that costs nothing measurable, and it buys the "create the asset, done"
  workflow above. If the content ever grows to hundreds of assets or includes
  large audio, that is the point to revisit it — and the answer would be
  Addressables, which the manuscript currently excludes.

---

See also: [SETUP.md](SETUP.md) for installing and opening the project,
[TECH_STACK.md](TECH_STACK.md) for why the stack is what it is, and
[ART.md](ART.md) for the sprite pipeline and [AUDIO.md](AUDIO.md) for the sound
pack.
