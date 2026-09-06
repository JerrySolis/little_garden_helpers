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
    /// This is also the only place rewards reach the profile, so points and
    /// coins cannot drift out of step with what happened in the garden.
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
        /// </summary>
        public static PlotAction Tap(SaveData profile, int plotIndex, PlantDefinition definition, long nowUnix)
        {
            PlantState plant = PlantAt(profile, plotIndex);

            if (plant == null)
            {
                profile.Plants.Add(GardenActions.Plant(plotIndex, definition, nowUnix));
                return PlotAction.Planted;
            }

            GrowthSimulator.Advance(plant, definition, nowUnix);

            if (plant.IsHarvestable)
            {
                profile.Plants.Remove(plant);
                Award(profile, RewardCalculator.ForHarvest());
                return PlotAction.Harvested;
            }

            if (GardenActions.RemoveWeed(plant, definition, nowUnix))
            {
                Award(profile, RewardCalculator.ForWeedRemoved());
                return PlotAction.Weeded;
            }

            if (GardenActions.Water(plant, definition, nowUnix))
            {
                Award(profile, RewardCalculator.ForWatering());
                return PlotAction.Watered;
            }

            return PlotAction.StillGrowing;
        }

        /// <summary>
        /// What the next tap on this plot would do. Drives the hint icon, so the
        /// child can see what the garden needs before touching anything.
        /// </summary>
        public static PlotAction NextAction(SaveData profile, int plotIndex, PlantDefinition definition)
        {
            PlantState plant = PlantAt(profile, plotIndex);

            if (plant == null) return PlotAction.Planted;
            if (plant.IsHarvestable) return PlotAction.Harvested;
            if (plant.WeedCount > 0) return PlotAction.Weeded;
            if (plant.WaterLevel01 < 1f) return PlotAction.Watered;

            return PlotAction.StillGrowing;
        }

        private static void Award(SaveData profile, Reward reward)
        {
            profile.Points += reward.Points;
            profile.Coins += reward.Coins;
        }

        /// <summary>Records a finished quiz and pays out for it.</summary>
        public static void CompleteQuiz(SaveData profile, string quizId, int correctCount, int questionCount, long nowUnix)
        {
            if (profile == null) return;

            profile.QuizHistory.Add(new QuizRecord
            {
                QuizId = quizId ?? "",
                CorrectCount = correctCount,
                QuestionCount = questionCount,
                CompletedAtUnix = nowUnix
            });

            Award(profile, RewardCalculator.ForQuiz(correctCount, questionCount));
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
