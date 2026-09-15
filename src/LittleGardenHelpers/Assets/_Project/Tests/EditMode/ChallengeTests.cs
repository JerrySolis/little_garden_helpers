using System.Collections.Generic;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Daily jobs, docs/GROWTH.md §7.1-§7.5 and §7.7, with coins per
    /// docs/ECONOMY.md E15-E16. Fake clock: every time is a Unix second.
    /// </summary>
    public class ChallengeTests
    {
        private const int Offset = Challenges.PhilippinesUtcOffsetSeconds;
        private const int Plots = 4;

        /// <summary>A local day far from the epoch, chosen so its index is 20 000 at +08:00.</summary>
        private const int Day = 20_000;

        private static long Noon(int dayIndex) => dayIndex * 86400L - Offset + 12 * 3600L;

        private static SaveData NewProfile() => SaveData.NewProfile("Tester", Noon(Day) - 86400L * 30);

        private static void Occupy(SaveData profile, int plots, bool ripe = false)
        {
            for (int i = 0; i < plots; i++)
            {
                profile.Plants.Add(new PlantState { PlotIndex = i, DefinitionId = "tomato", IsHarvestable = ripe });
            }
        }

        /// <summary>Finishes every slot of the current day by moving the stats they read.</summary>
        private static void DoEverything(SaveData profile)
        {
            profile.Stats.Watered += 10;
            profile.Stats.Weeded += 10;
            profile.Stats.Planted += 10;
            profile.Stats.Harvested += 10;
            profile.Stats.QuizzesCompleted += 10;
        }

        // --- The day (§7.3) ---

        [Test]
        public void DayIndex_IsLocalDaysSinceTheEpoch()
        {
            Assert.AreEqual(Day, Challenges.DayIndex(Noon(Day), Offset));
            Assert.AreEqual(Day, Challenges.DayIndex(Day * 86400L - Offset, Offset), "local midnight starts the day");
            Assert.AreEqual(Day - 1, Challenges.DayIndex(Day * 86400L - Offset - 1, Offset), "one second before is yesterday");
            Assert.AreEqual(0, Challenges.DayIndex(0, 0));
        }

        [Test]
        public void RollOver_FirstCall_MakesThreeSlotsFromTheThreePools()
        {
            SaveData profile = NewProfile();
            profile.Stats.Watered = 7;
            profile.Stats.Weeded = 11;

            Assert.IsTrue(Challenges.RollOver(profile, Plots, Noon(Day), Offset));

            ChallengeDay day = profile.Challenges;
            Assert.AreEqual(Day, day.DayIndex);
            Assert.AreEqual(Challenges.SlotCount, day.Slots.Count);
            Assert.AreEqual(Challenges.WaterPool[Day % 3].Id, day.Slots[0].Id);
            Assert.AreEqual(Challenges.WeedPool[Day % 4].Id, day.Slots[1].Id);
            Assert.AreEqual(Challenges.GrowPool[Day % 3].Id, day.Slots[2].Id);
            Assert.AreEqual(7, day.Slots[0].BaseCount);
            Assert.AreEqual(11, day.Slots[1].BaseCount);
            Assert.AreEqual(Challenges.SpecOf(day.Slots[1].Id).Target, day.Slots[1].Target);
            Assert.IsFalse(day.BonusClaimed);
            foreach (ChallengeSlot slot in day.Slots) Assert.IsFalse(slot.Claimed);
        }

        [Test]
        public void RollOver_OnlyMovesForward()
        {
            SaveData profile = NewProfile();
            Challenges.RollOver(profile, Plots, Noon(Day), Offset);

            Assert.IsFalse(Challenges.RollOver(profile, Plots, Noon(Day) + 3600, Offset), "same day");
            Assert.IsTrue(Challenges.RollOver(profile, Plots, Noon(Day + 1), Offset), "next day");
            Assert.AreEqual(Day + 1, profile.Challenges.DayIndex);
        }

        [Test]
        public void RollOver_ABackwardsClock_ChangesNothing()
        {
            SaveData profile = NewProfile();
            Challenges.RollOver(profile, Plots, Noon(Day), Offset);
            profile.Stats.Watered += 1;
            string before = profile.Challenges.Slots[0].Id + profile.Challenges.Slots[0].BaseCount;

            Assert.IsFalse(Challenges.RollOver(profile, Plots, Noon(Day - 3), Offset));

            Assert.AreEqual(Day, profile.Challenges.DayIndex);
            Assert.AreEqual(before, profile.Challenges.Slots[0].Id + profile.Challenges.Slots[0].BaseCount);
        }

        [Test]
        public void RollOver_ANewDay_ClearsYesterdaysClaims()
        {
            SaveData profile = NewProfile();
            Challenges.RollOver(profile, Plots, Noon(Day), Offset);
            DoEverything(profile);
            Challenges.Evaluate(profile);
            Assert.IsTrue(profile.Challenges.BonusClaimed, "precondition");

            Challenges.RollOver(profile, Plots, Noon(Day + 1), Offset);

            Assert.IsFalse(profile.Challenges.BonusClaimed);
            Assert.AreEqual(3, profile.Challenges.Slots.Count);
            foreach (ChallengeSlot slot in profile.Challenges.Slots) Assert.IsFalse(slot.Claimed);
            Assert.AreEqual(0, Challenges.Progress(profile, 0), "counts start again from the new base");
        }

        [Test]
        public void RollOver_NullProfileOrNullDay_IsSafe()
        {
            Assert.IsFalse(Challenges.RollOver(null, Plots, Noon(Day), Offset));

            SaveData profile = NewProfile();
            profile.Challenges = null;
            Assert.IsTrue(Challenges.RollOver(profile, Plots, Noon(Day), Offset));
        }

        // --- The pools (§7.1) and no dead ends (§7.2) ---

        [Test]
        public void Pools_MatchTheTable()
        {
            CollectionAssert.AreEqual(new[] { "water_2", "water_3", "water_4" }, Ids(Challenges.WaterPool));
            CollectionAssert.AreEqual(new[] { "weed_3", "weed_5", "weed_4", "weed_6" }, Ids(Challenges.WeedPool));
            CollectionAssert.AreEqual(new[] { "quiz_1", "plant_2", "harvest_1" }, Ids(Challenges.GrowPool));

            Assert.AreEqual(4, Challenges.SpecOf("water_4").Target);
            Assert.AreEqual(6, Challenges.SpecOf("weed_6").Target);
            Assert.AreEqual("Pick a ripe plant", Challenges.SpecOf("harvest_1").Text);
            Assert.AreEqual("icon_book", Challenges.SpecOf("quiz_1").IconName);
            Assert.AreEqual(ChallengeVerb.Plant, Challenges.SpecOf("plant_2").Verb);
            Assert.IsNull(Challenges.SpecOf("perfect_quiz"), "deliberately not in the pool");
            Assert.IsNull(Challenges.SpecOf(null));
        }

        [Test]
        public void Pools_RepeatEveryTwelveDays()
        {
            var seen = new HashSet<string>();
            for (int d = Day; d < Day + 12; d++)
            {
                string set = Challenges.WaterPool[d % 3].Id + Challenges.WeedPool[d % 4].Id + Challenges.GrowPool[d % 3].Id;
                Assert.IsTrue(seen.Add(set), "no child sees the same three jobs twice in twelve days");
            }
        }

        [Test]
        public void Pick_Plant2_IsNotPickedWhenTheGardenIsFull()
        {
            int plantDay = FirstDayPicking("plant_2");
            SaveData profile = NewProfile();
            Occupy(profile, 3);

            Challenges.RollOver(profile, Plots, Noon(plantDay), Offset);

            Assert.AreEqual("harvest_1", profile.Challenges.Slots[2].Id, "one free plot: the next entry, harvest, is doable");
        }

        [Test]
        public void Pick_Harvest1_IsNotPickedWhenFullAndNothingIsRipe()
        {
            int harvestDay = FirstDayPicking("harvest_1");
            SaveData full = NewProfile();
            Occupy(full, Plots);

            Challenges.RollOver(full, Plots, Noon(harvestDay), Offset);
            Assert.AreEqual("quiz_1", full.Challenges.Slots[2].Id);

            SaveData ripe = NewProfile();
            Occupy(ripe, Plots, ripe: true);
            Challenges.RollOver(ripe, Plots, Noon(harvestDay), Offset);
            Assert.AreEqual("harvest_1", ripe.Challenges.Slots[2].Id, "a ripe plant makes it doable");
        }

        [Test]
        public void Pick_AnEmptyOrMissingPool_FallsBackToQuiz()
        {
            Assert.AreSame(Challenges.Quiz1, Challenges.Pick(null, Day, NewProfile(), Plots));
            Assert.AreSame(Challenges.Quiz1, Challenges.Pick(new ChallengeSpec[0], Day, NewProfile(), Plots));
        }

        [Test]
        public void Feasibility_WaterWeedAndQuizAreAlwaysDoable()
        {
            SaveData full = NewProfile();
            Occupy(full, Plots);

            Assert.IsTrue(Challenges.IsFeasible(Challenges.SpecOf("water_4"), full, Plots));
            Assert.IsTrue(Challenges.IsFeasible(Challenges.SpecOf("weed_6"), full, Plots));
            Assert.IsTrue(Challenges.IsFeasible(Challenges.Quiz1, full, Plots));
            Assert.IsFalse(Challenges.IsFeasible(Challenges.SpecOf("plant_2"), full, Plots));
            Assert.IsFalse(Challenges.IsFeasible(null, full, Plots));
        }

        // --- Progress (§7.5) ---

        [TestCase(ChallengeVerb.Water)]
        [TestCase(ChallengeVerb.Weed)]
        [TestCase(ChallengeVerb.Plant)]
        [TestCase(ChallengeVerb.Harvest)]
        [TestCase(ChallengeVerb.Quiz)]
        public void Progress_EachVerbsCounterDrivesItsSlot(ChallengeVerb verb)
        {
            SaveData profile = NewProfile();
            ChallengeSpec spec = FirstSpec(verb);
            profile.Challenges.DayIndex = Day;
            profile.Challenges.Slots.Add(new ChallengeSlot { Id = spec.Id, Target = spec.Target, BaseCount = 3 });
            SetStat(profile, verb, 3);

            Assert.AreEqual(0, Challenges.Progress(profile, 0));
            Assert.IsFalse(Challenges.IsDone(profile, 0));

            foreach (ChallengeVerb other in new[] { ChallengeVerb.Water, ChallengeVerb.Weed, ChallengeVerb.Plant, ChallengeVerb.Harvest, ChallengeVerb.Quiz })
            {
                if (other != verb) SetStat(profile, other, 50);
            }
            Assert.AreEqual(0, Challenges.Progress(profile, 0), "another verb's counter does not move this slot");

            SetStat(profile, verb, 3 + spec.Target - 1);
            Assert.AreEqual(spec.Target - 1, Challenges.Progress(profile, 0));

            SetStat(profile, verb, 3 + spec.Target + 5);
            Assert.AreEqual(spec.Target, Challenges.Progress(profile, 0), "clamped to the target");
            Assert.IsTrue(Challenges.IsDone(profile, 0));
        }

        [Test]
        public void Progress_BadSlotsCountNothing()
        {
            SaveData profile = NewProfile();
            profile.Challenges.Slots.Add(new ChallengeSlot { Id = "no_such_job", Target = 1, BaseCount = 0 });
            profile.Challenges.Slots.Add(new ChallengeSlot { Id = "water_2", Target = 2, BaseCount = 10 });
            profile.Stats.Watered = 4;

            Assert.AreEqual(0, Challenges.Progress(profile, 0));
            Assert.AreEqual(0, Challenges.Progress(profile, 1), "a base above the stat never goes negative");
            Assert.AreEqual(0, Challenges.Progress(profile, 7));
            Assert.AreEqual(0, Challenges.Progress(null, 0));
        }

        // --- Evaluate and rewards (§7.4, ECONOMY.md E15-E16) ---

        [Test]
        public void Rewards_AreFifteenPlusOneAndTwentyFivePlusTwo()
        {
            Assert.AreEqual(15, RewardCalculator.ForChallenge().Points);
            Assert.AreEqual(1, RewardCalculator.ForChallenge().Coins);
            Assert.AreEqual(25, RewardCalculator.ForAllChallenges().Points);
            Assert.AreEqual(2, RewardCalculator.ForAllChallenges().Coins);
        }

        [Test]
        public void Evaluate_PaysEachJobOnce()
        {
            SaveData profile = NewProfile();
            Challenges.RollOver(profile, Plots, Noon(Day), Offset);
            ChallengeSpec water = Challenges.SpecOf(profile.Challenges.Slots[0].Id);

            profile.Stats.Watered += water.Target;
            Reward first = Challenges.Evaluate(profile);

            Assert.AreEqual(15, first.Points);
            Assert.AreEqual(1, first.Coins);
            Assert.AreEqual(15, profile.Points);
            Assert.AreEqual(1, profile.Coins);
            Assert.AreEqual(1, profile.Stats.CoinsEarned, "coins go through Wallet.Earn");
            Assert.AreEqual(1, profile.Stats.ChallengesCompleted);
            Assert.IsTrue(profile.Challenges.Slots[0].Claimed);

            profile.Stats.Watered += 10;
            Reward second = Challenges.Evaluate(profile);
            Assert.AreEqual(0, second.Points);
            Assert.AreEqual(0, second.Coins);
            Assert.AreEqual(15, profile.Points);
            Assert.AreEqual(1, profile.Stats.ChallengesCompleted);
        }

        [Test]
        public void Evaluate_TheBonusPaysExactlyOnce()
        {
            SaveData profile = NewProfile();
            Challenges.RollOver(profile, Plots, Noon(Day), Offset);
            DoEverything(profile);

            Reward all = Challenges.Evaluate(profile);

            Assert.AreEqual(3 * 15 + 25, all.Points);
            Assert.AreEqual(3 * 1 + 2, all.Coins, "5 coins a day (ECONOMY.md §1.1)");
            Assert.IsTrue(profile.Challenges.BonusClaimed);
            Assert.AreEqual(3, profile.Stats.ChallengesCompleted);

            DoEverything(profile);
            Reward again = Challenges.Evaluate(profile);
            Assert.AreEqual(0, again.Points + again.Coins);
            Assert.AreEqual(70, profile.Points);
            Assert.AreEqual(5, profile.Coins);
        }

        [Test]
        public void Evaluate_BeforeAnyDayHasRolled_PaysNothing()
        {
            SaveData profile = NewProfile();
            DoEverything(profile);

            Reward reward = Challenges.Evaluate(profile);

            Assert.AreEqual(0, reward.Points + reward.Coins);
            Assert.AreEqual(0, profile.Points);
            Assert.AreEqual(0, Challenges.Evaluate(null).Points);
        }

        // --- The streak (§7.3) ---

        private static void CompleteDay(SaveData profile, int dayIndex)
        {
            Challenges.RollOver(profile, Plots, Noon(dayIndex), Offset);
            DoEverything(profile);
            Challenges.Evaluate(profile);
        }

        [Test]
        public void Streak_StartsAtOneAndGrowsOnConsecutiveDays()
        {
            SaveData profile = NewProfile();

            CompleteDay(profile, Day);
            Assert.AreEqual(1, profile.Challenges.StreakDays);
            CompleteDay(profile, Day + 1);
            Assert.AreEqual(2, profile.Challenges.StreakDays);
            Assert.AreEqual(2, profile.Stats.BestStreakDays);
            Assert.AreEqual(Day + 1, profile.Challenges.LastCompletedDayIndex);
        }

        [Test]
        public void Streak_SurvivesAFourDayGap()
        {
            SaveData profile = NewProfile();
            CompleteDay(profile, Day);

            CompleteDay(profile, Day + Challenges.StreakGraceDays);

            Assert.AreEqual(2, profile.Challenges.StreakDays, "Friday to Tuesday");
        }

        [Test]
        public void Streak_ResetsOnAFiveDayGap_AndTheBestNeverDecreases()
        {
            SaveData profile = NewProfile();
            CompleteDay(profile, Day);
            CompleteDay(profile, Day + 1);
            CompleteDay(profile, Day + 2);
            Assert.AreEqual(3, profile.Stats.BestStreakDays);

            CompleteDay(profile, Day + 2 + Challenges.StreakGraceDays + 1);

            Assert.AreEqual(1, profile.Challenges.StreakDays, "\"Start a new streak!\"");
            Assert.AreEqual(3, profile.Stats.BestStreakDays);
        }

        [Test]
        public void Streak_APartDayDoesNotCount()
        {
            SaveData profile = NewProfile();
            Challenges.RollOver(profile, Plots, Noon(Day), Offset);
            profile.Stats.Watered += 10;
            Challenges.Evaluate(profile);

            Assert.AreEqual(0, profile.Challenges.StreakDays);
            Assert.AreEqual(0, profile.Stats.BestStreakDays);
        }

        // --- Badges (§7.7), data only ---

        [Test]
        public void AchievementConditions_AreAppendedNeverInserted()
        {
            Assert.AreEqual(10, (int)AchievementCondition.LessonRead);
            Assert.AreEqual(11, (int)AchievementCondition.ChallengesCompleted);
            Assert.AreEqual(12, (int)AchievementCondition.StreakReached);
        }

        [Test]
        public void AchievementConditions_ReadTheTwoNewCounters()
        {
            SaveData profile = NewProfile();
            profile.Stats.ChallengesCompleted = 10;
            profile.Stats.BestStreakDays = 2;
            var tenJobs = new AchievementDefinition { Id = "challenge_ten", Condition = AchievementCondition.ChallengesCompleted, Threshold = 10 };
            var threeDays = new AchievementDefinition { Id = "streak_three", Condition = AchievementCondition.StreakReached, Threshold = 3 };

            Assert.IsTrue(AchievementService.IsEarned(profile, tenJobs, null));
            Assert.IsFalse(AchievementService.IsEarned(profile, threeDays, null));
            Assert.AreEqual(2, AchievementService.Progress(profile, threeDays, null));
        }

        // --- helpers ---

        private static List<string> Ids(IReadOnlyList<ChallengeSpec> pool)
        {
            var ids = new List<string>();
            foreach (ChallengeSpec spec in pool) ids.Add(spec.Id);
            return ids;
        }

        private static int FirstDayPicking(string growId)
        {
            for (int d = Day; d < Day + 3; d++)
            {
                if (Challenges.GrowPool[d % 3].Id == growId) return d;
            }
            Assert.Fail("no day picks " + growId);
            return Day;
        }

        private static ChallengeSpec FirstSpec(ChallengeVerb verb)
        {
            foreach (IReadOnlyList<ChallengeSpec> pool in new[] { Challenges.WaterPool, Challenges.WeedPool, Challenges.GrowPool })
            {
                foreach (ChallengeSpec spec in pool)
                {
                    if (spec.Verb == verb) return spec;
                }
            }
            return null;
        }

        private static void SetStat(SaveData profile, ChallengeVerb verb, int value)
        {
            switch (verb)
            {
                case ChallengeVerb.Water: profile.Stats.Watered = value; break;
                case ChallengeVerb.Weed: profile.Stats.Weeded = value; break;
                case ChallengeVerb.Plant: profile.Stats.Planted = value; break;
                case ChallengeVerb.Harvest: profile.Stats.Harvested = value; break;
                case ChallengeVerb.Quiz: profile.Stats.QuizzesCompleted = value; break;
            }
        }
    }
}
