using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;

namespace LGH.EditorTools
{
    /// <summary>
    /// Gives every clip under Assets/_Project/Audio the import settings its
    /// group needs, the moment it is imported.
    ///
    /// This is not housekeeping. Audio import settings are where a mobile game
    /// spends or saves megabytes of RAM, and this project's floor is a 4 GB
    /// machine and a low-end Android tablet. Left on Unity's defaults, every
    /// music bed would be decompressed into memory at load - four tracks at
    /// 26 seconds each, sitting in RAM for the whole session, to play one at a
    /// time.
    ///
    /// So there are exactly two settings, chosen by what the clip is for:
    ///
    ///   Long and looping (music, the ambience bed)
    ///     Streaming + Vorbis. Read from disk a buffer at a time, so a track's
    ///     length costs disk, not RAM. A stream costs some CPU and a file
    ///     handle per playing clip - which is why only three clips in the whole
    ///     pack get this, and only one of each is ever playing.
    ///
    ///   Short one-shots (every tap, every splash, every bird)
    ///     Decompress On Load + ADPCM. These are hit constantly and must never
    ///     pay a decode when a child taps. They sit in RAM as PCM, which is
    ///     affordable precisely because they are short - see Log Audio Memory.
    ///
    /// Everything is forced to mono. This is a phone game played through a
    /// tablet speaker; stereo would double both numbers for nothing.
    ///
    /// Like ArtImportSettings, the automatic pass only touches an asset on its
    /// FIRST import. After that the file's settings belong to whoever is
    /// working on it - and Apply Audio Import Settings below is the manual
    /// escape hatch that forces the defaults back.
    /// </summary>
    public class AudioImportSettings : AssetPostprocessor
    {
        private const string AudioRoot = "Assets/_Project/Audio/";

        /// <summary>
        /// Clips that are streamed rather than held in memory, on top of
        /// everything named "music_*".
        ///
        /// The ambience bed is twenty seconds long and never stops, which makes
        /// it a music track in everything but name.
        /// </summary>
        private static readonly HashSet<string> AlsoStreamed = new() { "amb_garden_loop" };

        private static bool IsStreamed(string name) =>
            name.StartsWith("music_") || AlsoStreamed.Contains(name);

