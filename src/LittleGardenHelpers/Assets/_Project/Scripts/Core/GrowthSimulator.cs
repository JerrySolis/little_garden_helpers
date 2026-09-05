using System;

namespace LGH.Core
{
    /// <summary>
    /// Advances a plant to the present moment.
    ///
    /// Growth is time-based against the wall clock, not frame time, so a plant
    /// keeps developing while the app is closed - the "real-world plant growth
    /// cycle" the project requires. Growth is not free, though: it only accrues
    /// while the plant is watered and not overrun with weeds, so neglect stalls
    /// a crop instead of quietly finishing it.
    /// </summary>
    public static class GrowthSimulator
    {
        /// <summary>
        /// Brings <paramref name="state"/> up to <paramref name="nowUnix"/>.
        /// Safe to call every frame, on load, and after returning from
        /// background; it is idempotent once caught up.
        /// </summary>
        public static void Advance(PlantState state, PlantDefinition definition, long nowUnix)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            // A clock that jumped backwards (timezone change, manual set) must
            // never rewind progress. Skip the tick and re-anchor.
            double elapsed = nowUnix - state.LastTickUnix;
            state.LastTickUnix = nowUnix;
            if (elapsed <= 0d) return;

            // Measure the growth window against the state as it stood at the
            // START of the window - before this window's weeds and drainage are
            // applied - otherwise a long absence retroactively cancels growth
            // the plant genuinely earned while it was still healthy.
            double growthSeconds = EffectiveGrowthSeconds(state, definition, elapsed);

            AccrueWeeds(state, definition, elapsed);
            DrainWater(state, definition, elapsed);
            ApplyGrowth(state, definition, growthSeconds);
        }

        /// <summary>
        /// How much of the elapsed window actually counted as growth. The plant
        /// grows until whichever comes first: the water runs out, the weeds
        /// reach the stall threshold, or the window ends.
        /// </summary>
        private static double EffectiveGrowthSeconds(PlantState state, PlantDefinition definition, double elapsed)
        {
            if (state.WeedCount >= definition.MaxWeedsBeforeStall) return 0d;
            if (state.WaterLevel01 <= 0f) return 0d;

            double window = elapsed;

            if (definition.WaterDecayPerSecond > 0f)
            {
                double secondsUntilDry = state.WaterLevel01 / definition.WaterDecayPerSecond;
                if (secondsUntilDry < window) window = secondsUntilDry;
            }

            double secondsUntilStall = SecondsUntilWeedStall(state, definition);
            if (secondsUntilStall < window) window = secondsUntilStall;

            return window > 0d ? window : 0d;
        }

        /// <summary>
        /// Real seconds before enough weeds sprout to stall growth, measured
        /// from the state as it stood at the start of the window.
        /// </summary>
        private static double SecondsUntilWeedStall(PlantState state, PlantDefinition definition)
        {
            if (definition.WeedSpawnIntervalSeconds <= 0) return double.MaxValue;

            int weedsBeforeStall = definition.MaxWeedsBeforeStall - state.WeedCount;
            if (weedsBeforeStall <= 0) return 0d;

            // The first weed is already partly grown; the rest need a full interval each.
            double toNextWeed = definition.WeedSpawnIntervalSeconds - state.SecondsTowardNextWeed;
            return toNextWeed + (weedsBeforeStall - 1) * (double)definition.WeedSpawnIntervalSeconds;
        }

        private static void AccrueWeeds(PlantState state, PlantDefinition definition, double elapsed)
        {
            if (definition.WeedSpawnIntervalSeconds <= 0) return;

            double carried = state.SecondsTowardNextWeed + elapsed;
            int sprouted = (int)(carried / definition.WeedSpawnIntervalSeconds);

            state.WeedCount += sprouted;
            state.SecondsTowardNextWeed = (float)(carried - (double)sprouted * definition.WeedSpawnIntervalSeconds);

            // Cap so a month-long absence does not need a month of weeding.
            int cap = definition.MaxWeedsBeforeStall + 2;
            if (state.WeedCount > cap) state.WeedCount = cap;
        }

        private static void DrainWater(PlantState state, PlantDefinition definition, double elapsed)
        {
            double level = state.WaterLevel01 - elapsed * definition.WaterDecayPerSecond;
            state.WaterLevel01 = level <= 0d ? 0f : (float)level;
        }

        private static void ApplyGrowth(PlantState state, PlantDefinition definition, double growthSeconds)
        {
            if (growthSeconds <= 0d) return;

            double banked = state.SecondsIntoStage + growthSeconds;

            while (state.StageIndex < definition.StageCount)
            {
                int needed = definition.DurationOfStage(state.StageIndex);
                if (needed <= 0) { state.StageIndex++; continue; }
                if (banked < needed) break;

                banked -= needed;
                state.StageIndex++;
            }

            if (state.StageIndex >= definition.StageCount)
            {
                // Fully grown: clamp so surplus time does not accumulate.
                state.StageIndex = definition.StageCount;
                state.SecondsIntoStage = 0f;
                state.IsHarvestable = true;
                return;
            }

            state.SecondsIntoStage = (float)banked;
        }

        /// <summary>True when the plant needs the child to water it.</summary>
        public static bool NeedsWater(PlantState state) => state.WaterLevel01 <= 0f;

        /// <summary>True when weeds have stalled the plant entirely.</summary>
        public static bool IsChokedByWeeds(PlantState state, PlantDefinition definition)
            => state.WeedCount >= definition.MaxWeedsBeforeStall;

        /// <summary>Progress through the current stage, 0 to 1, for the UI.</summary>
        public static float StageProgress01(PlantState state, PlantDefinition definition)
        {
            if (state.StageIndex >= definition.StageCount) return 1f;
            int needed = definition.DurationOfStage(state.StageIndex);
            if (needed <= 0) return 1f;
            float progress = state.SecondsIntoStage / needed;
            return progress < 0f ? 0f : (progress > 1f ? 1f : progress);
        }
    }
}
