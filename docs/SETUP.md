# Setup — Little Garden Helpers

The Unity project already exists in this repository, fully configured. You do not
create it — you clone it.

> ⚠️ **Pull before you open Unity for the first time.** Unity generates a `.meta`
> file with a random GUID for every asset the first time it sees one. Those metas
> are already committed here, so everyone shares the same GUIDs. If you open a
> project whose metas are missing, Unity invents new ones, and every scene and
> prefab reference breaks for whoever ends up with the odd set. Clone, then open.

## 1. Install Unity

1. Open Unity Hub (installed at `E:\Unity Hub`) and sign in.
2. **Installs → Install Editor →** you need **6000.6.0f1**, the version this
   project was built with. Opening it in a different minor version will trigger
   an upgrade prompt and rewrite `ProjectVersion.txt` for everyone.
3. Required modules — add them via **Installs → ⚙ on 6000.6.0f1 → Add modules**
   if they are missing:
   - **Android Build Support** ← the project's primary target
     - **OpenJDK**
     - **Android SDK & NDK Tools**
   - **Microsoft Visual Studio Community 2022** (skip if you prefer VS Code)

   The project includes a `.vsconfig` listing the Visual Studio workloads it
   expects. If you open the solution on a machine without them, Visual Studio
   offers to install the missing components — that prompt is expected, not an
   error. Ignore it if you use VS Code.

   Windows Build Support is optional — a Mono desktop build needs no extra
   module. Add **Windows Build Support (IL2CPP)** later if you want an optimised
   desktop build for the classroom computers.

The editor lives at `C:\Program Files\Unity\Hub\Editor\6000.6.0f1`.

## 2. Open the project

Double-click **`Open Little Garden Helpers.bat`** in the repository root. That
opens the right folder every time and is the recommended way in.

> ⚠️ **Never double-click a `.unity` file in Windows Explorer, and never point
> Unity Hub at a subfolder.**
>
> Unity treats whatever you hand it as the project root. Opening
> `Garden.unity` from Explorer makes it use **the scene's own folder** —
> `Assets\_Project\Scenes` — as the root, and pointing Hub at `Assets\Scenes`
> does the same thing. Unity does not warn you. It creates a brand-new empty
> project inside this one and opens that instead.
>
> That project has no scripts and no packages, so the game does not run, the
> **Little Garden Helpers** menu is missing, and the scene looks broken or
> absent. The editor log gives it away — look for a project path ending in a
> folder that is not `LittleGardenHelpers`:
>
> ```
> Opening project via file: .../Assets/_Project/Scenes/Garden.unity
>   E:/.../Assets/_Project/Scenes          ← wrong root
> ```
>
> **If it happens:** close Unity, then delete the `Assets`, `Library`, `Logs`,
> `Packages`, `ProjectSettings` and `UserSettings` folders (and `.vsconfig` /
> `.slnx`) that appeared next to the scene — keep the `.unity` files — and
> reopen with the .bat. Nothing is lost; that project is always empty.
>
> Once Unity is open on the right project, double-clicking scenes **inside the
> Project window** is completely safe. Only Explorer misleads it.

To do it through Unity Hub instead:

1. Clone the repository (or `git pull` if you already have it).
2. Unity Hub → **Add → Add project from disk**.
3. Select the folder **`src\LittleGardenHelpers`** itself — the one containing
   `Assets`, `Packages` and `ProjectSettings`. Do not open it and pick something
   inside; highlight the folder and confirm.
4. Open it from Hub's project list. The first import takes a few minutes.

The scene is at **`Assets/_Project/Scenes/Garden.unity`**. It is also first in
the build settings, so pressing Play from a fresh open loads it.

## 3. Confirm the tests run

**Window → General → Test Runner → EditMode → Run All.**

The `LGH.Tests.EditMode` suite should pass. If the assembly does not appear, the
Test Framework package is missing from `Packages/manifest.json`.

### Running them without the editor

