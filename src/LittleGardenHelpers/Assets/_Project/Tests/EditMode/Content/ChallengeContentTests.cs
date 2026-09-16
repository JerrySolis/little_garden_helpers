using System.Collections.Generic;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;

namespace LGH.Tests.Content
{
    /// <summary>
    /// The three daily-job badges in the SHIPPED catalogue asset, and the
    /// Challenge panel's card arithmetic. docs/GROWTH.md §7.7 and §8.1.
    ///
    /// The rows only reach the asset through SampleGardenBuilder, so a row
    /// added to AchievementContent.cs and never built is a badge no child can
    /// earn - which looks like nothing at all on a tablet. This fails instead.
    /// </summary>
    public class ChallengeContentTests
    {
        private static AchievementDefinition Find(string id)
        {
            AchievementCatalogueAsset catalogue = ResourceSystem.Achievements;
            Assert.IsNotNull(catalogue, "No badge catalogue under Resources/Content.");

            foreach (AchievementDefinition definition in catalogue.achievements)
            {
                if (definition != null && definition.Id == id) return definition;
            }

            Assert.Fail("No badge with id '" + id + "' in the shipped catalogue. Re-run Build Sample Garden Scene.");
            return null;
        }

        [Test]
        public void ChallengeFirst_IsOneJob()
        {
            AchievementDefinition badge = Find("challenge_first");
            Assert.AreEqual(AchievementCondition.ChallengesCompleted, badge.Condition);
            Assert.AreEqual(1, badge.Threshold);
            Assert.IsNotEmpty(badge.Title);
            Assert.IsNotEmpty(badge.Description);
        }

        [Test]
        public void ChallengeTen_IsTenJobs()
        {
            AchievementDefinition badge = Find("challenge_ten");
            Assert.AreEqual(AchievementCondition.ChallengesCompleted, badge.Condition);
            Assert.AreEqual(10, badge.Threshold);
        }

        [Test]
        public void StreakThree_IsThreeDaysRunning()
        {
            AchievementDefinition badge = Find("streak_three");
            Assert.AreEqual(AchievementCondition.StreakReached, badge.Condition);
            Assert.AreEqual(3, badge.Threshold);
        }

        /// <summary>
        /// AchievementCondition is serialised as an int, so the two appended
        /// values must keep the positions AchievementContent wrote them at.
        /// Renumbering the enum would silently retarget every shipped badge.
        /// </summary>
        [Test]
        public void TheTwoAppendedConditions_KeepTheirNumbers()
        {
            Assert.AreEqual(11, (int)AchievementCondition.ChallengesCompleted);
            Assert.AreEqual(12, (int)AchievementCondition.StreakReached);
        }

        [Test]
        public void EveryBadgeId_IsUnique()
        {
            var seen = new HashSet<string>();
            foreach (AchievementDefinition definition in ResourceSystem.Achievements.achievements)
            {
                Assert.IsTrue(seen.Add(definition.Id), "Duplicate badge id '" + definition.Id + "'.");
            }
        }

        /// <summary>
        /// §8.1's budget: 40 + 80 + 16 + 48 + 40 + 428 + 40 + 160 + 56 = 908,
        /// and the list is exactly 3 x 132 + 2 x 16.
        /// </summary>
        [Test]
        public void ChallengeCard_IsThe81Budget()
        {
            Assert.AreEqual(428f, ChallengeScreen.ListHeight);
            Assert.AreEqual(Challenges.SlotCount * 132f + (Challenges.SlotCount - 1) * 16f,
                ChallengeScreen.ListHeight);
            Assert.AreEqual(908f, ChallengeScreen.CardHeight);
            Assert.AreEqual(40 + 80 + 16 + 48 + 40 + ChallengeScreen.ListHeight + 40 + 160 + 56,
                ChallengeScreen.CardHeight);
        }
    }
}
