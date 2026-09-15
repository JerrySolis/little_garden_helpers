using System;
using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>What a badge is measured against.</summary>
    public enum AchievementCondition
    {
        Planted,
        Watered,
        Weeded,
        Harvested,
        /// <summary>Harvest a particular crop at least once. Uses CropId.</summary>
        HarvestedCrop,
        /// <summary>Harvest every crop in the catalogue at least once.</summary>
        HarvestedEveryCrop,
        PointsReached,
        CoinsReached,
        QuizCompleted,
        PerfectQuiz,
        LessonRead,
        // Serialized as an int in Resources/Content, so append only (GROWTH.md §7.7).
        /// <summary>Stats.ChallengesCompleted.</summary>
        ChallengesCompleted,
        /// <summary>Stats.BestStreakDays.</summary>
        StreakReached
    }

    /// <summary>
    /// One badge: what it is called, what earns it, and how it looks.
    ///
    /// Public fields on a [Serializable] class so the same type can be authored
    /// in a ScriptableObject and evaluated here, with no parallel Unity-side
    /// copy to keep in step.
    /// </summary>
    [Serializable]
    public class AchievementDefinition
    {
        public string Id = "";
        public string Title = "";

        /// <summary>Says exactly what to do, in words a child can act on.</summary>
        public string Description = "";

        public AchievementCondition Condition = AchievementCondition.Harvested;

        /// <summary>How many are needed. Ignored by the one-off conditions.</summary>
        public int Threshold = 1;

        /// <summary>Only used by HarvestedCrop.</summary>
        public string CropId = "";

        /// <summary>0 star, 1 badge, 2 heart, 3 coin. The screen maps this to art.</summary>
        public int BadgeStyle;
    }

    /// <summary>
    /// Decides which badges a profile has earned.
    ///
    /// Everything is measured against SaveData.Stats, which are lifetime counts,
    /// so harvesting a plot - which empties it - never takes progress away.
    /// </summary>
    public static class AchievementService
    {
        /// <summary>
        /// Unlocks every newly earned badge and returns those, in catalogue
        /// order. Already-held badges are not returned, so calling this after
        /// every tap is safe and only surfaces genuinely new unlocks.
        /// </summary>
        public static List<string> Evaluate(SaveData profile,
            IReadOnlyList<AchievementDefinition> definitions,
            IReadOnlyList<string> allCropIds)
        {
            var unlocked = new List<string>();
            if (profile == null || definitions == null) return unlocked;

            foreach (AchievementDefinition definition in definitions)
            {
                if (definition == null || string.IsNullOrEmpty(definition.Id)) continue;
                if (profile.UnlockedAchievementIds.Contains(definition.Id)) continue;
                if (!IsEarned(profile, definition, allCropIds)) continue;

                if (GardenService.UnlockAchievement(profile, definition.Id)) unlocked.Add(definition.Id);
            }

            return unlocked;
        }

        /// <summary>True when the profile currently satisfies this badge.</summary>
        public static bool IsEarned(SaveData profile, AchievementDefinition definition,
            IReadOnlyList<string> allCropIds)
        {
            if (profile == null || definition == null) return false;

            return Progress(profile, definition, allCropIds) >= Target(definition, allCropIds);
        }

        /// <summary>
        /// How far along the child is, 0 to 1. Drives the "7 / 10" caption on
        /// the badges screen, so a locked badge still shows movement.
        /// </summary>
        public static float Progress01(SaveData profile, AchievementDefinition definition,
            IReadOnlyList<string> allCropIds)
        {
            int target = Target(definition, allCropIds);
            if (target <= 0) return 1f;

            float ratio = Progress(profile, definition, allCropIds) / (float)target;
            return ratio < 0f ? 0f : (ratio > 1f ? 1f : ratio);
        }

        /// <summary>Current count towards this badge.</summary>
        public static int Progress(SaveData profile, AchievementDefinition definition,
            IReadOnlyList<string> allCropIds)
        {
            if (profile == null || definition == null) return 0;

            PlayerStats stats = profile.Stats ?? new PlayerStats();

            switch (definition.Condition)
            {
                case AchievementCondition.Planted: return stats.Planted;
                case AchievementCondition.Watered: return stats.Watered;
                case AchievementCondition.Weeded: return stats.Weeded;
                case AchievementCondition.Harvested: return stats.Harvested;
                case AchievementCondition.PointsReached: return profile.Points;
                // Lifetime coins (ECONOMY.md §11): spending must never re-lock it.
                case AchievementCondition.CoinsReached: return stats.CoinsEarned;
                case AchievementCondition.QuizCompleted: return stats.QuizzesCompleted;
                case AchievementCondition.PerfectQuiz: return stats.PerfectQuizzes;
                case AchievementCondition.LessonRead: return profile.CompletedLessonIds.Count;
                case AchievementCondition.ChallengesCompleted: return stats.ChallengesCompleted;
                case AchievementCondition.StreakReached: return stats.BestStreakDays;

                case AchievementCondition.HarvestedCrop:
                    // An empty or unknown crop id can never be satisfied, rather
                    // than unlocking for free.
                    if (string.IsNullOrEmpty(definition.CropId)) return 0;
                    return stats.HarvestedCropIds.Contains(definition.CropId) ? 1 : 0;

                case AchievementCondition.HarvestedEveryCrop:
                    return CountHarvestedFrom(stats, allCropIds);

                default: return 0;
            }
        }

        /// <summary>What Progress has to reach.</summary>
        public static int Target(AchievementDefinition definition, IReadOnlyList<string> allCropIds)
        {
            if (definition == null) return 0;

            switch (definition.Condition)
            {
                case AchievementCondition.HarvestedCrop:
                    return string.IsNullOrEmpty(definition.CropId) ? int.MaxValue : 1;

                case AchievementCondition.HarvestedEveryCrop:
                    // No catalogue means nothing to complete, so the badge must
                    // stay locked rather than unlock on a target of zero.
                    return allCropIds == null || allCropIds.Count == 0 ? int.MaxValue : allCropIds.Count;

                default:
                    return definition.Threshold < 1 ? 1 : definition.Threshold;
            }
        }

        private static int CountHarvestedFrom(PlayerStats stats, IReadOnlyList<string> allCropIds)
        {
            if (allCropIds == null) return 0;

            int count = 0;
            foreach (string id in allCropIds)
            {
                if (stats.HarvestedCropIds.Contains(id)) count++;
            }
            return count;
        }
    }
}
