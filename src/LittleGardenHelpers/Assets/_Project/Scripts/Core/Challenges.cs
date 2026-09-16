using System.Collections.Generic;

namespace LGH.Core
{
    public enum ChallengeVerb
    {
        Water,
        Weed,
        Plant,
        Harvest,
        Quiz
    }

    /// <summary>One job a day can hold, from docs/GROWTH.md §7.1's table.</summary>
    public sealed class ChallengeSpec
    {
        public readonly string Id;
        public readonly ChallengeVerb Verb;
        public readonly int Target;
        public readonly string Text;
        public readonly string IconName;

        public ChallengeSpec(string id, ChallengeVerb verb, int target, string text, string iconName)
        {
            Id = id;
            Verb = verb;
            Target = target;
            Text = text;
            IconName = iconName;
        }
    }

    /// <summary>
    /// What one <see cref="Challenges.Evaluate(SaveData, out ChallengeOutcome)"/>
    /// actually changed. All zeroes when nothing did.
    /// </summary>
    public struct ChallengeOutcome
    {
        /// <summary>Jobs that finished on this call, 0 to <see cref="Challenges.SlotCount"/>.</summary>
        public readonly int JobsClaimed;

        /// <summary>Points and coins for those jobs alone, without the bonus.</summary>
        public readonly Reward JobReward;

        /// <summary>True on the one call that finished the third job.</summary>
        public readonly bool BonusClaimed;

        /// <summary>The all-three bonus, or none.</summary>
        public readonly Reward BonusReward;

        /// <summary>The streak after this call, for the toast and the panel.</summary>
        public readonly int StreakDays;

        public ChallengeOutcome(int jobsClaimed, Reward jobReward, bool bonusClaimed, Reward bonusReward, int streakDays)
        {
            JobsClaimed = jobsClaimed;
            JobReward = jobReward;
            BonusClaimed = bonusClaimed;
            BonusReward = bonusReward;
            StreakDays = streakDays;
        }

        public bool AnythingHappened => JobsClaimed > 0 || BonusClaimed;

        /// <summary>
        /// Two outcomes added together, for a screen that has to hold one back
        /// and may be handed a second before it can show either - a job finished
        /// behind an open panel (docs/GROWTH.md §8.2). Adding rather than
        /// replacing is what keeps the held line honest: two jobs claimed on two
        /// calls read as "2 jobs done!" and pay what both paid.
        ///
        /// The higher streak wins, not the later one: an outcome that claimed no
        /// job carries StreakDays 0, and that must never lower a real streak.
        /// </summary>
        public ChallengeOutcome Plus(ChallengeOutcome later) =>
            new ChallengeOutcome(
                JobsClaimed + later.JobsClaimed,
                new Reward { Points = JobReward.Points + later.JobReward.Points,
                             Coins = JobReward.Coins + later.JobReward.Coins },
                BonusClaimed || later.BonusClaimed,
                new Reward { Points = BonusReward.Points + later.BonusReward.Points,
                             Coins = BonusReward.Coins + later.BonusReward.Coins },
                later.StreakDays > StreakDays ? later.StreakDays : StreakDays);
    }

    /// <summary>
    /// Daily gardening jobs: three a day, one from each fixed pool, the same
    /// for every child on every tablet that day. docs/GROWTH.md §7.
    ///
    /// Progress is never counted by a call site. It is the lifetime stat
    /// minus the stat when the day rolled over, so a tap only has to move
    /// PlayerStats as it already does; Evaluate turns finished jobs into a
    /// payout. The day index is local time, with the UTC offset passed in so
    /// this stays engine-free.
    /// </summary>
    public static class Challenges
    {
        public const int SlotCount = 3;

        /// <summary>Carries a Friday streak to a Tuesday, over a Monday holiday (§7.3).</summary>
        public const int StreakGraceDays = 4;

        /// <summary>The fallback offset when the device's cannot be read. No daylight saving.</summary>
        public const int PhilippinesUtcOffsetSeconds = 28800;

        private const long SecondsPerDay = 86400L;

        public static readonly ChallengeSpec Quiz1 =
            new ChallengeSpec("quiz_1", ChallengeVerb.Quiz, 1, "Finish a quiz", "icon_book");

