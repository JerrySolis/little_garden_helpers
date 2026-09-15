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
        public static Reward Evaluate(SaveData profile)
        {
            ChallengeDay day = profile?.Challenges;
            if (day?.Slots == null || day.Slots.Count != SlotCount) return Reward.None;
            if (profile.Stats == null) profile.Stats = new PlayerStats();

            var earned = Reward.None;
            int claimed = 0;

            for (int i = 0; i < SlotCount; i++)
            {
                ChallengeSlot slot = day.Slots[i];
                if (slot == null) continue;

                if (!slot.Claimed && Progress(profile, i) >= TargetOf(slot))
                {
                    slot.Claimed = true;
                    profile.Stats.ChallengesCompleted++;
                    Add(ref earned, RewardCalculator.ForChallenge());
                }
                if (slot.Claimed) claimed++;
            }

            if (claimed == SlotCount && !day.BonusClaimed)
            {
                day.BonusClaimed = true;
                Add(ref earned, RewardCalculator.ForAllChallenges());

                day.StreakDays = day.LastCompletedDayIndex > 0 && day.DayIndex - day.LastCompletedDayIndex <= StreakGraceDays
                    ? day.StreakDays + 1
                    : 1;
                day.LastCompletedDayIndex = day.DayIndex;
                if (day.StreakDays > profile.Stats.BestStreakDays) profile.Stats.BestStreakDays = day.StreakDays;
            }

            if (earned.Points == 0 && earned.Coins == 0) return Reward.None;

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
}
