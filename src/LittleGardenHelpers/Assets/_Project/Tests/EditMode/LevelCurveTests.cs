using System.Collections.Generic;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// The XP table and the level curve as pure rules. docs/LEVELS.md §1.1,
    /// §2 and §6.2 (6ff6560); the test names are §7.4's. Designed numbers are
    /// written out as literals here on purpose: an edit to XpTable or
    /// LevelCurve that the spec did not make fails a test.
    /// </summary>
    public class LevelCurveTests
    {
        private static readonly int[] SpecXpToReach = { 0, 3, 35, 75, 130, 210, 340, 520, 800, 1200 };

        private static readonly string[] SpecTitles =
        {
            "New Gardener", "Seed Planter", "Water Helper", "Weed Puller", "Sprout Helper",
            "Plant Keeper", "Green Grower", "Crop Farmer", "Harvest Hero", "Garden Master"
        };

        // ---- The curve ------------------------------------------------

        [TestCase(-5, 1)]
        [TestCase(0, 1)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        [TestCase(34, 2)]
        [TestCase(35, 3)]
        [TestCase(1199, 9)]
        [TestCase(1200, 10)]
        [TestCase(int.MaxValue, 10)]
        public void LevelFor_Boundaries(int xp, int expectedLevel)
        {
            Assert.AreEqual(expectedLevel, LevelCurve.LevelFor(xp));
        }

        private static IEnumerable<int> LevelsAboveOne()
        {
            for (int level = 2; level <= 10; level++) yield return level;
        }

        /// <summary>Every threshold, one below, on, and one above.</summary>
        [TestCaseSource(nameof(LevelsAboveOne))]
        public void LevelFor_EveryThreshold_OneBelowOnAndOneAbove(int level)
        {
            int threshold = SpecXpToReach[level - 1];

            Assert.AreEqual(level - 1, LevelCurve.LevelFor(threshold - 1), $"XP {threshold - 1}");
            Assert.AreEqual(level, LevelCurve.LevelFor(threshold), $"XP {threshold}");
            Assert.AreEqual(level, LevelCurve.LevelFor(threshold + 1), $"XP {threshold + 1}");
        }

        [Test]
        public void LevelFor_AtTheXpCap_IsTheTopLevel()
        {
            Assert.AreEqual(10, LevelCurve.LevelFor(XpTable.XpCap - 1));
            Assert.AreEqual(10, LevelCurve.LevelFor(XpTable.XpCap));
            Assert.AreEqual(10, LevelCurve.LevelFor(XpTable.XpCap + 1));
        }

        [Test]
        public void LevelCurve_StrictlyIncreasing_GapsNeverShrink()
        {
            Assert.AreEqual(10, LevelCurve.MaxLevel);
            Assert.AreEqual(LevelCurve.MaxLevel, LevelCurve.LevelCount);
            Assert.AreEqual(LevelCurve.MaxLevel, LevelCurve.TitleCount);

            for (int level = 1; level <= LevelCurve.MaxLevel; level++)
            {
                Assert.AreEqual(SpecXpToReach[level - 1], LevelCurve.XpToReach(level), $"XP to reach level {level}");
            }

            Assert.AreEqual(0, LevelCurve.XpToReach(1), "a fresh profile is Level 1");
            int previousGap = 0;
            for (int level = 2; level <= LevelCurve.MaxLevel; level++)
            {
                int gap = LevelCurve.XpToReach(level) - LevelCurve.XpToReach(level - 1);
                Assert.Greater(gap, 0, $"level {level} must need more XP than level {level - 1}");
                Assert.GreaterOrEqual(gap, previousGap, $"the gap into level {level} shrank");
                previousGap = gap;
            }
        }

        [Test]
        public void LevelCurve_XpToReach_ClampsTheLevel()
        {
            Assert.AreEqual(0, LevelCurve.XpToReach(0));
            Assert.AreEqual(1200, LevelCurve.XpToReach(11));
        }

        [Test]
        public void LevelCurve_FirstLevelUpInsideOneRoundOfPechay()
        {
            Assert.LessOrEqual(LevelCurve.XpToReach(2), 4 * XpTable.HarvestXp(EconomyTable.Pechay),
                "four pechay plots harvested once must reach Level 2");
            Assert.LessOrEqual(LevelCurve.XpToReach(2), XpTable.QuizFirstCompletionXp,
                "one quiz must reach Level 2");
        }

        [Test]
        public void LevelCurve_Progress01_AndXpToNext()
        {
            Assert.AreEqual(23f / 40f, LevelCurve.Progress01(58), 1e-6f, "58 XP is 23 of Level 3's 40");
            Assert.AreEqual(17, LevelCurve.XpToNext(58));

            Assert.AreEqual(1f, LevelCurve.Progress01(1200), "full bar at the top level");
            Assert.AreEqual(0, LevelCurve.XpToNext(1200));
            Assert.AreEqual(1f, LevelCurve.Progress01(XpTable.XpCap));
            Assert.AreEqual(0, LevelCurve.XpToNext(XpTable.XpCap));

            Assert.AreEqual(0f, LevelCurve.Progress01(75), "exactly on a threshold is an empty bar");
            Assert.AreEqual(55, LevelCurve.XpToNext(75));

            Assert.AreEqual(0f, LevelCurve.Progress01(0));
            Assert.AreEqual(3, LevelCurve.XpToNext(0), "fresh profile: 3 more to Level 2");

            Assert.AreEqual(0f, LevelCurve.Progress01(-5), "negative XP reads as 0");
            Assert.AreEqual(3, LevelCurve.XpToNext(-5));

            Assert.AreEqual(399f / 400f, LevelCurve.Progress01(1199), 1e-6f);
            Assert.AreEqual(1, LevelCurve.XpToNext(1199));
        }

        [Test]
        public void Titles_AllPresent_AtMost13Chars_StartWithConsonant()
        {
            for (int level = 1; level <= LevelCurve.MaxLevel; level++)
            {
                string title = LevelCurve.Title(level);
                Assert.AreEqual(SpecTitles[level - 1], title, $"title of level {level}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(title));
                Assert.LessOrEqual(title.Length, 13, title);
                Assert.IsFalse("AEIOU".Contains(char.ToUpperInvariant(title[0]).ToString()),
                    $"\"You are a {title} now.\" needs a consonant");
            }

            Assert.AreEqual("New Gardener", LevelCurve.Title(0), "clamps below");
            Assert.AreEqual("Garden Master", LevelCurve.Title(99), "clamps above");
        }

        // ---- The XP table ---------------------------------------------

        [Test]
        public void XpTable_MatchesLevelsSpec_X1ToX10()
        {
            Assert.AreEqual(1, XpTable.HarvestXp(EconomyTable.Pechay), "X1");
            Assert.AreEqual(30, XpTable.HarvestXp(EconomyTable.Okra), "X2");
            Assert.AreEqual(40, XpTable.HarvestXp(EconomyTable.Tomato), "X3");
            Assert.AreEqual(60, XpTable.HarvestXp(EconomyTable.Eggplant), "X4");
            Assert.AreEqual(2, XpTable.CareXp(EconomyTable.Okra), "X5/X6");
            Assert.AreEqual(2, XpTable.CareXp(EconomyTable.Tomato), "X5/X6");
            Assert.AreEqual(2, XpTable.CareXp(EconomyTable.Eggplant), "X5/X6");
            Assert.AreEqual(0, XpTable.CareXp(EconomyTable.Pechay), "X7");
            Assert.AreEqual(20, XpTable.QuizFirstCompletionXp, "X9");
            Assert.AreEqual(2, XpTable.LongCropCareXp);
            Assert.AreEqual(999_999, XpTable.XpCap);

            foreach (string unknown in new[] { null, "", "mystery", "Tomato" })
            {
                Assert.AreEqual(0, XpTable.HarvestXp(unknown), $"harvest of '{unknown}'");
                Assert.AreEqual(0, XpTable.CareXp(unknown), $"care of '{unknown}'");
            }
        }

        [Test]
        public void XpTable_LongCropsEqualPerPlotOverBeta()
        {
            // GROWTH.md §3.3: okra 4, tomato 3, eggplant 2 harvests per plot in the beta.
            Assert.AreEqual(120, 4 * XpTable.HarvestXp(EconomyTable.Okra));
            Assert.AreEqual(120, 3 * XpTable.HarvestXp(EconomyTable.Tomato));
            Assert.AreEqual(120, 2 * XpTable.HarvestXp(EconomyTable.Eggplant));
        }

        [Test]
        public void XpTable_PechayCareIsZero_HarvestAtMostOne()
        {
            Assert.AreEqual(0, XpTable.CareXp(EconomyTable.Pechay));
            Assert.LessOrEqual(XpTable.HarvestXp(EconomyTable.Pechay), 1);
        }

        // ---- The level-up toast rule ----------------------------------

        [Test]
        public void LevelAnnounce_OneToastForHighestLevel()
        {
            // Sporadic child, session 2: 82 XP jumps from Level 2 over 3 to 4.
            Assert.AreEqual(4, LevelToast.ShouldAnnounce(82, 2), "one toast, the highest level");
            Assert.AreEqual(0, LevelToast.ShouldAnnounce(82, 4), "then nothing");

            Assert.AreEqual(2, LevelToast.ShouldAnnounce(3, 1), "first level-up");
            Assert.AreEqual(10, LevelToast.ShouldAnnounce(XpTable.XpCap, 9));
            Assert.AreEqual(0, LevelToast.ShouldAnnounce(XpTable.XpCap, 10));
            Assert.AreEqual(0, LevelToast.ShouldAnnounce(34, 3), "never re-announces a lower level");
        }

        /// <summary>
        /// The rule half of §7.4's test. The SaveData half - NewProfile and the
        /// v4 migration both set LevelAnnounced to 1 - is LGH-8's, because the
        /// field does not exist yet.
        /// </summary>
        [Test]
        public void LevelAnnounce_FreshProfileNeverToasts()
        {
            Assert.AreEqual(0, LevelToast.ShouldAnnounce(0, 1));
            Assert.AreEqual(0, LevelToast.ShouldAnnounce(2, 1));
            Assert.AreEqual(0, LevelToast.ShouldAnnounce(0, 0),
                "a LevelAnnounced left at the int default must not toast \"Level 1!\"");
        }

        [Test]
        public void LevelToast_For_IsTheSpecToast()
        {
            AchievementDefinition toast = LevelToast.For(4);
            Assert.AreEqual("level-4", toast.Id);
            Assert.AreEqual("Level 4!", toast.Title);
            Assert.AreEqual("You are a Weed Puller now.", toast.Description);
            Assert.AreEqual(4, toast.BadgeStyle);
            Assert.AreEqual(4, toast.Threshold);

            AchievementDefinition top = LevelToast.For(10);
            Assert.AreEqual("Level 10!", top.Title);
            Assert.AreEqual("You are a Garden Master now.", top.Description);
            Assert.LessOrEqual(top.Title.Length, 9);
        }

        // ---- The Progress panel row (§6.1, §6.3) ----------------------

        [TestCase(0, "1", "Level 1: New Gardener", 0f, "3 more to Level 2", TestName = "LevelRow_FreshProfile")]
        [TestCase(3, "2", "Level 2: Seed Planter", 0f, "32 more to Level 3", TestName = "LevelRow_FirstLevelUp")]
        [TestCase(58, "3", "Level 3: Water Helper", 23f / 40f, "17 more to Level 4", TestName = "LevelRow_MidLevel")]
        [TestCase(75, "4", "Level 4: Weed Puller", 0f, "55 more to Level 5", TestName = "LevelRow_ExactlyOnThreshold")]
        [TestCase(1199, "9", "Level 9: Harvest Hero", 399f / 400f, "1 more to Level 10", TestName = "LevelRow_OneShortOfTop")]
        [TestCase(1200, "10", "Level 10: Garden Master", 1f, "Top level!", TestName = "LevelRow_MaxLevel")]
        [TestCase(1250, "10", "Level 10: Garden Master", 1f, "Top level!", TestName = "LevelRow_PastMaxKeepsFullBar")]
        [TestCase(-5, "1", "Level 1: New Gardener", 0f, "3 more to Level 2", TestName = "LevelRow_CorruptNegativeXp")]
        public void LevelRow_EveryState(int xp, string number, string title, float fill, string caption)
        {
            Assert.AreEqual(number, LevelRow.Number(xp));
            Assert.AreEqual(title, LevelRow.Title(xp));
            Assert.AreEqual(fill, LevelRow.Fill(xp), 1e-6f);
            Assert.AreEqual(caption, LevelRow.Caption(xp));
        }

        [Test]
        public void LevelRow_LongestTitleFitsTheSpecBudget()
        {
            int longest = 0;
            for (int level = 1; level <= LevelCurve.MaxLevel; level++)
            {
                longest = System.Math.Max(longest, LevelRow.Title(LevelCurve.XpToReach(level)).Length);
            }
            Assert.AreEqual(23, longest, "\"Level 10: Garden Master\" is §6.1's measured longest line");
        }
    }
}