        /// <summary>Slot A, picked by dayIndex % 3.</summary>
        public static readonly IReadOnlyList<ChallengeSpec> WaterPool = new[]
        {
            new ChallengeSpec("water_2", ChallengeVerb.Water, 2, "Water 2 plants", "hint_water"),
            new ChallengeSpec("water_3", ChallengeVerb.Water, 3, "Water 3 plants", "hint_water"),
            new ChallengeSpec("water_4", ChallengeVerb.Water, 4, "Water 4 plants", "hint_water")
        };

        /// <summary>Slot B, picked by dayIndex % 4. The order is §7.1's, not ascending.</summary>
        public static readonly IReadOnlyList<ChallengeSpec> WeedPool = new[]
        {
            new ChallengeSpec("weed_3", ChallengeVerb.Weed, 3, "Pull 3 weeds", "hint_weed"),
            new ChallengeSpec("weed_5", ChallengeVerb.Weed, 5, "Pull 5 weeds", "hint_weed"),
            new ChallengeSpec("weed_4", ChallengeVerb.Weed, 4, "Pull 4 weeds", "hint_weed"),
            new ChallengeSpec("weed_6", ChallengeVerb.Weed, 6, "Pull 6 weeds", "hint_weed")
        };

        /// <summary>Slot C, picked by dayIndex % 3.</summary>
        public static readonly IReadOnlyList<ChallengeSpec> GrowPool = new[]
        {
            Quiz1,
            new ChallengeSpec("plant_2", ChallengeVerb.Plant, 2, "Plant 2 seeds", "hint_plant"),
            new ChallengeSpec("harvest_1", ChallengeVerb.Harvest, 1, "Pick a ripe plant", "hint_harvest")
        };

        public static int DayIndex(long nowUnix, int utcOffsetSeconds) =>
            (int)((nowUnix + utcOffsetSeconds) / SecondsPerDay);

        public static ChallengeSpec SpecOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            ChallengeSpec spec = Find(WaterPool, id) ?? Find(WeedPool, id);
            return spec ?? Find(GrowPool, id);
        }

        /// <summary>
        /// Starts a new day's jobs if the local day is later than the stored
        /// one. A clock moved backwards does nothing - no new set, no second
        /// payout - as GrowthSimulator.Advance never rewinds (§7.3). Reads
        /// PlantState.IsHarvestable as stored, so call it after the plants have
        /// been caught up to now. Returns true if a new day was started.
        /// </summary>
        public static bool RollOver(SaveData profile, int plotCount, long nowUnix, int utcOffsetSeconds)
        {
            if (profile == null) return false;
            if (profile.Challenges == null) profile.Challenges = new ChallengeDay();
            if (profile.Stats == null) profile.Stats = new PlayerStats();

            ChallengeDay day = profile.Challenges;
            int today = DayIndex(nowUnix, utcOffsetSeconds);
            if (today <= day.DayIndex) return false;

            day.DayIndex = today;
            day.BonusClaimed = false;
            if (day.Slots == null) day.Slots = new List<ChallengeSlot>();
            day.Slots.Clear();

            AddSlot(profile, Pick(WaterPool, today, profile, plotCount));
            AddSlot(profile, Pick(WeedPool, today, profile, plotCount));
            AddSlot(profile, Pick(GrowPool, today, profile, plotCount));
            return true;
        }

        /// <summary>
        /// The pool entry for this day, walking forward past any job the
        /// garden cannot do (§7.2). quiz_1 is always doable, so it is the
        /// answer when nothing else is.
        /// </summary>
        public static ChallengeSpec Pick(IReadOnlyList<ChallengeSpec> pool, int dayIndex, SaveData profile, int plotCount)
        {
            if (pool == null || pool.Count == 0) return Quiz1;

            int start = ((dayIndex % pool.Count) + pool.Count) % pool.Count;
            for (int step = 0; step < pool.Count; step++)
            {
                ChallengeSpec spec = pool[(start + step) % pool.Count];
                if (IsFeasible(spec, profile, plotCount)) return spec;
            }
            return Quiz1;
        }

