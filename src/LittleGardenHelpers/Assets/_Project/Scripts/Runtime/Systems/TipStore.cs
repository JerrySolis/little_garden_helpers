using System.Collections.Generic;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Remembers which tip is on screen and where the shuffle bag has got to,
    /// so the loading screen and the main menu show the same sentence and a
    /// child does not see the same tip on two launches in a row.
    ///
    /// PlayerPrefs, deliberately, not the save file. The save schema is
    /// versioned and migrated, and a decorative sentence has not earned a
    /// schemaVersion bump, a migration and a test that loads the old shape.
    /// Losing this state costs the child one reshuffle and nothing else, which
    /// is exactly what PlayerPrefs is for - the same argument NEXT_TASKS.md §5
    /// makes for the mute setting.
    ///
    /// The rule itself lives in <see cref="TipBag"/> in LGH.Core, under test.
    /// This class is only the glue: three strings, some int parsing, and the
    /// decision about which tip counts as "the one on screen".
    /// </summary>
    public static class TipStore
    {
        public const string OrderKey = "lgh.tips.order";
        public const string CursorKey = "lgh.tips.cursor";
        public const string CurrentKey = "lgh.tips.current";

        /// <summary>
        /// The tip already on screen, or <see cref="TipBag.NoTip"/> if there
        /// is not one yet.
        ///
        /// The menu asks this rather than drawing, so the tip the loading
        /// screen showed is the tip the child gets time to read. An index that
        /// is no longer a tip - the set shrank between sessions - reads as
        /// "there is not one yet".
        /// </summary>
        public static int Current(int tipCount)
        {
            int current = PlayerPrefs.GetInt(CurrentKey, TipBag.NoTip);
            return current >= 0 && current < tipCount ? current : TipBag.NoTip;
        }

        /// <summary>
        /// Draws the next tip and remembers it, along with where the bag now
        /// stands. Returns <see cref="TipBag.NoTip"/> when there are no tips.
        /// </summary>
        public static int Draw(int tipCount)
        {
            if (tipCount <= 0) return TipBag.NoTip;

            var bag = new TipBag(tipCount, new System.Random(), ReadOrder(), ReadCursor());
            int tip = bag.Draw();

            PlayerPrefs.SetString(OrderKey, Encode(bag.Order));
            PlayerPrefs.SetInt(CursorKey, bag.Cursor);
            PlayerPrefs.SetInt(CurrentKey, tip);
            PlayerPrefs.Save();

            return tip;
        }

        /// <summary>
        /// The tip on screen, drawing a fresh one if there is not one yet.
        /// What the menu calls: a child who reaches Garden.unity directly -
        /// which is every press of Play in the editor - still gets a tip board
        /// with a tip on it rather than a blank plank.
        /// </summary>
        public static int CurrentOrDraw(int tipCount)
        {
            int current = Current(tipCount);
            return current != TipBag.NoTip ? current : Draw(tipCount);
        }

        private static int ReadCursor() => PlayerPrefs.GetInt(CursorKey, 0);

        /// <summary>
        /// The stored order, or null if there is not a usable one. Anything
        /// unparseable is null rather than a partial array: TipBag treats null
        /// as "shuffle a fresh bag", which is the right answer for a key a
        /// child's tablet lost, a key from an older tip set, and a key
        /// somebody edited by hand.
        /// </summary>
        private static int[] ReadOrder()
        {
            string stored = PlayerPrefs.GetString(OrderKey, "");
            if (string.IsNullOrEmpty(stored)) return null;

            string[] parts = stored.Split(',');
            var order = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], out order[i])) return null;
            }

            return order;
        }

        private static string Encode(IReadOnlyList<int> order)
        {
            var builder = new System.Text.StringBuilder(order.Count * 3);
            for (int i = 0; i < order.Count; i++)
            {
                if (i > 0) builder.Append(',');
                builder.Append(order[i]);
            }
            return builder.ToString();
        }
    }
}
