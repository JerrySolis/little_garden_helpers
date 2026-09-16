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
  > **Nico did not confirm - she disagrees (2026-09-12).** Her position: the
  > signboard settles the game's *name*; the mark ties the *launcher icon* to
  > the landing screen, a learnability link for a pre-reader who finds the app
  > by its picture. It fits (494 of 720 units used on the plate) and clears
  > contrast on wood. Positions recorded, neither picked - **this is now
  > DECISION D13 for Jerry**: (a) close as overtaken (Tala), or (b) build it,
  > `[S]` + a scene rebuild (Nico). Nothing downstream blocks on it.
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
  *Update, 2026-09-12 23:xx:* Jerry reports having "verified the APK build",
  but `Builds/` is unchanged (still 2026-09-11 04:56, 30,985,886 bytes), so
  whatever was verified, **the only build artifact on disk now also predates
  `63c263a`'s growth re-tune and lesson content**. That verification therefore
  establishes nothing about the splash (D10), the re-tuned crops, or risk #4;
  the Alpha table rows it can honestly support are only those true of the
  04:56 binary: launch, main menu, icon, portrait, progress panel. The
  Watering / Weed Removal / Plant Growth rows need a **new** build from
  `63c263a` or later - and any Play verification of the re-tune needs the dev
  profile wiped first, or the garden shows stale pre-re-tune plants.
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
> **Resolved in `63c263a`:** Pechay is first (`displayOrder: 0` in the asset)
> and the comment now states the true reason (`SampleGardenBuilder.cs:69-74`).

- [ ] **Move the crop table into `LGH.Core` as `CropDefaults` (GROWTH.md §3.4).** `[S]`
  Deliberately deferred by Kai in `63c263a` to keep that change reviewable.
  *Why: today the numbers live in an Editor class, so `LGH.Core` tests can only
  see them via the generated assets; §3.4 argues the table is a rule, not a
  build detail.* Land it **with the v3 schema work** (challenges + profiles),
  not as its own churn. Owner: Kai. Touches `Scripts/Core/`,
  `SampleGardenBuilder.CreateCrop`, `CropAssetTests`.
  *Unblocked 2026-09-12 late (D9 answered) - rides §3's "v3 bump" item,
  **after** Jerry's D1 verification run: this move writes the growth numbers
  into `LGH.Core`, and unratified numbers do not get enshrined.*
  *Status 2026-09-17 (Tala, verified): **still not done, and it has now missed
  both schema bumps.** D23 (2026-09-16) made v3 the economy bump (LGH-8,
  PR #30) and v4 the profiles + daily-jobs bump (v4-A, PR #35); `CropDefaults`
  rode neither, and `grep -rn CropDefaults Scripts/` returns **zero hits** on
  `feature-mute-and-doc-rot` @ `636bd4e`. Still gated on D1, which is still
  not confirmed (below). It is no longer "rides the v3 bump" - it is now
  free-standing `[S]` work for whenever D1 closes, or an explicit drop.*

- [ ] **DECISION: what a real growth cycle is for a two-week beta.** `[S]` `[BETA]` **MANUSCRIPT**
  *Status 2026-09-12 evening: option (c) is now **implemented and committed**
  (`63c263a`) - Kai built it under a stated assumption, Jerry committed it, but
  **Jerry has not formally answered this decision or confirmed GROWTH.md
  §13.1's visit model** (one session per weekday - the load-bearing assumption
  behind every number). The question is now keep-or-revert, not
  design-from-options; rejecting (c) is a code revert. Kept unchecked until
  Jerry says "keep" and confirms the visit model.*
  *Confirmed by Jerry 2026-09-12 late: `63c263a` was a checkpoint, not
  ratification. Closure path: the profile-wiped Play run on a fresh build
  from `63c263a`+ (order-of-attack step 3) plus the §13.1 visit-model
  confirm. The v3 bump's `CropDefaults` move waits on this.*
  *Status 2026-09-17 (Tala): **still open - this is now the oldest unclosed
  item in the file.** Half of what the run was for has been met another way:
  D23.2 records the v3 migration fixture as a real v2 `profile.json` captured
  in editor Play mode on 2026-09-15, so no migration test is waiting on a
  tablet any more. What is still missing is the part only Jerry can do - the
  profile-wiped Play run that ratifies the numbers, and a fresh APK. Meanwhile
  every merged PR since `63c263a` (v3/LGH-8 through v4-A) has been built on
  top of numbers nobody has ratified in a Play run, so a "revert" answer is far
  more expensive today than it was on 2026-09-12. Treat this as
  ratify-or-say-so, and settle it **before** the beta APK, not after.*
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
- [x] **Re-tune `secondsToDryOut` and `weedSpawnIntervalSeconds` relative to the new cycle.** `[S]` `[BETA]`
  **Done in `63c263a` (Kai), Play-mode verification pending.** The `Crops`
  tuple gained per-crop DryOut / WeedInterval / MaxWeeds columns
  (`SampleGardenBuilder.cs:80-87`: Pechay 3 min / 120 / 50, Okra 44 h,
  Tomato 68 h, Eggplant 92 h - exactly GROWTH.md §3.1) and the four assets
  are regenerated (`Plant_Pechay.asset:24-25` reads `120` / `50`). The
  acceptance criterion holds by construction and by test: G > max(D, S) per
  crop is enforced **against the shipped `.asset` files** by the new
  Editor-only `LGH.Tests.Content` assembly
  (`Tests/EditMode/Content/CropAssetTests.cs`). GROWTH.md §6's
  `WaterTopUpThreshold = 0.9f` also landed, shared by both call sites
  (`GardenActions.cs:16`, `:43`; `GardenService.cs:108`), so the hint and the
  refusal can never disagree. Evidence: EditMode **117/117** after Rebuild
  Crop Assets (108/117 before - the 9 failures were the drift detector doing
  its job), scratch `dotnet test` 99/99. One pre-existing test needed its
  *test-crop data* fixed, not production
  (`AchievementServiceTests.cs:197` watered at 0.95, above the new
  threshold) - GROWTH.md §6's "no existing test breaks" claim was wrong; see
  the §7 erratum item.
  *Editor verification pending - Jerry: wipe the dev profile first (a stale
  profile shows pre-re-tune plants), then Play: Pechay ripens in ~3 min
  attended; a long crop plus `Debug -> Skip Ahead` shows it dry and
  weed-stalled, not ripe.* The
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
  *Unblocked 2026-09-12 late: both prerequisites are in the tree (`63c263a`)
  and D9 is answered (b). Rides **The v3 bump** below.*
  > **DECISION - the Challenge button's slot: Jerry chose Option C
  > (2026-09-16/17).** *This needs a register number; it is left unnumbered
  > here because Nico is editing `docs/GROWTH.md` and `docs/UI.md` in the same
  > worktree and may be numbering decisions of her own - Jerry or Nico to
  > assign it, and to add it to `docs/MANUSCRIPT_REVISIONS.md` if it changes a
  > figure there.*
  > The question was raised in PR #36's body: GROWTH.md §8.2 had written the
  > Challenge button's slot as `(0, -902)`, which UI.md §6.3 had already given
  > to the tip board and §6.10 had filled out to a 1408-tall card, so -902 now
  > falls inside **Play** and -1082 inside the **Market | Settings** row. The
  > button had to be re-sited before v4-B2 could be built.
  > **Option C as chosen and built:** a **560 x 132 `button_orange`** row
  > reading "Today's Jobs" **directly under Play at `(0, -1138)`**, Heading 48,
  > glyph `reward_badge` swapping to `mark_correct` once the day is clear.
  > Market | Settings drop to -1310 and "Who made this?" to -1474; the menu
  > card grows **1408 -> 1580** with the economy on, **1244 -> 1416** with it
  > off. `SampleGardenBuilder.cs:2115-2126`; the constants live on
  > `MainMenuScreen` and `Tests/EditMode/Content/MenuLayoutTests.cs` holds one
  > copy to the budget.
  > **The cost of that choice is logged as risk RK1 in §8** - 132 is the size
  > ladder's secondary-wide height, not GROWTH.md §8.2's specified 140, which
  > is 62 dp on the floor device against this project's own 64 dp aim.
  **Built and committed, not merged (v4-B2, 2026-09-17).** `Core/Challenges.cs`
  (the three jobs, roll-over, `StreakGraceDays = 4` at `:101`, streak at
  `:305`), `ChallengeScreen` + `GameState.Challenge`, the "Today's Jobs" menu
  row, and three new achievements (`challenge_first`, `challenge_ten`,
  `streak_three`) landed in `f3c3efb`..`636bd4e` on branch
  **`feature-v4b2-challenge-panel`**. Payouts are **15 points + 1 coin a job**
  and **25 points + 2 coins for all three**, ungated by `EconomyEnabled` per
  **D24.1** (`Challenges.cs:252-258`). Kai's commit messages report
  **471/471 scratch `dotnet test` and 566/566 Unity EditMode** at `f3c3efb`,
  rising to **474/474 and 569/569** at `636bd4e`.
  *Not ticked, for two reasons, both checked on 2026-09-17:* the branch is
  **unmerged and has no pull request** (`gh pr list` tops out at #36, which is
  v4-B1), and **no editor Play verification of the Challenge panel is recorded
  anywhere in the repo**.
  *Editor verification pending - Jerry:* Play -> Today's Jobs lists three jobs
  for today; do one and the message line reads "Job done! +15 points and 1
  coin"; complete the third with a panel open and confirm the line is still
  there when the panel closes (that is what `636bd4e` fixes); relaunch on a
  later day and confirm the jobs rolled over and the streak held.
