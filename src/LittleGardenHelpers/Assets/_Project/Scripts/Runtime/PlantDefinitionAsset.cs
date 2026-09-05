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
        public Sprite[] stageSprites;

        [Header("Growth")]
        [Tooltip("Seconds of watered, weed-free growth each stage needs.")]
        public int[] stageDurationsSeconds = { 300, 600, 900 };

        [Header("Care")]
        [Tooltip("Real seconds for a full water meter to run dry.")]
        public int secondsToDryOut = 14400;
        public int weedSpawnIntervalSeconds = 3600;
        public int maxWeedsBeforeStall = 3;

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
