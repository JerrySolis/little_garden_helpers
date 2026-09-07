using System.Collections.Generic;
using LGH.Runtime;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// Seeds the sound library with one row per sound the game asks for, and
    /// no clips attached.
    ///
    /// The rows exist so adding audio is a drag-and-drop: open the asset, drop
    /// a clip beside the id it belongs to, press Play. Nothing else changes -
    /// the calls are already wired into the views.
    ///
    /// Clips are deliberately not created or downloaded here. The project ships
    /// no audio, and inventing placeholder binaries would put files into Git
    /// LFS that nobody chose. Every missing clip plays silently.
    ///
    /// Re-running this preserves clips that have already been assigned; it only
    /// adds rows that are missing.
    /// </summary>
    public static class SoundContent
    {
        public const string AssetPath = "Assets/_Project/Resources/Content/Sounds.asset";

        /// <summary>
        /// Creates the sound library without rebuilding the whole scene, for
        /// when you just want somewhere to drop a clip.
        /// </summary>
        [MenuItem("Little Garden Helpers/Create Sound Library", priority = 20)]
        public static void CreateFromMenu()
        {
            SoundLibrary library = CreateOrUpdate();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[LGH] Sound library ready at {AssetPath} with {library.Count} sound(s). " +
                      "Drop clips beside the ids that need them.");
        }

        public static SoundLibrary CreateOrUpdate()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(AssetPath);
            bool isNew = library == null;
            if (isNew) library = ScriptableObject.CreateInstance<SoundLibrary>();

            if (library.sounds == null) library.sounds = new List<SoundEntry>();

            foreach (string id in SoundId.All)
            {
                if (library.sounds.Exists(entry => entry != null && entry.id == id)) continue;

                library.sounds.Add(new SoundEntry
                {
                    id = id,
                    clip = null,
                    volume = 1f,
                    pitchJitter = PitchJitterFor(id),
                    loop = false
                });
            }

            if (isNew) AssetDatabase.CreateAsset(library, AssetPath);
            EditorUtility.SetDirty(library);
            return library;
        }

        /// <summary>
        /// Taps repeat, so their sounds get a little pitch variation to stop
        /// them grating. A badge is rare and should sound the same every time.
        /// </summary>
        private static float PitchJitterFor(string id) =>
            id == SoundId.BadgeUnlocked ? 0f : 0.05f;
    }
}
