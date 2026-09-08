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

            // Three passes, because the normalize flag and every other setting
            // are written through two different mechanisms that silently
            // overwrite each other when they are interleaved.

            // Pass 1: everything the AudioImporter exposes to script.
            foreach (string path in paths)
            {
                Apply((AudioImporter)AssetImporter.GetAtPath(path));
                AssetDatabase.WriteImportSettingsIfDirty(path);
            }

            // Pass 2: normalize, which Unity exposes only through
            // SerializedObject. It has to come after pass 1: writing the
            // importer's own properties re-serialises it from native state and
            // throws a pending SerializedObject write away. That is exactly
            // what made the first version of this menu item report success on
            // 20 clips while changing the flag on none of them.
            foreach (string path in paths)
            {
                ClearNormalize((AudioImporter)AssetImporter.GetAtPath(path));
                AssetDatabase.WriteImportSettingsIfDirty(path);
            }

            // Pass 3: one forced import each, batched into a single refresh.
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (string path in paths)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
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
        /// Reads the .meta files back off disk and says loudly if the settings
        /// did not take.
        ///
        /// Off disk, specifically. The version of this check that asked the
        /// importer was worthless: it read back the same object the pass above
        /// had just written to, so it agreed with itself and reported success
        /// on twenty clips whose .meta files had not been touched at all. The
        /// file on disk is the only answer that cannot be a rephrasing of the
        /// question.
        /// </summary>
        private static void Verify(List<string> paths)
        {
            var stillNormalised = new List<string>();

            foreach (string path in paths)
            {
                string meta = path + ".meta";
                if (!File.Exists(meta)) continue;
                if (File.ReadAllText(meta).Contains("normalize: 1"))
                {
                    stillNormalised.Add(Path.GetFileNameWithoutExtension(path));
                }
            }

            if (stillNormalised.Count > 0)
            {
                Debug.LogError(
                    $"[LGH] Applied audio import settings to {paths.Count} clip(s), but " +
                    $"{stillNormalised.Count} still have Normalize switched on: " +
                    string.Join(", ", stillNormalised) + ". Those clips get peak-normalised " +
                    "on import, which flattens the levels the pack sets on purpose - the " +
                    "ambience bed is 11 dB under the music because it is meant to sit there. " +
                    "See docs/AUDIO.md.");
                return;
            }

            Debug.Log($"[LGH] Applied audio import settings to {paths.Count} clip(s) under " +
                      $"{AudioRoot}. Normalize is off on all of them.");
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
        /// Unity does not expose it to script, hence the SerializedObject, and
        /// it is done here rather than in Apply because writing serialized
        /// fields on an importer that is mid-import is not safe; this path runs
        /// from the menu, outside any import.
        ///
        /// It used to give up silently when the property was not found, which
        /// is how twenty clips kept a flag this method claimed to clear. If the
        /// name ever moves again, this now says so and prints what the importer
        /// does expose.
        /// </summary>
        private static void ClearNormalize(AudioImporter importer)
        {
            var serialized = new SerializedObject(importer);
            SerializedProperty normalize = FindNormalize(serialized);

            if (normalize == null)
            {
                Debug.LogError(
                    $"[LGH] The importer for {importer.assetPath} has no normalize property. " +
                    "If one of these is the Normalize flag under another name, add that name " +
                    "to FindNormalize:\n" + PropertyPaths(serialized));
                return;
            }

            normalize.boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Without this the write can sit in the SerializedObject and never
            // reach the .meta, because WriteImportSettingsIfDirty has no reason
            // to think the importer changed.
            EditorUtility.SetDirty(importer);
        }

        /// <summary>The normalize flag, whatever this Unity version calls it.</summary>
        private static SerializedProperty FindNormalize(SerializedObject serialized)
        {
            SerializedProperty iterator = serialized.GetIterator();

            while (iterator.NextVisible(true))
            {
                if (iterator.name.Equals("normalize", System.StringComparison.OrdinalIgnoreCase) ||
                    iterator.name.Equals("m_Normalize", System.StringComparison.OrdinalIgnoreCase))
                {
                    return serialized.FindProperty(iterator.propertyPath);
                }
            }

            return null;
        }

        /// <summary>Every serialized field on an importer, for the error above.</summary>
        private static string PropertyPaths(SerializedObject serialized)
        {
            var paths = new StringBuilder();
            SerializedProperty iterator = serialized.GetIterator();

            while (iterator.NextVisible(true))
            {
                paths.Append("  ").Append(iterator.propertyPath).Append('\n');
            }

            return paths.ToString();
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
