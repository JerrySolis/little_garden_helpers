# Tech Stack — Little Garden Helpers

The manuscript (*Chap 1-3 Manuscript REVISED*, Ch. II Technical Background and
Ch. III Software Requirements) already commits this project to **Unity + C#**.
Everything below is the concrete stack around that commitment. Any change to a
row marked **locked** means revising the manuscript before the defense.

## Choices

| Layer | Choice | Why |
|---|---|---|
| Engine | Unity **6000.6.0f1** (Unity 6.6) | **Locked** by Ch. II. This exact version is pinned in `ProjectSettings/ProjectVersion.txt`; everyone must install the same one. |
| Render pipeline | URP **17.6.0** with the 2D Renderer | Art is the project's own flat 2D pack, replaceable one PNG at a time by something drawn in Canva; target is low-end Android tablets; team is three people. 2D is the honest fit. |
| Language | C# | **Locked** by Ch. II. |
| IDE | Visual Studio Community 2022, "Game development with Unity" workload | **Locked** by Ch. III. On a 4 GB machine, VS Code + C# Dev Kit is the lighter substitute. |
| Input | Input System **1.20.0** | Ch. I Scope claims both mobile and computers; this unifies touch and mouse in one binding set. |
| UI | uGUI **2.6.0** (TextMeshPro ships inside it) | Readable child-facing UI. The bouncy feedback is short coroutines in the views themselves — no tween library. |
| Content authoring | ScriptableObjects (`PlantDefinitionAsset`, quiz banks, lessons, achievements) | Teammates add crops and quiz items in the Inspector — no code, no database. |
| Data Tier | JSON via `JsonUtility` → `Application.persistentDataPath`, with `schemaVersion` | Satisfies the Data Tier in the Ch. III three-tier diagram. **Not PlayerPrefs** — meaning *the child's progress* is never PlayerPrefs. Device settings that are not progress (mute, which tip was on screen, which helper greeted last) do use it; see [AUDIO.md](AUDIO.md). |
| Testing | Unity Test Framework **1.8.0**, EditMode tests against `LGH.Core` | Makes the Alpha Testing table and the ISO 25010 *maintainability* claim defensible with evidence. |
| Build | Android APK, **Mono + ARMv7** for dev builds and **IL2CPP + ARM64** for the beta build, **min API 26**, target API 36, **debug-signed**; Windows standalone for the "computers" claim | IL2CPP is painful on 4 GB RAM (10-20 min vs 36 s), so it is reserved for the build handed to beta participants, where a 32-bit-only APK would risk not installing on a 2023+ device at all. Debug-signing is accepted deliberately: side-loaded by hand, never Play Store. Both decided 2026-09-12. |
| Version control | Git + GitHub, Git LFS for art/audio, UnityYAMLMerge | Three people sharing a Unity project without version control is the single largest project risk. |
| Assets | **Original, code-generated packs**: sprites from SVG sources via `tools/art/build-art.mjs`, sounds synthesised by `tools/audio/build-audio.mjs`; both committed through Git LFS. Plain Unity `AudioSource`, no middleware | Every sprite and every clip is this project's own work, reproducible from committed code — so the provenance question at the defense has an answer stronger than a licence file: *we generated it, here is the generator*. No third-party asset licence, nothing to attribute in the build. See [ART.md](ART.md) and [AUDIO.md](AUDIO.md). |

## Deliberately excluded

Addressables, analytics, multiplayer, AI, and any cloud backend. Ch. I
Limitations explicitly excludes multiplayer and advanced AI, and states the core
gameplay is standalone with internet needed only "if such services are
implemented." Keep v1 offline.

**DOTween is not in the project**, and this table no longer lists it. Every
animation the game has — the button bounce, the toast, the loading bar, the
helper fade — is a short coroutine in the view that owns it, and there are six
of those. Adding DOTween is still a reasonable future decision, but it is a
*package* decision with an import cost on the 4 GB dev machine, taken when
something needs it; a third-party dependency listed in a manuscript-facing
document and never imported is a claim the panel can check and find false.

If the panel insists on a named database, the answer is **SQLite** for the Data
Tier. If they insist on cloud sync, that is a **phase-2** answer (Unity Cloud
Save or Firebase) — not something to build now.

## Architecture

The Ch. III three-tier architecture maps onto assemblies:

