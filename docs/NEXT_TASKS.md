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

> **Status as of `892cfff`:** all six are done. The pack is back at
> `Assets/_Project/Art/Pack/` and committed, the 190-file blob was split into
> four commits, the WAVs went through LFS, and the normalize fix landed -
> `AudioImportSettings.cs:254` clears `m_Normalize`, and all 20 `.wav.meta`
> files now carry `normalize: 0`.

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

  *Confirmed on `5e64774`: the tree is clean with no `D` lines; `Garden.unity`
  references 27 pack sprite GUIDs, so the rebuilt scene does have its sprites;
  and the import settings did take -* `tile_grass`*,* `tile_soil_path` *and*
  `fence` *carry* `wrapU: 0` *(Repeat) with* `spriteMeshType: 0` *(FullRect)
  while every other sprite is Clamp + Tight,* `panel_wood` *carries its 80 px
  9-slice border, and PPU is 100 throughout.*
- [x] **Confirm `git lfs status` shows the 20 WAVs staged through LFS, not as raw binaries.** `[S]`
  `*.wav` is already under the LFS filter in `.gitattributes`; verify before
  committing rather than after, because un-LFS'd binaries are painful to undo.
- [x] **Fix `ClearNormalize` in `AudioImportSettings.cs` - it silently does nothing.** `[S]` `[ALPHA]`
  **Fixed and verified on all 20 files.** The real cause was neither of the two
  readings on the table. The serialized field is **`m_Normalize`**, not
  `normalize`: the `.meta` writes it as `normalize` because Unity strips the
  `m_` and lower-cases the first letter when it serialises an importer to YAML,
  so the name you read in the file is not the name `FindProperty` wants.
  `FindProperty("normalize")` returned `null`, `ClearNormalize` hit its
  `if (normalize == null) return;` guard, and nothing was ever written -
  through two rewrites, because `FindProperty` does not throw on a name that
  does not exist.
  The three-pass structure was built on the wrong diagnosis (nothing was
  overwriting anything) and is gone; one pass of
  `Apply` + `ClearNormalize` + `SaveAndReimport` inside a single
  `StartAssetEditing` batch does it, tested from a clean `normalize: 1` state.
  `Verify` also read the flag back off the **in-memory importer** - the same
  object the write had just touched - so it would have reported success on a
  write that never reached disk, and scored a null property as "not
  normalised". It now reads the `.meta` text.
  *Evidence:* `git diff` on `Assets/_Project/Audio` is exactly 20 files,
  one line each, `normalize: 1` -> `normalize: 0`. No regression:
  `loadType: 2` on the four music beds plus `amb_garden_loop`, `loadType: 0` +
  `compressionFormat: 2` on the fifteen one-shots, `forceToMono: 1` throughout.
  *Why it mattered:* Normalize peak-normalises each clip on import, which
  flattens every level relationship the pack sets deliberately - the ambience
  bed is 11 dB under the music **because it is meant to sit under it**. This
  was live in every build since `01c1625`.
- [x] **Commit the pending work as four reviewable commits, not one.** `[M]`
  *Done - all four landed:* `01c1625` *(audio pack),* `bbdfaa2` *(scene feel and
  audio wiring),* `8c58058` *(art import fixes),* `9f4d1cb` *(docs). They landed
  **ahead of** the normalize verification they were meant to wait for, so*
  `01c1625` *committed the 20 WAVs with* `normalize: 1` *in every* `.meta`*.
  That is now a follow-up commit rather than a precondition.*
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

~~**No APK has ever been produced.**~~ **One has.**
`Builds/Little-Garden-Helpers-1.0.apk`, 29.5 MB, Mono2x / ARMv7, min SDK 26,
target SDK 36, debug-signed, with the app icon and splash mark in it. Every
settings item in this group is closed, and it has been installed and driven on
two real tablets. What is left is the two DECISIONs below, which are a team's
to take rather than a build's to default into.

Every row of the manuscript's Alpha Testing table is still written past-tense
as "Passed", and none of them can be honestly recorded until that APK has been
driven on a tablet.

- [x] **Lock screen orientation to Portrait.** `[S]` `[ALPHA]`
  *Done in* `ed46880`*:* `ProjectSettings/ProjectSettings.asset` *now reads*
  `defaultScreenOrientation: 0` *(Portrait). The four* `allowedAutorotateTo*`
  *flags are still* `1` *and can stay - Unity reads them only when the default
  orientation is AutoRotation, so nothing greps as half-done.*
  The UI canvas built by `SampleGardenBuilder` is **1080x1920 portrait**, so on
  a tablet held sideways the garden was unusable.
