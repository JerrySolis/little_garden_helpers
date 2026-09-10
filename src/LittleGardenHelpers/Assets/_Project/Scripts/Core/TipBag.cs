using System;
using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>
    /// Chooses which "Did you know?" tip to show, so a child sees all of them
    /// before seeing any of them twice.
    ///
    /// A shuffle bag, not a dice roll. The tip indices are shuffled once, drawn
    /// one at a time, and reshuffled when the bag runs out. Over twenty draws
    /// every tip has appeared exactly once, which plain random picking cannot
    /// promise - it happily shows the same tip on three launches in a row, and
    /// on a screen the child sees every single time they open the game that
    /// reads as the game being broken.
    ///
    /// The one extra rule is at the seam: a fresh bag never opens with the tip
    /// the previous bag closed with, or the "never twice in a row" promise
    /// would hold everywhere except the one place it is most visible.
    ///
    /// The bag's state is three numbers - the order, how far through it we are,
    /// and what is on screen now - which is why it can live in PlayerPrefs and
    /// leave the save schema alone. See docs/UI.md §6.2.
    /// </summary>
    public sealed class TipBag
    {
        /// <summary>Returned by <see cref="Draw"/> when there are no tips at all.</summary>
        public const int NoTip = -1;

        private readonly int _count;
        private readonly Random _random;

        private int[] _order;
        private int _cursor;
        private int _last = NoTip;

        /// <summary>A fresh, shuffled bag.</summary>
        public TipBag(int count, Random random) : this(count, random, null, 0)
        {
        }

        /// <summary>
        /// A bag restored from storage. A stored order that does not describe
        /// this many tips - the wrong length, a duplicate, an index that is not
        /// a tip - is discarded and a fresh bag shuffled, because the tip set
        /// growing by one is a content edit and must not be able to crash the
        /// loading screen.
        /// </summary>
        public TipBag(int count, Random random, int[] order, int cursor)
        {
            _count = Math.Max(0, count);
            _random = random ?? new Random();

            if (IsUsable(order, _count))
            {
                _order = (int[])order.Clone();
                _cursor = cursor < 0 || cursor > _count ? 0 : cursor;
                if (_cursor > 0) _last = _order[_cursor - 1];
            }
            else
            {
                _order = FreshOrder();
                _cursor = 0;
            }
        }

        /// <summary>The shuffled indices, for storing between sessions.</summary>
        public IReadOnlyList<int> Order => _order;

        /// <summary>How many of <see cref="Order"/> have been drawn.</summary>
        public int Cursor => _cursor;

        /// <summary>
        /// The next tip, reshuffling when the bag empties. Returns
        /// <see cref="NoTip"/> only when there are no tips to draw.
        /// </summary>
        public int Draw()
        {
            if (_count == 0) return NoTip;

            if (_cursor >= _order.Length)
            {
                _order = FreshOrder();
                _cursor = 0;

                // The seam. Without this the last tip of one bag and the first
                // of the next can be the same tip, twice in a row, which is
                // exactly the repeat the bag exists to prevent.
                if (_count > 1 && _order[0] == _last)
                {
                    int swap = 1 + _random.Next(_count - 1);
                    (_order[0], _order[swap]) = (_order[swap], _order[0]);
                }
            }

            _last = _order[_cursor];
            _cursor++;
            return _last;
        }

        private int[] FreshOrder()
        {
            var order = new int[_count];
            for (int i = 0; i < _count; i++) order[i] = i;

            for (int i = _count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            return order;
        }

        private static bool IsUsable(int[] order, int count)
        {
            if (count == 0 || order == null || order.Length != count) return false;

            var seen = new bool[count];
            foreach (int index in order)
            {
                if (index < 0 || index >= count || seen[index]) return false;
                seen[index] = true;
            }

            return true;
        }
    }
}
