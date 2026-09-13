using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>What a tap on a plot actually did, so the UI can react in kind.</summary>
    public enum PlotAction
    {
        /// <summary>Nothing happened - the plot is healthy and still growing.</summary>
        StillGrowing,
        Planted,
        Watered,
        Weeded,
        Harvested
    }

    /// <summary>
    /// One tap, one sensible action. Children should not have to select a tool
    /// first: an empty plot gets planted, a ripe one gets harvested, a weedy one
    /// gets weeded, a thirsty one gets watered. The plot's hint icon tells them
    /// which of those the next tap will do.
    ///
    /// This is also the only place gardening and quiz rewards reach the
    /// profile, so points and coins cannot drift out of step with what
    /// happened in the garden. Coins go through Wallet.Earn, as Shop.Sell's do.
    /// </summary>
    public static class GardenService
    {
        public static PlantState PlantAt(SaveData profile, int plotIndex)
        {
            if (profile?.Plants == null) return null;

            foreach (PlantState plant in profile.Plants)
            {
                if (plant.PlotIndex == plotIndex) return plant;
            }
            return null;
        }

        /// <summary>
        /// Resolves a tap on one plot and applies any reward earned.
        /// Priority is harvest, then weeding, then watering - the most rewarding
        /// action the plot currently offers.
        ///
        /// With no <paramref name="basket"/>, a harvest pays coins as it always
        /// has. With one, the crop goes into the basket as an item and the
        /// harvest pays no coins - the market pays instead. That switch ships
        /// only together with selling (docs/ECONOMY.md §2, D22).
        /// </summary>
        public static PlotAction Tap(SaveData profile, int plotIndex, IPlantCatalogue catalogue,
            string seedId, long nowUnix, Inventory basket = null)
        {
            PlantState plant = PlantAt(profile, plotIndex);

            if (plant == null)
            {
                PlantDefinition seed = catalogue.Get(seedId);

                // An unknown seed plants nothing rather than throwing. The
                // picker should never offer one, but a save naming a crop that
                // has since been removed must not break the garden.
                if (seed == null) return PlotAction.StillGrowing;

                profile.Plants.Add(GardenActions.Plant(plotIndex, seed, nowUnix));
                profile.Stats.Planted++;
                return PlotAction.Planted;
            }

            // Always the plant's own rules, never the selected seed's - an
            // eggplant must not grow on a tomato's timings.
            PlantDefinition definition = catalogue.Get(plant.DefinitionId);
            if (definition == null) return PlotAction.StillGrowing;

            GrowthSimulator.Advance(plant, definition, nowUnix);

            if (plant.IsHarvestable)
            {
                profile.Plants.Remove(plant);
                profile.Stats.RecordHarvest(plant.DefinitionId);
                if (basket == null)
                {
                    Award(profile, RewardCalculator.ForHarvest());
                }
                else
                {
                    basket.Add(plant.DefinitionId, 1);
                    Award(profile, RewardCalculator.ForHarvestIntoBasket());
                }
                return PlotAction.Harvested;
            }

            if (GardenActions.RemoveWeed(plant, definition, nowUnix))
            {
                profile.Stats.Weeded++;
                Award(profile, RewardCalculator.ForWeedRemoved());
                return PlotAction.Weeded;
            }

            if (GardenActions.Water(plant, definition, nowUnix))
            {
                profile.Stats.Watered++;
                Award(profile, RewardCalculator.ForWatering());
                return PlotAction.Watered;
            }

            return PlotAction.StillGrowing;
        }

        /// <summary>
        /// What the next tap on this plot would do. Drives the hint icon, so the
        /// child can see what the garden needs before touching anything.
        /// </summary>
        public static PlotAction NextAction(SaveData profile, int plotIndex, IPlantCatalogue catalogue)
        {
            PlantState plant = PlantAt(profile, plotIndex);

            if (plant == null) return PlotAction.Planted;
            if (catalogue.Get(plant.DefinitionId) == null) return PlotAction.StillGrowing;
            if (plant.IsHarvestable) return PlotAction.Harvested;
            if (plant.WeedCount > 0) return PlotAction.Weeded;
            // The same threshold GardenActions.Water acts on, so the hint never
            // promises a tap that would then do nothing.
            if (plant.WaterLevel01 < GardenActions.WaterTopUpThreshold) return PlotAction.Watered;

            return PlotAction.StillGrowing;
        }

        private static void Award(SaveData profile, Reward reward)
        {
            profile.Points += reward.Points;
            Wallet.Earn(profile, reward.Coins);
        }

        /// <summary>True if this quiz has been finished at least once before.</summary>
        public static bool HasCompletedQuiz(SaveData profile, string quizId)
        {
            if (profile?.QuizHistory == null || string.IsNullOrEmpty(quizId)) return false;

            foreach (QuizRecord record in profile.QuizHistory)
            {
                if (record.QuizId == quizId) return true;
            }
            return false;
        }

        /// <summary>
        /// Records a finished quiz and pays out for it. The first completion
        /// pays in full; retakes pay a smaller, points-only reward so practice
        /// stays worthwhile without becoming a coin farm.
        /// Returns what was earned, so the results screen can show it.
        /// </summary>
        public static Reward CompleteQuiz(SaveData profile, string quizId, int correctCount, int questionCount, long nowUnix)
        {
            if (profile == null) return Reward.None;

            bool isRepeat = HasCompletedQuiz(profile, quizId);

            profile.QuizHistory.Add(new QuizRecord
            {
                QuizId = quizId ?? "",
                CorrectCount = correctCount,
                QuestionCount = questionCount,
                CompletedAtUnix = nowUnix
            });

            profile.Stats.QuizzesCompleted++;
            if (questionCount > 0 && correctCount >= questionCount) profile.Stats.PerfectQuizzes++;

            Reward reward = isRepeat
                ? RewardCalculator.ForQuizRepeat(correctCount, questionCount)
                : RewardCalculator.ForQuiz(correctCount, questionCount);

            Award(profile, reward);
            return reward;
        }

        /// <summary>Marks a lesson as read. Returns false if it already was.</summary>
        public static bool CompleteLesson(SaveData profile, string lessonId)
        {
            if (profile == null || string.IsNullOrEmpty(lessonId)) return false;

            if (profile.CompletedLessonIds.Contains(lessonId)) return false;

            profile.CompletedLessonIds.Add(lessonId);
            return true;
        }

        /// <summary>Unlocks an achievement once. Returns false if already held.</summary>
        public static bool UnlockAchievement(SaveData profile, string achievementId)
        {
            if (profile == null || string.IsNullOrEmpty(achievementId)) return false;

            List<string> unlocked = profile.UnlockedAchievementIds;
            if (unlocked.Contains(achievementId)) return false;

            unlocked.Add(achievementId);
            return true;
        }
    }
}