        /// <summary>
        /// §7.2. Water, weed and quiz are always possible while pechay exists
        /// and is fast; planting needs enough free plots; a harvest needs a
        /// ripe plant or a free plot to grow a pechay in.
        /// </summary>
        public static bool IsFeasible(ChallengeSpec spec, SaveData profile, int plotCount)
        {
            if (spec == null) return false;

            switch (spec.Verb)
            {
                case ChallengeVerb.Plant:
                    return FreePlots(profile, plotCount) >= spec.Target;
                case ChallengeVerb.Harvest:
                    return AnyRipe(profile) || FreePlots(profile, plotCount) >= 1;
                default:
                    return true;
            }
        }

        /// <summary>How far along a slot is, 0 to its target.</summary>
        public static int Progress(SaveData profile, int slotIndex)
        {
            ChallengeSlot slot = SlotAt(profile, slotIndex);
            if (slot == null) return 0;

            int target = TargetOf(slot);
            if (target == int.MaxValue) return 0;

            int done = CurrentStat(profile.Stats, SpecOf(slot.Id).Verb) - slot.BaseCount;
            return done < 0 ? 0 : (done > target ? target : done);
        }

        public static bool IsDone(SaveData profile, int slotIndex)
        {
            ChallengeSlot slot = SlotAt(profile, slotIndex);
            return slot != null && (slot.Claimed || Progress(profile, slotIndex) >= TargetOf(slot));
        }

        /// <summary>
        /// Every one of today's jobs is finished. What the main menu button's
        /// glyph swaps on (docs/GROWTH.md §8.2), so a child can see from the
        /// menu whether there is anything left to do. False on a profile that
        /// has no day yet, which is what an unrolled save looks like.
        /// </summary>
        public static bool AllDone(SaveData profile)
        {
            ChallengeDay day = profile?.Challenges;
            if (day?.Slots == null || day.Slots.Count != SlotCount) return false;

            for (int i = 0; i < SlotCount; i++)
            {
                if (!IsDone(profile, i)) return false;
            }
            return true;
        }

        /// <summary>
        /// Claims every newly finished job and, once, the all-three bonus, and
        /// pays for them: points to the profile, coins through Wallet.Earn.
        /// Updates Stats.ChallengesCompleted, the streak and
        /// Stats.BestStreakDays. Returns what was newly earned, or Reward.None,
        /// so calling it after every tap is safe - the same contract as
        /// AchievementService.Evaluate.
        ///
        /// Not gated on EconomySettings.EconomyEnabled: like a quiz's coins
        /// (D19), a job pays the same with the switch either way.
        /// </summary>
        public static Reward Evaluate(SaveData profile) => Evaluate(profile, out _);

        /// <summary>
        /// As <see cref="Evaluate(SaveData)"/>, and also says what happened, so
        /// a screen can word the message and fire the toast without counting
        /// the slots again. The jobs and the bonus are kept apart because they
        /// are two different pieces of feedback: MessagePanel says "Job done!"
        /// and the toast says "All three jobs done!" (docs/GROWTH.md §8.2).
        /// </summary>
        public static Reward Evaluate(SaveData profile, out ChallengeOutcome outcome)
        {
            outcome = default;

            ChallengeDay day = profile?.Challenges;
            if (day?.Slots == null || day.Slots.Count != SlotCount) return Reward.None;
            if (profile.Stats == null) profile.Stats = new PlayerStats();

            var jobs = Reward.None;
            var bonus = Reward.None;
            int jobsClaimed = 0;
            int claimed = 0;

            for (int i = 0; i < SlotCount; i++)
            {
                ChallengeSlot slot = day.Slots[i];
                if (slot == null) continue;

                if (!slot.Claimed && Progress(profile, i) >= TargetOf(slot))
                {
                    slot.Claimed = true;
                    jobsClaimed++;
                    profile.Stats.ChallengesCompleted++;
                    Add(ref jobs, RewardCalculator.ForChallenge());
                }
                if (slot.Claimed) claimed++;
            }

            bool bonusJustClaimed = false;
            if (claimed == SlotCount && !day.BonusClaimed)
            {
                day.BonusClaimed = true;
                bonusJustClaimed = true;
                Add(ref bonus, RewardCalculator.ForAllChallenges());

                day.StreakDays = day.LastCompletedDayIndex > 0 && day.DayIndex - day.LastCompletedDayIndex <= StreakGraceDays
                    ? day.StreakDays + 1
                    : 1;
                day.LastCompletedDayIndex = day.DayIndex;
                if (day.StreakDays > profile.Stats.BestStreakDays) profile.Stats.BestStreakDays = day.StreakDays;
            }

            var earned = jobs;
            Add(ref earned, bonus);
            if (earned.Points == 0 && earned.Coins == 0) return Reward.None;

            outcome = new ChallengeOutcome(jobsClaimed, jobs, bonusJustClaimed, bonus, day.StreakDays);

            profile.Points += earned.Points;
            Wallet.Earn(profile, earned.Coins);
            return earned;
        }

