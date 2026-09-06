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
        public const int CurrentSchemaVersion = 1;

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

            // Future steps go here, one `if` per version, never renumbered.

            if (data.Plants == null) data.Plants = new List<PlantState>();
            if (data.UnlockedAchievementIds == null) data.UnlockedAchievementIds = new List<string>();
            if (data.CompletedLessonIds == null) data.CompletedLessonIds = new List<string>();
            if (data.QuizHistory == null) data.QuizHistory = new List<QuizRecord>();

            return data;
        }
    }
}