Unity will run the same suite from the command line, which is how
`docs/test-results/editmode-results.xml` — the artefact the manuscript cites —
is produced. **Close the editor first:** a second Unity cannot open a project
that already has `Temp/UnityLockfile` in it.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" `
  -batchmode -nographics `
  -projectPath "src\LittleGardenHelpers" `
  -runTests -testPlatform EditMode `
  -testResults "docs\test-results\editmode-results.xml" `
  -logFile "$env:TEMP\lgh-tests.log"
```

No `-quit` on a test run — it kills the run before the results are written.
Exit code 0 means every test passed, 2 means some failed, 3 means the run
itself broke. **Do not trust the exit code for compile errors**: a `-quit` run
has returned 0 on a project that would not compile, so grep the log for
`error CS` as well.

The same mechanism runs a menu item headlessly, which is how the three
settings-and-build tools below are meant to be driven:

```powershell
-executeMethod LGH.EditorTools.AudioImportSettings.ApplyToAll
-executeMethod LGH.EditorTools.PlayerSettingsSetup.Apply
-executeMethod LGH.EditorTools.BuildAndroid.Apk     # add -buildTarget Android
```

> **Trap: an Android build dirties files you did not edit.** Switching the
> active build target rewrites `Assets/Settings/UniversalRP.asset` (URP's
> shader-prefilter flags) and populates `m_RuntimeSettings` in
> `UniversalRenderPipelineGlobalSettings.asset`. Both are derived state, both
> will flip again the next time somebody switches platform, and both belong in
> their own commit rather than smuggled into a feature one — otherwise two
> people who last built for different platforms will conflict on them
> endlessly. The build also leaves `src/LittleGardenHelpers/.utmp/` and
> `build/outputs/`; both are gitignored.
>
> The switch is **sticky** — it lives in `Library/`, so the editor stays in
> Android mode until somebody changes it. Leave it there. Switching back to
> Windows costs another full reimport, which is where nearly all of the first
> build's nine minutes went.

## 4. Wire up Git

```powershell
powershell -ExecutionPolicy Bypass -File tools\setup-git.ps1
```

This enables Git LFS and registers UnityYAMLMerge so scenes and prefabs can be
merged instead of conflicting. Run it **after** Unity is installed — the merge
tool ships inside the editor.

## Working agreement

- **Never** commit `Library/`, `Temp/`, or `Logs/`. The `.gitignore` handles it.
- Avoid two people editing the same **scene** at once. Scene merges work, but
  prevention is cheaper. Build UI as **prefabs** and keep scenes thin.
- Game rules go in `Assets/_Project/Scripts/Core/` **with a test**. Anything that
  touches `UnityEngine` goes in `Runtime/` — in `Managers/` if it owns and
  coordinates other things, `Systems/` if it is a service with no scene
  presence, `Views/` if it draws a screen or a plot, `Data/` if it is a
  ScriptableObject. One asmdef covers all four, and the namespace stays
  `LGH.Runtime` in every one of them.
- **Where does a new X go?** [ARCHITECTURE.md](ARCHITECTURE.md) has the table.
- New crops and quiz questions are **assets**, not code:
  **Assets → Create → Little Garden Helpers → Plant Definition**.

## How the project container was built

For the record, since this normally happens through Unity Hub's New Project
dialog and there was no visible step:

The container was created from the editor's own bundled template,
`com.unity.template.2d-cross-platform-2d-7.0.0`, shipped inside 6000.6.0f1 —
the same tarball Hub extracts for a **2D (Cross-Platform)** project, so the
package versions match the editor exactly rather than being guessed.

Changes made on top of the stock template:

- Removed `com.unity.learn.iet-framework` and `Assets/Welcome/` — a tutorial
  overlay that opens on first launch and is not wanted here.
- Removed `com.unity.visualscripting` — unused, and a real import cost.
- Set `companyName` to `PLMun CITCS`, `productName` to `Little Garden Helpers`,
  and the application identifier to `ph.edu.plmun.littlegardenhelpers`.
  **`productName` determines the save location** (`persistentDataPath`), so
  changing it later orphans every existing save file. It is set now for that
  reason.

### Packages

The project deliberately carries a small package set. Unity 6 template projects
arrive with extras this game never uses, and they have been removed:
`collab-proxy` (Unity Version Control — this project uses Git), `ide.rider`,
`analytics`, `purchasing`, `ai.navigation`, `multiplayer.center`,
`xr.legacyinputhelpers` and `microsoft.gdk` (Xbox tooling).

A second pass on 2026-09-17 removed 26 more entries — the built-in engine
modules and sprite importers a 2D game never touches. Nothing under `Assets/`
references any of them (checked by grepping every C# file for the module's API,
and every scene and prefab for its components), and the EditMode suite passed at
539/539 both before and after:

- **3D-only modules:** `terrain`, `terrainphysics`, `vehicles`, `cloth`,
  `tetgen`, `umbra`, `wind`, `ai`. The `NavMeshSettings` block in every `.unity`
  file is scene-format boilerplate Unity writes whether or not the AI module is
  installed — it is not a reference to it.
- **Features with no consumer:** `xr`, `video`, `adaptiveperformance`,
  `unityanalytics`, `vectorgraphics`, and all five `unitywebrequest*` modules.
  The game is offline by design, so nothing here can ever be used.
- **Unused importers and tooling:** `2d.aseprite` and `2d.psdimporter` (all art
  is generated PNG from `tools/art/`; there is not one `.psd`, `.psb` or
  `.aseprite` file in the project), `2d.spriteshape`, `2d.tilemap.extras`, and
  `timeline` with its `director` and `timelinefoundation` modules.

**One module came back, and that is the expected answer.** Removing
`com.unity.modules.physics` (3D physics) from `manifest.json` does not uninstall
it: `com.unity.ugui` requires it (`packages-lock.json:195`) and so does
`com.unity.modules.uielements` (`packages-lock.json:311`). The resolver
reinstates it as an implicit dependency at `depth: 1`. That is still an
improvement — it is no longer something this team declares and has to defend,
just something uGUI drags in. Conversely `com.unity.modules.subsystems`
disappeared on its own once `adaptiveperformance` and `xr` were gone: it had no
other consumer.

**Kept because something demonstrably uses them:** `ugui`, `inputsystem`,
`render-pipelines.universal`, `test-framework`, `ide.visualstudio`,
`2d.sprite`, and the modules those pull in or the game calls directly —
`ui`, `uielements`, `imgui`, `physics2d`/`physicscore2d` (uGUI),
`jsonserialize` (`JsonUtility`, the save format — 9 files),
`audio` (4 files), `animation`, `androidjni` (the Android player needs it),
`imageconversion`, `accessibility`.

**Kept but not used by anything today**, because this pass deliberately stuck
to the modules named in the backlog item: `2d.animation` (no `SpriteSkin`,
`SpriteLibrary` or `SpriteResolver` anywhere), `2d.tooling`, `2d.tilemap` and
`modules.tilemap` (no `Tilemap` in any script, scene or prefab),
`modules.assetbundle`, `modules.screencapture` and `modules.particlesystem`
(zero references each). They are the obvious candidates for the next pass —
left in place here so that one change had one reason.

The manifest is down from 50 direct dependencies to 24.

**On editing the package list.** Unity reconciles `manifest.json` against its
own defaults for a new project only when there is **no `packages-lock.json`**.
That file is now committed, so a hand edit sticks — but remove the package from
**both** `manifest.json` and `packages-lock.json`, or the resolver reinstalls
it from the lock. Doing it through **Window → Package Manager → In Project** with
the editor open updates both for you and is the easier route.

## Repository layout

```
Open Little Garden Helpers.bat   double-click this to open the project
README.md
art/                             SVG sprite sources + asset-pack.json
audio/                           sound-pack.json, the generated clip index
docs/                            SETUP, ARCHITECTURE, TECH_STACK, ART, AUDIO
tools/art/                       the Node sprite generator
tools/audio/                     the Node sound generator
tools/setup-git.ps1              per-machine Git + LFS + merge tool
src/LittleGardenHelpers/         the Unity project
```

Inside the Unity project, everything this team writes lives under `_Project/`.
The folders beside it (`Settings/`, `TextMesh Pro/`) come from Unity and its
packages; leave them alone.

The four folders under `Runtime/` share the single `LGH.Runtime.asmdef` that
sits above them — an asmdef covers its own folder and everything beneath it, so
do not add a second one.

```
src/LittleGardenHelpers/Assets/_Project/
├── Scripts/
│   ├── Core/          LGH.Core      — engine-free game rules, fully tested
│   │   ├── IClock.cs
│   │   ├── IPlantCatalogue.cs       — look a crop up by id
│   │   ├── PlantDefinition.cs
│   │   ├── PlantState.cs
│   │   ├── GrowthSimulator.cs       — wall-clock growth + catch-up
│   │   ├── GardenActions.cs         — plant / water / weed / harvest
│   │   ├── GardenService.cs         — one tap, one action; rewards; stats
│   │   ├── Quiz.cs
│   │   ├── QuizSession.cs           — one run through a quiz
│   │   ├── Achievements.cs          — badge conditions and progress
│   │   ├── RewardCalculator.cs
│   │   └── SaveData.cs              — save schema + migration
│   ├── Runtime/       LGH.Runtime   — the Unity-facing shell
│   │   ├── Managers/                — objects that own and coordinate
│   │   │   ├── GameManager.cs       — entry point, catch-up, autosave, state
│   │   │   ├── PlotManager.cs       — owns the plots and the refresh timer
│   │   │   └── AudioManager.cs      — sounds by id, music shuffle, ambience, mute
│   │   ├── Systems/                 — services with no scene presence
│   │   │   ├── ResourceSystem.cs    — finds everything under Resources/
│   │   │   ├── FileSaveStore.cs     — atomic JSON saves + backup
│   │   │   └── SystemClock.cs
│   │   ├── Data/                    — ScriptableObject authoring types
│   │   │   ├── PlantDefinitionAsset.cs  — crop authoring
│   │   │   ├── QuizAsset.cs             — lesson + quiz authoring
│   │   │   ├── AchievementCatalogueAsset.cs
│   │   │   └── SoundLibrary.cs          — SoundId, SoundEntry, the library
│   │   └── Views/                   — one class per screen, or per plot
│   │       ├── GardenScreen.cs      — drives the garden
│   │       ├── GardenPlotView.cs    — one plot
│   │       ├── SeedPicker.cs        — choose what to plant
│   │       ├── QuizScreen.cs        — lesson, questions, score
│   │       ├── AchievementsScreen.cs — the badge cabinet
│   │       ├── AchievementToast.cs  — the unlock banner
│   │       └── MuteToggle.cs        — the HUD speaker button
│   └── Editor/        LGH.Editor    — tooling; never ships in a build
│       ├── SampleGardenBuilder.cs   — generates the whole scene
│       ├── QuizContent.cs           — seeds the starter quiz
│       ├── AchievementContent.cs    — seeds the starter badges
│       ├── SoundContent.cs          — seeds the sound library and its clips
│       ├── ResourceReport.cs        — logs what ResourceSystem can see
│       ├── ArtPack.cs               — finds pack sprites by name
│       ├── ArtImportSettings.cs     — sprite import defaults + slice borders
│       └── AudioImportSettings.cs   — audio import defaults + memory report
├── Tests/EditMode/    LGH.Tests.EditMode
├── Resources/         loaded at startup by ResourceSystem
│   └── Content/       crops, quiz, badges, sound library
├── Art/Pack/          the 2D sprite pack (Git LFS)
├── Prefabs/           GardenPlot
├── Scenes/            Garden.unity
└── Audio/             the generated sound pack (Git LFS) — see AUDIO.md
```

## Building the garden scene

The garden scene is **generated, not hand-assembled**. Run:

**Little Garden Helpers → Build Sample Garden Scene**

It creates the four crop assets, the starter quiz and badges, the `GardenPlot`
prefab, and
`Assets/_Project/Scenes/Garden.unity`, then opens it and adds it to the build
settings. Press Play and tap a plot.

The first run may report that **TextMeshPro's essential resources were missing**
and import them. That triggers a domain reload, so just run the menu item a
second time — the scene builds on that pass.

> **Run the two import-settings menu items first, then build:**
> **Little Garden Helpers → Apply Art Import Settings**, then
> **Little Garden Helpers → Apply Audio Import Settings**, then
> **Build Sample Garden Scene**. The audio one is what keeps the four music
> beds streaming instead of decompressed into ~9 MB of RAM — see
> [AUDIO.md](AUDIO.md). The art one matters on a clone made before September
> 2026.**
> The ground, path and fence are drawn with repeating sprites, and a repeating
> sprite needs a **Full Rect** mesh. Unity's default is Tight — it trims the
> quad to the drawn pixels — and a tiled Tight sprite renders as torn scraps
> rather than seamless grass. `ArtImportSettings` only fixes this on a
> sprite's *first* import, so art already in your project needs the menu item
> once. Build the scene before applying it and the garden looks broken.

Generating the scene rather than building it by hand means anyone can rebuild it
identically, and a broken scene is a re-run rather than an archaeology exercise.
Re-running overwrites the generated assets only.

### Choosing a seed

The row of seed packets above the garden picks what the next empty plot gets
planted with. All four crops the art pack ships — tomato, eggplant, okra and
pechay — are plantable, and each grows on its own timings.

The chosen packet is shown by size **and** a tick, never by colour alone, so a
colour-blind child can still tell which is selected. The choice is saved, so the
garden opens the way it was left.

Tapping an occupied plot always tends the plant that is there and ignores the
selected seed — a child cannot accidentally destroy a growing crop by having a
different packet chosen.

Cells are built at runtime from whatever crops the `ResourceSystem` finds, so
adding a fifth vegetable really is just an asset change: create the Plant
Definition and save it under `Assets/_Project/Resources/`. It appears in the
picker on the next Play. No scene edit, no code, and no list to drag it into —
the **Plant Catalogue** field on the `Game` object is an override for testing
and is normally left empty.

Packets are ordered by each crop's **Display Order** field, lowest first. Pechay
is 0 so a fresh profile opens on the 3-minute demo crop; give a new vegetable
the next number.

### How a plot behaves

One tap does the most useful thing available, so a child never has to pick a tool
first. The hint icon in the corner of each plot shows what the next tap will do,
and it breathes gently so it is noticed. What the plot itself looks like:

| Plot state | What is drawn |
|---|---|
| Empty | `soil_hole` — a bed with a planting hole in it |
| Thirsty | `soil_dry` fades in over the wet bed as the water meter falls |
| 1–2 weeds | one `weed` sprite, plus the count |
| 3+ weeds | the larger `weed_patch`, plus the count |

The count label stays in every case on purpose: children read the sprite,
teachers read the number.

| Plot state | Tap does | Reward |
|---|---|---|
| Empty | Plants a seed | — |
| Ripe | Harvests, clearing the plot | 20 points, 5 coins |
| Weedy | Pulls one weed | 3 points |
| Thirsty | Waters it | 2 points |
| Healthy and growing | Nothing — shows "still growing" | — |

Pechay is deliberately fast (40s / 60s / 80s stages, dry after 2 minutes, a weed
every 50 seconds) so a full grow-and-harvest loop is testable in one sitting.
The other three run in real hours — Okra 44 h of watered growth, Tomato 68 h,
Eggplant 92 h — which is what the "real-world growth cycle" claim rests on.
Every one of them is tuned so that a plant left alone runs dry **and** chokes on
weeds before it could ripen; [GROWTH.md](GROWTH.md) has the arithmetic.

**The numbers live in one place: the `Crops` table in
`Scripts/Editor/SampleGardenBuilder.cs`.** Editing a `Plant_*.asset` in the
Inspector is lost on the next **Little Garden Helpers → Rebuild Crop Assets**.
Change the table, re-run that menu item, and `LGH.Tests.Content` checks the
result still satisfies the rule.

### The learning panel

**Learn & Play** below the garden opens the lesson-and-quiz panel. It offers
three lessons to choose from — Garden Basics, Our Four Vegetables, and From Seed
to Harvest — and each one reads four short lesson pages, then asks eight
questions, then shows a score out of three stars. A lesson the child has already
finished carries a tick, and can be retaken. Answering wrong is not punished —
the explanation is shown either way, so a wrong answer still teaches.

The content lives in `Assets/_Project/Resources/Content/Quiz_*.asset` and is
edited in the Inspector. Adding questions needs no code:
**Assets → Create → Little Garden Helpers → Quiz**. Set **Display Order** so the
picker's rows have a stable order.

> **Three lessons is the ceiling, not a soft limit.** The picker reuses the
> panel's three answer buttons, so a fourth lesson would be authored, imported,
> loaded and unreachable. `QuizScreen` logs a loud error rather than hiding one
> silently. A fourth needs a `ScrollRect` on that panel first — see
> [LESSONS.md](LESSONS.md) §1 and [UI.md](UI.md) §6.8.
>
> Starter lessons are **generated**, not hand-authored: they come from
> `Scripts/Editor/QuizContent.cs`, and **Build Sample Garden Scene** overwrites
> the assets. An Inspector edit you want to keep goes in that file.

Two rules worth keeping when you edit it:

- **Give every question an explanation.** The screen shows it after answering,
  right or wrong. An empty one wastes the teaching moment.
- **Move the correct answer around.** If it always sits in the same position,
  children learn the position instead of the lesson and the quiz measures
  nothing.

**Retakes pay less.** The first completion pays full points and coins; every
retake after that pays one point per correct answer and no coins. Practice stays
worthwhile, but a short quiz does not become a coin farm that makes the garden —
which takes real time to grow — pointless. The manuscript does not settle this,
so change it in `RewardCalculator.ForQuizRepeat` if the panel prefers otherwise.

### Badges

**Badges** shows the badge cabinet. Ten badges ship, ordered so the first one
lands within a minute of starting — a child who sees nothing happen for ten
minutes has no reason to believe badges exist.

Locked badges are **shown, not hidden**, with what to do and how far along the
child is ("7 / 10"). A badge nobody can see is not a goal.

When one is earned, a banner drops in from the top. Unlocks are queued, because
harvesting the tenth crop can earn two at once and both deserve to be seen.

### Progress

**My Work**, beside Badges, shows what the child has *done* rather than what
they have won: the six lifetime counters (planted, watered, weeded, picked,
quizzes, perfect quizzes), a shelf of every crop with the ones grown at least
once shown ripe and the rest still as seeds, and the last three quiz attempts.

All of it was already in the save file. `SaveData.PlayerStats` has counted
since schema v2 and `QuizHistory` keeps every attempt; the panel reads them and
writes nothing, so it is safe to open at any time and there is no state to keep
in step. It is the per-child record the beta needs and the "Progress Tracking
Module" the manuscript commits to.

Badges are measured against **lifetime counts** in `SaveData.Stats`, not against
what is in the garden right now — harvesting empties a plot, and progress a child
earned must not vanish with the plant.

Content lives in `Assets/_Project/Resources/Content/Achievements.asset` and is edited in
the Inspector: **Assets → Create → Little Garden Helpers → Achievement
Catalogue**. Each badge names a condition, a threshold, and a badge style
(0 star, 1 badge, 2 heart, 3 coin).

Adding a badge to an existing save works: `GardenScreen` re-evaluates on load, so
a child who already qualifies is awarded it the next time they play rather than
being stuck locked forever.

### Replacing a sprite

All art comes from the 2D pack in `Assets/_Project/Art/Pack/`, generated from
SVG sources — see [ART.md](ART.md). To swap in something drawn in Canva instead,
drop the PNG into the same folder and point the asset at it.

A crop's **Stage Sprites** array needs **one more sprite than it has stages**:
index 0 is the freshly planted seed and the last index is the ripe plant.

