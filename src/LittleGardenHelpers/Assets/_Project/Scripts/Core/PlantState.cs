using System;

namespace LGH.Core
{
    /// <summary>
    /// The saved, mutable condition of one planted crop in one garden plot.
    /// Fields are public and primitive because this type round-trips through
    /// JsonUtility, which ignores properties and private fields.
    /// </summary>
    [Serializable]
    public class PlantState
    {
        public int PlotIndex;
        public string DefinitionId = "";

        /// <summary>Current stage; equals StageCount once fully grown.</summary>
        public int StageIndex;

        /// <summary>Effective growth seconds banked into the current stage.</summary>
        public float SecondsIntoStage;

        /// <summary>Water meter, 0 (bone dry) to 1 (just watered).</summary>
        public float WaterLevel01 = 1f;

        public int WeedCount;

        /// <summary>Real seconds carried toward the next weed sprouting.</summary>
        public float SecondsTowardNextWeed;

        /// <summary>UTC Unix seconds when this plant was last simulated.</summary>
        public long LastTickUnix;

        public bool IsHarvestable;
    }
}
