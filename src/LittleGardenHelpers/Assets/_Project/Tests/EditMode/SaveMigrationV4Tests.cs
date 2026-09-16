using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Schema v4: per-child profile fields (docs/PROFILES.md §8) and the daily
    /// jobs' data (docs/GROWTH.md §7.6), with the v3 -> v4 migration proven on a
    /// captured real v3 save.
    ///
    /// Engine-free. The JsonUtility and FileSaveStore halves are
    /// LGH.Tests.Content.SaveJsonTests and ProfileStoreTests.
    /// </summary>
    public class SaveMigrationV4Tests
    {
        private const long T0 = 1_700_000_000L;

        /// <summary>
        /// SaveFixtures.V3CapturedProfileJson, field for field, as JsonUtility
        /// hands it to the migrator: the v4 fields are absent from the file, so
        /// the strings keep their "" initialisers, Challenges keeps its fresh
        /// object and the two new counters read 0.
        /// </summary>
        public static SaveData CapturedV3() => new SaveData
        {
            SchemaVersion = 3,
            PlayerName = "Gardener",
            CreatedAtUnix = 1789053033,
            LastSavedAtUnix = 1789501418,
            Points = 1395,
            Coins = 89,
            SelectedSeedId = "pechay",
            Stats = new PlayerStats
            {
                Planted = 69,
                Watered = 57,
                Weeded = 38,
                Harvested = 57,
                QuizzesCompleted = 2,
                PerfectQuizzes = 0,
                CoinsEarned = 289,
                HarvestedCropIds = new List<string> { "tomato", "okra", "pechay", "eggplant" }
            },
            Plants = new List<PlantState>
            {
                Plant(2, 111255f, 6855f),
                Plant(3, 111255f, 6855f),
                Plant(1, 111254f, 6854f),
                Plant(0, 111254f, 6854f)
            },
            UnlockedAchievementIds = new List<string>
            {
                "first-seed", "bookworm", "green-thumb", "first-harvest", "kamatis-king",
                "full-basket", "farmer", "rich-gardener", "weed-warrior"
            },
            CompletedLessonIds = new List<string> { "garden-basics", "garden-crops" },
            QuizHistory = new List<QuizRecord>
            {
                new QuizRecord { QuizId = "garden-basics", CorrectCount = 4, QuestionCount = 8, CompletedAtUnix = 1789053182 },
                new QuizRecord { QuizId = "garden-basics", CorrectCount = 7, QuestionCount = 8, CompletedAtUnix = 1789149808 }
            },
            Basket = new Inventory(),
            OwnedTools = new OwnedTools
            {
                ItemIds = new List<string> { "glove_t2", "watering_can_t2", "basket_t2", "watering_can_t3" }
            },
            Xp = new PlayerXp { Xp = 212 },
            LevelAnnounced = 1
        };

        private static PlantState Plant(int plot, float secondsIntoStage, float towardWeed) => new PlantState
        {
            PlotIndex = plot,
            DefinitionId = "eggplant",
            StageIndex = 1,
            SecondsIntoStage = secondsIntoStage,
            WaterLevel01 = 0.9991399645805359f,
            WeedCount = 0,
            SecondsTowardNextWeed = towardWeed,
            LastTickUnix = 1789501418,
            IsHarvestable = false
        };

        [Test]
        public void SaveFixtureV3_IsByteIdenticalToTheCapturedFile()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(SaveFixtures.V3CapturedProfileJson);
            var hex = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
            {
                foreach (byte b in sha.ComputeHash(bytes)) hex.Append(b.ToString("x2"));
            }

            Assert.AreEqual(SaveFixtures.V3CapturedProfileSha256, hex.ToString(),
                "the embedded fixture drifted from the captured profile.json (a CRLF conversion does this)");
        }

        [Test]
        public void Migration_V3ToV4_CapturedFixture_EngineFree()
        {
            SaveData migrated = SaveMigrator.Migrate(CapturedV3());

            AssertCapturedV3Migrated(migrated);
        }

        /// <summary>
        /// The whole v3 -> v4 contract for the captured save. Shared with the
        /// Unity-only tests so all three paths assert exactly the same shape.
        /// </summary>
        public static void AssertCapturedV3Migrated(SaveData migrated)
        {
            Assert.IsNotNull(migrated);
            Assert.AreEqual(4, migrated.SchemaVersion);
            Assert.AreEqual(SaveData.CurrentSchemaVersion, migrated.SchemaVersion);

            // New in v4.
            Assert.IsTrue(ProfileFiles.IsValidId(migrated.ProfileId), "a 32-hex id: " + migrated.ProfileId);
            Assert.AreEqual("reward_star", migrated.AvatarId, "PROFILES.md §3: the first entry in §6's list");
            Assert.AreEqual("Gardener", migrated.PlayerName, "PROFILES.md §3: preserved, and honest");
            Assert.AreEqual(1789053033, migrated.CreatedAtUnix, "the picker's sort key is preserved, not stamped fresh");
            Assert.IsNotNull(migrated.Challenges);
            Assert.AreEqual(0, migrated.Challenges.DayIndex, "no day has rolled yet");
            Assert.AreEqual(0, migrated.Challenges.Slots.Count);
            Assert.IsFalse(migrated.Challenges.BonusClaimed);
            Assert.AreEqual(0, migrated.Challenges.StreakDays);
            Assert.AreEqual(0, migrated.Challenges.LastCompletedDayIndex);
            Assert.AreEqual(0, migrated.Stats.ChallengesCompleted);
            Assert.AreEqual(0, migrated.Stats.BestStreakDays);

            // Everything v3 had, unchanged.
            Assert.AreEqual(1789501418, migrated.LastSavedAtUnix);
            Assert.AreEqual(1395, migrated.Points);
            Assert.AreEqual(89, migrated.Coins);
            Assert.AreEqual("pechay", migrated.SelectedSeedId);

            Assert.AreEqual(69, migrated.Stats.Planted);
            Assert.AreEqual(57, migrated.Stats.Watered);
            Assert.AreEqual(38, migrated.Stats.Weeded);
            Assert.AreEqual(57, migrated.Stats.Harvested);
            Assert.AreEqual(2, migrated.Stats.QuizzesCompleted);
            Assert.AreEqual(0, migrated.Stats.PerfectQuizzes);
            Assert.AreEqual(289, migrated.Stats.CoinsEarned, "v3's lifetime coins are not reset to Coins");
            CollectionAssert.AreEqual(new[] { "tomato", "okra", "pechay", "eggplant" }, migrated.Stats.HarvestedCropIds);

            Assert.AreEqual(4, migrated.Plants.Count);
            CollectionAssert.AreEqual(new[] { 2, 3, 1, 0 }, PlotIndexes(migrated.Plants));
            foreach (PlantState plant in migrated.Plants)
            {
                Assert.AreEqual("eggplant", plant.DefinitionId);
                Assert.AreEqual(1, plant.StageIndex);
                Assert.AreEqual(1789501418, plant.LastTickUnix, "growth resumes from the stored tick");
                Assert.IsFalse(plant.IsHarvestable);
            }
            Assert.AreEqual(111255f, migrated.Plants[0].SecondsIntoStage);
            Assert.AreEqual(6854f, migrated.Plants[3].SecondsTowardNextWeed);

            CollectionAssert.AreEqual(new[]
            {
                "first-seed", "bookworm", "green-thumb", "first-harvest", "kamatis-king",
                "full-basket", "farmer", "rich-gardener", "weed-warrior"
            }, migrated.UnlockedAchievementIds);
            CollectionAssert.AreEqual(new[] { "garden-basics", "garden-crops" }, migrated.CompletedLessonIds);
            Assert.AreEqual(2, migrated.QuizHistory.Count);
            Assert.AreEqual(7, migrated.QuizHistory[1].CorrectCount);

            Assert.AreEqual(0, migrated.Basket.Stacks.Count);
            CollectionAssert.AreEqual(new[] { "glove_t2", "watering_can_t2", "basket_t2", "watering_can_t3" },
                migrated.OwnedTools.ItemIds);
            Assert.AreEqual(212, migrated.Xp.Xp, "earned XP is kept, never re-back-filled (that would give 204)");
            Assert.AreEqual(1, migrated.LevelAnnounced);
        }

        private static List<int> PlotIndexes(List<PlantState> plants)
        {
            var indexes = new List<int>();
            foreach (PlantState plant in plants) indexes.Add(plant.PlotIndex);
            return indexes;
        }

        [Test]
        public void Migration_V3ToV4_KeepsAValidIdAndAvatarItAlreadyHas()
        {
            SaveData v3 = CapturedV3();
            v3.ProfileId = "0123456789abcdef0123456789abcdef";
            v3.AvatarId = "tool_glove";

            SaveData migrated = SaveMigrator.Migrate(v3);

            Assert.AreEqual("0123456789abcdef0123456789abcdef", migrated.ProfileId);
            Assert.AreEqual("tool_glove", migrated.AvatarId);
        }

        [TestCase("  Maria   Luz ", "Maria Luz")]
        [TestCase("", "Gardener")]
        [TestCase("Maria Angelica Santos", "Gardener")]
        public void Migration_V3ToV4_TidiesTheNameOnce(string stored, string expected)
        {
            SaveData v3 = CapturedV3();
            v3.PlayerName = stored;

            Assert.AreEqual(expected, SaveMigrator.Migrate(v3).PlayerName);
        }

        /// <summary>The name rule runs in the v4 step only; a v4 save's name is the teacher's, as typed and saved.</summary>
        [Test]
        public void Migration_V4Save_KeepsItsProfileAndChallengeFields()
        {
            SaveData v4 = SaveData.NewProfile("Tester", T0);
            string id = v4.ProfileId;
            v4.AvatarId = "butterfly";
            v4.Challenges.DayIndex = 20_000;
            v4.Challenges.Slots.Add(new ChallengeSlot { Id = "water_2", Target = 2, BaseCount = 5, Claimed = true });
            v4.Challenges.StreakDays = 3;
            v4.Challenges.LastCompletedDayIndex = 19_999;
            v4.Stats.ChallengesCompleted = 9;
            v4.Stats.BestStreakDays = 4;

            SaveData migrated = SaveMigrator.Migrate(v4);

            Assert.AreEqual(id, migrated.ProfileId);
            Assert.AreEqual("butterfly", migrated.AvatarId);
            Assert.AreEqual("Tester", migrated.PlayerName);
            Assert.AreEqual(20_000, migrated.Challenges.DayIndex);
            Assert.AreEqual(1, migrated.Challenges.Slots.Count);
            Assert.IsTrue(migrated.Challenges.Slots[0].Claimed);
            Assert.AreEqual(3, migrated.Challenges.StreakDays);
            Assert.AreEqual(9, migrated.Stats.ChallengesCompleted);
            Assert.AreEqual(4, migrated.Stats.BestStreakDays);
        }

        [Test]
        public void Migration_NullChallengeObjects_AreReplacedWithEmptyOnes()
        {
            SaveData withNullDay = CapturedV3();
            withNullDay.Challenges = null;
            withNullDay.ProfileId = null;
            withNullDay.AvatarId = null;

            SaveData migrated = SaveMigrator.Migrate(withNullDay);
            Assert.IsNotNull(migrated.Challenges.Slots);
            Assert.IsTrue(ProfileFiles.IsValidId(migrated.ProfileId));
            Assert.AreEqual("reward_star", migrated.AvatarId);

            SaveData v4 = SaveData.NewProfile("Tester", T0);
            v4.Challenges.Slots = null;
            Assert.IsNotNull(SaveMigrator.Migrate(v4).Challenges.Slots);
        }

        [Test]
        public void NewProfile_ProfileDefaults()
        {
            SaveData a = SaveData.NewProfile("Tester", T0);
            SaveData b = SaveData.NewProfile("Tester", T0);

            Assert.AreEqual(4, a.SchemaVersion);
            Assert.IsTrue(ProfileFiles.IsValidId(a.ProfileId));
            Assert.AreNotEqual(a.ProfileId, b.ProfileId, "two Marias made in the same second are two profiles");
            Assert.AreEqual("reward_star", a.AvatarId);
            Assert.AreEqual(T0, a.CreatedAtUnix);
            Assert.AreEqual(0, a.Challenges.DayIndex);
            Assert.AreEqual(0, a.Challenges.Slots.Count);
            Assert.AreEqual(0, a.Stats.ChallengesCompleted);
            Assert.AreEqual(0, a.Stats.BestStreakDays);
        }
    }
}
