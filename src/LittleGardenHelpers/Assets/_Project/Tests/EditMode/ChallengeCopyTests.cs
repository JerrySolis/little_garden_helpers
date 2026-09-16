using System.Collections.Generic;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// What the daily jobs SAY, and the outcome a screen words it from:
    /// docs/GROWTH.md §8.1-§8.3. The panel and the message line are the only
    /// places a child ever meets §7's rules, so the sentences are tested here
    /// rather than read off a tablet.
    ///
    /// Nothing here types a reward number. Every payout is asserted against
    /// RewardCalculator, because GROWTH §8.1 still prints ECONOMY.md's
    /// pre-repricing "4 coins" and the panel must follow the code.
    /// </summary>
    public class ChallengeCopyTests
    {
        private const int Offset = Challenges.PhilippinesUtcOffsetSeconds;
        private const int Plots = 4;
        private const int Day = 20_000;

        private static readonly string[] AllCrops = { "tomato", "eggplant", "okra", "pechay" };

        private static long Noon(int dayIndex) => dayIndex * 86400L - Offset + 12 * 3600L;

        private static SaveData NewProfile() => SaveData.NewProfile("Tester", Noon(Day) - 86400L * 30);

        private static SaveData Today()
        {
            SaveData profile = NewProfile();
            Challenges.RollOver(profile, Plots, Noon(Day), Offset);
            return profile;
        }

        private static void DoEverything(SaveData profile)
        {
            profile.Stats.Watered += 10;
            profile.Stats.Weeded += 10;
            profile.Stats.Planted += 10;
            profile.Stats.Harvested += 10;
            profile.Stats.QuizzesCompleted += 10;
        }

        // --- ChallengeOutcome ---

        [Test]
        public void Outcome_IsEmpty_WhenNothingFinished()
        {
            SaveData profile = Today();

            Assert.AreEqual(Reward.None.Points, Challenges.Evaluate(profile, out ChallengeOutcome outcome).Points);
            Assert.IsFalse(outcome.AnythingHappened);
            Assert.AreEqual(0, outcome.JobsClaimed);
            Assert.IsFalse(outcome.BonusClaimed);
        }

        [Test]
        public void Outcome_KeepsTheJobsAndTheBonusApart()
        {
            SaveData profile = Today();
            DoEverything(profile);

            Reward total = Challenges.Evaluate(profile, out ChallengeOutcome outcome);

            Assert.AreEqual(Challenges.SlotCount, outcome.JobsClaimed);
            Assert.IsTrue(outcome.BonusClaimed);
            Assert.AreEqual(Challenges.SlotCount * RewardCalculator.PointsPerChallenge, outcome.JobReward.Points);
            Assert.AreEqual(Challenges.SlotCount * RewardCalculator.CoinsPerChallenge, outcome.JobReward.Coins);
            Assert.AreEqual(RewardCalculator.AllChallengesBonusPoints, outcome.BonusReward.Points);
            Assert.AreEqual(RewardCalculator.AllChallengesBonusCoins, outcome.BonusReward.Coins);
            Assert.AreEqual(outcome.JobReward.Points + outcome.BonusReward.Points, total.Points);
            Assert.AreEqual(outcome.JobReward.Coins + outcome.BonusReward.Coins, total.Coins);
            Assert.AreEqual(1, outcome.StreakDays);
        }

        [Test]
        public void Outcome_CountsOnlyTheJobsThisCallFinished()
        {
            SaveData profile = Today();
            profile.Stats.Watered += 10;
            Challenges.Evaluate(profile, out ChallengeOutcome first);
            Assert.AreEqual(1, first.JobsClaimed);

            profile.Stats.Weeded += 10;
            Challenges.Evaluate(profile, out ChallengeOutcome second);
            Assert.AreEqual(1, second.JobsClaimed, "the watering job was already claimed");
            Assert.IsFalse(second.BonusClaimed);
        }

        /// <summary>
        /// GardenScreen holds a job's message while a panel is open and adds to
        /// it if a second lands before the garden comes back. Two single-job
        /// outcomes must read as two jobs and pay what both paid; replacing the
        /// first would tell the child they earned half of what they did.
        /// </summary>
        [Test]
        public void Plus_AddsTwoClaimsInsteadOfReplacingThem()
        {
            SaveData profile = Today();

            profile.Stats.Watered += 10;
            Challenges.Evaluate(profile, out ChallengeOutcome first);

            profile.Stats.Weeded += 10;
            Challenges.Evaluate(profile, out ChallengeOutcome second);

            ChallengeOutcome held = first.Plus(second);

            Assert.AreEqual(2, held.JobsClaimed);
            Assert.AreEqual(2 * RewardCalculator.PointsPerChallenge, held.JobReward.Points);
            Assert.AreEqual(2 * RewardCalculator.CoinsPerChallenge, held.JobReward.Coins);
            StringAssert.StartsWith("2 jobs done!", ChallengeCopy.JobDone(held));
        }

        [Test]
        public void Plus_OntoNothing_IsTheOutcomeItself()
        {
            var one = new ChallengeOutcome(1, RewardCalculator.ForChallenge(), false, Reward.None, 0);
            ChallengeOutcome held = default(ChallengeOutcome).Plus(one);

            Assert.IsFalse(default(ChallengeOutcome).AnythingHappened, "default is the empty state");
            Assert.AreEqual(1, held.JobsClaimed);
            Assert.AreEqual(ChallengeCopy.JobDone(one), ChallengeCopy.JobDone(held));
        }

        [Test]
        public void Plus_KeepsTheBonusAndTheHigherStreak()
        {
            var jobOnly = new ChallengeOutcome(1, RewardCalculator.ForChallenge(), false, Reward.None, 0);
            var withBonus = new ChallengeOutcome(1, RewardCalculator.ForChallenge(), true,
                RewardCalculator.ForAllChallenges(), 4);

            ChallengeOutcome held = jobOnly.Plus(withBonus);

            Assert.IsTrue(held.BonusClaimed);
            Assert.AreEqual(RewardCalculator.AllChallengesBonusPoints, held.BonusReward.Points);
            Assert.AreEqual(4, held.StreakDays);
            Assert.AreEqual(4, withBonus.Plus(jobOnly).StreakDays, "a later zero never lowers the streak");
        }

        /// <summary>
        /// The reason GameManager.CheckAchievements evaluates the jobs BEFORE the
        /// badges: challenge_first reads Stats.ChallengesCompleted, so the other
        /// order leaves it locked until the next tap.
        /// </summary>
        [Test]
        public void ChallengeFirst_IsEarnedByTheSameTapThatFinishesTheJob()
        {
            SaveData profile = Today();
            var badge = new AchievementDefinition
            {
                Id = "challenge_first",
                Condition = AchievementCondition.ChallengesCompleted,
                Threshold = 1
            };
            var catalogue = new List<AchievementDefinition> { badge };

            Assert.IsEmpty(AchievementService.Evaluate(profile, catalogue, AllCrops), "nothing done yet");

            profile.Stats.Watered += 10;
            Challenges.Evaluate(profile);

            CollectionAssert.AreEqual(new[] { "challenge_first" },
                AchievementService.Evaluate(profile, catalogue, AllCrops));
        }

        // --- The message line (§8.2) ---

        [Test]
        public void JobDone_IsSingularForOneJob_AndNamesWhatItPaid()
        {
            var outcome = new ChallengeOutcome(1, RewardCalculator.ForChallenge(), false, Reward.None, 0);
            string line = ChallengeCopy.JobDone(outcome);

            Assert.AreEqual("Job done! " + ChallengeCopy.Payout(RewardCalculator.ForChallenge()), line);
            StringAssert.Contains(RewardCalculator.PointsPerChallenge.ToString(), line);
        }

        [Test]
        public void JobDone_CountsWhenTwoJobsLandOnOneTap()
        {
            var two = new Reward { Points = 30, Coins = 2 };
            string line = ChallengeCopy.JobDone(new ChallengeOutcome(2, two, false, Reward.None, 0));

            StringAssert.StartsWith("2 jobs done!", line);
        }

        [Test]
        public void Payout_SaysCoinNotCoins_ForOne()
        {
            Assert.AreEqual("+15 points and 1 coin", ChallengeCopy.Payout(new Reward { Points = 15, Coins = 1 }));
            Assert.AreEqual("+25 points and 2 coins", ChallengeCopy.Payout(new Reward { Points = 25, Coins = 2 }));
            Assert.AreEqual("+25 points", ChallengeCopy.Payout(new Reward { Points = 25, Coins = 0 }));
            Assert.AreEqual("+1 point", ChallengeCopy.Payout(new Reward { Points = 1, Coins = 0 }));
        }

        // --- The panel (§8.1, §8.3) ---

        [Test]
        public void BonusRow_FollowsTheConstants_NotGrowth81sFourCoins()
        {
            string row = ChallengeCopy.BonusRow();

            StringAssert.StartsWith("All three done:\n", row);
            StringAssert.Contains(ChallengeCopy.Payout(RewardCalculator.ForAllChallenges()), row);
            Assert.AreEqual(2, RewardCalculator.AllChallengesBonusCoins,
                "ECONOMY.md E15-E16 repriced the bonus; GROWTH §8.1's '4 coins' is stale");
        }

        [Test]
        public void Rows_ReadTheStoredSlots()
        {
            SaveData profile = Today();

            Assert.AreEqual(Challenges.SpecOf(profile.Challenges.Slots[0].Id).Text,
                ChallengeCopy.RowText(profile, 0));
            Assert.AreEqual(Challenges.SpecOf(profile.Challenges.Slots[0].Id).IconName,
                ChallengeCopy.RowIcon(profile, 0));

            int target = profile.Challenges.Slots[0].Target;
            Assert.AreEqual("0 / " + target, ChallengeCopy.RowProgress(profile, 0));

            profile.Stats.Watered += 1;
            Assert.AreEqual("1 / " + target, ChallengeCopy.RowProgress(profile, 0));

            profile.Stats.Watered += 100;
            Assert.AreEqual(target + " / " + target, ChallengeCopy.RowProgress(profile, 0),
                "progress is clamped to the target");
        }

        [Test]
        public void Rows_AreEmpty_ForASlotThisBuildDoesNotKnow()
        {
            SaveData profile = Today();
            profile.Challenges.Slots[0].Id = "water_99";

            Assert.AreEqual("", ChallengeCopy.RowText(profile, 0));
            Assert.AreEqual("", ChallengeCopy.RowIcon(profile, 0));
            Assert.AreEqual("", ChallengeCopy.RowProgress(profile, 0));
        }

        /// <summary>
        /// What the main menu button's glyph swaps on: reward_badge while
        /// anything is left, mark_correct once the day is clear (§8.2).
        /// </summary>
        [Test]
        public void AllDone_IsFalseUntilEveryJobIsFinished()
        {
            SaveData profile = NewProfile();
            Assert.IsFalse(Challenges.AllDone(profile), "no day has rolled yet");

            Challenges.RollOver(profile, Plots, Noon(Day), Offset);
            Assert.IsFalse(Challenges.AllDone(profile));

            profile.Stats.Watered += 10;
            Challenges.Evaluate(profile);
            Assert.IsFalse(Challenges.AllDone(profile), "one of three");

            DoEverything(profile);
            Assert.IsTrue(Challenges.AllDone(profile));

            // A new day puts three fresh jobs up, so the glyph goes back.
            Challenges.RollOver(profile, Plots, Noon(Day + 1), Offset);
            Assert.IsFalse(Challenges.AllDone(profile));
        }

        [Test]
        public void StreakLine_InvitesAFirstStreak()
        {
            SaveData profile = Today();
            Assert.AreEqual(ChallengeCopy.NoStreakYet, ChallengeCopy.StreakLine(profile));
        }

        [Test]
        public void StreakLine_ReadsTheNewStreak_OnTheDayItIsFinished()
        {
            SaveData profile = Today();
            DoEverything(profile);
            Challenges.Evaluate(profile);

            Assert.AreEqual("1 day in a row!", ChallengeCopy.StreakLine(profile));
        }

        [Test]
        public void StreakLine_KeepsARunningStreakAlive_Before_TodaysJobsAreDone()
        {
            SaveData profile = Today();
            DoEverything(profile);
            Challenges.Evaluate(profile);

            Challenges.RollOver(profile, Plots, Noon(Day + 1), Offset);

            StringAssert.StartsWith("Keep it going!", ChallengeCopy.StreakLine(profile));
            StringAssert.Contains("1 day", ChallengeCopy.StreakLine(profile));
        }

        [Test]
        public void StreakLine_AfterABrokenStreak_NamesTheBest_AndNeverAPenalty()
        {
            SaveData profile = Today();
            DoEverything(profile);
            Challenges.Evaluate(profile);

            // One day past the four-day grace: the streak is gone, the best is not.
            Challenges.RollOver(profile, Plots, Noon(Day + Challenges.StreakGraceDays + 1), Offset);

            string line = ChallengeCopy.StreakLine(profile);
            Assert.AreEqual("Start a new streak! Best: 1 day", line);
            StringAssert.DoesNotContain("lost", line.ToLowerInvariant());
        }

        [Test]
        public void AllThreeToast_IsSyntheticAndSaysWhatTheBonusPaid()
        {
            SaveData profile = Today();
            DoEverything(profile);
            Challenges.Evaluate(profile, out ChallengeOutcome outcome);

            AchievementDefinition toast = ChallengeCopy.AllThreeToast(outcome);

            Assert.AreEqual(ChallengeCopy.AllThreeTitle, toast.Title);
            Assert.AreEqual(ChallengeCopy.Payout(RewardCalculator.ForAllChallenges()), toast.Description);
            StringAssert.StartsWith("challenge-all-", toast.Id);
            CollectionAssert.DoesNotContain(profile.UnlockedAchievementIds, toast.Id,
                "a synthetic badge is never stored");
        }
    }
}