| Tier (manuscript) | Assembly | Contains |
|---|---|---|
| Application Tier | `LGH.Core` | Growth simulation, quiz validation, reward calculation, save schema. **No engine reference at all** — plain C#, unit-testable, and portable across Unity versions. |
| Presentation Tier | `LGH.Runtime` | MonoBehaviours, ScriptableObjects, file I/O. Thin — it displays and persists, it does not decide. |
| — | `LGH.Tests.EditMode` | NUnit tests over `LGH.Core`. Engine-free, so it also compiles and runs outside Unity. |
| — | `LGH.Tests.Content` | NUnit tests over the shipped assets in `Resources/Content/` — needs `LGH.Runtime` to read a ScriptableObject, which is why it is not folded into `LGH.Tests.EditMode`. |
| — | `LGH.Editor` | Editor-only tooling: generates the crop assets, starter quiz, badges and sound library, the plot prefab and the garden scene. Never ships in a build. |

Keeping the rules out of MonoBehaviours is what allows the growth model to be
tested in milliseconds instead of by waiting real hours for a plant to grow.

## Growth model (decided, not deferred)

Ch. I requires "time-based gardening mechanics that simulate real-world plant
growth cycles," and that plants "require proper care… before they can fully
mature." Two consequences that shape the save format:

1. **Growth runs on the wall clock, not frame time.** Each plant stores
   `LastTickUnix`; on load and on resume, `GrowthSimulator.Advance` integrates
   the whole absence at once. A plant keeps growing while the app is closed.
2. **Growth only accrues while the plant is watered and not choked by weeds.**
   A naive "elapsed time → stage" model would make watering decorative, which
   contradicts the manuscript. Catch-up is therefore piecewise: growth counts
   until whichever comes first — the water runs dry, weeds hit the stall
   threshold, or the window ends.

A clock moved backwards never rewinds progress; it re-anchors and skips the tick.

## Save-format constraints

`JsonUtility` silently drops properties, dictionaries, and `DateTime`. The save
DTO therefore uses only public fields, primitives, `List<T>`, and
`[Serializable]` classes, with all times as `long` Unix seconds. Writes go to a
temp file, then the previous save is copied to `.bak`, then the temp replaces the
live file — a tablet losing power mid-save costs at most one session.

## Known doc inconsistencies to resolve

1. **Ch. III specifies i3 / 4 GB RAM**; Unity's own recommendation is 8 GB.
   Either revise that line or accept a slow editor. A panelist may catch it.
2. **Ch. III lists Android Studio as required.** It isn't — Unity Hub's Android
   Build Support module bundles the JDK, SDK, and NDK. Keep the listing if it
   helps the manuscript, but know it is optional.
3. ~~**The repository path contains a space.**~~ **Closed - it does not matter
   here.** The repo now lives at
   `C:\Users\My PC\source\repos\Game development\little_garden_helpers`, with
   **two** spaces, and the first Android APK built cleanly through the bundled
   Gradle 9.1 and OpenJDK. The warning came from older Gradle/NDK versions.
   Nobody needs to move the repo; doing so would invalidate every path in these
   docs for no gain.
4. **Unity 6.6 is what is installed, and it may not carry the LTS badge.** The
   recommendation was "Unity 6 LTS." Check Unity Hub: if 6000.6 is not marked
   LTS, its support window is shorter than the two years assumed above. That is
   acceptable for a capstone that ships once, but do not claim "LTS" in the
   manuscript unless Hub actually says so.
5. ~~**Android Build Support is not installed yet.**~~ **Resolved.**
   `Editor/Data/PlaybackEngines/` now holds `AndroidPlayer` alongside
   `WebGLSupport`, `iOSSupport` and `windowsstandalonesupport`, and the bundled
   SDK carries `platforms/android-34`, `android-36` and `android-37.0`.
6. **The manuscript says min API 23; the project builds min API 26.** The code
   is the one that is enforced, so this row now reads 26 — but it is a real
   narrowing, not a typo: it drops Android 6.0 and 7.x, which is the vintage of
   a donated school tablet. Either the manuscript is revised to 26, or somebody
   deliberately lowers `AndroidMinSdkVersion` and re-tests. Note that dropping
   below 26 also changes the launcher icon: adaptive icons are the only kind
   Unity offers at 26+, and below that Android wants the legacy square as well.