- [ ] **The v4 `SaveData` bump - one migration, three passengers.** `[M-L]` `[BETA]`
  > **Status 2026-09-17 (Tala, verified against the tree): two of the three
  > passengers have shipped; the third never boarded, so this stays open.**
  > `SaveData.CurrentSchemaVersion` is **4** (`Scripts/Core/SaveData.cs:17`)
  > with a v0 -> v1 -> v2 -> v3 -> v4 chain from `:200`, and both
  > `SaveMigrationV3Tests.cs` and `SaveMigrationV4Tests.cs` exist in
  > `Tests/EditMode/`.
  > 1. **Daily challenges - data: SHIPPED** in v4-A (PR #35, merged
  >    2026-09-16). The panel and the menu row are v4-B2, built and unmerged -
  >    see the item above.
  > 2. **Per-child profiles - data: SHIPPED** in v4-A. The "Who is playing?"
  >    picker and teacher mode are **v4-B1, PR #36, still open** on 2026-09-17.
  > 3. **`CropDefaults` into `LGH.Core`: NOT SHIPPED.** Zero hits under
  >    `Scripts/`. Still gated on D1. See §2's item.
  > Tick this when passenger 3 lands **or** when Jerry formally drops it; if he
  > drops it, close the §2 item the same way and say so in both places.
  *Renumbered by D23 (2026-09-16): v3 became the economy bump (LGH-8, #8), so
  this item is now v4 and its migration test needs a captured v3 save. Read
  "v3" below as "v4" and "v2 fixture" as "v3 fixture".*
  Now that D9 is (b), three deferred pieces ride one schema change, so
  children's saves migrate **once**: (1) daily challenges - `ChallengeDay`
  fields + two `PlayerStats` counters (GROWTH.md §7.6-§8); (2) per-child
  profiles - real `PlayerName`, profile id, `FileSaveStore` keyed per profile;
  (3) the `CropDefaults` move into `LGH.Core` (GROWTH.md §3.4, the §2 item).
  **Split as two briefs:** *v3-A (Core + data):* schema `2 -> 3`, the three
  passengers' data shapes, one migration, and - non-negotiable, before
  anything else compiles - **a test that loads a captured, real v2 save file
  as a fixture and asserts the migrated shape**, per the standing
  `docs/ARCHITECTURE.md` rule. *v3-B (UI):* the profile-picker screen and the
  Challenge panel (GROWTH.md §8).
  **Preconditions before Kai types:** D1 closed by Jerry's profile-wiped
  verification run (CropDefaults enshrines the growth numbers in Core - do
  not enshrine unratified numbers), and Nico's profile data contract (v3-A)
  plus her picker screen spec (v3-B). Owner: Kai. **MANUSCRIPT:** R11.
  *Precondition check, 2026-09-13:* **the contract is MET** -
  `docs/PROFILES.md` (Nico): 8 profiles + a "new gardener" slot, GUID
  identity, `profiles/<id>.json` with no index file, names 1-14 chars,
  **teacher types the name once at setup** with the child picking by avatar.
  **D1 is NOT met** (Jerry's run not yet reported), and the run is also the
  source of the **v2 fixture** the migration test needs - so v3-A stays
  unbriefed. **Soft gate: D0** - PROFILES.md itself says the teacher-types
  recommendation flips if the band is Grade 4-6; answer D0 before the
  contract is locked into a schema. *v3-B note from the art:* a plant sprite
  dies below ~144 units, so the picker must be a **tile grid, not a list**.
  *Soft gate cleared 2026-09-13: **D0 ANSWERED (Jerry) - ages 6-12, Grade 3
  reading level, fixed.** The Grade 4-6 flip PROFILES.md describes does not
  apply; the teacher-types-names contract is locked as written, and Nico's
  lesson string budgets are final. v3-A now waits on exactly one thing:
  Jerry's run (D1 closure + the v2 fixture).*
  *Overtaken 2026-09-16 by D23.2 - the fixture was captured in editor Play mode
  instead of on a tablet, so the data bump was briefed and shipped without D1
  ever closing. The two paragraphs above are left standing because they record
  what was true when written; what is true now is the blockquote at the top of
  this item. D1 itself is still open (§2).*
  *Consequence for the beta:* v3 lands before the IL2CPP beta build, and the
  two-tablet install check re-runs after it.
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
- [x] **Author a second and third quiz asset.** `[S]` `[BETA]`
  **Done in the working tree (Kai, 2026-09-13).**
  `Quiz_GardenCrops.asset` and `Quiz_SeedToHarvest.asset` generated via
  `QuizContent.cs` from `docs/LESSONS.md` §2-§3, verified **mechanically, not
  by eye**: every string pulled from LESSONS.md's tables and searched in the
  generated assets - **88 of 88 verbatim**, correct-answer sequences matching
  LESSONS.md §1 for all three lessons. A new `QuizAssetTests.cs` guards the
  content side; EditMode **130/130** (was 117), scratch `dotnet test` 99/99.
  Reachability rides the Pick step below and its Play check.
  One `Quiz_GardenBasics.asset` is the entire learning content for two weeks
  with 25 students. Add two more via `Scripts/Editor/QuizContent.cs` (per
  `docs/ARCHITECTURE.md` section 4, starter content is generated, not
  hand-authored), each with its own `lessonPages` -
  `AchievementCondition.LessonRead` already counts them and
  `GardenService.CompleteLesson` already records them.
  *Content is now **fully written**: `docs/LESSONS.md` (Nico, 2026-09-12) -
  lessons `garden-crops` and `seed-to-harvest` with every page, question,
  answer and explanation, string budgets measured (§5), fact sourcing (§4),
  and the build spec for Kai (§6). Generation is done (above); the Pick step
  landed alongside it, so the content is reachable pending the Play check.*
  *Economy watch (Nico): three first-time quizzes pay up to 24 coins where one
  paid 8, against 5 for a harvest. Nothing is bought today so nothing breaks,
  but that number is the natural funding for a shop's first purchase - reprice
  then, not now (LESSONS.md §7).*
- [ ] **Build the lesson Pick step - without it, lessons 2 and 3 are dead content.** `[S-M]` `[BETA]`
  *Found by Nico while designing the content:* `GardenScreen.cs:308` hard-codes
  `ResourceSystem.Quiz("garden-basics")`, so a second quiz asset would ship and
  never be reachable. Her design (`docs/UI.md` §6.8, `docs/LESSONS.md` §6): a
  fifth "Pick" step **inside the existing quiz panel**, reusing the three
  answer buttons as lesson choices - no new panel, no new `GameState`, no new
  art, ceiling of three lessons before the layout must change.
  Given the quiz panel opens, when the child is on the Pick step, then the
  three lessons are offered, a completed one is marked, and picking one runs
  the existing lesson->questions flow unchanged. Owner: Kai. Touches
  `GardenScreen.cs`, `QuizScreen.cs`, `QuizContent.cs`; EditMode tests per
  LESSONS.md §6.
  **Built in the working tree (Kai, 2026-09-13) - editor Play verification
  pending, so not ticked.** Exactly the predicted shape: `QuizScreen.cs:19`
  gained `Pick` as a fifth `Step`, `RenderPick()` at `:316` reuses the three
  `choiceButtons`, no new panel, no new `GameState`, no new art, no Core
  change. `ResourceSystem.AllQuizzes` (`:85`) + `QuizAsset.displayOrder`
  (`:26`) give the picker a stable order - authoring data, not save data, so
  no schema collision with v3. The three-lesson ceiling is enforced with a
  loud `LogError` (~`:152`); its fourth-asset branch has **no test**,
  deliberately - no fourth asset exists and none was manufactured; the
  content side is guarded by `QuizAssetTests`. ~~One assumption to ratify -
  owner: Nico, in her next report: §6.8 names no picker-row tap sound, so
  rows play `SoundId.UiConfirm`.~~ **Ratified (Nico, 2026-09-13):**
  `UiConfirm` is correct and is now written into `docs/UI.md` §6.8 - it is the
  "yes, this one" sound Play and Next already use; no new clip, no code change.
  **Scene rebuild declared:** `Garden.unity` and `Loading.unity` both
  regenerated (fresh fileIDs make the diffs near-total); Kai audited rather
  than eyeballed - three `Tick` objects, three non-zero reference arrays,
  missing-sprite count 6 before and after. `Loading.unity` is **pure churn**
  (27 names added, 27 removed, identical sorted sets) - Jerry's call whether
  that file rides the commit or is dropped from it.
  *Editor verification pending - Jerry: Play -> Learn -> Pick shows three
  rows with the completed one marked -> lesson 2 -> a wrong answer shows its
  explanation -> results; then the same entry with `Quiz_GardenBasics`
  completed.*
  *Status 2026-09-17 (Tala): **the code has been merged for days** - it is in
  `feature-lesson-picker`, which every branch since descends from, and
  `QuizScreen`'s `Pick` step is in the tree on `feature-mute-and-doc-rot`.
  The **only** thing keeping this unticked is the Play check above, which is
  still not recorded anywhere. Fold it into the same editor session as the
  v4-B verification and the Badges glance; it is three taps, not a task.*
- [x] **Fix the badge-row slice clamping - locked badges look struck through.** `[S]` `[BETA]`
  **Done in `a16995d` (PR #29, merged 2026-09-15).** The commit sets
  `pixelsPerUnitMultiplier = 2` on `AchievementsScreen.BuildCell`
  (`AchievementsScreen.cs:134`) and `DevelopersScreen.BuildRow`
  (`DevelopersScreen.cs:151`) - the Settings rows already had it from PR #28 -
  so `button_cream`'s 64-unit borders become 32 + 32 inside 120 and nothing is
  clamped. Both rows are built at runtime, so no scene rebuild was involved.
  > **The glance this item asked for is still not on record (Tala,
  > 2026-09-17).** PR #29's own Verification section says *"Not yet checked in
  > the editor"* and asks Jerry to open Badges and Main Menu -> Makers; nothing
  > committed since records that he did, and `docs/HANDOFF.md` does not either.
  > Ticked because the code change **is** the task and it is merged - but filed
  > honestly: *fix landed, live confirmation never recorded.* It is a
  > thirty-second look, not a task; do it during the next editor session rather
  > than scheduling it.
  *Original diagnosis (Nico, 2026-09-13), kept for the record:*
  `button_cream` / `button_green` carry a 64-unit 9-slice border on every side
  (`button_cream.png.meta:55`), so a 120-tall badge row asks for 128 units of
  border in 120; Unity clamped both and the face outline landed ~28 from the
  row's bottom - through the `Detail` capitals at 22-44, which read as
  strikethrough on a locked badge's "what to do next" line.
- [x] **Add `case GameState.Garden` to `GardenScreen.OnStateChanged`.** `[S]` `[BETA]`
  **Done in `f4ff3cd` (PR #28, merged 2026-09-15)** - it rode the two-row
  Settings panel, because that panel was the first thing that could change the
  garden behind a closing panel. Verified with
  `git log -S 'case GameState.Garden' -- .../GardenScreen.cs`, which returns
  that one commit.
  `GardenScreen.cs:277` reads `case GameState.Garden:` and calls
  `RefreshAll()` then `ShowPendingJob()`, under the comment *"A panel that
  changed the garden must not leave the plots drawing what it deleted.
  docs/UI.md §6.9."* The second call is v4-B2's "Job done!" hold (`636bd4e`)
  riding the same case, so the two are now one mechanism rather than two.
  The switch has also gained Settings, Market, ProfilePicker and Challenge
  since this item was written.
  *Original finding (Nico, 2026-09-13):* the switch then at
  `GardenScreen.cs:180-192` handled Quiz / Badges / Progress / MainMenu /
  Developers and **nothing refreshed on returning to the garden** - harmless at
  the time, but a child would have landed on four plots still drawing plants
  that a per-profile reset had just deleted.
- [ ] **Add a Developers / credits panel.** `[S]` `[DEFENCE]`
  > **Checkbox restored 2026-09-17 (Tala).** This item's header line had gone
  > missing at some point and its entire body was sitting orphaned underneath
  > the item above, which is why it has been invisible in every checkbox count
  > taken from this file. The work itself is real and still open.
  > **Blocked on Jerry (D11), not on design:** `SampleGardenBuilder.cs:114-120`
  > still ships `("[Team member 2]", "Artist", ...)`,
  > `("[Team member 3]", "Designer", ...)` and `("[Adviser]", "Teacher", ...)`
  > as literal placeholder strings, and the shipped `Makers` table has **four**
  > rows where Nico's revised §6.1 card (960 x 1208) holds five. One edit to
  > that table, plus **Build Sample Garden Scene**, plus a round-trip play
  > (menu -> credits -> Back -> menu) closes it. Placeholder names in a build a
  > panel may see is the risk here, not the layout.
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
  *Layout unblocked 2026-09-12: Nico revised the card to **960 x 1208**
  (`docs/UI.md` §6.1, ~:1085-1119) - five rows fit (three students + Jerry +
  adviser), each extra row costs 130, ceiling nine before a ScrollRect. Still
  blocked on Jerry for the roster and spellings (decision D11).*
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
>
> **Answered so far:** **D9** = (b) per-child profiles (2026-09-12);
> **D0** = ages 6-12, Grade 3 reading level, fixed (2026-09-13) - the
> audience assumption every string, quiz and the PROFILES.md name-entry
> contract were designed against is now settled, so none of that work needs
> rework; **D8** = (c) `PlayerPrefs` for the mute setting (2026-09-17, see
> §5); **D23** = build the Market now and reverse the save bumps
> (2026-09-16); **D24** = three rulings on v4 profiles and daily jobs
> (2026-09-16), the first of which also closes PR #35's open question 3
> (daily-job coins are ungated). D18-D24 are written out in
> `docs/FEATURE_ISSUES.md` §7. One further decision was taken and is **not
> numbered yet**: Jerry chose **Option C** for the Challenge button's slot on
> the Main Menu (2026-09-16/17) - recorded in full on §3's daily-challenges
> item, needs a register number from Jerry or Nico.
>
> **Still open as of 2026-09-17:** **D1** (Jerry's ratification run - the
> oldest open item in this file), **D2**, **D5**, **D10**, **D11** (the
> credits roster; placeholder names are in the build today), **D13**,
> **D14** (overtaken by events - everything was built pre-defence; it now
> needs a retrospective answer, see `docs/FEATURE_ISSUES.md` §7),
> **D18**-**D22**, plus the five below.

- [ ] **DECISION: Interactive storytelling.** `[S-M]` **MANUSCRIPT**
  Functional Requirement #17, plus Ch. I Purpose and Capabilities.
  - **(a) Reframe what exists.** `QuizAsset.lessonPages` already shows a lesson
    one page at a time before the questions. Give the pages a narrator
    character (the art pack has `speech_bubble`, and `ArtImportSettings` already
    9-slices it) and a name, and the claim is honestly met. `[S]`
    *(a) is now designed in full: the narrators are **Maya and Ben** - the
    existing `kid_helper_*` sprites, reusing the `HelperStore` choice - with
    the speech-bubble lesson-page treatment specced in numbers in `docs/UI.md`
    §6.8 and the voice rules in `docs/LESSONS.md`. Zero new art. The decision
    itself is still Jerry's; only the design cost has already been paid.*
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

- [x] **DECISION: persist the mute setting (D8).** `[S]` `[BETA]`
  > **DECIDED 2026-09-16/17 (Jerry): (c) - `PlayerPrefs`.** Mute is a *device*
  > preference, not a child's progress, so it stays with the tablet rather than
  > following a child between profiles. No `SaveData` change, no schema bump,
  > no migration - which matters now that the schema is already at v4.
  > **Implemented the same day (Kai, `8e4436e` on `feature-mute-and-doc-rot`,
  > unmerged).** `AudioManager` stores the flag under `lgh.audio.muted` with
  > the same key shape and explicit `Save()` as `TipStore` and `HelperStore`
  > (`AudioManager.cs:129` restores it in `Awake`, `:384-385` writes it), and
  > `MasterVolume`'s implicit unmute now routes through `SetMuted` instead of
  > clearing the flag behind its back. Kai declares **no new test** - the
  > feature is `GetInt`/`SetInt` against an engine API and `LGH.Tests.EditMode`
  > is engine-free by design - and **device verification instead: mute,
  > force-close, relaunch silent.** EditMode 569/569, unchanged.
  > *Given a teacher mutes a tablet, when the app is closed and reopened, then
  > it is still muted.* **Met.** §7's ARCHITECTURE.md / AUDIO.md item closed
  > with it in `06c0216`. **Volume stays open** - nothing in the game sets it.
  > *Ticked as a decision that has been answered and built. It is still on an
  > unmerged branch; the merge is step 9 of the order of attack.*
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
- [x] **DECISION: one save per device, or per-child profiles.** `[M]` `[BETA]` **MANUSCRIPT**
  > **DECIDED 2026-09-12 (Jerry): (b) - name entry + per-child profiles**,
  > landing in the same v3 `SaveData` bump as the daily challenges (the
  > GROWTH.md §11.6 argument: on shared tablets, one profile means the second
  > child each day finds Today's Jobs already done, and per-child streak data
  > for the ISO evaluation cannot exist). This unblocks the whole
  > schema-shaped queue - see **The v3 bump** item in section 3. Register:
  > R10 DECIDED, R11 repositioned. One design input is still needed before
  > Kai touches the schema: the **profile data contract** (how many profiles
  > per tablet, how a Grade-3 child enters or picks a name, name length) -
  > asked of Nico in her current brief.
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
- [x] **~~Ship the two-row pre-v3 Settings panel.~~ Shipped, then superseded.** `[S]` `[BETA]`
  **Shipped in PR #28 (`f4ff3cd`, merged 2026-09-15)** - the two-row card
  (mute + the device-wide garden reset with its confirmation) and the §6.3
  Main Menu Settings button, exactly as specified here.
  **Superseded 2026-09-15 by v4-B1 (PR #36, still open):** the panel is now
  **four** rows - Sound, Switch gardener, Start a new garden, and a teacher
  "Gardeners" row behind a 2000 ms hold gate - added as `SettingsRowKind`
  entries (`SettingsScreen.cs:15-20`, rows filled from
  `SampleGardenBuilder.SettingsRows`). **The acceptance criterion held
  exactly**: rows three and four arrived by adding list entries, not by
  relayout. That is worth keeping on the record - it is a cheap, concrete
  maintainability data point for the ISO/IEC 25010 argument in §6.
  > **One correction to how this was handed over (Tala, 2026-09-17).** The
  > branch `feature-settings-panel` @ `f4ff3cd` is **not abandoned work - it
  > is merged.** `git merge-base --is-ancestor f4ff3cd HEAD` returns true on
  > `feature-mute-and-doc-rot`, and `ef5a692` is its merge commit. Nobody
  > should rebase or revive it, but the reason is that **there is nothing in it
  > that is not already in the line**, not that it was dropped. Deleting the
  > branch is safe and is Jerry's call, not mine.
- [x] **Add a Settings panel.** `[S]` `[BETA]`
  **Done, in two steps.** Two rows in PR #28 (merged 2026-09-15); four rows in
  v4-B1 / PR #36 (open on 2026-09-17) - Sound, Switch gardener, Start a new
  garden behind the shared `ConfirmDialog`, and Gardeners behind the 2000 ms
  hold gate. `Scripts/Runtime/Views/SettingsScreen.cs` (the gate constant and
  its "2000, not 3000, and linear" note at `:96`), `GameState.Settings`, and
  the `SettingsButton` on the Main Menu card. The app is now teacher-operable
  and D8's mute answer has somewhere to live.
  *Editor verification of the four-row version rides PR #36's own play-test
  list (its steps 2, 5 and 6) - Jerry, before that PR merges. Ticked here
  because the panel exists and is wired; the unverified part is v4-B1's, and
  it is tracked on the PR.*
  *Written before either shipped:* Today the only setting in the game is the
  HUD mute button. Even a small panel
  (mute, and a "start a new garden" reset) makes the app teacher-operable and
  gives the mute decision above somewhere to live.
  **Now fully specced: `docs/UI.md` §6.9 (Nico, 2026-09-13).** The panel is
  four rows on a **960 x 942** card - mute, per-profile "start a new garden"
  (with the game's one child-facing confirmation), and a teacher "Gardeners"
  row behind a **2000 ms hold** gate - and it is **built from a list, so
  before v3 it drops to two rows and can ship without waiting for the
  schema** - that two-row version is its own item above, blocked on the
  Pick-step tree being committed first (scene-rebuild collision). Her spec is
  unchanged whichever way D8 goes, and argues against mute entering
  `SaveData`.
  **Geometry corrected against §6.3** (the numbers previously quoted here
  were §6's superseded draft): `SettingsButton` is **272 x 132** `button_blue`
  at **(144, -1138)**, glyph 64 - `docs/UI.md:1707`, §6.9 at `:3424`.
  **Build the button in the same change as the panel**, never before it. The
  reset is the one destructive control in the game and owes the child a
  confirmation; profile *deletion* is the teacher's, behind the hold gate
  (PROFILES.md, UI.md §6.9).
- [ ] **Add the teacher roster-entry sentence to Ch. III's Installation and Setup week.** `[S]` `[BETA]` **MANUSCRIPT**
  Register **R14**: `docs/PROFILES.md` §7 has the teacher typing each child's
  name once at setup; if the manuscript's IPO or a use-case diagram shows the
  *child* entering their own name, the two disagree. One sentence in Ch. III,
  and a diagram check. ~~Gated on D0~~ **D0 answered 2026-09-13 (Jerry: ages
  6-12, Grade 3 reading level, fixed)** - the Grade 4-6 flip does not apply,
  the contract is locked, and this is schedulable now: do it alongside the
  consent/assent materials, before the orientation day. Owner: student team.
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

Right now the *maintainability* claim is well supported: **569 EditMode tests**
(Kai's figure at `06c0216`; the number in this paragraph read 95 until
2026-09-17 and is the same drift the XML item below is about) over a
`LGH.Core` that the asmdef's `"noEngineReferences": true` genuinely prevents
from touching `UnityEngine` - verified, and the reference graph
`Tests -> Core <- Runtime <- Editor` is exactly as `docs/ARCHITECTURE.md`
describes. A second, cheaper maintainability datum is now available and worth
citing beside it: §5's Settings panel went from two rows to four by adding
list entries, with **no relayout**, exactly as its acceptance criterion
predicted. *Performance efficiency* still has no evidence at all - PR #32
specifies the profiler run for the tool feedback but no numbers are recorded.

- [x] **Capture a test-run artifact for the manuscript.** `[S]` `[DEFENCE]`
  `docs/test-results/editmode-results.xml` - NUnit 3 XML from
  `-runTests -testPlatform EditMode`, now **95 of 95 passed, 0 failed, 0
  skipped** (regenerated in `ea31306`; the original capture was 70 of 70).
  Regenerate with the command in `docs/SETUP.md`. A Test Runner
  *Stale again as of `63c263a`: the suite is now 117 tests (Kai reports
  117/117) but the committed XML still says 95/95 - Kai deliberately did not
  overwrite a committed, manuscript-cited artifact. New item below.*
  screenshot is still worth taking for the appendix; the XML is the citable
  artefact.
- [ ] **Regenerate `docs/test-results/editmode-results.xml` - the committed capture covers about a sixth of the suite.** `[S]` `[DEFENCE]`
  *Restated 2026-09-17 (Tala); the old title said "now at 130 tests" and that
  is four rounds of work out of date.* The committed artifact still reads
  **95 total / 95 passed / 0 failed**, the figure captured in `ea31306`. The
  suite has since grown through `63c263a` (117), the Pick step (130), LGH-5
  through LGH-12, v4-A, v4-B1 and v4-B2. **Kai's most recent commit message
  (`636bd4e`) reports 474/474 scratch `dotnet test` on `LGH.Core` and
  569/569 Unity EditMode.** Those are Kai's reported numbers, not a capture -
  the citable artifact is the XML, and the manuscript cites the XML.
  *Given the `docs/SETUP.md` command runs in the Unity editor on the merged
  tree, when the XML is regenerated, then `total` equals `passed`, `failed`
  is 0, and the total matches what the Test Runner window shows.*
  Owner: **Jerry (editor run)**. Cheapest `[DEFENCE]` item on the list. Do it
  **after** the v4-B branches merge, not before, or it is stale again the same
  week - and take the Test Runner screenshot for the appendix in the same
  sitting.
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
- [x] **`docs/TECH_STACK.md` - the "Assets" row is wrong.** `[S]`
  **Done in `06c0216` (Kai, 2026-09-17).** The row now credits this project's
  own generated work. Kai also found the **Render pipeline row two above it
  carrying the same CC0 claim** and corrected both; Canva stays, since the
  manuscript names it and it is still the replacement path.
  It said "Kenney.nl / OpenGameArt (CC0) sprites and SFX". Both packs are now
  original, code-generated work (`tools/art/`, `tools/audio/`), which is a
  *stronger* provenance answer for the panel - free credit that was being
  given away.
- [x] **`docs/TECH_STACK.md` - Build row says "min API 23".** `[S]`
  The project is set to 26. See section 1.
- [x] **`docs/TECH_STACK.md` - DOTween is listed as "free, not yet added".** `[S]`
  **Done in `06c0216` (Kai, 2026-09-17): dropped, not added.** It is absent
  from both `manifest.json` and the lock file, six views hand-roll coroutines
  instead, and it is now recorded under *Deliberately excluded* - so it reads
  as a decision rather than an unclaimed third-party dependency in a
  manuscript-facing document.
- [x] **`docs/GROWTH.md` §6 erratum - "no existing test breaks" was wrong.** `[S]`
  Done (Nico, 2026-09-13): a correcting erratum block at `docs/GROWTH.md:~531`
  that corrects rather than quietly repairs - the wrong sentence is left
  standing so the correction has something to correct, and it names the
  generalisable lesson: the audit *query* was wrong (it swept tests that name
  watering, not tests that water in passing), not merely incomplete.
  §6 claims no existing test breaks at the 0.9 water threshold; the audit
  missed `AchievementServiceTests.cs:197`
  (`Tap_RecordsWhatTheChildActuallyDid`), which watered at 0.95. Kai fixed the
  *test crop's data* in `63c263a` (decay 1/1000 -> 1/250), not production
  behaviour. One correcting sentence in §6 keeps the document trustworthy as
  the spec of record. Owner: Nico (her document - not edited by anyone else).
- [x] **`Scripts/Editor/ArtPack.cs` - the class doc references `PlaceholderArt`.** `[S]`
  **Done in `06c0216` (Kai, 2026-09-17).** The dead `see cref` and its
  paragraph are gone; the doc now names `IsBuilt` as the guard that replaced
  the fallback art, and `SampleGardenBuilder` stops with "run git lfs pull"
  rather than building a garden of invisible sprites.
  That system was deleted in `5f238c8`.
- [ ] **Record D0's answer inside `docs/PROFILES.md` and `docs/GROWTH.md` §13.2.** `[S]`
  Both documents state ages 6-12 / Grade 3 as an *open assumption* in their own
  words (PROFILES.md's preamble: "Still assumed, not answered"; GROWTH.md
  §13.2). D0 was answered 2026-09-13 - confirmed as fixed - so each needs its
  one-line update from its author. Owner: Nico (her files; not edited by
  anyone else).
- [x] **`docs/ARCHITECTURE.md` section 8 and `docs/AUDIO.md` - close the mute item once section 5 is decided.** `[S]`
  **Done in `06c0216` (Kai, 2026-09-17),** alongside the implementation in
  `8e4436e`. Both documents now state the decision - `PlayerPrefs`, per §5's
  option (c) - with the device-versus-progress argument and the per-child
  profile case spelled out. It also adds **the one line §5 asked for**:
  `docs/TECH_STACK.md`'s "Not PlayerPrefs" scopes the **Data Tier** (progress
  is JSON in `persistentDataPath`) and is not a ban on device settings, so a
  panelist cannot read the two as a contradiction; the Data Tier row carries
  the same scoping so the two cannot drift apart again.
  **Volume is still open** - AUDIO.md keeps it on the open list because nothing
  in the game sets it. That is a real gap for a classroom of tablets, but it is
  not this item.
  Both previously presented mute as open.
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

## 8. Risk register

*New section, 2026-09-17 (Tala). There was no risk register anywhere in
`docs/` before this - §1's APK item at `:254` cites "risk #4", and there has
never been a numbered list for it to point at. This is that list, and the old
numbering is deliberately not revived: the RK prefix means these rows are the
only ones. It opens with the risks that are live today;
`docs/FEATURE_ISSUES.md` §8's two named risks are carried in by reference
rather than re-scored here.*

**Each row: risk - likelihood - impact - owner - mitigation - escalation
trigger.** Anything that is only a task belongs in §1-§7, not here.

### RK1 - "Today's Jobs" ships 132 tall against our own 140

- **Risk.** GROWTH.md §8.2 specifies the Challenge button at **140** tall.
  What shipped in v4-B2 is **560 x 132** at `(0, -1138)`
  (`SampleGardenBuilder.cs:2115-2126`, sprite `button_orange`; the constants
  are mirrored on `MainMenuScreen` so
  `Tests/EditMode/Content/MenuLayoutTests.cs` can hold one copy of the card
  budget). **Jerry chose this geometry - Option C, 2026-09-16/17** - so the
  miss is a decision with a known cost, not an oversight; §3's
  daily-challenges item records the option in full. On the 7-inch floor device
  it measures **262 x 62 dp** (Kai's measurement, v4-B2). That
  clears Material's 48 dp minimum comfortably, but it is **under this
  project's own 64 dp aim** - and the 64 dp aim, not Material's 48, is the
  number our ISO/IEC 25010 *operability* argument is written against.
- **Likelihood.** Low that a child actually mis-taps a 262 dp-wide row.
  **Certain** that the self-imposed standard is missed - it already is.
- **Impact.** Low on gameplay. **Moderate at the panel**: a standard we set
  ourselves and then quietly missed is a worse answer than one we never set.
- **Owner.** Nico owns the standard; Kai owns the geometry.
- **Mitigation.** The 132 was a deliberate, defensible choice, not a slip:
  132 is the size ladder's secondary-wide button, and a lone 140-tall button
  sitting among 132s would read as a layout error to a child and to a panelist
  both. Two honest ways to close it:
  **(a) recommended** - accept 132 and put one line in GROWTH.md §8.2 changing
  140 to 132 *with the reason*, so the spec and the build agree and the
  reasoning is on record; **(b)** raise the whole secondary-wide tier to 140,
  which is a menu-card relayout and re-measurement of every row - not `[S]`.
  Either way, say in the ISO write-up that the aim is 64 dp, that this control
  is 62, and why.
- **Escalation trigger.** Any beta child mis-taps this row in observation,
  **or** the size ladder ever gains a genuine 140-tall wide button - at that
  point 132 stops being "the ladder" and becomes an exception, and (b) is the
  only honest answer left.

### RK2 - `EconomyEnabled` is on, and nothing owns turning it off

- **Risk.** `EconomySettings.EconomyEnabled` is a `const` in `LGH.Core` and
  it is **on**. D23.3 says turning it off is a **required step before the
  evaluated beta build** if D22's recommendation still stands. That step is
  currently written down in exactly one place - a decision paragraph in
  `docs/FEATURE_ISSUES.md` §7 - and appears in no checklist, no gate plan and
  no build note.
- **Likelihood.** High. It is one line that nobody is named on.
- **Impact.** High. The build 25 children and 5 teachers rate would contain a
  shop, a market and tool tiers that the approved manuscript does not
  describe, which converts **R15-R17 from Recommendations-chapter paragraphs
  into pre-beta manuscript edits**, and invites the question "which build did
  your evaluation actually measure?".
- **Owner.** Jerry decides (D22); Kai flips the switch and rebuilds the scene
  (`SampleGardenBuilder` branches on it - see `:863-868`).
- **Mitigation.** Now step 12 of the order of attack below. A test already
  asserts that off equals today's behaviour, so the flip is verifiable rather
  than hopeful.
- **Escalation trigger.** Any beta APK is produced without its build note
  stating the switch state. The state, not the intention, is the evidence.

### RK3 - the pre-filled Alpha and Beta testing tables

Standing, unchanged, and still the highest-risk item in the manuscript.
Both Ch. III tables are written in past tense with every row **Passed**.
Owner: the student team. Details and the two honest fixes are in §4's last
item; register entry **R1** in `docs/MANUSCRIPT_REVISIONS.md`. **Escalation
trigger:** none needed - it is already escalated, and it stays at the top of
this register until the rows are either run or blanked.

### RK4 - scope expansion, and evaluated-build vs defence-build

The two risks named in `docs/FEATURE_ISSUES.md` §8. Both have stopped being
hypothetical: **LGH-1 through LGH-12 were all built and merged pre-defence**,
against D14's recommendation that the build issues wait until after it.
Owner: Jerry (D14). **Mitigation:** none available retrospectively - what is
left is to answer D14 as a record of what was chosen, and to control the
consequence through D22 and RK2. **Escalation trigger:** already fired;
carried here so it is not quietly dropped.

---

## Suggested order of attack

*Rewritten 2026-09-17 (Tala). Steps 3-7 of the previous version described a
world in which the v3 bump had not happened. It has happened twice, and in the
opposite order to the one that list assumed (D23). Finished steps are kept,
struck through, so the sequence still reads as a record rather than a plan
that quietly edited its own past.*

1. ~~**Section 0 in full**~~ **Done.** The pack is back, the blob is split, and
   the normalize flag is off on all 20 clips.
2. ~~**Section 1**~~ **Effectively done.** Settings, the APK, the two-tablet
   install and both DECISIONs are closed. Only `app_mark` beside the wordmark
   is still open (D13), and it is `[S]`, not `[ALPHA]`.
3. ~~**Jerry first: the D1 verification run and a fresh APK.**~~ **Still not
   done - and it is now the oldest open item in this file.** It was overtaken,
   not closed: D23.2 found another way to capture the migration fixture, so
   every merged PR since `63c263a` and both schema bumps have been built on
   growth numbers nobody has ratified in a Play run. ~40 minutes, zero agent
   time. **Do it before the beta APK is built, not after.**
4. ~~**In parallel - Kai: Pick step + quizzes; Nico: Settings spec, erratum,
   profile contract.**~~ **Delivered and merged.**
5. ~~**Code-only fixes that can start now.**~~ **Done.** `case
   GameState.Garden` is at `GardenScreen.cs:277`; the badge-row clamping fix
   is `a16995d` / PR #29. The live glance at the Badges panel that the fix was
   supposed to wait for was never recorded - see §3.
6. ~~**The two-row pre-v3 Settings panel.**~~ **Shipped in PR #28 and already
   superseded** by v4-B1's four-row panel. Its "rows by list entry, not
   relayout" criterion held.
7. ~~**Then the v3 bump.**~~ **Done, in reverse (D23).** v3 carried the economy
   (LGH-8, PR #30, merged 2026-09-15); v4 carried per-child profiles and
   daily-job data (v4-A, PR #35, merged 2026-09-16). **One passenger never
   boarded either bump: `CropDefaults` into `LGH.Core` (§2), still gated on
   D1.** It is the only piece of the old plan still outstanding.

**From here - the live queue as of 2026-09-17:**

8. **Merge the v4-B tail, and let nothing else touch `Garden.unity` until it
   lands.** PR #36 (v4-B1, profile picker + teacher mode) is open; **v4-B2
   (Challenge panel, "Today's Jobs") is committed on
   `feature-v4b2-challenge-panel` with no pull request at all.** Both carry a
   scene rebuild. Two unmerged scene regenerations in one tree is §0's lesson
   again; three would be a merge nobody can review. Jerry: review #36 against
   its own play-test list, then open and merge v4-B2, then play the Challenge
   panel (the steps are on §3's challenges item).
9. **The mute setting - D8 answered (c) `PlayerPrefs` - built, not merged.**
   `8e4436e` (the implementation, device-verified by Kai: mute, force-close,
   relaunch silent) and `06c0216` (the doc close-out, plus two TECH_STACK rows
   and the `ArtPack` doc) are on `feature-mute-and-doc-rot`. Four §7 items and
   one §5 decision close when this merges. **Volume is still unset by anything
   in the game** - a separate, unraised question for a room of tablets.
10. **Close GitHub issues #9 and #11.** Their code merged in PRs #31 and #33 on
    2026-09-15; the other ten LGH issues are already closed. Two
    `gh issue close` calls - Jerry's to make, not an agent's. See
    `docs/FEATURE_ISSUES.md` §9 for the full delivery table.
11. **Jerry's ratification run (step 3), then immediately regenerate
    `docs/test-results/editmode-results.xml`** (§6). The committed artifact
    says 95/95 against Kai's reported 569/569. Take the Test Runner screenshot
    in the same sitting.
12. **Before any beta APK: answer D22 and set `EconomyEnabled` accordingly**,
    then state the switch's value in the build note. Risk **RK2** in §8. This
    is the one step that decides whether R15-R17 are Recommendations-chapter
    paragraphs or pre-beta manuscript edits.
13. **Section 4 decisions, as a team, in one sitting.** Still cheap to decide,
    still expensive to defer, and the list has grown: **D1, D2, D5, D10, D11,
    D13, D14, D18-D22** plus §4's five. Every "revise" answer has a manuscript
    deadline. The sitting is prepared: GROWTH.md §11,
    `docs/MANUSCRIPT_REVISIONS.md`, and `docs/FEATURE_ISSUES.md` §7.
    **D11 is the one with a build consequence** - `[Team member 2]`,
    `[Team member 3]` and `[Adviser]` are literal strings in the credits
    panel today.
14. **Sections 5 and 6 in parallel** with the beta scheduling. Section 5's
    remaining items are logistics (consent, orientation, the ISO instrument,
    the one-child dry run), which are the student team's and do not compete
    with Kai or Nico for machine time.
15. **Section 7** whenever someone is blocked on something else.
16. **Post-beta: Economy & Progression.** ~~Recommended post-beta (D14)~~
    **overtaken: LGH-1 through LGH-12 are all delivered**, built and merged
    pre-defence, with ten of the twelve issues closed. What remains of D14 is
    the release question (D22, step 12) and the manuscript consequence
    (R15-R17). Rationale, the blocked-by graph and decisions D14-D24 stay in
    `docs/FEATURE_ISSUES.md`.
