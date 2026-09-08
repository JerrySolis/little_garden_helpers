using System.Collections.Generic;
using LGH.Runtime;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// Seeds the sound library with one row per sound the game asks for, and
    /// points each row at the clip the audio pipeline generates for it.
    ///
    /// The clips are code-authored, the same way the sprites are: tools/audio
    /// synthesises every one of them from source that is committed and
    /// diffable, so the pack has the same provenance as tools/art and nothing
    /// in it is a binary nobody chose. (This file used to say the project would
    /// ship no audio for exactly that reason - that has been answered by
    /// generating the clips instead of finding them. See docs/AUDIO.md.)
    ///
    /// Re-running this preserves clips that have already been assigned. It only
    /// adds rows that are missing and fills in rows whose clip is empty, so a
    /// teammate who drops their own recording over a generated one keeps it.
    ///
    /// A row whose clip is still missing is not an error: the game plays that
    /// sound silently. That is what a clone without `git lfs pull` looks like.
    /// </summary>
    public static class SoundContent
    {
        public const string AssetPath = "Assets/_Project/Resources/Content/Sounds.asset";

        private const string ClipFolder = "Assets/_Project/Audio/";

        /// <summary>
        /// Which generated clip each id plays, as "Group/filename".
        ///
        /// This is the one place the game's ids and the audio pipeline's file
        /// names meet. Adding a sound means: a constant in SoundId, a clip in
        /// tools/audio, and a line here.
        /// </summary>
        private static readonly Dictionary<string, string> ClipPaths = new()
        {
            { SoundId.Plant,          "Garden/sfx_plant" },
            { SoundId.Water,          "Garden/sfx_water" },
            { SoundId.Weed,           "Garden/sfx_weed" },
            { SoundId.Harvest,        "Garden/sfx_harvest" },
            { SoundId.AnswerCorrect,  "Garden/sfx_answer_correct" },
            { SoundId.AnswerWrong,    "Garden/sfx_answer_wrong" },
            { SoundId.BadgeUnlocked,  "Garden/sfx_badge" },

            { SoundId.UiTap,          "Ui/ui_tap" },
            { SoundId.UiBack,         "Ui/ui_back" },
            { SoundId.UiConfirm,      "Ui/ui_confirm" },
            { SoundId.UiSeed,         "Ui/ui_seed" },
            { SoundId.UiPanel,        "Ui/ui_panel" },

            { SoundId.MusicMorning,   "Music/music_morning" },
            { SoundId.MusicSunny,     "Music/music_sunny" },
            { SoundId.MusicBreeze,    "Music/music_breeze" },
            { SoundId.MusicEvening,   "Music/music_evening" },

            { SoundId.AmbienceGarden, "Ambience/amb_garden_loop" },
            { SoundId.AmbienceBirdA,  "Ambience/amb_bird_a" },
            { SoundId.AmbienceBirdB,  "Ambience/amb_bird_b" },
            { SoundId.AmbienceBreeze, "Ambience/amb_breeze" },
        };

        /// <summary>
        /// Creates the sound library without rebuilding the whole scene, for
        /// when clips have just been regenerated.
        /// </summary>
        [MenuItem("Little Garden Helpers/Create Sound Library", priority = 20)]
        public static void CreateFromMenu()
        {
            SoundLibrary library = CreateOrUpdate();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int withClips = 0;
            foreach (SoundEntry entry in library.sounds)
            {
                if (entry != null && entry.clip != null) withClips++;
            }

            Debug.Log($"[LGH] Sound library ready at {AssetPath}: {library.Count} sound(s), " +
                      $"{withClips} with clips. Missing clips play silently - if that number is 0, " +
                      "run 'node build-audio.mjs' in tools/audio or 'git lfs pull'.");
        }

        public static SoundLibrary CreateOrUpdate()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(AssetPath);
            bool isNew = library == null;
            if (isNew) library = ScriptableObject.CreateInstance<SoundLibrary>();

            if (library.sounds == null) library.sounds = new List<SoundEntry>();

            foreach (string id in SoundId.All)
            {
                SoundEntry entry = library.sounds.Find(row => row != null && row.id == id);

                if (entry == null)
                {
                    entry = new SoundEntry
                    {
                        id = id,
                        volume = 1f,
                        pitchJitter = PitchJitterFor(id),
                        loop = id == SoundId.AmbienceGarden
                    };
                    library.sounds.Add(entry);
                }

                // Only ever fills an empty row. A clip somebody assigned by
                // hand - their own recording, a teacher's voice - is theirs.
                if (entry.clip == null) entry.clip = LoadClip(id);
            }

            if (isNew) AssetDatabase.CreateAsset(library, AssetPath);
            EditorUtility.SetDirty(library);
            return library;
        }

        private static AudioClip LoadClip(string id)
        {
            if (!ClipPaths.TryGetValue(id, out string relative)) return null;
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{ClipFolder}{relative}.wav");
        }

        /// <summary>
        /// Taps repeat, so their sounds get a little pitch variation to stop
        /// them grating. A badge is rare and should sound the same every time.
        ///
        /// Music and ambience get none at all, and that is not a taste call.
        /// They play on shared sources: the music source's length is what the
        /// playlist times its next track from, and the ambience source is
        /// looping the bed while a bird plays over it. Bending either source's
        /// pitch would bend the bed and desynchronise the playlist.
        /// </summary>
        private static float PitchJitterFor(string id)
        {
            if (id == SoundId.BadgeUnlocked) return 0f;
            if (id.StartsWith("music-") || id.StartsWith("ambience-")) return 0f;
            return 0.05f;
        }
    }
}
