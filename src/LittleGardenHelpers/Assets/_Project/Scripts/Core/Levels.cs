using System;

namespace LGH.Core
{
    /// <summary>
    /// A profile's lifetime XP. XP never decreases and is paid only by
    /// GardenService, on the same call that bumps the PlayerStats counter it
    /// is aligned with (docs/LEVELS.md §1.4).
    ///
    /// Stored on the profile as SaveData.Xp since schema v3 (LEVELS.md §7.3);
    /// a class rather than a bare int so GardenService can take it as a ledger
    /// that may be null (economy off, no XP).
    /// </summary>
    [Serializable]
    public class PlayerXp
    {
        public int Xp;
    }

    /// <summary>
    /// docs/LEVELS.md §1.1 (6ff6560), transcribed. Everything not listed pays
    /// 0 XP by name (§1.2): planting, pechay care, a quiz repeat, a perfect
    /// score, selling, buying, owning a tool, and time passing.
    /// </summary>
    public static class XpTable
    {
        /// <summary>X9: the first completion of a quiz id, any score.</summary>
        public const int QuizFirstCompletionXp = 20;

        /// <summary>X5, X6: per okra, tomato or eggplant watered, per weed pulled from one.</summary>
        public const int LongCropCareXp = 2;

        /// <summary>X1-X4.</summary>
        public const int PechayHarvestXp = 1;
        public const int OkraHarvestXp = 30;
        public const int TomatoHarvestXp = 40;
        public const int EggplantHarvestXp = 60;

        /// <summary>§2. Integer safety, not a design limit.</summary>
        public const int XpCap = 999_999;

        /// <summary>An unknown crop id pays 0, as the growth and tool rules treat it.</summary>
        public static int HarvestXp(string cropId)
        {
            switch (cropId)
            {
                case EconomyTable.Pechay: return PechayHarvestXp;
                case EconomyTable.Okra: return OkraHarvestXp;
                case EconomyTable.Tomato: return TomatoHarvestXp;
                case EconomyTable.Eggplant: return EggplantHarvestXp;
                default: return 0;
            }
        }

        /// <summary>
        /// X5-X7. Pechay care pays 0 because its water can be re-tapped every
        /// 12 seconds (§3).
        /// </summary>
        public static int CareXp(string cropId)
        {
            switch (cropId)
            {
                case EconomyTable.Okra:
                case EconomyTable.Tomato:
                case EconomyTable.Eggplant:
                    return LongCropCareXp;
                default:
                    return 0;
            }
        }
    }

    /// <summary>
    /// docs/LEVELS.md §2: level is a pure function of XP. Nothing in the
    /// garden, the shop or growth reads it - a level is a name, never a gate.
    /// </summary>
    public static class LevelCurve
    {
        public const int MaxLevel = 10;

        // Index = level - 1. Private so no caller can overwrite a designed value.
        private static readonly int[] XpToReachTable = { 0, 3, 35, 75, 130, 210, 340, 520, 800, 1200 };

        private static readonly string[] TitleTable =
        {
            "New Gardener", "Seed Planter", "Water Helper", "Weed Puller", "Sprout Helper",
            "Plant Keeper", "Green Grower", "Crop Farmer", "Harvest Hero", "Garden Master"
        };

        public static int LevelCount => XpToReachTable.Length;
        public static int TitleCount => TitleTable.Length;

        /// <summary>XP needed to reach <paramref name="level"/>, clamped to 1..MaxLevel.</summary>
        public static int XpToReach(int level) => XpToReachTable[ClampLevel(level) - 1];

        /// <summary>1..10. XP below 0 reads as 0.</summary>
        public static int LevelFor(int xp)
        {
            int level = 1;
            while (level < MaxLevel && xp >= XpToReachTable[level]) level++;
            return level;
        }

        /// <summary>XP still needed for the next level; 0 at the top level.</summary>
        public static int XpToNext(int xp)
        {
            int level = LevelFor(xp);
            if (level == MaxLevel) return 0;
            return XpToReachTable[level] - (xp < 0 ? 0 : xp);
        }

        /// <summary>How far into the current level, 0..1; 1 at the top level.</summary>
        public static float Progress01(int xp)
        {
            int level = LevelFor(xp);
            if (level == MaxLevel) return 1f;

            int from = XpToReachTable[level - 1];
            int to = XpToReachTable[level];
            int into = (xp < 0 ? 0 : xp) - from;
            return (float)into / (to - from);
        }

        public static string Title(int level) => TitleTable[ClampLevel(level) - 1];

        private static int ClampLevel(int level) => level < 1 ? 1 : level > MaxLevel ? MaxLevel : level;
    }

    /// <summary>
    /// docs/LEVELS.md §6.1: what the Progress panel's level row shows, derived
    /// from XP so the screen only copies strings.
    /// </summary>
    public static class LevelRow
    {
        public const string TopLevelCaption = "Top level!";

        /// <summary>The number drawn on the badge.</summary>
        public static string Number(int xp) => LevelCurve.LevelFor(xp).ToString();

        /// <summary>"Level 3: Water Helper".</summary>
        public static string Title(int xp)
        {
            int level = LevelCurve.LevelFor(xp);
            return "Level " + level + ": " + LevelCurve.Title(level);
        }

        /// <summary>0..1 into the current level; a full bar at the top level.</summary>
        public static float Fill(int xp) => LevelCurve.Progress01(xp);

        /// <summary>"17 more to Level 4", or "Top level!".</summary>
        public static string Caption(int xp)
        {
            int level = LevelCurve.LevelFor(xp);
            if (level == LevelCurve.MaxLevel) return TopLevelCaption;
            return LevelCurve.XpToNext(xp) + " more to Level " + (level + 1);
        }
    }

    /// <summary>
    /// docs/LEVELS.md §6.2: one toast, for the highest level reached, never
    /// one per level crossed. The runtime hook is LGH-11's; the rule is here
    /// so it is testable.
    /// </summary>
    public static class LevelToast
    {
        /// <summary>The toast's BadgeStyle: 0-3 are the badge styles, 4 is level_badge.</summary>
        public const int LevelBadgeStyle = 4;

        /// <summary>
        /// The level to announce, or 0 for none. Level 1 is never announced,
        /// and a level already announced is never announced again.
        /// </summary>
        public static int ShouldAnnounce(int xp, int levelAnnounced)
        {
            int level = LevelCurve.LevelFor(xp);
            return level > 1 && level > levelAnnounced ? level : 0;
        }

        /// <summary>
        /// A synthetic badge so the existing toast queue can show a level-up.
        /// Never added to the catalogue or to UnlockedAchievementIds.
        /// </summary>
        public static AchievementDefinition For(int level)
        {
            int n = level < 1 ? 1 : level > LevelCurve.MaxLevel ? LevelCurve.MaxLevel : level;
            return new AchievementDefinition
            {
                Id = "level-" + n,
                Title = "Level " + n + "!",
                Description = "You are a " + LevelCurve.Title(n) + " now.",
                BadgeStyle = LevelBadgeStyle,
                Threshold = n
            };
        }
    }
}
