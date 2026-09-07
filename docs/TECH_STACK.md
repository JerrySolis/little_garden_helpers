# Tech Stack — Little Garden Helpers

The manuscript (*Chap 1-3 Manuscript REVISED*, Ch. II Technical Background and
Ch. III Software Requirements) already commits this project to **Unity + C#**.
Everything below is the concrete stack around that commitment. Any change to a
row marked **locked** means revising the manuscript before the defense.

## Choices

| Layer | Choice | Why |
|---|---|---|
| Engine | Unity **6000.6.0f1** (Unity 6.6) | **Locked** by Ch. II. This exact version is pinned in `ProjectSettings/ProjectVersion.txt`; everyone must install the same one. |
| Render pipeline | URP **17.6.0** with the 2D Renderer | Art comes from Canva and free CC0 assets; target is low-end Android tablets; team is three people. 2D is the honest fit. |
| Language | C# | **Locked** by Ch. II. |
| IDE | Visual Studio Community 2022, "Game development with Unity" workload | **Locked** by Ch. III. On a 4 GB machine, VS Code + C# Dev Kit is the lighter substitute. |
| Input | Input System **1.20.0** | Ch. I Scope claims both mobile and computers; this unifies touch and mouse in one binding set. |
| UI | uGUI **2.6.0** (TextMeshPro ships inside it), plus DOTween (free, not yet added) | Readable child-facing UI; DOTween handles the bouncy feedback without hand-written tween math. |
| Content authoring | ScriptableObjects (`PlantDefinitionAsset`, quiz banks, lessons, achievements) | Teammates add crops and quiz items in the Inspector — no code, no database. |
| Data Tier | JSON via `JsonUtility` → `Application.persistentDataPath`, with `schemaVersion` | Satisfies the Data Tier in the Ch. III three-tier diagram. Not PlayerPrefs. |
| Testing | Unity Test Framework **1.8.0**, EditMode tests against `LGH.Core` | Makes the Alpha Testing table and the ISO 25010 *maintainability* claim defensible with evidence. |
| Build | Android APK, **Mono** backend for dev builds, min API 23; Windows standalone for the "computers" claim | IL2CPP is painful on 4 GB RAM and is only required for Play Store distribution. |
| Version control | Git + GitHub, Git LFS for art/audio, UnityYAMLMerge | Three people sharing a Unity project without version control is the single largest project risk. |
| Assets | Kenney.nl / OpenGameArt (CC0) sprites and SFX; plain Unity `AudioSource` | No middleware, no licensing questions at the defense. |

## Deliberately excluded

Addressables, analytics, multiplayer, AI, and any cloud backend. Ch. I
Limitations explicitly excludes multiplayer and advanced AI, and states the core
gameplay is standalone with internet needed only "if such services are
implemented." Keep v1 offline.

If the panel insists on a named database, the answer is **SQLite** for the Data
Tier. If they insist on cloud sync, that is a **phase-2** answer (Unity Cloud
Save or Firebase) — not something to build now.

## Architecture

The Ch. III three-tier architecture maps onto assemblies:

| Tier (manuscript) | Assembly | Contains |
|---|---|---|
| Application Tier | `LGH.Core` | Growth simulation, quiz validation, reward calculation, save schema. **No engine reference at all** — plain C#, unit-testable, and portable across Unity versions. |
| Presentation Tier | `LGH.Runtime` | MonoBehaviours, ScriptableObjects, file I/O. Thin — it displays and persists, it does not decide. |
| — | `LGH.Tests.EditMode` | NUnit tests over `LGH.Core`. |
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
3. **The repository path contains a space** (`Capstone - Miles`). This has
   historically tripped Gradle/NDK during Android builds. If the first APK build
   fails on a path error, that is the first suspect; moving the repo is a
   two-minute fix at that point.
4. **Unity 6.6 is what is installed, and it may not carry the LTS badge.** The
   recommendation was "Unity 6 LTS." Check Unity Hub: if 6000.6 is not marked
   LTS, its support window is shorter than the two years assumed above. That is
   acceptable for a capstone that ships once, but do not claim "LTS" in the
   manuscript unless Hub actually says so.
5. **Android Build Support is not installed yet.** The editor currently has only
   WebGL and Windows Standalone playback engines, so the manuscript's primary
   deployment target cannot be built. Add it via Unity Hub → Installs → ⚙ on
   6000.6.0f1 → Add modules → Android Build Support + OpenJDK + Android SDK &
   NDK Tools.
