using System;
using System.Collections.Generic;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// The sound ids the game asks for. Views call AudioManager.Play with one
    /// of these instead of a loose string, so a typo is a compile error rather
    /// than a sound that silently never plays.
    ///
    /// Adding a sound to the game is: add a constant here, add a matching entry
    /// to the sound library asset, call it from wherever it belongs.
    /// </summary>
    public static class SoundId
    {
        public const string Plant = "plant";
        public const string Water = "water";
        public const string Weed = "weed";
        public const string Harvest = "harvest";
        public const string AnswerCorrect = "answer-correct";
        public const string AnswerWrong = "answer-wrong";
        public const string BadgeUnlocked = "badge-unlocked";

        /// <summary>Every id the game plays, for seeding a starter library.</summary>
        public static readonly string[] All =
        {
            Plant, Water, Weed, Harvest, AnswerCorrect, AnswerWrong, BadgeUnlocked
        };
    }

    /// <summary>
    /// One sound: the id the game asks for, and the clip to play for it.
    ///
    /// The clip may be left empty. That is the normal state until real audio is
    /// added, and it is not an error - AudioManager simply plays nothing.
    /// </summary>
    [Serializable]
    public class SoundEntry
    {
        [Tooltip("Must match a constant in SoundId, e.g. \"water\".")]
        public string id;

        [Tooltip("Leave empty until there is a clip. The game runs silently " +
                 "for this sound rather than failing.")]
        public AudioClip clip;

        [Range(0f, 1f)]
        public float volume = 1f;

        [Tooltip("Randomly shifts the pitch by up to this much each time, so a " +
                 "sound tapped ten times in a row does not grate. 0 disables it.")]
        [Range(0f, 0.5f)]
        public float pitchJitter = 0.05f;

        [Tooltip("Music and ambience loop; one-off effects do not.")]
        public bool loop;
    }

    /// <summary>
    /// Every sound in the game, authored in the Inspector.
    ///
    /// Lives under Assets/_Project/Resources/ so the ResourceSystem finds it
    /// without anything having to hold a reference to it. Adding audio is then
    /// a drag-and-drop into this asset - no code change, no scene edit.
    /// </summary>
    [CreateAssetMenu(menuName = "Little Garden Helpers/Sound Library", fileName = "Sounds")]
    public class SoundLibrary : ScriptableObject
    {
        [Tooltip("One row per sound the game asks for. A row with no clip is " +
                 "silent, which is a normal state, not a mistake.")]
        public List<SoundEntry> sounds = new List<SoundEntry>();

        private Dictionary<string, SoundEntry> _byId;

        public int Count => sounds?.Count ?? 0;

        /// <summary>
        /// The entry for an id, or null. Builds a lookup on first use so taps
        /// do not walk the list; the list is short, but this runs on a child
        /// hammering a plot.
        /// </summary>
        public SoundEntry Find(string id)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, SoundEntry>(sounds?.Count ?? 0);
                if (sounds != null)
                {
                    foreach (SoundEntry entry in sounds)
                    {
                        if (entry == null || string.IsNullOrEmpty(entry.id)) continue;
                        _byId[entry.id] = entry;
                    }
                }
            }

            _byId.TryGetValue(id ?? "", out SoundEntry found);
            return found;
        }

        private void OnDisable()
        {
            // ScriptableObjects survive between play sessions in the editor, so
            // drop the cache or an id renamed in the Inspector keeps resolving
            // to the old entry until the editor is restarted.
            _byId = null;
        }
    }
}
