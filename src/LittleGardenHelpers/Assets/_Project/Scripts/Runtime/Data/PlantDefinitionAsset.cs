using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Editor-authored crop. Teammates add new plants here in the Inspector -
    /// no code, no database. Create via Assets > Create > Little Garden Helpers.
    /// </summary>
    [CreateAssetMenu(menuName = "Little Garden Helpers/Plant Definition", fileName = "Plant_")]
    public class PlantDefinitionAsset : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id written into save files. Never rename after release.")]
        public string id = "tomato";
        public string displayName = "Tomato";

        [Tooltip("Where this crop sits in the seed picker, lowest first. Ties " +
                 "are broken by display name, so the row never changes order " +
                 "between two machines. Pechay is 0 because it is the 3-minute " +
                 "demo crop: a fresh profile opens on the one plant whose whole " +
                 "loop fits in a single session. The other three run in hours.")]
        public int displayOrder;

        [Tooltip("One sprite per growth stage PLUS one for the ripe plant, so " +
                 "this array must be exactly one longer than Stage Durations. " +
                 "Index 0 is the freshly planted seed; the last index is ready " +
                 "to harvest.")]
        public Sprite[] stageSprites;

        [Header("Growth")]
        [Tooltip("Seconds of watered, weed-free growth each stage needs.")]
        public int[] stageDurationsSeconds = { 300, 600, 900 };

        [Header("Care")]
        [Tooltip("Real seconds for a full water meter to run dry.")]
        public int secondsToDryOut = 14400;
        public int weedSpawnIntervalSeconds = 3600;
        public int maxWeedsBeforeStall = 3;

        /// <summary>How many stage sprites this crop has authored.</summary>
        public int StageSpriteCount => stageSprites?.Length ?? 0;

        /// <summary>
        /// The sprite for a given growth stage. StageIndex reaches StageCount
        /// when the plant is ripe, which is why there is one more sprite than
        /// there are stages. Clamps rather than throwing, so a half-filled
        /// array during authoring shows the last sprite instead of an error.
        /// </summary>
        public Sprite SpriteForStage(int stageIndex)
        {
            if (stageSprites == null || stageSprites.Length == 0) return null;

            int index = Mathf.Clamp(stageIndex, 0, stageSprites.Length - 1);
            return stageSprites[index];
        }

        /// <summary>Converts to the engine-free type the simulation runs on.</summary>
        public PlantDefinition ToDefinition() => new PlantDefinition
        {
            Id = id,
            DisplayName = displayName,
            StageDurationsSeconds = stageDurationsSeconds,
            WaterDecayPerSecond = secondsToDryOut > 0 ? 1f / secondsToDryOut : 0f,
            WeedSpawnIntervalSeconds = weedSpawnIntervalSeconds,
            MaxWeedsBeforeStall = maxWeedsBeforeStall
        };
    }
}
