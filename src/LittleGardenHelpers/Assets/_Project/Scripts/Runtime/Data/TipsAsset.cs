using System;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// One "Did you know?" tip: a short true sentence about growing food, and
    /// a picture that says the same thing.
    ///
    /// The glyph is not decoration. A Grade 2 child who cannot yet read
    /// "Weeds steal food from your plants" can still read a picture of a weed,
    /// so every tip has to work as a picture on its own.
    /// </summary>
    [Serializable]
    public class Tip
    {
        [Tooltip("Stable id. Only used in logs and for finding a tip again, " +
                 "never written to a save file.")]
        public string id;

        [Tooltip("Five to seven words, at most 37 characters, and true of a " +
                 "Philippine home garden. See docs/UI.md §6.2.")]
        [TextArea(1, 3)]
        public string text;

        [Tooltip("Drawn at 160 on the loading screen and 144 on the menu tip " +
                 "board. Preview any new one at true size - plant sprites are " +
                 "drawn to be read at 240 and turn to mush below 144.")]
        public Sprite glyph;
    }

    /// <summary>
    /// The tip set the loading screen and the menu's tip board draw from.
    ///
    /// Content, not code - but the starter set is generated, so a twenty-first
    /// tip belongs in Editor/TipContent.cs rather than typed in here, where
    /// the next 'Build Sample Garden Scene' would overwrite it. Editing rows
    /// in the Inspector is for trying wording out, not for keeping it.
    ///
    /// <see cref="LGH.Core.TipBag"/> validates the count on the way in, so
    /// growing or shrinking this list is safe even for a child who is mid-bag.
    /// </summary>
    [CreateAssetMenu(menuName = "Little Garden Helpers/Tips", fileName = "Tips_")]
    public class TipsAsset : ScriptableObject
    {
        [Tooltip("Stable id. One tip set ships today; the id is here so a " +
                 "second one - a Filipino set, say - does not need a schema.")]
        public string id = "garden";

        public Tip[] tips = Array.Empty<Tip>();

        public int Count => tips != null ? tips.Length : 0;

        /// <summary>The tip at an index, or null if the index is not one.</summary>
        public Tip At(int index) =>
            tips != null && index >= 0 && index < tips.Length ? tips[index] : null;
    }
}
