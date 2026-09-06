using System;
using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>
    /// The whole player profile as it is written to disk.
    ///
    /// Everything here is a public field of a primitive, string, [Serializable]
    /// class, or List of those - JsonUtility silently drops properties,
    /// dictionaries, and DateTime, so times are stored as Unix seconds.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Bump when the shape changes, then migrate in SaveMigrator.</summary>
        public const int CurrentSchemaVersion = 2;

        // Defaults to 0, not CurrentSchemaVersion, so a save file written before
        // this field existed deserializes as v0 and hits the migration path.
        // Every write sets it explicitly.
        public int SchemaVersion;

        public string PlayerName = "";
        public long CreatedAtUnix;
        public long LastSavedAtUnix;

        public int Points;
        public int Coins;

        /// <summary>
        /// The seed the child last chose in the picker. Remembered so a garden
        /// opens the way they left it. Empty means "not chosen yet"; the screen
        /// falls back to the first crop in the catalogue.
        /// </summary>
        public string SelectedSeedId = "";

        /// <summary>Lifetime activity counts. Never reset, including on harvest.</summary>
        public PlayerStats Stats = new PlayerStats();

        public List<PlantState> Plants = new List<PlantState>();
        public List<string> UnlockedAchievementIds = new List<string>();
        public List<string> CompletedLessonIds = new List<string>();
        public List<QuizRecord> QuizHistory = new List<QuizRecord>();

        public static SaveData NewProfile(string playerName, long nowUnix) => new SaveData
        {
            SchemaVersion = CurrentSchemaVersion,
            PlayerName = playerName ?? "",
            CreatedAtUnix = nowUnix,
            LastSavedAtUnix = nowUnix
        };
    }

    /// <summary>
    /// How much gardening the child has done, over the whole life of the
    /// profile. Achievements are measured against these rather than against
    /// what is in the garden right now, because harvesting empties a plot and
    /// progress a child has earned must not disappear with the plant.
    /// </summary>
    [Serializable]
    public class PlayerStats
    {
        public int Planted;
        public int Watered;
        public int Weeded;
        public int Harvested;
        public int QuizzesCompleted;
        public int PerfectQuizzes;

        /// <summary>
        /// Every crop id harvested at least once. A list rather than a set
        /// because JsonUtility cannot serialize a HashSet; treat it as a set
        /// and check Contains before adding.
        /// </summary>
        public List<string> HarvestedCropIds = new List<string>();

        public void RecordHarvest(string cropId)
        {
            Harvested++;
            if (string.IsNullOrEmpty(cropId)) return;
            if (!HarvestedCropIds.Contains(cropId)) HarvestedCropIds.Add(cropId);
        }
    }

    [Serializable]
    public class QuizRecord
    {
        public string QuizId = "";
        public int CorrectCount;
        public int QuestionCount;
        public long CompletedAtUnix;
    }

    /// <summary>
    /// Upgrades a save written by an older build. Every migration step is
    /// additive so a child never loses a garden to an app update.
    /// </summary>
    public static class SaveMigrator
    {
        public static SaveData Migrate(SaveData data)
        {
            if (data == null) return null;

            // v0 -> v1: saves written before SchemaVersion existed.
            if (data.SchemaVersion < 1)
            {
                data.SchemaVersion = 1;
            }

            // v1 -> v2: activity counters added for achievements. Purely
            // additive, so an older save simply starts counting from zero -
            // JsonUtility leaves the whole Stats object null when the field was
            // not in the file, which is what this restores.
            if (data.SchemaVersion < 2)
            {
                data.SchemaVersion = 2;
            }

            // Future steps go here, one `if` per version, never renumbered.

            if (data.Stats == null) data.Stats = new PlayerStats();
            if (data.Stats.HarvestedCropIds == null) data.Stats.HarvestedCropIds = new List<string>();
            if (data.Plants == null) data.Plants = new List<PlantState>();
            if (data.UnlockedAchievementIds == null) data.UnlockedAchievementIds = new List<string>();
            if (data.CompletedLessonIds == null) data.CompletedLessonIds = new List<string>();
            if (data.QuizHistory == null) data.QuizHistory = new List<QuizRecord>();

            return data;
        }
    }
}
