using System;

namespace LGH.Core
{
    /// <summary>
    /// The unchanging recipe for one crop: how long each growth stage takes and
    /// how quickly it needs attention. Authored in the editor as a
    /// PlantDefinitionAsset and converted to this plain type for simulation.
    /// </summary>
    [Serializable]
    public class PlantDefinition
    {
        public string Id = "tomato";
        public string DisplayName = "Tomato";

        /// <summary>
        /// Seconds of *effective growth* each stage needs. Length is the number
        /// of stages; the plant is harvestable once the last one completes.
        /// Effective growth only accrues while the plant is watered and not
        /// choked by weeds, so real elapsed time is always longer than this.
        /// </summary>
        public int[] StageDurationsSeconds = { 300, 600, 900 };

        /// <summary>Fraction of the water meter lost per real second.</summary>
        public float WaterDecayPerSecond = 1f / 14400f; // dry after 4 hours

        /// <summary>Real seconds between new weeds sprouting.</summary>
        public int WeedSpawnIntervalSeconds = 3600;

        /// <summary>
        /// Weeds tolerated before growth stalls entirely. Below this the plant
        /// still grows, so a child is never hard-blocked by a short absence.
        /// </summary>
        public int MaxWeedsBeforeStall = 3;

        public int StageCount => StageDurationsSeconds?.Length ?? 0;

        public int DurationOfStage(int stageIndex)
        {
            if (StageDurationsSeconds == null) return 0;
            if (stageIndex < 0 || stageIndex >= StageDurationsSeconds.Length) return 0;
            return StageDurationsSeconds[stageIndex];
        }
    }
}
