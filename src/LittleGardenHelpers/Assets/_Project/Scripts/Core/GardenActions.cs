using System;

namespace LGH.Core
{
    /// <summary>The four gardening verbs, kept together so their rules are testable.</summary>
    public static class GardenActions
    {
        /// <summary>
        /// How empty the meter has to be before watering does anything. Without
        /// it the meter is below full one second after planting, so the hint
        /// asks for water on every launch and a child can farm watering points
        /// one tap per second. GardenService.NextAction reads this same
        /// constant, so the plot hint and the main menu can never disagree.
        /// docs/GROWTH.md §6.
        /// </summary>
        public const float WaterTopUpThreshold = 0.9f;

        public static PlantState Plant(int plotIndex, PlantDefinition definition, long nowUnix)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            return new PlantState
            {
                PlotIndex = plotIndex,
                DefinitionId = definition.Id,
                StageIndex = 0,
                SecondsIntoStage = 0f,
                WaterLevel01 = 1f, // planting counts as the first watering
                WeedCount = 0,
                SecondsTowardNextWeed = 0f,
                LastTickUnix = nowUnix,
                IsHarvestable = false
            };
        }

        /// <summary>
        /// Refills the water meter. Returns false if the plant is still wet
        /// enough not to want it - see <see cref="WaterTopUpThreshold"/>.
        /// </summary>
        public static bool Water(PlantState state, PlantDefinition definition, long nowUnix)
        {
            GrowthSimulator.Advance(state, definition, nowUnix);
            if (state.WaterLevel01 >= WaterTopUpThreshold) return false;

            state.WaterLevel01 = 1f;
            return true;
        }

        /// <summary>Pulls one weed. Returns false if there was nothing to pull.</summary>
        public static bool RemoveWeed(PlantState state, PlantDefinition definition, long nowUnix)
        {
            GrowthSimulator.Advance(state, definition, nowUnix);
            if (state.WeedCount <= 0) return false;

            state.WeedCount--;
            return true;
        }

        /// <summary>
        /// Harvests a mature crop, clearing the plot. Returns false if the plant
        /// is not ready, so the UI can show an encouraging "not yet" instead.
        /// </summary>
        public static bool TryHarvest(PlantState state, PlantDefinition definition, long nowUnix)
        {
            GrowthSimulator.Advance(state, definition, nowUnix);
            return state.IsHarvestable;
        }
    }
}
