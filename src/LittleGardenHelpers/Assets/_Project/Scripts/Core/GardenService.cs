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
    /// A tap's full result once tools can reach more than the tapped plot.
    /// PlotAction keeps its members because hint sprites are indexed by it;
    /// the extra reach is carried here instead, allocation-free. TOOLS.md §2.6.
    /// </summary>
    public struct TapResult
    {
        /// <summary>What happened to the tapped plot. Still drives the hint and the sound.</summary>
        public PlotAction Action;

        /// <summary>Bit i set = plot i was watered by this tap, the tapped plot included.</summary>
        public int WateredMask;

        /// <summary>Plots this tap watered, 0 to 4.</summary>
        public int WateredCount;

        /// <summary>Weeds this tap pulled from the tapped plot, 0 to 2.</summary>
        public int WeedsPulled;
    }

    /// <summary>
    /// One tap, one sensible action. Children should not have to select a tool
    /// first: an empty plot gets planted, a ripe one gets harvested, a weedy one
    /// gets weeded, a thirsty one gets watered. The plot's hint icon tells them
    /// which of those the next tap will do.
    ///
    /// This is also the only place gardening and quiz rewards reach the
    /// profile, so points, coins and XP cannot drift out of step with what
    /// happened in the garden. Coins go through Wallet.Earn, as Shop.Sell's do;
    /// XP goes through AddXp, in the same call as the PlayerStats counter it is
    /// aligned with (docs/LEVELS.md §1.4).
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
            string seedId, long nowUnix, Inventory basket = null) =>
            TapWithTools(profile, plotIndex, catalogue, seedId, nowUnix, basket).Action;

        /// <summary>
        /// The tap the garden screen makes. With the economy on, the profile's
        /// own basket, tools and XP are used; with it off, this is exactly
        /// <see cref="Tap(SaveData, int, IPlantCatalogue, string, long, Inventory)"/>
        /// with no basket. The screen passes <see cref="EconomySettings.EconomyEnabled"/>.
        /// </summary>
        public static PlotAction Tap(SaveData profile, int plotIndex, IPlantCatalogue catalogue,
            string seedId, long nowUnix, bool economyEnabled) =>
            TapDetailed(profile, plotIndex, catalogue, seedId, nowUnix, economyEnabled).Action;

        /// <summary>
        /// <see cref="Tap(SaveData, int, IPlantCatalogue, string, long, bool)"/>
        /// with the whole result, so the screen can splash every plot the can
        /// reached and raise every weed the glove pulled (docs/TOOLS.md §5).
        /// With the economy off the tools are tier 1: one plot in the mask and
        /// at most one weed.
        /// </summary>
        public static TapResult TapDetailed(SaveData profile, int plotIndex, IPlantCatalogue catalogue,
            string seedId, long nowUnix, bool economyEnabled) =>
            economyEnabled
                ? TapWithTools(profile, plotIndex, catalogue, seedId, nowUnix,
                    profile?.Basket, profile?.OwnedTools, profile?.Xp)
                : TapWithTools(profile, plotIndex, catalogue, seedId, nowUnix);

        /// <summary>
        /// <see cref="Tap(SaveData, int, IPlantCatalogue, string, long, Inventory)"/>, with the tools the child has bought. The priority
        /// is the same; a tool only changes how far the chosen action reaches.
        /// The can acts only when the tapped plot itself wants water, the glove
        /// only on the tapped plot, and the basket not at all - it pays at the
        /// sale (Shop.Sell). Tools reach GardenActions and never GrowthSimulator,
        /// so no tool changes how a plant grows. docs/TOOLS.md §2.
        ///
        /// Tiers come from <paramref name="owned"/> and XP goes to
        /// <paramref name="xp"/> - normally the profile's own OwnedTools and Xp.
        /// Null owned means every tool at tier 1; null xp records no XP. Both
        /// null is exactly <see cref="Tap(SaveData, int, IPlantCatalogue, string, long, Inventory)"/>.
        ///
        /// XP is written here and never read: no level changes what a tap does
        /// (LEVELS.md §0).
        /// </summary>
        public static TapResult TapWithTools(SaveData profile, int plotIndex, IPlantCatalogue catalogue,
            string seedId, long nowUnix, Inventory basket = null, OwnedTools owned = null, PlayerXp xp = null)
        {
            var result = new TapResult { Action = PlotAction.StillGrowing };
            PlantState plant = PlantAt(profile, plotIndex);

            if (plant == null)
            {
                PlantDefinition seed = catalogue.Get(seedId);

                // An unknown seed plants nothing rather than throwing. The
                // picker should never offer one, but a save naming a crop that
                // has since been removed must not break the garden.
                if (seed == null) return result;

                profile.Plants.Add(GardenActions.Plant(plotIndex, seed, nowUnix));
                profile.Stats.Planted++;
                result.Action = PlotAction.Planted;
                return result;
            }

            // Always the plant's own rules, never the selected seed's - an
            // eggplant must not grow on a tomato's timings.
            PlantDefinition definition = catalogue.Get(plant.DefinitionId);
            if (definition == null) return result;

            GrowthSimulator.Advance(plant, definition, nowUnix);

            if (plant.IsHarvestable)
            {
                profile.Plants.Remove(plant);
                profile.Stats.RecordHarvest(plant.DefinitionId);
                AddXp(xp, XpTable.HarvestXp(plant.DefinitionId));
                if (basket == null)
                {
                    Award(profile, RewardCalculator.ForHarvest());
                }
                else
                {
                    basket.Add(plant.DefinitionId, 1);
                    Award(profile, RewardCalculator.ForHarvestIntoBasket());
                }
                result.Action = PlotAction.Harvested;
                return result;
            }

            // Points and stats are per weed and per plant, not per tap, so a
            // bought tool never slows a child's badges down. TOOLS.md §2.5.
            int pullsAllowed = ToolTable.GloveWeedsPerPull(ToolTable.TierOf(owned, ToolId.Glove));
            while (result.WeedsPulled < pullsAllowed && GardenActions.RemoveWeed(plant, definition, nowUnix))
            {
                result.WeedsPulled++;
                profile.Stats.Weeded++;
                Award(profile, RewardCalculator.ForWeedRemoved());
                AddXp(xp, XpTable.CareXp(plant.DefinitionId));
            }
            if (result.WeedsPulled > 0)
            {
                result.Action = PlotAction.Weeded;
                return result;
            }

            if (GardenActions.Water(plant, definition, nowUnix))
            {
                RecordWatering(profile, plant, xp, ref result);
                int extraPlots = ToolTable.CanPlotsPerWaterTap(ToolTable.TierOf(owned, ToolId.Can)) - 1;
                if (extraPlots > 0) SpillWater(profile, plant, catalogue, nowUnix, extraPlots, xp, ref result);
                result.Action = PlotAction.Watered;
            }

            return result;
        }

        /// <summary>
        /// Waters up to <paramref name="extraPlots"/> other thirsty plants,
        /// driest first, lower plot number on a tie. Ripe plants are skipped;
        /// weedy ones are watered and keep their weeds. Nothing is planted or
        /// harvested. A selection pass per plot rather than a sort, so a tap
        /// allocates nothing. TOOLS.md §2.2.
        /// </summary>
        private static void SpillWater(SaveData profile, PlantState tapped, IPlantCatalogue catalogue,
            long nowUnix, int extraPlots, PlayerXp xp, ref TapResult result)
        {
            List<PlantState> plants = profile.Plants;

            foreach (PlantState other in plants)
            {
                if (other == tapped) continue;
                PlantDefinition definition = catalogue.Get(other.DefinitionId);
                if (definition != null) GrowthSimulator.Advance(other, definition, nowUnix);
            }

            for (int reached = 0; reached < extraPlots; reached++)
            {
                PlantState driest = null;
                foreach (PlantState other in plants)
                {
                    if (other == tapped || other.IsHarvestable) continue;
                    if (other.WaterLevel01 >= GardenActions.WaterTopUpThreshold) continue;
                    if (catalogue.Get(other.DefinitionId) == null) continue;

                    if (driest == null
                        || other.WaterLevel01 < driest.WaterLevel01
                        || (other.WaterLevel01 == driest.WaterLevel01 && other.PlotIndex < driest.PlotIndex))
                    {
                        driest = other;
                    }
                }

                // A watered plant is back at 1.0, above the threshold, so the
                // next pass cannot pick it again.
                if (driest == null || !GardenActions.Water(driest, catalogue.Get(driest.DefinitionId), nowUnix)) return;
                RecordWatering(profile, driest, xp, ref result);
            }
        }

        /// <summary>XP is the watered plant's crop's, not the tapped plant's.</summary>
        private static void RecordWatering(SaveData profile, PlantState watered, PlayerXp xp, ref TapResult result)
        {
            // The garden has four plots; a save naming a plot outside 0-30 gets
            // no mask bit rather than a shift that wraps onto a real plot.
            int plotIndex = watered.PlotIndex;
            if (plotIndex >= 0 && plotIndex < 31) result.WateredMask |= 1 << plotIndex;
            result.WateredCount++;
            profile.Stats.Watered++;
            Award(profile, RewardCalculator.ForWatering());
            AddXp(xp, XpTable.CareXp(watered.DefinitionId));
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

        /// <summary>
        /// "Start a new garden": empties every plot and touches nothing else.
        /// Points, coins, badges, lessons, quiz history, lifetime stats, the
        /// name and the chosen seed all stay - the Settings row and its
        /// confirmation both promise that, so a test holds it. docs/UI.md §6.9.
        /// Returns false if the garden was already empty.
        /// </summary>
        public static bool ResetGarden(SaveData profile)
        {
            if (profile?.Plants == null || profile.Plants.Count == 0) return false;

            profile.Plants.Clear();
            return true;
        }

        private static void Award(SaveData profile, Reward reward)
        {
            profile.Points += reward.Points;
            Wallet.Earn(profile, reward.Coins);
        }

        /// <summary>
        /// The only place XP is added. Never subtracts, and stops at the cap.
        /// A null ledger records nothing, which is how the economy-off build
        /// behaves exactly as before.
        /// </summary>
        private static void AddXp(PlayerXp xp, int amount)
        {
            if (xp == null || amount <= 0) return;

            int room = XpTable.XpCap - xp.Xp;
            if (room <= 0) return;

            xp.Xp += amount < room ? amount : room;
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
        ///
        /// XP is flat on a first completion whatever the score, and 0 on a
        /// retake, so a weaker reader never levels slower (LEVELS.md X9, X10).
        /// </summary>
        public static Reward CompleteQuiz(SaveData profile, string quizId, int correctCount, int questionCount,
            long nowUnix, PlayerXp xp = null)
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
            if (!isRepeat && questionCount > 0) AddXp(xp, XpTable.QuizFirstCompletionXp);
            return reward;
        }

        /// <summary>
        /// The quiz screen's call. Coins and points are the same either way
        /// (D19); only XP depends on <paramref name="economyEnabled"/>.
        /// </summary>
        public static Reward CompleteQuiz(SaveData profile, string quizId, int correctCount, int questionCount,
            long nowUnix, bool economyEnabled) =>
            CompleteQuiz(profile, quizId, correctCount, questionCount, nowUnix, economyEnabled ? profile?.Xp : null);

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
