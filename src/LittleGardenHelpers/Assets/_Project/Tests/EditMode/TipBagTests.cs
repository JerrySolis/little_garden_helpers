using System;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    public class TipBagTests
    {
        private const int TipCount = 20;

        /// <summary>
        /// Seeded, so a failure is reproducible. The bag is only as fair as
        /// the generator it is handed, and a test that shuffles differently
        /// every run cannot be debugged.
        /// </summary>
        private static Random Seeded() => new Random(12345);

        [Test]
        public void OneThousandDraws_ShowsEveryTipFiftyTimes()
        {
            var bag = new TipBag(TipCount, Seeded());
            var counts = new int[TipCount];

            for (int i = 0; i < 1000; i++) counts[bag.Draw()]++;

            // 1000 draws is exactly 50 full bags, so every tip lands exactly
            // 50 times. docs/UI.md §6.2 allows 50 +/- 1; a shuffle bag is
            // tighter than that and there is no reason to accept the slack.
            for (int tip = 0; tip < TipCount; tip++)
            {
                Assert.AreEqual(50, counts[tip], $"Tip {tip} was drawn {counts[tip]} times.");
            }
        }

        [Test]
        public void OneThousandDraws_NeverRepeatsTheTipBefore()
        {
            var bag = new TipBag(TipCount, Seeded());
            int previous = TipBag.NoTip;

            for (int i = 0; i < 1000; i++)
            {
                int tip = bag.Draw();
                Assert.AreNotEqual(previous, tip, $"Tip {tip} was drawn twice in a row at draw {i}.");
                previous = tip;
            }
        }

        [Test]
        public void ReshuffleSeam_DoesNotRepeat_AcrossManySeeds()
        {
            // The seam is the one case a plain shuffle bag gets wrong, and one
            // seed can miss it: it only bites when the fresh shuffle happens to
            // open with the tip the last bag closed with, which is a 1-in-20
            // event per seam.
            for (int seed = 0; seed < 200; seed++)
            {
                var bag = new TipBag(TipCount, new Random(seed));
                int previous = TipBag.NoTip;

                for (int i = 0; i < TipCount * 3; i++)
                {
                    int tip = bag.Draw();
                    Assert.AreNotEqual(previous, tip, $"Seed {seed} repeated tip {tip} at draw {i}.");
                    previous = tip;
                }
            }
        }

        [Test]
        public void ARestoredBag_CarriesOnWhereItLeftOff()
        {
            var first = new TipBag(TipCount, Seeded());
            for (int i = 0; i < 7; i++) first.Draw();

            var order = new int[TipCount];
            for (int i = 0; i < TipCount; i++) order[i] = first.Order[i];

            var restored = new TipBag(TipCount, new Random(999), order, first.Cursor);

            Assert.AreEqual(first.Draw(), restored.Draw());
            Assert.AreEqual(first.Cursor, restored.Cursor);
        }

        [Test]
        public void ARestoredBag_DoesNotRepeatTheTipItWasShowing()
        {
            // Restored one draw short of empty: the next Draw reshuffles, and
            // the seam rule has to survive the round trip through storage.
            var order = new int[TipCount];
            for (int i = 0; i < TipCount; i++) order[i] = i;

            for (int seed = 0; seed < 200; seed++)
            {
                var bag = new TipBag(TipCount, new Random(seed), order, TipCount);
                Assert.AreNotEqual(TipCount - 1, bag.Draw(), $"Seed {seed} repeated across the seam.");
            }
        }

        [TestCase(null, TestName = "no stored order")]
        [TestCase(new[] { 0, 1, 2 }, TestName = "wrong length")]
        [TestCase(new[] { 0, 0, 2, 3, 4 }, TestName = "a duplicate index")]
        [TestCase(new[] { 0, 1, 2, 3, 99 }, TestName = "an index that is not a tip")]
        [TestCase(new[] { 0, 1, 2, 3, -1 }, TestName = "a negative index")]
        public void AnUnusableStoredOrder_ShufflesAFreshBag(int[] stored)
        {
            const int count = 5;
            var bag = new TipBag(count, Seeded(), stored, 3);

            Assert.AreEqual(0, bag.Cursor);
            Assert.AreEqual(count, bag.Order.Count);

            var seen = new bool[count];
            foreach (int index in bag.Order)
            {
                Assert.IsFalse(seen[index]);
                seen[index] = true;
            }
        }

        [Test]
        public void ACursorPastTheEndOfTheOrder_StartsOver()
        {
            var bag = new TipBag(5, Seeded(), new[] { 4, 3, 2, 1, 0 }, 99);

            Assert.AreEqual(0, bag.Cursor);
            Assert.AreEqual(4, bag.Draw());
        }

        [Test]
        public void AnEmptyTipSet_DrawsNoTip()
        {
            var bag = new TipBag(0, Seeded());

            Assert.AreEqual(TipBag.NoTip, bag.Draw());
            Assert.AreEqual(0, bag.Order.Count);
        }

        [Test]
        public void ASingleTip_RepeatsRatherThanFailing()
        {
            // The seam rule cannot hold with one tip in the set, and must not
            // try: a one-tip bag draws that tip forever.
            var bag = new TipBag(1, Seeded());

            Assert.AreEqual(0, bag.Draw());
            Assert.AreEqual(0, bag.Draw());
        }
    }
}
