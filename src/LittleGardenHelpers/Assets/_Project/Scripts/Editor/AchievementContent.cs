using System.Collections.Generic;
using LGH.Core;
using LGH.Runtime;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// The starter badge set.
    ///
    /// Ordered so the first badge lands within a minute of starting - a child
    /// who sees nothing happen for ten minutes has no reason to believe badges
    /// exist. Descriptions say exactly what to do, because a locked badge is
    /// only motivating if the child knows how to earn it.
    ///
    /// This seeds the asset; after that it is edited in the Inspector.
    /// </summary>
    public static class AchievementContent
    {
        public const string AssetPath = "Assets/_Project/Resources/Content/Achievements.asset";

        // BadgeStyle: 0 star, 1 badge, 2 heart, 3 coin. 4 is level_badge, used
        // only by the level-up toast (LevelToast.LevelBadgeStyle), never here.
        private const int Star = 0;
        private const int Badge = 1;
        private const int Heart = 2;
        private const int Coin = 3;

        public static AchievementCatalogueAsset CreateOrUpdate()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<AchievementCatalogueAsset>(AssetPath);
            bool isNew = catalogue == null;
            if (isNew) catalogue = ScriptableObject.CreateInstance<AchievementCatalogueAsset>();

            catalogue.achievements = new List<AchievementDefinition>
            {
                Make("first-seed", "First Seed", "Plant your very first seed.",
                    AchievementCondition.Planted, 1, Star),

                Make("first-harvest", "First Harvest", "Harvest a plant you grew yourself.",
                    AchievementCondition.Harvested, 1, Star),

                // Third, not eleventh. Finishing one of today's jobs is the
                // fastest badge in the game - watering two plants earns it - and
                // this list is ordered by how soon a badge can land, not by when
                // it was written. Order is display only: nothing indexes the
                // catalogue by position, and saves key on UnlockedAchievementIds.
                Make("challenge_first", "First Job Done", "Finish one of today's jobs.",
                    AchievementCondition.ChallengesCompleted, 1, Badge),

                Make("green-thumb", "Green Thumb", "Water your plants 10 times.",
                    AchievementCondition.Watered, 10, Heart),

                Make("weed-warrior", "Weed Warrior", "Pull out 10 weeds.",
                    AchievementCondition.Weeded, 10, Badge),

                Make("bookworm", "Bookworm", "Read a gardening lesson all the way through.",
                    AchievementCondition.LessonRead, 1, Badge),

                Make("quiz-star", "Quiz Star", "Answer every question in a quiz correctly.",
                    AchievementCondition.PerfectQuiz, 1, Star),

                Make("kamatis-king", "Kamatis King", "Harvest a tomato.",
                    AchievementCondition.HarvestedCrop, 1, Heart, cropId: "tomato"),

                Make("farmer", "Busy Farmer", "Harvest 10 plants.",
                    AchievementCondition.Harvested, 10, Badge),

                Make("full-basket", "Full Basket", "Harvest every kind of vegetable at least once.",
                    AchievementCondition.HarvestedEveryCrop, 1, Star),

                Make("rich-gardener", "Rich Gardener", "Collect 50 coins.",
                    AchievementCondition.CoinsReached, 50, Coin),

                // The rest of the daily jobs, docs/GROWTH.md §7.7. These two are
                // long hauls, so they sit with the other long hauls.
                Make("challenge_ten", "Busy Helper", "Finish ten jobs.",
                    AchievementCondition.ChallengesCompleted, 10, Badge),

                Make("streak_three", "Three Days Running", "Finish all your jobs three days in a row.",
                    AchievementCondition.StreakReached, 3, Star)
            };

            if (isNew) AssetDatabase.CreateAsset(catalogue, AssetPath);
            EditorUtility.SetDirty(catalogue);
            return catalogue;
        }

        private static AchievementDefinition Make(string id, string title, string description,
            AchievementCondition condition, int threshold, int badgeStyle, string cropId = "") =>
            new AchievementDefinition
            {
                Id = id,
                Title = title,
                Description = description,
                Condition = condition,
                Threshold = threshold,
                CropId = cropId,
                BadgeStyle = badgeStyle
            };
    }
}
