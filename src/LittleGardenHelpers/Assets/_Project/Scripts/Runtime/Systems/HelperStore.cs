using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Remembers which garden helper greeted the child last, so the next launch
    /// shows the other one.
    ///
    /// PlayerPrefs, deliberately, not the save file - the same argument
    /// <see cref="TipStore"/> makes beside it: losing this key costs a child one
    /// repeated helper and nothing else, which has not earned a schemaVersion
    /// bump, a migration and a test that loads the old shape.
    ///
    /// And unlike TipStore this has no rule in LGH.Core to sit on top of,
    /// because alternating between two has no rule. A shuffle bag has a seam to
    /// get wrong and a stored order to validate; this has one edge case - C#'s %
    /// returns a negative for a negative input, so a key somebody edited by hand
    /// could index -1 - and one wrap expression handles it.
    ///
    /// docs/UI.md §6.6.
    /// </summary>
    public static class HelperStore
    {
        public const string CurrentKey = "lgh.helper.current";

        /// <summary>
        /// The helper for this launch, advanced and remembered.
        ///
        /// The default of -1 makes a fresh install open on index 0, so the
        /// first child a new tablet shows is always the same one and a
        /// first-run screenshot is reproducible.
        /// </summary>
        public static int Next(int count)
        {
            if (count <= 0) return 0;

            int next = PlayerPrefs.GetInt(CurrentKey, -1) + 1;
            next = ((next % count) + count) % count;

            PlayerPrefs.SetInt(CurrentKey, next);
            PlayerPrefs.Save();

            return next;
        }
    }
}
