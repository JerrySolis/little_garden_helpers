using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Schema v3: the economy fields (basket, owned tools, XP, level announced,
    /// lifetime coins earned) and the v2 -> v3 migration with its XP back-fill.
    /// docs/LEVELS.md §7.3 and docs/ECONOMY.md §8 and §11.
    ///
    /// Engine-free. The JsonUtility half of the captured-fixture test is
    /// LGH.Tests.Content.SaveJsonTests, because JsonUtility needs the editor.
    /// </summary>
    public class SaveMigrationV3Tests
    {
        private const long T0 = 1_700_000_000L;

        /// <summary>
        /// SaveFixtures.V2CapturedProfileJson, field for field, as JsonUtility
        /// hands it to the migrator: the v3 object fields are absent from the
        /// file, so they arrive null, and the missing LevelAnnounced reads 0.
        /// </summary>
        private static SaveData CapturedV2()
        {
            var data = new SaveData
            {
                SchemaVersion = 2,
                PlayerName = "Gardener",
                CreatedAtUnix = 1789053033,
                LastSavedAtUnix = 1789487825,
                Points = 1375,
                Coins = 289,
                SelectedSeedId = "eggplant",
                Stats = new PlayerStats
                {
                    Planted = 69,
                    Watered = 53,
                    Weeded = 34,
                    Harvested = 57,
                    QuizzesCompleted = 2,
                    PerfectQuizzes = 0,
                    HarvestedCropIds = new List<string> { "tomato", "okra", "pechay", "eggplant" }
                },
                Plants = new List<PlantState>
                {
                    Plant(2, 97662f, 0.9983534216880798f, 36462f),
                    Plant(3, 97662f, 0.9983441829681396f, 36462f),
                    Plant(1, 97661f, 0.9983441829681396f, 36461f),
                    Plant(0, 97661f, 0.9983349442481995f, 36461f)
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
                Basket = null,
                OwnedTools = null,
                Xp = null,
                LevelAnnounced = 0
            };
            return data;
        }

        private static PlantState Plant(int plot, float secondsIntoStage, float water, float towardWeed) => new PlantState
        {
            PlotIndex = plot,
            DefinitionId = "eggplant",
            StageIndex = 1,
            SecondsIntoStage = secondsIntoStage,
            WaterLevel01 = water,
            WeedCount = 0,
            SecondsTowardNextWeed = towardWeed,
            LastTickUnix = 1789487825,
            IsHarvestable = false
        };

        /// <summary>
        /// The captured fixture's back-fill, by §7.3: one distinct quiz id
        /// (two records of garden-basics) = 20, 57 harvests = 57, okra 29 +
        /// tomato 39 + eggplant 59 = 127. Pechay adds nothing beyond its 1.
        /// </summary>
        private const int CapturedBackfillXp = 20 + 57 + (30 - 1) + (40 - 1) + (60 - 1);

        [Test]
        public void SaveFixture_IsByteIdenticalToTheCapturedFile()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(SaveFixtures.V2CapturedProfileJson);
            string hex;
            using (SHA256 sha = SHA256.Create())
            {
                var builder = new StringBuilder();
                foreach (byte b in sha.ComputeHash(bytes)) builder.Append(b.ToString("x2"));
                hex = builder.ToString();
            }

            Assert.AreEqual(SaveFixtures.V2CapturedProfileSha256, hex,
                "the embedded fixture drifted from the captured profile.json (a CRLF conversion does this)");
        }

        [Test]
        public void Migration_V2ToV3_CapturedFixture_EngineFree()
        {
            Assert.AreEqual(204, CapturedBackfillXp, "precondition: the arithmetic in the comment");

            SaveData migrated = SaveMigrator.Migrate(CapturedV2());

            // The v2 fixture migrates all the way: v3's economy step, then v4's profile step.
            Assert.AreEqual(4, migrated.SchemaVersion);
            Assert.AreEqual(SaveData.CurrentSchemaVersion, migrated.SchemaVersion);
            Assert.IsTrue(ProfileFiles.IsValidId(migrated.ProfileId));
            Assert.AreEqual("reward_star", migrated.AvatarId);
            Assert.AreEqual(0, migrated.Challenges.DayIndex);
            Assert.AreEqual(0, migrated.Challenges.Slots.Count);
            Assert.AreEqual(0, migrated.Stats.ChallengesCompleted);
            Assert.AreEqual(0, migrated.Stats.BestStreakDays);

            Assert.AreEqual("Gardener", migrated.PlayerName);
            Assert.AreEqual(1789053033, migrated.CreatedAtUnix);
            Assert.AreEqual(1375, migrated.Points);
            Assert.AreEqual(289, migrated.Coins, "coins a child earned are never taken back");
            Assert.AreEqual("eggplant", migrated.SelectedSeedId);

            Assert.AreEqual(69, migrated.Stats.Planted);
            Assert.AreEqual(53, migrated.Stats.Watered);
            Assert.AreEqual(34, migrated.Stats.Weeded);
            Assert.AreEqual(57, migrated.Stats.Harvested);
            Assert.AreEqual(2, migrated.Stats.QuizzesCompleted);
            CollectionAssert.AreEqual(new[] { "tomato", "okra", "pechay", "eggplant" }, migrated.Stats.HarvestedCropIds);
            Assert.AreEqual(289, migrated.Stats.CoinsEarned, "nothing could be spent before v3");

            Assert.AreEqual(4, migrated.Plants.Count);
            foreach (PlantState plant in migrated.Plants) Assert.AreEqual("eggplant", plant.DefinitionId);
            Assert.AreEqual(9, migrated.UnlockedAchievementIds.Count);
            CollectionAssert.AreEqual(new[] { "garden-basics", "garden-crops" }, migrated.CompletedLessonIds);
            Assert.AreEqual(2, migrated.QuizHistory.Count);

            Assert.IsNotNull(migrated.Basket);
            Assert.AreEqual(0, migrated.Basket.Stacks.Count, "the basket starts empty");
            Assert.IsNotNull(migrated.OwnedTools);
            Assert.AreEqual(0, migrated.OwnedTools.ItemIds.Count, "every tool starts at tier 1");

            Assert.AreEqual(CapturedBackfillXp, migrated.Xp.Xp);
            Assert.AreEqual(5, LevelCurve.LevelFor(migrated.Xp.Xp));
            Assert.AreEqual(1, migrated.LevelAnnounced);
            Assert.AreEqual(5, LevelToast.ShouldAnnounce(migrated.Xp.Xp, migrated.LevelAnnounced),
                "\"your old work counted\": one toast, for Level 5");
        }

        /// <summary>LEVELS.md §7.3's two worked examples, exactly.</summary>
        [Test]
        public void BackfillXp_LevelsSpecWorkedExamples()
        {
            var diligent = new SaveData
            {
                Stats = new PlayerStats
                {
                    Harvested = 57,
                    HarvestedCropIds = new List<string>
                        { EconomyTable.Pechay, EconomyTable.Okra, EconomyTable.Tomato, EconomyTable.Eggplant }
                },
                QuizHistory = new List<QuizRecord>
                {
                    new QuizRecord { QuizId = "garden-basics", QuestionCount = 8 },
                    new QuizRecord { QuizId = "garden-crops", QuestionCount = 8 },
                    new QuizRecord { QuizId = "garden-care", QuestionCount = 8 }
                }
            };
            Assert.AreEqual(244, SaveMigrator.BackfillXp(diligent));
            Assert.AreEqual(6, LevelCurve.LevelFor(244));

            var pechayOnly = new SaveData
            {
                Stats = new PlayerStats { Harvested = 80, HarvestedCropIds = new List<string> { EconomyTable.Pechay } },
                QuizHistory = new List<QuizRecord> { new QuizRecord { QuizId = "garden-basics", QuestionCount = 8 } }
            };
            Assert.AreEqual(100, SaveMigrator.BackfillXp(pechayOnly));
            Assert.AreEqual(4, LevelCurve.LevelFor(100));
        }

        [Test]
        public void BackfillXp_IgnoresEmptyQuizzesDuplicatesAndUnknownCrops()
        {
            var data = new SaveData
            {
                Stats = new PlayerStats
                {
                    Harvested = 3,
                    HarvestedCropIds = new List<string> { EconomyTable.Okra, EconomyTable.Okra, "mystery", null }
                },
                QuizHistory = new List<QuizRecord>
                {
                    new QuizRecord { QuizId = "a", QuestionCount = 0 },
                    new QuizRecord { QuizId = "b", QuestionCount = 5 },
                    new QuizRecord { QuizId = "b", QuestionCount = 5 },
                    null
                }
            };

            Assert.AreEqual(20 + 3 + 29, SaveMigrator.BackfillXp(data));
        }

        [Test]
        public void BackfillXp_ClampsAtTheCap()
        {
            var data = new SaveData { Stats = new PlayerStats { Harvested = int.MaxValue } };

            Assert.AreEqual(XpTable.XpCap, SaveMigrator.BackfillXp(data));
        }

        [Test]
        public void Migration_V2WithNoStats_BackfillsZero()
        {
            var v2 = new SaveData { SchemaVersion = 2, Stats = null, QuizHistory = null, Xp = null, LevelAnnounced = 0 };

            SaveData migrated = SaveMigrator.Migrate(v2);

            Assert.AreEqual(SaveData.CurrentSchemaVersion, migrated.SchemaVersion);
            Assert.AreEqual(0, migrated.Xp.Xp);
            Assert.AreEqual(1, migrated.LevelAnnounced);
            Assert.AreEqual(0, LevelToast.ShouldAnnounce(migrated.Xp.Xp, migrated.LevelAnnounced));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Migration_V0AndV1_ReachV4(int fromVersion)
        {
            var old = new SaveData
            {
                SchemaVersion = fromVersion,
                Coins = 40,
                Points = 300,
                Stats = null,
                Plants = null,
                UnlockedAchievementIds = null,
                CompletedLessonIds = null,
                QuizHistory = null,
                Basket = null,
                OwnedTools = null,
                Xp = null
            };

            SaveData migrated = SaveMigrator.Migrate(old);

            Assert.AreEqual(4, migrated.SchemaVersion);
            Assert.AreEqual("Gardener", migrated.PlayerName, "a v0 save's empty name fails PROFILES.md §5");
            Assert.IsTrue(ProfileFiles.IsValidId(migrated.ProfileId));
            Assert.IsNotNull(migrated.Challenges.Slots);
            Assert.AreEqual(40, migrated.Coins);
            Assert.AreEqual(300, migrated.Points);
            Assert.AreEqual(40, migrated.Stats.CoinsEarned);
            Assert.AreEqual(0, migrated.Xp.Xp);
            Assert.AreEqual(1, migrated.LevelAnnounced);
            Assert.IsNotNull(migrated.Basket.Stacks);
            Assert.IsNotNull(migrated.OwnedTools.ItemIds);
            Assert.IsNotNull(migrated.Plants);
            Assert.IsNotNull(migrated.QuizHistory);
        }

        /// <summary>The back-fill and CoinsEarned = Coins happen once, in the v3 step, never on every load.</summary>
        [Test]
        public void Migration_V3Save_KeepsItsEconomyFields()
        {
            SaveData v3 = SaveData.NewProfile("Tester", T0);
            v3.Coins = 50;
            v3.Stats.CoinsEarned = 120;
            v3.Stats.Harvested = 90;
            v3.Xp.Xp = 7;
            v3.LevelAnnounced = 2;
            v3.Basket.Add(EconomyTable.Tomato, 2);
            v3.OwnedTools.ItemIds.Add(EconomyTable.GloveT2);

            SaveData migrated = SaveMigrator.Migrate(v3);

            Assert.AreEqual(120, migrated.Stats.CoinsEarned);
            Assert.AreEqual(7, migrated.Xp.Xp);
            Assert.AreEqual(2, migrated.LevelAnnounced);
            Assert.AreEqual(2, migrated.Basket.CountOf(EconomyTable.Tomato));
            Assert.IsTrue(migrated.OwnedTools.Owns(EconomyTable.GloveT2));
        }

        [TestCase(-5, 0, 0, 1)]
        [TestCase(2_000_000, 99, XpTable.XpCap, LevelCurve.MaxLevel)]
        public void Migration_ClampsXpAndLevelAnnounced(int xp, int announced, int expectedXp, int expectedAnnounced)
        {
            SaveData v3 = SaveData.NewProfile("Tester", T0);
            v3.Xp.Xp = xp;
            v3.LevelAnnounced = announced;

            SaveData migrated = SaveMigrator.Migrate(v3);

            Assert.AreEqual(expectedXp, migrated.Xp.Xp);
            Assert.AreEqual(expectedAnnounced, migrated.LevelAnnounced);
        }

        [Test]
        public void Migration_NullBasketAndToolLists_AreReplacedWithEmptyOnes()
        {
            SaveData v3 = SaveData.NewProfile("Tester", T0);
            v3.Basket.Stacks = null;
            v3.OwnedTools.ItemIds = null;

            SaveData migrated = SaveMigrator.Migrate(v3);

            Assert.AreEqual(0, migrated.Basket.CountOf(EconomyTable.Tomato));
            Assert.IsFalse(migrated.OwnedTools.Owns(EconomyTable.GloveT2));
        }

        [Test]
        public void NewProfile_EconomyDefaults()
        {
            SaveData profile = SaveData.NewProfile("Tester", T0);

            Assert.AreEqual(SaveData.CurrentSchemaVersion, profile.SchemaVersion);
            Assert.AreEqual(1, profile.LevelAnnounced, "at 0 a fresh profile would toast Level 1");
            Assert.AreEqual(0, profile.Xp.Xp);
            Assert.AreEqual(0, profile.Basket.Stacks.Count);
            Assert.AreEqual(0, profile.OwnedTools.ItemIds.Count);
            Assert.AreEqual(0, profile.Stats.CoinsEarned);
            Assert.AreEqual(0, LevelToast.ShouldAnnounce(profile.Xp.Xp, profile.LevelAnnounced));
        }
    }
}