        private static void AddSlot(SaveData profile, ChallengeSpec spec)
        {
            profile.Challenges.Slots.Add(new ChallengeSlot
            {
                Id = spec.Id,
                Target = spec.Target,
                BaseCount = CurrentStat(profile.Stats, spec.Verb),
                Claimed = false
            });
        }

        private static ChallengeSlot SlotAt(SaveData profile, int slotIndex)
        {
            List<ChallengeSlot> slots = profile?.Challenges?.Slots;
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Count) return null;
            return slots[slotIndex];
        }

        /// <summary>
        /// The stored target, validated at the save boundary: an unknown id can
        /// never be finished, and a missing target falls back to the spec's.
        /// </summary>
        private static int TargetOf(ChallengeSlot slot)
        {
            ChallengeSpec spec = SpecOf(slot.Id);
            if (spec == null) return int.MaxValue;
            return slot.Target > 0 ? slot.Target : spec.Target;
        }

        private static int CurrentStat(PlayerStats stats, ChallengeVerb verb)
        {
            if (stats == null) return 0;

            switch (verb)
            {
                case ChallengeVerb.Water: return stats.Watered;
                case ChallengeVerb.Weed: return stats.Weeded;
                case ChallengeVerb.Plant: return stats.Planted;
                case ChallengeVerb.Harvest: return stats.Harvested;
                case ChallengeVerb.Quiz: return stats.QuizzesCompleted;
                default: return 0;
            }
        }

        private static int FreePlots(SaveData profile, int plotCount)
        {
            int occupied = 0;
            if (profile?.Plants != null)
            {
                foreach (PlantState plant in profile.Plants)
                {
                    if (plant != null && plant.PlotIndex >= 0 && plant.PlotIndex < plotCount) occupied++;
                }
            }
            int free = plotCount - occupied;
            return free < 0 ? 0 : free;
        }

        private static bool AnyRipe(SaveData profile)
        {
            if (profile?.Plants == null) return false;

            foreach (PlantState plant in profile.Plants)
            {
                if (plant != null && plant.IsHarvestable) return true;
            }
            return false;
        }

        private static ChallengeSpec Find(IReadOnlyList<ChallengeSpec> pool, string id)
        {
            foreach (ChallengeSpec spec in pool)
            {
                if (spec.Id == id) return spec;
            }
            return null;
        }

        private static void Add(ref Reward total, Reward reward)
        {
            total.Points += reward.Points;
            total.Coins += reward.Coins;
        }
    }

    /// <summary>
    /// Every sentence the Challenge panel, the message line and the all-three
    /// toast say, kept out of the MonoBehaviours the way MarketCopy is - so the
    /// wording is testable and the numbers are read from RewardCalculator
    /// rather than typed twice.
    ///
    /// docs/GROWTH.md §8.1 prints "4 coins" for the bonus; the shipped constant
    /// is AllChallengesBonusCoins = 2 (ECONOMY.md E15-E16, applied when §7.5 was
    /// built). Nothing here repeats a number, so the panel follows the code.
    /// </summary>
    public static class ChallengeCopy
    {
        public const string Title = "Today's Jobs";
        public const string NoStreakYet = "Do today's jobs to start a streak!";
        public const string AllThreeTitle = "All three jobs done!";

        /// <summary>reward_badge, the bonus row's glyph. 0 star, 1 badge, 2 heart, 3 coin.</summary>
        public const int AllThreeBadgeStyle = 1;

        /// <summary>"+15 points and 1 coin". A zero part is left out.</summary>
        public static string Payout(Reward reward)
        {
            if (reward.Points > 0 && reward.Coins > 0) return "+" + Points(reward.Points) + " and " + Coins(reward.Coins);
            if (reward.Coins > 0) return "+" + Coins(reward.Coins);
            return "+" + Points(reward.Points);
        }

        /// <summary>The MessagePanel line for the jobs that just finished (§8.2).</summary>
        public static string JobDone(ChallengeOutcome outcome)
        {
            string lead = outcome.JobsClaimed > 1 ? outcome.JobsClaimed + " jobs done!" : "Job done!";
            return lead + " " + Payout(outcome.JobReward);
        }

        /// <summary>The toast's second line: what the bonus paid.</summary>
        public static string AllThreeLine(Reward bonus) => Payout(bonus);

        /// <summary>
        /// A synthetic badge so the existing toast queue can announce the day,
        /// exactly as LevelToast.For does for a level-up. Never added to the
        /// catalogue or to UnlockedAchievementIds.
        /// </summary>
        public static AchievementDefinition AllThreeToast(ChallengeOutcome outcome) =>
            new AchievementDefinition
            {
                Id = "challenge-all-" + outcome.StreakDays,
                Title = AllThreeTitle,
                Description = AllThreeLine(outcome.BonusReward),
                BadgeStyle = AllThreeBadgeStyle,
                Threshold = Challenges.SlotCount
            };

        /// <summary>BonusRow's two lines, §8.1.</summary>
        public static string BonusRow() =>
            "All three done:\n" + Payout(RewardCalculator.ForAllChallenges());

        /// <summary>"Water 3 plants", or "" for a slot no build understands.</summary>
        public static string RowText(SaveData profile, int slotIndex)
        {
            ChallengeSpec spec = Challenges.SpecOf(SlotIdAt(profile, slotIndex));
            return spec != null ? spec.Text : "";
        }

        /// <summary>The art pack name for a row's glyph, or "" if there is no spec.</summary>
        public static string RowIcon(SaveData profile, int slotIndex)
        {
            ChallengeSpec spec = Challenges.SpecOf(SlotIdAt(profile, slotIndex));
            return spec != null ? spec.IconName : "";
        }

        /// <summary>"2 / 3" under a row's sentence. The stored target wins, as TargetOf does.</summary>
        public static string RowProgress(SaveData profile, int slotIndex)
        {
            ChallengeSlot slot = SlotAt(profile, slotIndex);
            ChallengeSpec spec = Challenges.SpecOf(slot != null ? slot.Id : "");
            if (slot == null || spec == null) return "";

            int target = slot.Target > 0 ? slot.Target : spec.Target;
            return Challenges.Progress(profile, slotIndex) + " / " + target;
        }

        /// <summary>
        /// StreakLine, §8.3. Never a penalty and never a lost-streak animation:
        /// a broken streak invites a new one and names the best, which is the
        /// number Stats.BestStreakDays keeps and never lowers.
        /// </summary>
        public static string StreakLine(SaveData profile)
        {
            ChallengeDay day = profile?.Challenges;
            if (day == null) return NoStreakYet;

            int best = profile.Stats != null ? profile.Stats.BestStreakDays : 0;
            bool live = day.LastCompletedDayIndex > 0 &&
                        day.DayIndex - day.LastCompletedDayIndex <= Challenges.StreakGraceDays;

            if (day.BonusClaimed) return Days(day.StreakDays) + " in a row!";
            if (live) return "Keep it going! " + Days(day.StreakDays) + " so far";
            if (best > 0) return "Start a new streak! Best: " + Days(best);
            return NoStreakYet;
        }

        private static ChallengeSlot SlotAt(SaveData profile, int slotIndex)
        {
            ChallengeDay day = profile?.Challenges;
            if (day?.Slots == null || slotIndex < 0 || slotIndex >= day.Slots.Count) return null;
            return day.Slots[slotIndex];
        }

        private static string SlotIdAt(SaveData profile, int slotIndex)
        {
            ChallengeSlot slot = SlotAt(profile, slotIndex);
            return slot != null ? slot.Id : "";
        }

        private static string Points(int points) => points == 1 ? "1 point" : points + " points";

        private static string Coins(int coins) => coins == 1 ? "1 coin" : coins + " coins";

        private static string Days(int days) => days == 1 ? "1 day" : days + " days";
    }
}
