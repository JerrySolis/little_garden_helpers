using System.Collections.Generic;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;

namespace LGH.Tests.Content
{
    /// <summary>
    /// Capacity, for the lists a child reads.
    ///
    /// This file exists because 569 tests passed while three badges were
    /// drawing outside the card. Adding challenge_first, challenge_ten and
    /// streak_three took the catalogue from 10 to 13 against a fixed 1300 grid
    /// that held 10, and nothing anywhere asserted how many rows would fit - so
    /// the only thing standing between the catalogue and a silent overflow was
    /// a comment four lines above the edit.
    ///
    /// The badges cabinet now scrolls, so the pixel cap is gone and what is
    /// left is a READING cap: past about sixteen rows a single list stops being
    /// something a seven-year-old scans and starts needing sections.
    ///
    /// The other capped lists in the tree do not all want a ScrollRect. The
    /// test is where the length comes from: authored content scrolls, a
    /// constant gets asserted. docs/UI.md §BadgesPanel.
    /// </summary>
    public class AchievementCabinetTests
    {
        private static IReadOnlyList<AchievementDefinition> Catalogue()
        {
            AchievementCatalogueAsset asset = ResourceSystem.Achievements;
            Assert.IsNotNull(asset, "No badge catalogue under Resources/Content.");
            Assert.IsNotNull(asset.achievements, "The badge catalogue is empty.");
            return asset.achievements;
        }

        /// <summary>
        /// Not a pixel budget any more - the cabinet scrolls. This is the point
        /// at which one flat list stops being readable.
        /// </summary>
        [Test]
        public void Catalogue_StaysWithinTheReadingCap()
        {
            Assert.LessOrEqual(Catalogue().Count, 16,
                "Past 16 the cabinet needs sections, not one list - docs/UI.md §BadgesPanel.");
        }

        [Test]
        public void EveryBadge_HasADistinctId()
        {
            var seen = new HashSet<string>();
            foreach (AchievementDefinition definition in Catalogue())
            {
                Assert.IsNotNull(definition, "A null row in the badge catalogue.");
                Assert.IsNotEmpty(definition.Id, "A badge with no id.");
                Assert.IsTrue(seen.Add(definition.Id), "Duplicate badge id '" + definition.Id + "'.");
            }
        }

        /// <summary>
        /// The description is the "what to do next" line on a locked badge,
        /// which is the whole reason locked badges are shown at all.
        /// </summary>
        [Test]
        public void EveryBadge_SaysWhatToDo()
        {
            foreach (AchievementDefinition definition in Catalogue())
            {
                Assert.IsNotEmpty(definition.Title, "Badge '" + definition.Id + "' has no title.");
                Assert.IsNotEmpty(definition.Description,
                    "Badge '" + definition.Id + "' has no description, so a locked row says nothing to do.");
            }
        }

        /// <summary>
        /// The grid is sized from the count rather than fitted, so the number
        /// the screen computes has to be the number the rows actually occupy.
        /// </summary>
        [Test]
        public void GridHeight_IsTheRowsPlusTheGaps()
        {
            Assert.AreEqual(0f, AchievementsScreen.GridHeightFor(0));
            Assert.AreEqual(120f, AchievementsScreen.GridHeightFor(1), "one row, no gap");
            Assert.AreEqual(1290f, AchievementsScreen.GridHeightFor(10), "the old fixed grid held exactly this");
            Assert.AreEqual(1680f, AchievementsScreen.GridHeightFor(13), "what overflowed the 1300 grid");

            int count = Catalogue().Count;
            Assert.AreEqual(count * 120f + (count - 1) * 10f, AchievementsScreen.GridHeightFor(count));
        }

        /// <summary>
        /// 1230, not 1300, is the whole design: a viewport ending in the
        /// 1290..1300 gap makes a ten-row list look complete. This pins the
        /// property rather than the number - the edge must fall strictly inside
        /// a row, never in a gap.
        /// </summary>
        [Test]
        public void TheViewportEdge_CutsARowRatherThanLandingInAGap()
        {
            const float viewport = 1230f;

            // Rows repeat every 130: 120 of cell then 10 of gap.
            float into = viewport % 130f;
            Assert.Greater(into, 0f, "the edge sits exactly on a row boundary, so the list looks complete");
            Assert.Less(into, 120f, "the edge sits in a gap, so the list looks complete");
            Assert.AreEqual(60f, into, "row 10 should be cut exactly in half");

            // And there is genuinely something to scroll to.
            Assert.Greater(AchievementsScreen.GridHeightFor(Catalogue().Count), viewport,
                "the catalogue fits the viewport, so the half-cut row would be a lie");
        }

        // --- The lists that do NOT scroll, because their length is a constant ---

        [Test]
        public void ChallengePanel_HoldsAConstantThreeJobs()
        {
            Assert.AreEqual(3, Challenges.SlotCount,
                "The Challenge panel's list is sized for exactly 3 and has no ScrollRect - docs/UI.md §BadgesPanel.");
        }

        [Test]
        public void CropShelf_HoldsTheFourManuscriptCrops()
        {
            Assert.AreEqual(4, ResourceSystem.AllPlants.Count,
                "The Progress panel's crop shelf is sized for exactly 4 and has no ScrollRect. " +
                "Four crops is a locked manuscript constraint - docs/UI.md §BadgesPanel.");
        }

        /// <summary>
        /// The quiz list is capped in ProgressScreen's loop, not by the grid
        /// clipping the overflow - so the cap and the grid have to agree.
        /// </summary>
        [Test]
        public void QuizList_CapMatchesTheGridTheBuilderAuthors()
        {
            Assert.AreEqual(276f, ProgressScreen.QuizListHeightFor(ProgressScreen.QuizRowsWithLevel));
            Assert.AreEqual(420f, ProgressScreen.QuizListHeightFor(ProgressScreen.QuizRowsWithoutLevel));
            Assert.AreEqual(ProgressScreen.QuizRowsWithLevel + 1, ProgressScreen.QuizRowsWithoutLevel,
                "the level row costs exactly one quiz row - docs/LEVELS.md §6.1, Layout A");
        }
    }
}
