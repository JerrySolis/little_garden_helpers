# The sound pack

Little Garden Helpers makes its own sound. Every clip is synthesised in code
and written as a 16-bit PCM WAV, so the whole pack is version-controlled,
diffable, and reproducible — re-running the build on any machine produces
byte-identical output.

That is the same argument as the sprite pack in [ART.md](ART.md), and it is the
reason the pack exists at all: a folder of downloaded clips is a licence
question and a provenance question, and neither has a good answer in a
capstone defence. Code that generates the clips has both.

> **What this is not.** These are synthesised tones, band-limited noise and
> generated melodies, not recorded or performed music. They are a complete,
> coherent, shippable set for a capstone build, and each one is deliberately
> easy to replace with a real recording — drop your file beside the id in
> `Sounds.asset` and the generated one is never loaded again.

## Where things live

| What | Where |
| --- | --- |
| Clip WAVs (what the game loads) | `src/LittleGardenHelpers/Assets/_Project/Audio/<Group>/` |
| Machine-readable index, with every clip's measurements | `audio/sound-pack.json` |
| The generator | `tools/audio/` |
| The id → clip mapping | `Scripts/Editor/SoundContent.cs` |
| Import settings | `Scripts/Editor/AudioImportSettings.cs` |

The WAVs are **committed** (through Git LFS, like all the project's binaries).
A teammate who only wants to open the project needs `git lfs pull` and nothing
else. Node is only needed to *change* a sound.

`tools/audio` has **no dependencies at all** — the WAV encoder is 40 lines in
`lib/wav.mjs`. There is no `npm install` step, which matters on the 4 GB dev
machine.

## What is in it

20 clips, in four groups.

- **Music** (4) — `music_morning`, `music_sunny`, `music_breeze`,
  `music_evening`. Eight-bar beds, 26.7 s each, all in F major at 72 BPM. The
  game shuffles them.
- **Ui** (5) — `ui_tap`, `ui_back`, `ui_confirm`, `ui_seed`, `ui_panel`.
- **Ambience** (4) — `amb_garden_loop` (the 20 s outdoor bed) plus
  `amb_bird_a`, `amb_bird_b` and `amb_breeze`, which the game fires at
  randomised intervals over the bed.
- **Garden** (7) — `sfx_plant`, `sfx_water`, `sfx_weed`, `sfx_harvest`,
  `sfx_answer_correct`, `sfx_answer_wrong`, `sfx_badge`.

## Rebuilding

```sh
cd tools/audio
node build-audio.mjs            # rebuild every clip
node build-audio.mjs music      # rebuild only clips matching "music"
node build-audio.mjs Ui         # ...or a whole group
```

Then, **in this order**, in Unity:

1. **Little Garden Helpers → Apply Audio Import Settings**
2. **Little Garden Helpers → Create Sound Library**

The first gives every clip the settings its group needs (see below). The second
points each `SoundId` at its clip. Neither is optional after a first-time
generate: the WAVs and the scripts arrive in the same asset refresh, so the
automatic first-import hook cannot be relied on for that one run.

The build only ever writes files; it never deletes. If you rename a clip, the
old WAV and its `.meta` stay behind until you delete them by hand.

### Reading the build output

Nobody running the build can hear it, so it measures every clip instead:

```
  music_morning       Music      26.67s  44100Hz   2297 KB  peak   -9.0 dB  rms  -23.2 dB  seam 0.00003 vs 0.04075 ok
```

- **peak / rms** — how loud, and how spiky. Every clip in a group is normalised
  to the same peak, so nothing can be accidentally louder than its neighbours.
- **seam** *(loops only)* — the jump in the waveform across the loop point,
  against the largest jump anywhere else in the clip. If the first number is
  smaller than the second, the loop point is indistinguishable from any other
  sample boundary and there is no click. `CHECK` means look at it.
- The build **fails** if any clip reaches full scale.

Byte-identical rebuilds assume the same major version of Node — the same
caveat `tools/art` carries for its renderer.

## How the style holds together

Three rules do almost all the work.

1. **One palette.** `tools/audio/lib/palette.mjs` is the only file allowed to
   contain a frequency, a tempo, an envelope time or a level. A clip that needs
   a new sound gets a *named* entry there first. This is the direct twin of the
   hex-code rule in the sprite pack.

2. **One key, one scale.** Everything is in F major, and every melody — in the
   music, in the interface, even the birds — is drawn from the **major
   pentatonic** scale. That scale contains no semitone and no tritone, so no
   two notes from it can sound harsh together, in any order, over any of the
   four chords. It is what makes a *generated* melody safe to put in front of a
   class, and it is why a bird calling over a music bed sounds like part of the
   garden instead of an accident.

3. **Nothing bright.** Every instrument is a stack of sine partials, none above
   the 4th harmonic and none of them loud. All noise is band-limited by a named
   entry in the palette's `NOISE` table — there is no raw white noise anywhere
   in the pack. This is a classroom of nine-year-olds on tablet speakers.

Beyond that: slow tempo, sparse melodies with a lot of rest, peaks 9 dB or more
below full scale, and the ambience bed another 11 dB below that.

Two decisions worth knowing about:

- **A wrong answer does not punish.** `sfx_answer_wrong` is two soft notes
  falling, not a buzzer, and it is the quietest melodic sound in the pack.
  Twenty-four other children can hear it.
- **Loops are seamless by construction.** Music beds are rendered three seconds
  past their end and that tail is folded back onto the start, so the bell struck
  in the last bar is still ringing when the loop comes round. The ambience bed
  is noise and has no tail to fold, so it cross-fades its last 2.5 s over its
  first instead.

### Adding a clip

Add an entry to the relevant module in `tools/audio/clips/`, returning
`{ name, group, note, sampleRate, loop, render }`. Compose `render` from the
primitives in `lib/synth.mjs` rather than writing an oscillator, and take every
number from the palette. Then:

1. `node build-audio.mjs <name>`
2. a constant in `SoundId` (`Scripts/Runtime/Data/SoundLibrary.cs`)
3. a line in `SoundContent.ClipPaths`
4. **Apply Audio Import Settings**, then **Create Sound Library**

**Never use `Math.random`.** Every random choice comes from `rng(clipName)` in
`lib/synth.mjs`. One `Math.random` and rebuilds stop being byte-identical, and
every rebuild then churns a multi-megabyte Git LFS object.

## How Unity picks it up

`AudioImportSettings` gives every clip under `Assets/_Project/Audio/` the
settings for its kind. There are exactly two, and the choice is memory:

| Kind | Load type | Format | Why |
| --- | --- | --- | --- |
| `music_*`, `amb_garden_loop` | **Streaming** | Vorbis, q 0.7 | Long and looping. Read from disk a buffer at a time, so length costs disk, not RAM. |
| everything else | **Decompress On Load** | ADPCM | Short, and hit constantly. Must never pay a decode when a child taps. |

Everything is forced to **mono** — this is a phone game through a tablet
speaker, and stereo would double both numbers for nothing — and the importer's
**Normalize** flag, which rides along with Force To Mono, is switched off. That
flag peak-normalises the clip on import, which would flatten every level
relationship the pack sets on purpose: the ambience bed is 11 dB below the
music because it is meant to sit *under* it.

To check the settings actually landed, open a `.wav.meta` in a text editor.
A music bed should read `loadType: 2` (Streaming), `compressionFormat: 1`
(Vorbis), `loadInBackground: 1`, `preloadAudioData: 0`, `normalize: 0`. A
one-shot should read `loadType: 0` (Decompress On Load), `compressionFormat: 2`
(ADPCM), `preloadAudioData: 1`. Unity's own defaults are `loadType: 0`,
`compressionFormat: 1`, `normalize: 1` — which is what you get if you generate
the pack and skip the menu item, and it costs about 9 MB of RAM.

Like the sprite postprocessor, the automatic pass only fires on an asset's
**first** import, so your own Inspector tweaks survive a reimport.
**Little Garden Helpers → Apply Audio Import Settings** is the manual escape
hatch that forces the defaults back onto everything. It now reads every
`.meta` back off disk afterwards and logs an error naming the files if any of
them still says `normalize: 1`, so you do not have to take its word for it.

> **If you ever need to reach another importer setting Unity does not expose
> to script:** the name in the `.meta` is not the name `SerializedObject`
> wants. Unity strips the `m_` prefix and lower-cases the first letter when it
> writes a `.meta`, so the field the file calls `normalize` is `m_Normalize` to
> `FindProperty` — which returns `null` rather than throwing on a name that
> does not exist. That silently did nothing here for two rewrites. Print
> `new SerializedObject(importer).GetIterator()` once and read the real names.

### What it costs

Measured from the generated pack. This is the number that matters on the
i3 / 4 GB floor and on a low-end Android tablet.

| Group | Clips | On disk (WAV, LFS) | Resident in RAM |
| --- | ---: | ---: | ---: |
| Music | 4 | 9 188 KB | *streamed* |
| Ui | 5 | 108 KB | 108 KB |
| Ambience | 4 | 1 904 KB | 181 KB |
| Garden | 7 | 297 KB | 297 KB |
| **Total** | **20** | **11 497 KB** | **586 KB** |

Two things are doing the work there. The four music beds and the ambience bed
are 96% of the bytes on disk and **none** of the resident memory. And every
one-shot is generated at 22.05 kHz rather than 44.1 kHz, which halves what it
costs in RAM for material that has nothing above 11 kHz in it anyway.

The disk figure is the *source* WAV, which is what Git LFS stores. The Android
build carries the Vorbis and ADPCM re-encodes instead, which are far smaller.

**Little Garden Helpers → Log Audio Memory** prints the same table measured
from the imported clips, for when you want the number rather than this page's
copy of it.

## Music, ambience and mute at runtime

`AudioManager` (`Scripts/Runtime/Managers/`) owns three groups of
`AudioSource` and they never borrow from each other: one for music, one for
ambience, and a fixed pool of four for effects. A bird is not worth stealing a
voice from a child's tap.

- **The playlist** picks a random track that is never the one just played, and
  books the next change on `AudioSettings.dspTime` — the audio clock, not the
  frame clock. Nothing polls `isPlaying`. The per-frame cost is two
  comparisons, and `Update` switches itself off entirely if there is no audio
  at all.
- **The ambience bed** loops on its own source, with a bird or a breeze mixed
  over it every 9–26 seconds. Those intervals are randomised so the garden
  never ticks.
- **Mute** is the speaker button in the HUD, and the Sound row in Settings.
  It is **remembered on the device** — see below.

A missing clip still plays silently and logs nothing. That contract has not
changed now that the pack exists: a clone without `git lfs pull` gets a silent
game, not a console full of warnings.

## Mute is remembered — decided 2026-09-17

**Decision (Jerry): option (c), `PlayerPrefs`.** `NEXT_TASKS.md` §5 put three
options on the table; this is the one taken. A teacher mutes a tablet once and
it stays muted through every launch after it.

| | |
| --- | --- |
| Where | `PlayerPrefs`, key `lgh.audio.muted`, stored as `0` or `1` |
| Default | `0` — a tablet that has never been muted starts with sound on |
| Restored | `AudioManager.Awake`, into `_muted` and `AudioListener.volume` |
| Written | `AudioManager.SetMuted`, with an explicit `PlayerPrefs.Save()` |
| Schema | **unchanged.** No `schemaVersion` bump, no migration |

### Why the device and not the save file

**Mute is a device preference, not a child's progress.** That distinction was
always the argument, and v4's per-child profiles made it concrete: a save-file
setting travels with the child. Two children share a tablet at the back of a
classroom; one of them mutes it because the teacher is talking. If mute lived
in `SaveData`, switching to the second profile would bring the sound back in
the middle of the lesson, and the first child would carry silence with them to
whatever tablet they sit at tomorrow. Neither is what anybody meant by "mute".

So mute stays with the tablet. `TipStore` and `HelperStore` make the same call
for the same reason, and the cost of the alternative was real: a `schemaVersion`
bump, a migration and a test that loads the old shape, all to get the wrong
behaviour.

### "Not PlayerPrefs" in TECH_STACK.md is not a contradiction

`docs/TECH_STACK.md`'s Data Tier row says **Not PlayerPrefs**. That is a
statement about **the Data Tier** — the child's progress is JSON in
`Application.persistentDataPath`, versioned and migrated, which is what the
Ch. III three-tier diagram requires and what the panel will ask about. It is
not a ban on device settings. Mute is not progress: losing it costs one tap,
not a garden. Both statements are true at once, and the row now says so.

### What is still not stored

**Volume.** `AudioManager.MasterVolume` is session-only, because nothing sets
it — there is no volume slider in the game. If one ever ships, "what does
unmute restore to" becomes a real design question, and that is the point to
decide whether volume is stored too.

### Restoring before the first sound

The restore happens in `Awake`, not `Start`, and that ordering is the whole
point of the feature: a muted tablet must not make a noise on launch. Nothing
can beat it. `Loading.unity` has no `AudioManager` at all and is silent by
design; the generated scenes carry no `AudioSource` of their own at all — every
one in the game is built by `AudioManager` itself with `playOnAwake` off — and
`AudioManager.Play`
is a no-op before `Instance` exists. The listener volume is therefore already
correct before the first frame of the garden draws.

## Licence

The pack is original work for this project, generated by
`tools/audio/build-audio.mjs`. It carries no third-party asset licence and
nothing in it needs attribution in the build.
