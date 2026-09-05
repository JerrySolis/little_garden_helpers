using System;

namespace LGH.Core
{
    /// <summary>The four gardening verbs, kept together so their rules are testable.</summary>
    public static class GardenActions
    {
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

        /// <summary>Refills the water meter. Returns false if it was already full.</summary>
        public static bool Water(PlantState state, PlantDefinition definition, long nowUnix)
        {
            GrowthSimulator.Advance(state, definition, nowUnix);
            if (state.WaterLevel01 >= 1f) return false;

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