- [x] **Add an app icon.** `[S]` `[ALPHA]`
  Done. Three new generated sprites - `app_mark` (the rounded plate),
  `app_icon_bg` and `app_icon_fg` - and a new menu item
  **Little Garden Helpers -> Apply Player Settings**
  (`Scripts/Editor/PlayerSettingsSetup.cs`) that wires them in.
  `m_BuildTargetPlatformIcons` now has an **Android** entry with all six
  adaptive slots (432/324/216/162/108/81) carrying background + foreground, and
  `m_BuildTargetIcons` has the Standalone entry filled at all eight sizes.
  *One thing the backlog assumed wrongly:* Android does **not** offer Legacy or
  Round icon kinds here. `AndroidMinSdkVersion` is 26, and at 26+ adaptive is
  the only kind Unity 6 exposes - which is why one sprite could not close this
  item and three were needed. See "The app mark" in `docs/ART.md`.
  *Layer order verified in the built APK,* not just asserted: the generated
  `mipmap-anydpi-v26/ic_launcher.xml` binds `ic_launcher_background` and
  `ic_launcher_foreground`, and the two PNGs Unity wrote next to it are flat
  sky and the sprout respectively. `aapt2 dump badging` reports
  `application-icon-*: 'res/Qu.xml'` at all seven densities, so the adaptive
  icon really is in the APK.
- [x] **Set the splash screen (or disable it if the licence allows).** `[S]` `[ALPHA]`
  Done by the same menu item: `m_SplashScreenLogos` now carries `app_mark` for
  2 s — and, since the studio mark landed, `studio_mark` for 2 s ahead of it,
  publisher then title, 4 s in total. `m_ShowUnitySplashLogo` was **turned off
  in `4beec88`** - `ProjectSettings.asset:21` reads `0`. Whether this seat's
  tier actually permits that is still unverified; it is a licence question, not
  a code one. Confirm the tier in Unity Hub, or flip it back in the Player
  Settings window until somebody has.
  > **Drift found 2026-09-12 (Tala): the asset and the menu item now disagree.**
  > `ea31306` hand-edited `ProjectSettings.asset` to a **single** splash logo -
  > `:42-44` carries only `studio_mark` (guid `6b853900...`) at 2 s, `app_mark`
  > was removed, background went grey and blur off - but
  > `PlayerSettingsSetup.ApplySplash` (`PlayerSettingsSetup.cs:165`) still
  > writes **two** logos, publisher then title. The next run of
  > **Apply Player Settings** silently reverts the hand-edit. DECISION for
  > Jerry: which configuration is final? If one-logo, `ApplySplash` needs the
  > one-line fix; if two, re-run the menu item. Either way, no APK in `Builds/`
  > contains any studio splash (see the APK note below).