        /// <summary>
        /// Vorbis quality for the streamed clips. 0.7 is transparent for soft,
        /// band-limited material like this and roughly a tenth of the WAV.
        /// </summary>
        private const float VorbisQuality = 0.7f;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot)) return;

            // importSettingsMissing is true only before the .meta exists, i.e.
            // the very first time Unity sees this file.
            if (!assetImporter.importSettingsMissing) return;

            Apply((AudioImporter)assetImporter);
        }

        /// <summary>
        /// Forces these settings back onto every clip under Audio/, including
        /// files that already have a .meta.
        ///
        /// Run this after generating the pack with tools/audio. The automatic
        /// pass above cannot be relied on for that first run: the WAVs and this
        /// script arrive in the same refresh, and there is no guarantee the
        /// postprocessor is compiled before the clips are imported.
        /// </summary>
        [MenuItem("Little Garden Helpers/Apply Audio Import Settings", priority = 22)]
        public static void ApplyToAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot.TrimEnd('/') });
            var paths = new List<string>(guids.Length);

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is AudioImporter) paths.Add(path);
            }

            // One pass, batched into a single refresh. An earlier version did
            // this in three, on the theory that writing the importer's own
            // properties threw away a pending SerializedObject write - so the
            // normalize pass had to be separated out and forced. That theory
            // was wrong: nothing was overwriting anything, the normalize write
            // was simply never happening. See ClearNormalize.
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (string path in paths)
                {
                    var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                    Apply(importer);
                    ClearNormalize(importer);
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();
            Verify(paths);
        }

        /// <summary>
        /// Reads the settings back off disk and says so loudly if they did not
        /// take.
        ///
        /// This exists because the bug it catches was invisible. The menu item
        /// logged "applied to 20 clip(s)" while the normalize flag on all 20
        /// stayed exactly as it was, and nothing anywhere said otherwise - the
        /// only way to find out was to open a .meta in a text editor. A pass
        /// that cannot fail out loud is a pass nobody checks.
        ///
        /// It reads the .meta text, not the importer. An earlier version asked
        /// the importer, which answers with whatever is in memory - which is
        /// exactly what the write it is meant to be checking just put there.
        /// It would have reported success on a write that never reached disk,
        /// and on a misspelt property name (FindProperty returning null read
        /// as "not normalised"). The .meta is the only witness that is not
        /// also the suspect.
        /// </summary>
        private static void Verify(List<string> paths)
        {
            var stillNormalised = new List<string>();
            var unreadable = new List<string>();

            foreach (string path in paths)
            {
                string flag = ReadMetaFlag(path, "normalize");

                if (flag == null) unreadable.Add(Path.GetFileName(path));
                else if (flag != "0") stillNormalised.Add(Path.GetFileName(path));
            }

            if (stillNormalised.Count > 0)
            {
                Debug.LogError(
                    $"[LGH] Applied audio import settings to {paths.Count} clip(s), but " +
                    $"{stillNormalised.Count} still read 'normalize: 1' in their .meta after " +
                    "the forced reimport. Those clips get peak-normalised on import, which " +
                    "flattens the levels the pack sets on purpose - the ambience bed is 11 dB " +
                    "under the music because it is meant to sit there. See docs/AUDIO.md.\n" +
                    string.Join(", ", stillNormalised));
            }

            if (unreadable.Count > 0)
            {
                Debug.LogError(
                    $"[LGH] {unreadable.Count} clip(s) have no 'normalize' line in their .meta, " +
                    "so this pass cannot say whether the flag was cleared. Either the .meta is " +
                    "missing or the AudioImporter's serialised field has been renamed - in " +
                    "which case ClearNormalize is writing to a property that no longer exists.\n" +
                    string.Join(", ", unreadable));
            }

            if (stillNormalised.Count == 0 && unreadable.Count == 0)
            {
                Debug.Log($"[LGH] Applied audio import settings to {paths.Count} clip(s) under " +
                          $"{AudioRoot}. Every .meta on disk reads 'normalize: 0'.");
            }
        }

        /// <summary>
        /// The value of a top-level scalar in an asset's .meta, or null if the
        /// file or the key is not there.
        /// </summary>
        private static string ReadMetaFlag(string assetPath, string key)
        {
            string meta = assetPath + ".meta";
            if (!File.Exists(meta)) return null;

            foreach (string line in File.ReadLines(meta))
            {
                string trimmed = line.TrimStart();
                if (!trimmed.StartsWith(key + ":")) continue;

                return trimmed.Substring(key.Length + 1).Trim();
            }

            return null;
        }

        private static void Apply(AudioImporter importer)
        {
            string name = Path.GetFileNameWithoutExtension(importer.assetPath);
            bool streamed = IsStreamed(name);

            importer.forceToMono = true;
            importer.ambisonic = false;
            // A streamed clip's first buffer is fetched off the main thread, so
            // starting a music track never costs a frame.
            importer.loadInBackground = streamed;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = streamed
                ? AudioClipLoadType.Streaming
                : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = streamed
                ? AudioCompressionFormat.Vorbis
                : AudioCompressionFormat.ADPCM;
            settings.quality = VorbisQuality;
            // The pack already picks its own rates - 44.1 kHz for the streamed
            // beds, 22.05 kHz for the one-shots that live in RAM. Unity must
            // not second-guess that.
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = !streamed;
            importer.defaultSampleSettings = settings;
        }

        /// <summary>
        /// Turns off the importer's "Normalize" flag.
        ///
        /// That flag rides along with Force To Mono and peak-normalises the
        /// clip on import. The sound pack sets its own levels on purpose - the
        /// ambience bed is 11 dB below the music because it is meant to sit
        /// under it - and normalising would flatten every one of those
        /// relationships to the same peak.
        ///
        /// Unity does not expose it to script, hence the SerializedObject. It
        /// is done here rather than in Apply because writing serialized fields
        /// on an importer that is mid-import is not safe; this path runs from
        /// the menu, outside any import.
        ///
        /// The property is "m_Normalize", not "normalize". The .meta writes it
        /// as "normalize", because Unity strips the m_ prefix and lower-cases
        /// the first letter when it serialises an importer to YAML - so the
        /// name you read in the file is not the name FindProperty wants. Every
        /// earlier version of this method asked for "normalize", got null back,
        /// and returned without writing anything. FindProperty does not throw
        /// on a name that does not exist, which is why that was invisible for
        /// two rewrites.
        /// </summary>
        private static void ClearNormalize(AudioImporter importer)
        {
            var serialized = new SerializedObject(importer);
            SerializedProperty normalize = serialized.FindProperty("m_Normalize");
            if (normalize == null) return;

            normalize.boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Prints what the audio actually costs in memory, per group.
        ///
        /// The ISO/IEC 25010 performance-efficiency claim needs a measured
        /// number, not a calculated one, and this is where it comes from. Run
        /// it after Apply Audio Import Settings and paste the output.
        ///
        /// Editor figures, so treat them as the right order of magnitude rather
        /// than the exact bytes an Android build will use; the split between
        /// streamed and resident is the part that matters.
        /// </summary>
        [MenuItem("Little Garden Helpers/Log Audio Memory", priority = 23)]
        public static void LogMemory()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot.TrimEnd('/') });
            var byGroup = new SortedDictionary<string, (int count, long runtime, long file)>();

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;

                // Assets/_Project/Audio/<Group>/<clip>.wav
                string group = Path.GetFileName(Path.GetDirectoryName(path));

                // The pack is generated mono. A stereo clip here is somebody's
                // own recording, and it costs twice what it needs to.
                if (clip.channels > 1)
                {
                    Debug.LogWarning($"[LGH] '{clip.name}' is {clip.channels}-channel. " +
                                     "This is a phone game - re-export it as mono.");
                }

                byGroup.TryGetValue(group, out var totals);

                byGroup[group] = (
                    totals.count + 1,
                    totals.runtime + Profiler.GetRuntimeMemorySizeLong(clip),
                    totals.file + new FileInfo(path).Length);
            }

            var report = new StringBuilder("[LGH] Audio memory:\n");
            long runtimeTotal = 0;
            long fileTotal = 0;

            foreach (var pair in byGroup)
            {
                runtimeTotal += pair.Value.runtime;
                fileTotal += pair.Value.file;
                report.Append($"  {pair.Key,-10} {pair.Value.count,3} clips   ")
                      .Append($"{pair.Value.file / 1024,7} KB on disk   ")
                      .Append($"{pair.Value.runtime / 1024,7} KB in memory\n");
            }

            report.Append($"  {"TOTAL",-10} {guids.Length,3} clips   ")
                  .Append($"{fileTotal / 1024,7} KB on disk   ")
                  .Append($"{runtimeTotal / 1024,7} KB in memory");

            Debug.Log(report.ToString());
        }
    }
}
