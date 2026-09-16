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
        public const int CurrentSchemaVersion = 4;

        // Defaults to 0, not CurrentSchemaVersion, so a save file written before
        // this field existed deserializes as v0 and hits the migration path.
        // Every write sets it explicitly.
        public int SchemaVersion;

        /// <summary>
        /// The profile's file stem, 32 lowercase hex (v4). Redundant with the
        /// file name on purpose, so a save copied off the tablet still says
        /// whose it is; FileSaveStore trusts the file name when they disagree.
        /// docs/PROFILES.md §3.
        /// </summary>
        public string ProfileId = "";

        /// <summary>1-14 characters since v4 (docs/PROFILES.md §5).</summary>
        public string PlayerName = "";

        /// <summary>A pack sprite name (v4). Empty means "use the list position" (docs/PROFILES.md §6).</summary>
        public string AvatarId = "";

        /// <summary>The picker's sort key (docs/PROFILES.md §4), so migration must preserve it.</summary>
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

        /// <summary>Harvested crops waiting to be sold (v3). Kept by "Start a new garden".</summary>
        public Inventory Basket = new Inventory();

        /// <summary>Shop item ids bought (v3). Tiers are derived by ToolTable.TierOf, never stored.</summary>
        public OwnedTools OwnedTools = new OwnedTools();

        /// <summary>Lifetime XP (v3). Level is derived from it by LevelCurve, never stored.</summary>
        public PlayerXp Xp = new PlayerXp();

        /// <summary>
        /// The highest level already toasted (v3). Must start at 1: a missing
        /// int reads as 0, and at 0 a fresh profile would toast "Level 1!".
        /// </summary>
        public int LevelAnnounced;

        /// <summary>Today's three jobs (v4). DayIndex 0 means no day has rolled yet. docs/GROWTH.md §7.6.</summary>
        public ChallengeDay Challenges = new ChallengeDay();

        public static SaveData NewProfile(string playerName, long nowUnix) => new SaveData
        {
            SchemaVersion = CurrentSchemaVersion,
            ProfileId = ProfileFiles.NewId(),
            PlayerName = playerName ?? "",
            AvatarId = AvatarAssignment.List[0],
            CreatedAtUnix = nowUnix,
            LastSavedAtUnix = nowUnix,
            LevelAnnounced = 1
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
        /// Every coin ever added, before any spending (v3). Added to only by
        /// Wallet.Earn, so buying a tool never lowers it.
        /// </summary>
        public int CoinsEarned;

        /// <summary>Daily jobs ever finished (v4). docs/GROWTH.md §7.6.</summary>
        public int ChallengesCompleted;

        /// <summary>The longest run of all-three-jobs days (v4). Never decreases.</summary>
        public int BestStreakDays;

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

    /// <summary>One of today's jobs. docs/GROWTH.md §7.6.</summary>
    [Serializable]
    public class ChallengeSlot
    {
        public string Id = "";
        public int Target;

        /// <summary>The lifetime stat when this day started; progress is the stat minus this.</summary>
        public int BaseCount;

        public bool Claimed;
    }

    /// <summary>
    /// The day's jobs and the streak. A List of a [Serializable] class: the
    /// shape List&lt;PlantState&gt; already proves JsonUtility round-trips.
    /// </summary>
    [Serializable]
    public class ChallengeDay
    {
        /// <summary>Local days since the epoch (Challenges.DayIndex). 0 means no day has rolled yet.</summary>
        public int DayIndex;

        public List<ChallengeSlot> Slots = new List<ChallengeSlot>();
        public bool BonusClaimed;
        public int StreakDays;
        public int LastCompletedDayIndex;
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

            // Before the version steps, because the v3 back-fill reads Stats and
            // QuizHistory. JsonUtility leaves an object field null when it was
            // not in the file, which is what these restore.
            if (data.Stats == null) data.Stats = new PlayerStats();
            if (data.Stats.HarvestedCropIds == null) data.Stats.HarvestedCropIds = new List<string>();
            if (data.Plants == null) data.Plants = new List<PlantState>();
            if (data.UnlockedAchievementIds == null) data.UnlockedAchievementIds = new List<string>();
            if (data.CompletedLessonIds == null) data.CompletedLessonIds = new List<string>();
            if (data.QuizHistory == null) data.QuizHistory = new List<QuizRecord>();
            if (data.Basket == null) data.Basket = new Inventory();
            if (data.Basket.Stacks == null) data.Basket.Stacks = new List<InventoryStack>();
            if (data.OwnedTools == null) data.OwnedTools = new OwnedTools();
            if (data.OwnedTools.ItemIds == null) data.OwnedTools.ItemIds = new List<string>();
            if (data.Xp == null) data.Xp = new PlayerXp();
            if (data.Challenges == null) data.Challenges = new ChallengeDay();
            if (data.Challenges.Slots == null) data.Challenges.Slots = new List<ChallengeSlot>();
            if (data.ProfileId == null) data.ProfileId = "";
            if (data.AvatarId == null) data.AvatarId = "";

            // v0 -> v1: saves written before SchemaVersion existed.
            if (data.SchemaVersion < 1)
            {
                data.SchemaVersion = 1;
            }

            // v1 -> v2: activity counters added for achievements. Purely
            // additive, so an older save simply starts counting from zero.
            if (data.SchemaVersion < 2)
            {
                data.SchemaVersion = 2;
            }

            // v2 -> v3: the economy. The basket and tools start empty and the
            // coins are kept (docs/ECONOMY.md §8). Nothing could be spent
            // before v3, so every coin held was earned. XP is back-filled from
            // the counters a v2 save already has (docs/LEVELS.md §7.3), and
            // LevelAnnounced starts at 1 so a back-filled level of 2 or more is
            // announced once.
            if (data.SchemaVersion < 3)
            {
                data.Stats.CoinsEarned = data.Coins > 0 ? data.Coins : 0;
                data.Xp.Xp = BackfillXp(data);
                data.LevelAnnounced = 1;
                data.SchemaVersion = 3;
            }

            // v3 -> v4: per-child profiles and daily jobs (docs/PROFILES.md §8,
            // docs/GROWTH.md §7.6). Everything the child has is kept; the
            // challenge day and its two counters start empty. A save migrated
            // outside FileSaveStore gets a fresh id here; the store sets the id
            // from the file name. The name is tidied once, in this step, and one
            // that fails §5 becomes "Gardener" rather than a blank tile.
            // CreatedAtUnix is untouched: it is the picker's sort key.
            if (data.SchemaVersion < 4)
            {
                if (!ProfileFiles.IsValidId(data.ProfileId)) data.ProfileId = ProfileFiles.NewId();
                if (string.IsNullOrEmpty(data.AvatarId)) data.AvatarId = AvatarAssignment.List[0];
                data.PlayerName = ProfileNames.NormalizeOrDefault(data.PlayerName);
                data.SchemaVersion = 4;
            }

            // Future steps go here, one `if` per version, never renumbered.

            if (data.Xp.Xp < 0) data.Xp.Xp = 0;
            if (data.Xp.Xp > XpTable.XpCap) data.Xp.Xp = XpTable.XpCap;
            if (data.LevelAnnounced < 1) data.LevelAnnounced = 1;
            if (data.LevelAnnounced > LevelCurve.MaxLevel) data.LevelAnnounced = LevelCurve.MaxLevel;

            return data;
        }

        /// <summary>
        /// docs/LEVELS.md §7.3: XP for work done before XP existed, from the
        /// counters a v2 save holds. Stats.Harvested does not say which crop,
        /// so every harvest counts as pechay except one of each long crop ever
        /// picked, and care is not counted at all. It never over-credits.
        /// </summary>
        public static int BackfillXp(SaveData data)
        {
            if (data == null) return 0;

            long xp = 0;

            if (data.QuizHistory != null)
            {
                var seenQuizIds = new List<string>();
                foreach (QuizRecord record in data.QuizHistory)
                {
                    if (record == null || record.QuestionCount <= 0) continue;
                    string id = record.QuizId ?? "";
                    if (seenQuizIds.Contains(id)) continue;
                    seenQuizIds.Add(id);
                    xp += XpTable.QuizFirstCompletionXp;
                }
            }

            if (data.Stats != null)
            {
                if (data.Stats.Harvested > 0) xp += data.Stats.Harvested * (long)XpTable.PechayHarvestXp;

                if (data.Stats.HarvestedCropIds != null)
                {
                    var seenCropIds = new List<string>();
                    foreach (string cropId in data.Stats.HarvestedCropIds)
                    {
                        int extra = XpTable.HarvestXp(cropId) - XpTable.PechayHarvestXp;
                        if (extra <= 0 || seenCropIds.Contains(cropId)) continue;
                        seenCropIds.Add(cropId);
                        xp += extra;
                    }
                }
            }

            return xp > XpTable.XpCap ? XpTable.XpCap : (int)xp;
        }
    }
}