> **The icon, the splash and the missing wordmark are one problem, not three.**
> `docs/UI.md` §6 puts the game's name on the Main Menu in type - which the
> other two cannot use, because an icon at 48 dp cannot carry lettering. The
> cheapest honest answer is **one new sprite: a mark with no letters in it**
> (the pack's sprout over a rounded square), generated in
> `tools/art/sprites/ui.mjs` like everything else, exported at 512 for the icon
> and reused at 120 beside the wordmark on the menu. `[S]`, and it closes all
> three items at once. It is deliberately **not** a drawn wordmark: `resvg`
> renders shapes reproducibly and text only with whatever font the building
> machine happens to have, which would break the pack's "byte-identical on any
> machine" guarantee.
- [ ] **Put `app_mark` beside the wordmark on the Main Menu.** `[S]`
  The third use the blockquote above asks for. The sprite exists and is
  imported; what is missing is a `MakeImage` call in
  `SampleGardenBuilder.BuildMainMenuPanel` at 120x120 next to the title, and a
  rerun of **Build Sample Garden Scene**. Left undone deliberately: that
  rewrites `Garden.unity` wholesale, and the Main Menu layout is currently
  somebody else's uncommitted work.
  > **Contested by the shipped design, 2026-09-12 (Tala).** The menu that
  > landed in `4beec88` puts the name on a `panel_wood` signboard and the
  > builder now states outright *"The game has no logo and this is the only
  > screen with room for its name"* (`SampleGardenBuilder.cs:1716`); the
  > loading screen makes the matching argument at `:876` ("the Android splash
  > showed it two seconds ago"). Recommend **closing this item as overtaken**
  > once Nico confirms in one line; do not build it just because it is listed.
- [x] **Produce the first APK and install it on two real Android devices.** `[M]` `[ALPHA]`
  **The APK exists.** `Builds/Little-Garden-Helpers-1.0.apk`, **29.5 MB on
  disk** (112.7 MB uncompressed), Mono2x / ARMv7, min SDK 26, target SDK 36,
  debug-signed. Built by **Little Garden Helpers -> Build Android APK**
  (`Scripts/Editor/BuildAndroid.cs`), which is also the `-executeMethod` target
  so anyone on the team can produce one - see `docs/SETUP.md` §3.
  Timings on this machine: the **first** build took about nine minutes wall
  clock, nearly all of it the one-time switch of the active build target to
  Android reimporting every asset in the project; the **second** took 36 s.
  Quote the second figure for iteration and the first for "what it costs a
  teammate who has never built for Android".
  *The path-with-a-space warning did not bite.* This repo now sits at
  `C:\Users\My PC\source\repos\Game development\little_garden_helpers` - **two**
  spaces - and Gradle 9.1 with the bundled OpenJDK built it without complaint.
  `docs/TECH_STACK.md` inconsistency #3 is closed; nobody needs to move the
  repo.
  **Installed and driven on two real tablets** (Jerry, 2026-09-12), which was
  the part only a person could do. All four checks pass: the launcher icon
  shows the sprout and not a flat sky square, the splash shows the mark, the
  screen stays portrait, and the garden is legible at the device's real dp.
  This also retires the last unverified claim in the icon and splash items
  above - they are now confirmed on hardware, not just asserted from the asset.
  *Still to record for the defence:* the two device models and their Android
  versions, and the frame-rate, cold-start and memory figures section 6 asks
  for. The install is done; the measurement is a separate item.
  *Staleness note (Tala, 2026-09-12):* the APK on disk was built
  **2026-09-11 04:56**, after `4beec88` (so it contains the loading scene,
  credits and helper) but **before `892cfff` and `ea31306`** - no built APK
  contains the studio splash or the final splash/player settings. Rebuild
  before the next demo or any splash claim.
- [x] **DECISION: scripting backend and target architecture for the beta build.** `[M]` `[BETA]`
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
  > **DECIDED 2026-09-12 (Jerry) - the recommended split: (a) now, (b) for the
  > beta build.** Alpha iteration stays on **Mono + ARMv7**, which is what the
  > first APK was built on, unchanged: nothing in Player Settings was touched
  > except icons, splash and target SDK. The build handed to the 30 beta
  > participants is **IL2CPP + ARM64**, produced as a separate, timed build so
  > the 10-20 minute figure above is measured rather than quoted. Switching is
  > one line in `PlayerSettingsSetup` plus an NDK download.
  > **Two things this decision obliges:** do the IL2CPP build *before* the
  > devices are borrowed, not on the morning; and re-run the two-tablet install
  > check against it, because it is a different binary from the Mono one that
  > passed on hardware.
- [x] **Set up a release keystore, or accept debug-signed APKs and write that down.** `[S]` `[BETA]`
  `androidUseCustomKeystore: 0`, `AndroidKeystoreName:` empty. Fine for a
  side-loaded capstone; record the choice so the panel is not surprised.
  > **DECIDED 2026-09-12 (Jerry): accept debug-signed for the capstone, and
  > record it.** `androidUseCustomKeystore` stays `0`; no release keystore will
  > be generated. This is deliberate rather than defaulted-into, which is what
  > the item existed to ensure. The two consequences, written down so the panel
  > is not surprised: a debug-signed APK **cannot be updated in place** by a
  > release-signed one - testers must uninstall first - and it **can never go on
  > Google Play**. Both are acceptable for a side-loaded capstone handed out in
  > person, which is the only distribution this project plans.
- [x] **Set `AndroidTargetSdkVersion` explicitly.** `[S]` `[BETA]`
  Pinned to **36** (Android 16) by `PlayerSettingsSetup.Apply`. 36 rather than
  the highest number in the SDK folder: `platforms/` holds `android-34`,
  `android-36` and `android-37.0`, and 37 is a preview with no entry in Unity's
  `AndroidSdkVersions` enum. Pinning to a level whose platform is **not**
  installed fails the Gradle build rather than downloading it, so this number
  and that folder have to stay in step.
- [x] **Reconcile min SDK: code says 26, `docs/TECH_STACK.md` says 23.** `[S]`
  Doc fixed - the Build row now reads min API 26, target API 36. **But this is
  a manuscript question, not a typo:** the approved manuscript says API 23, and
  26 drops Android 6.0 and 7.x, which is exactly the vintage of a donated
  school tablet. Recorded as inconsistency #6 in `docs/TECH_STACK.md`. Either
  revise the manuscript to 26, or lower `AndroidMinSdkVersion` deliberately and
  re-test - note that going below 26 also brings back the legacy square icon,
  which the pack does not currently generate.

---

## 2. Make growth actually time-based - the manuscript's central claim

**The most serious gameplay gap found.** The growth *engine* is excellent:
wall-clock integration from `LastTickUnix`, piecewise over the whole absence,
backwards clocks re-anchor without rewinding, and 15 EditMode tests - including
the unwatered/watered pair added for the L338 item below, which proves the
engine enforces exactly the rule the manuscript claims. The *content values*
make all of it invisible.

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

> **A full pacing spec now exists: `docs/GROWTH.md` (landed in `1e00493`).**
> It takes option (c) below as given and supplies per-crop numbers (§3.1),
> the invariant they satisfy (G > max(D, S), §1), the test plan (§5), and one
> prerequisite - a shared `WaterTopUpThreshold` constant in `LGH.Core` (§6).
> The decision below is now a ratification, not a design job.
>
> **Drift introduced by `5e64774`, still unresolved.** That commit reordered the
> `Crops` table so Tomato is first, and the comment above it at
> `Scripts/Editor/SampleGardenBuilder.cs:61` now reads *"Tomato is first because
> it is the fast crop"*. Tomato is **not** the fast crop - it runs 180 s against
> Pechay's 135 s - and option (c) below names Pechay as the crop to keep fast.
> Whichever option is taken, fix the comment and the `displayOrder` alongside
> the numbers: a fresh profile currently opens on the second-fastest crop, for a
> stated reason that is false.

- [ ] **DECISION: what a real growth cycle is for a two-week beta.** `[S]` `[BETA]` **MANUSCRIPT**
  *Verified still open 2026-09-12: the table still reads 30/60/90 etc. at
  `SampleGardenBuilder.cs:66-69` and `docs/GROWTH.md` §3.1 has the replacement
  numbers waiting. Ratify (c) and confirm GROWTH.md §13.1's visit model
  (one session per weekday) before Kai types anything.*
  Edit the `Crops` table at `Scripts/Editor/SampleGardenBuilder.cs:64-70`, then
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
- [ ] **Re-tune `secondsToDryOut` and `weedSpawnIntervalSeconds` relative to the new cycle.** `[S]` `[BETA]`
  Both live in `SampleGardenBuilder.CreateCrop` - now at `:299-301`, still the
  uniform `300 / 120 / 3`; `docs/GROWTH.md` §3.1 gives per-crop values, so the
  `Crops` tuple needs D and S columns rather than shared constants. The
  acceptance criterion is not "a weed appears" - one already does. It is that,
  on a plant left alone, **`WaterLevel01` must reach zero at least once and
  `WeedCount` must reach `maxWeedsBeforeStall` at least once before maturity**,
  so an unattended crop visibly fails to ripen on time. Until that holds,
  watering and weeding are decoration and the Alpha table's "Watering" and
  "Weed Removal" rows test nothing.
- [x] **Add a Core test that a crop cannot mature without being re-watered.** `[S]` `[DEFENCE]`
  Done as a **pair**, which is stronger evidence than the negative alone: same
  crop, same elapsed wall-clock time, the only difference is the watering.
  `GrowthSimulatorTests.cs:213` `Advance_LeftUnwateredForAWholeCycle_NeverMatures`
  runs twice the full cycle unwatered and asserts not-harvestable, and
  `:250` `Advance_WateredThroughTheSameElapsedTime_Matures` ripens it. The
  negative runs both as one long tick *and* as 60 s ticks, so it also pins
  growth to the wall clock rather than to frames. Both read cycle length and
  dry-out length **off the plant definition**, so the L315 re-tune cannot
  invalidate them. EditMode **95/95** (was 92 tests), regenerated into
  `docs/test-results/editmode-results.xml`.
  > **Read this before quoting the test at the panel.** The test defends the
  > *simulator rule*. It does **not** yet describe the shipped game: with
  > cycles at 135-240 s against `secondsToDryOut: 300` and a weed stall at
  > 3 x 120 = 360 s, **every one of the four crops ripens untended on a single
  > watering**. A panelist who plants a tomato and walks away comes back to a
  > ripe tomato. The re-tune below is what makes the claim true of the product;
  > until then the honest sentence is "the engine enforces it", not "the game
  > demonstrates it". The guard at `GrowthSimulatorTests.cs:218` fails loudly if
  > a re-tune gets this wrong - but it guards the test's own crop, not the
  > shipped `.asset` values, which `LGH.Core` cannot see. Covering those needs a
  > PlayMode or Editor test and is a separate item.
- [x] **Add a debug time-skip so long cycles stay demonstrable.** `[S]` `[DEFENCE]`
  `Scripts/Editor/DebugTimeSkip.cs` - **Little Garden Helpers -> Debug -> Skip
  Ahead 1 Hour / 6 Hours / 1 Day**, put under a `Debug/` submenu so nobody
  mistakes them for a build step. Works in Play mode (ages the live profile,
  then runs the same `CatchUpAllPlants()` the game runs on resume) and out of it
  (edits the saved profile). `SkipHours(int)` is public, so it is also drivable
  with `-executeMethod`. Cannot ship: `LGH.Editor.asmdef` is
  `"includePlatforms": ["Editor"]`, so the class does not exist in a player
  build. Verified headlessly - one skip moved `LastTickUnix` by exactly 3600 s
  on all four plants. *The Play-mode path is compile-verified only and still
  wants a click-through.*
  > **The original wording of this item had the sign backwards** and is
  > corrected above: growth is `now - LastTickUnix`, so *adding* hours makes a
  > plant younger and skips nothing. The menu **subtracts**.
  > **No reset.** A skip persists to the profile, so the garden stays aged after
  > a demo. A "Reset Profile" debug item is the obvious companion and is not
  > built.

---

## 3. Build the missing modules the manuscript commits to

Verified present and working: planting, watering, weeding, growth, monitoring,
harvesting, seed selection, lesson pages, quizzes with validation and
explanations, points, coins, badges, save/load with migration, achievement
toasts. That is most of the Functional Decomposition Diagram.

These are the gaps where **building is cheaper than revising the manuscript**.

- [x] **Add a Main Menu.** *(built to `docs/UI.md` §6; play-tested by Jerry)* `[M]` `[ALPHA]` **MANUSCRIPT**
  Alpha Testing table row 1 reads, verbatim: *"The application should start
  successfully and display the main menu."* It now can.
  `GameManager.GameState` gained `MainMenu`, appended after `Progress`;
  `MainMenuScreen` builds the chips and the caption at runtime;
  `SampleGardenBuilder.BuildMainMenuPanel` lays the card out between the
  progress panel and the toast; and `GardenScreen.Start` ends in
  `GoTo(GameState.MainMenu)` when one is wired. A new state plus a panel, not a
  refactor - the existing pattern already forbids screens opening each other.

  *Designed in* `docs/UI.md` *§6,* `MainMenuPanel` *- every rect, sprite, string
  and font size, plus the states, the dp check and the greyscale check. Preview
  it at true size with* `node preview-ui.mjs menu 0.703` *in* `tools/art`.
  **What it is:** a 960 x 832 `panel_cream` card over the garden carrying the
  game's name on a `panel_wood` plate, a one-line caption, up to four
  `hint_*` chips counting what the garden needs, and a 560 x 200 **Play**
  button - the largest touch target in the game at 94 dp on the floor device.
  **What it deliberately is not:** a hub. It does not repeat Learn and Play,
  Badges or My Work, nothing in §2's garden layout moves, and Play is the only
  way off it.
  **Zero new art** - `panel_wood`, `btn_play` and the four `hint_*` are already
  in the pack. **No `LGH.Core` change**, so no EditMode test change: the chip
  counts are `GardenService.NextAction` read four times, the same call the plot
  hints already make.
  **Three open items handed back to the team**, all costed in UI.md §6:
  1. The menu is **launch-only** - nothing leads back to it. Alternatives are
     Android hardware Back (~10 lines, but nothing in the game handles Back
     today and children-and-Back is a playtest question) or a `btn_home` disc
     in the HUD (does not fit; the HUD has 24 units of slack).
  2. The **Settings** button (§5 below) belongs on this card; its geometry is
     already specified. Do not build the button before the panel behind it.
  3. **The manuscript could not be read from the machine this was designed on**
     (`E:\Capstone - Miles\...` was not mounted). If the Functional
     Decomposition Diagram or a Ch. III screen list enumerates menu items,
     check the no-duplication decision against it. A Quit button belongs to
     §4's "computers" decision, not to this screen.
  *Also note: the chip row inherits §2 of this document. Until the growth cycle
  is re-tuned,* `NextAction` *reports "thirsty" within a second of planting, so
  the menu will say so on nearly every launch. That is the plot hints' truth,
  not a menu bug - do not paper over it with a second threshold.*
- [x] **Add a Progress panel.** *(built, in the scene, play-tested by Jerry)* `[S]` `[BETA]` **MANUSCRIPT**
  Functional Requirements #14 and #16 and the whole "Progress Tracking Module"
  of the Functional Decomposition Diagram; the Beta table claims *"Participants
  were able to view their recorded progress."* Today the HUD shows only Points
  and Coins. `SaveData.PlayerStats` already holds Planted / Watered / Weeded /
  Harvested / QuizzesCompleted / PerfectQuizzes / HarvestedCropIds, and
  `QuizHistory` holds every attempt - **all of it is already saved and none of
  it is ever shown.** This is a read-only panel over data that exists, modelled
  on `AchievementsScreen.cs`. Highest value per hour on this list.

  *Built as* `Scripts/Runtime/Views/ProgressScreen.cs` *plus* `GameState.Progress`*,
  a* `BuildProgressPanel` *in the builder, and the badges row split into two
  272-wide halves so the panel gets a button without a fourth row - the vertical
  budget has none to give (see* `docs/UI.md` *§6). Both assemblies compile clean,
  and* **Build Sample Garden Scene** *has been run, so* `Garden.unity` *carries
  ProgressPanel, ProgressButton, StatGrid, CropMeter, CropShelf and QuizList.
  The crop assets and the plot prefab regenerated byte-identically, so that
  rebuild touched only the scene.*
  *Play-tested and confirmed working. Alpha Testing row 1 - "the application
  should start successfully and display the main menu" - is now deliverable
  rather than fiction, and Functional Requirements #14 and #16 are met by a
  panel rather than by an argument.*
- [ ] **Add daily gardening challenges.** `[M]` `[BETA]` **MANUSCRIPT**
  *Verified still absent from the code 2026-09-12 (zero hits for "Challenge"
  under `Scripts/` and `Tests/`), but now **fully designed**: `docs/GROWTH.md`
  §7 (the challenges), §8 (the panel), §7.6 (the v3 schema fields). Two
  prerequisites before building: the growth re-tune, and GROWTH.md §6's
  `WaterTopUpThreshold` - without it "water 3 plants" is farmable by tapping.
  Bundle the schema bump with the §5 profiles decision.*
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
- [ ] **Add a Developers ("Who made this?") panel.** `[S]` `[ALPHA]` **MANUSCRIPT**
  *Designed in* `docs/UI.md` *§6.1, with the wiring in §6.5A and the flow in
  §6.0. Preview it at true size with* `node preview-ui.mjs credits 0.703`.
  Verified absent today: `GameState` has six values and none is a credits
  screen, and nothing under `Scripts/` or `Art/Pack/` mentions credits or
  developers.
  **What it is:** a 960 x 1078 `panel_cream` card with four 860 x 120 maker
  rows - *exactly* `AchievementsScreen.BuildCell`, reused rather than
  reinvented - each carrying a garden tool as the maker's avatar, plus a note
  block and a 560 x 140 **Back** button beside the usual 120 close disc.
  **Zero new art.** **No `LGH.Core` change**, so no test change.
  **The one thing that is easy to get wrong:** its close and Back call
  `GoTo(GameState.MainMenu)`, **not** `GoTo(GameState.Garden)`. Every other
  panel goes to the garden, so pattern-matching produces a bug that is
  invisible in review and obvious to a child. `docs/ARCHITECTURE.md` §2.2's
  *"nothing leads back to it"* needs one clause added in the same change.
  **Blocked on Jerry for content, not for design:** the other three names as
  they want them spelled, whether AI assistance is credited, and whether the
  school is named. Also check Ch. III's menu-item list, if it has one - the
  manuscript is `E:\Capstone - Miles.zip` and could not be opened from the
  machine this was designed on.
  **Built 2026-09-10, unverified in Play mode.** `DevelopersScreen.cs`,
  `GameState.Developers` and `BuildDevelopersPanel` are in; the names are
  placeholders in the `Makers` table at the top of `SampleGardenBuilder.cs` and
  are the only thing left. Tick this once Jerry has run the generator, played
  the round trip menu → credits → Back → menu, and put the real names in.
- [ ] **Add a Loading scene with rotating garden tips.** `[M]` `[BETA]` **MANUSCRIPT**
  *Designed in* `docs/UI.md` *§6.2 (twenty starter tips written out), §6.3 (what
  it changes on the main menu) and §6.5B (wiring). Preview with*
  `node preview-ui.mjs loading 0.703`.
  **This is the one screen in the game that has to be a scene**, and §6.2 gives
  the argument: a loading screen must be drawn *before* the thing it loads
  exists, which a panel cannot be. `Loading.unity` goes to build index 0, Garden
  to 1, and `AddSceneToBuildSettings` needs an explicit index instead of its
  current "insert at 0".
  **What it is:** a full-bleed §6.7 wallpaper - not `BuildWorld`'s sky, hills
  and fence as first planned (`SampleGardenBuilder.cs:868-872`) - the wordmark
  on `panel_wood`, one
  "Did you know?" tip, and a real 480 x 120 meter driven from
  `AsyncOperation.progress` mapped through `/ 0.9` so it cannot stall at 90%.
  **Zero new art.**
  **The honest part:** a seven-year-old reads about one word a second, so a
  six-word tip needs five to seven seconds and the load takes one or two. The
  tip is therefore **never finished on this screen**, and the fix is not to
  make the child wait - it is that the same tip carries onto the **main menu's
  tip board**, where the dwell is the child's own and tapping gives the next
  one. That grows the menu card from 832 to 1244 and moves `PlayButton` to
  (0, -932); nothing above the tip board moves.
  **Touches `LGH.Core`:** `TipBag` (a shuffle bag) plus its EditMode test.
  **Does not touch `SaveData`** - the bag's state is three `PlayerPrefs` keys,
  the same argument §5 makes for mute.
  **Built 2026-09-10, unverified in Play mode.** `TipBag` + 13 EditMode tests,
  `TipsAsset`, `TipContent`, `TipStore`, `LoadingScreen`, `BuildLoadingScene`
  and the menu's tip board are in; `SetBuildSettings` states Loading 0 /
  Garden 1 outright. Tick this once Jerry has run the generator and watched a
  cold start on a real tablet.
  *Status check 2026-09-12 (Tala): the generator **has** been run -
  `Loading.unity` is committed and `EditorBuildSettings.asset:9` carries it at
  index 0, Garden at 1 - and the APK driven on two tablets on 2026-09-12 was
  built after `4beec88`, so those cold starts went through this scene. All that
  is left is Jerry's one-line confirm that the tip card and meter looked right;
  then tick it.*
  **One thing the design's §6.2 argument got wrong about this codebase:**
  `ResourceSystem.Reload` carries `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`,
  so `Resources.LoadAll` already runs behind the Android splash rather than at
  Garden activation. `LoadingScreen.Start` still starts the async load before
  asking for tips - it costs nothing and stays correct if that attribute ever
  goes - but the freeze-at-full it was meant to prevent is prevented by the
  attribute, not by the ordering. Profile a cold start before believing either.

---

## 4. Decide what to build and what to revise

Each of these is in the manuscript and **not** in the code. Building all of them
is not realistic for three students. Each needs an explicit decision, and every
"revise" answer is a manuscript edit that must land before the panel.

> **The sitting is prepared: `docs/GROWTH.md` §11 is a one-page decision sheet**
> covering all five items below plus §5's profiles question, each with a
> recommendation, cost and deadline. `docs/MANUSCRIPT_REVISIONS.md` is the
> register the answers land in.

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
  Ch. I Capabilities promises them. ~~Nothing in the code; the art pack has no
  character sprites.~~ *Partly overtaken by `4beec88`: the pack now **has** two
  character sprites - `kid_helper_girl` and `kid_helper_boy` in
  `Art/Pack/World/` - and they greet the child on the loading screen,
  alternating per launch (`HelperStore.cs`). What remains is giving one a name
  and a speaking role on the lesson pages.* Folds into the storytelling
  decision above - a narrator character satisfies both at once - or revise.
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
  **Passed** - before the software could pass them. Row 1 ("display the main
  menu") is deliverable now that §3's menu is built, but it has not been
  *tested*, which is the same problem one row further down. Either every row
  becomes deliverable and is then actually run, or
  the Actual Result / Status columns revert to blank until testing is genuinely
  performed. **A panelist who plays the build for five minutes can falsify this
  table.** Treat it as the highest-risk item in the manuscript.

---

## 5. Prerequisites for beta with 25 students and 5 teachers

- [ ] **DECISION: persist the mute setting.** `[S]` `[BETA]`
  Flagged as open in `docs/AUDIO.md` and `docs/ARCHITECTURE.md` section 8. Today
  `AudioManager` sets `_muted = false` in `Awake` and drives
  `AudioListener.volume`; nothing is stored. *Correction:* the project no longer
  has zero `PlayerPrefs` calls - `TipStore.cs:40-58` and `HelperStore.cs:37-41`
  both use it, so option (c) below already has precedent in the repo.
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
  **Its button belongs on the Main Menu** (§3), and `docs/UI.md` §6 already
  specifies the row: `SettingsButton`, 560 x 140 `button_blue` at
  `anchoredPosition (0, -902)`, with the card growing from 832 to 1012. That is
  the only place it fits - §3 of UI.md shows the HUD has 24 units of horizontal
  slack and §2 shows the garden column has no vertical room for a fourth row.
  It is also the right place on its own merits: launch is when a teacher sets
  up thirty tablets. **Build the button in the same change as the panel**, never
  before it. The reset is the one destructive control in the game and is the
  one place in this design that owes the child a confirmation.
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

Right now the *maintainability* claim is well supported: 95 EditMode tests over
a `LGH.Core` that the asmdef's `"noEngineReferences": true` genuinely prevents
from touching `UnityEngine` - verified, and the reference graph
`Tests -> Core <- Runtime <- Editor` is exactly as `docs/ARCHITECTURE.md`
describes. *Performance efficiency* has no evidence at all.

- [x] **Capture a test-run artifact for the manuscript.** `[S]` `[DEFENCE]`
  `docs/test-results/editmode-results.xml` - NUnit 3 XML from
  `-runTests -testPlatform EditMode`, now **95 of 95 passed, 0 failed, 0
  skipped** (regenerated in `ea31306`; the original capture was 70 of 70).
  Regenerate with the command in `docs/SETUP.md`. A Test Runner
  screenshot is still worth taking for the appendix; the XML is the citable
  artefact.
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

- [x] **`docs/TECH_STACK.md` - Known doc inconsistency #5 is stale.** `[S]`
  It says Android Build Support is not installed. It is -
  `Editor/Data/PlaybackEngines/AndroidPlayer` exists. ~~Delete the item.~~
  **Closed a different way:** `docs/TECH_STACK.md:94` is struck through and
  marked **Resolved** rather than deleted, matching how item #3 was already
  closed in the same list. Both numbers are still cited from here - #3 by the
  repo-path item and #6 by the min-SDK item, both in section 1 - so deleting
  entries outright would break those references.
- [ ] **`docs/TECH_STACK.md` - the "Assets" row is wrong.** `[S]`
  It says "Kenney.nl / OpenGameArt (CC0) sprites and SFX". Both packs are now
  original, code-generated work (`tools/art/`, `tools/audio/`), which is a
  *stronger* provenance answer for the panel. Fix the row to say so - this is
  free credit currently being given away.
- [x] **`docs/TECH_STACK.md` - Build row says "min API 23".** `[S]`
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
- [x] **Add a manuscript-revision register to `docs/`.** `[S]` `[DEFENCE]`
  Done 2026-09-12: `docs/MANUSCRIPT_REVISIONS.md`, thirteen entries (R1-R13)
  consolidating every **MANUSCRIPT** item here plus GROWTH.md §11-§12, each
  with the claim, what the code does, the cheapest honest fix, cost, status and
  a gate-relative deadline. R1 (the pre-filled testing tables) is flagged as
  the highest-risk entry.
  One table: every **MANUSCRIPT** item above, the decision taken, and whether
  the manuscript text has been updated. The panel will ask why the document and
  the software differ; a maintained list is a much better answer than being
  surprised.

---

## Suggested order of attack

1. ~~**Section 0 in full**~~ **Done.** The pack is back, the blob is split, and
   the normalize flag is off on all 20 clips.
2. ~~**Section 1**~~ **Effectively done.** Settings, the APK, the two-tablet
   install and both DECISIONs are closed; the Alpha Testing table can now be
   written from real runs instead of fiction. Only `app_mark` beside the
   wordmark is still open, and it is `[S]`, not `[ALPHA]`.
3. **Section 2** - implement `docs/GROWTH.md` §3.1 (plus §6's
   `WaterTopUpThreshold`) once Jerry ratifies option (c) and the §13.1 visit
   model. It is what makes the project's headline claim true.
4. ~~**Section 3: Progress panel, then Main Menu**~~ **Both done and
   play-tested.** What remains in section 3: daily challenges (designed,
   GROWTH.md §7-8), quiz assets 2-3 (needs Nico's content), credits names
   (Jerry), loading-scene confirm (Jerry).
5. **Section 4 decisions, as a team, in one sitting.** They are cheap to decide
   and expensive to defer, because each "revise" answer has a manuscript
   deadline. The sitting is prepared: GROWTH.md §11 + the decision list in
   `docs/MANUSCRIPT_REVISIONS.md`.
6. **Sections 5 and 6 in parallel** with the beta scheduling.
7. **Section 7** whenever someone is blocked on something else.
