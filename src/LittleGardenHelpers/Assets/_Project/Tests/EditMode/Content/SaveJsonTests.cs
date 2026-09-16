using System.IO;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LGH.Tests.Content
{
    /// <summary>
    /// The save schema through the real serializer. JsonUtility needs the
    /// editor, so these run only in Unity's Test Runner; the engine-free halves
    /// are LGH.Tests.SaveMigrationV3Tests and SaveMigrationV4Tests.
    /// </summary>
    public class SaveJsonTests
    {
        [Test]
        public void Migration_V2ToV4_CapturedFixture_JsonUtility()
        {
            SaveData loaded = JsonUtility.FromJson<SaveData>(SaveFixtures.V2CapturedProfileJson);
            Assert.AreEqual(2, loaded.SchemaVersion, "precondition: the fixture is a v2 save");

            SaveData migrated = SaveMigrator.Migrate(loaded);

            AssertCapturedProfileMigrated(migrated);
        }

        /// <summary>
        /// The same fixture as a root profile.json, opened by the shipped
        /// store's startup path: imported into profiles/ and migrated v2 -> v4.
        /// </summary>
        [Test]
        public void Migration_V2ToV4_CapturedFixture_ThroughFileSaveStore()
        {
            string directory = NewTempDirectory();
            try
            {
                File.WriteAllText(Path.Combine(directory, ProfileFiles.LegacyFileName), SaveFixtures.V2CapturedProfileJson);

                SaveData opened = new FileSaveStore(directory).LoadStartupProfile(1_789_600_000L);

                AssertCapturedProfileMigrated(opened);
                Assert.IsTrue(File.Exists(Path.Combine(directory, ProfileFiles.DirectoryName, ProfileFiles.FileNameFor(opened.ProfileId))));
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
        }

        [Test]
        public void Migration_V3ToV4_CapturedFixture_JsonUtility()
        {
            SaveData loaded = JsonUtility.FromJson<SaveData>(SaveFixtures.V3CapturedProfileJson);
            Assert.AreEqual(3, loaded.SchemaVersion, "precondition: the fixture is a v3 save");

            SaveMigrationV4Tests.AssertCapturedV3Migrated(SaveMigrator.Migrate(loaded));
        }

        /// <summary>
        /// The captured v3 save as the root profile.json an existing install
        /// has, through the startup path GameManager.Awake uses: imported as
        /// profile #1 under profiles/, and the legacy file kept byte-for-byte.
        /// </summary>
        [Test]
        public void Migration_V3ToV4_CapturedFixture_ThroughFileSaveStore()
        {
            string directory = NewTempDirectory();
            try
            {
                File.WriteAllText(Path.Combine(directory, ProfileFiles.LegacyFileName), SaveFixtures.V3CapturedProfileJson);
                var store = new FileSaveStore(directory);

                SaveData opened = store.LoadStartupProfile(1_789_600_000L);

                Assert.AreEqual(1_789_600_000L, opened.LastSavedAtUnix, "the import is a save");
                SaveMigrationV4Tests.AssertCapturedV3Migrated(IgnoringSaveTime(opened));

                string profileFile = Path.Combine(store.ProfilesDirectory, ProfileFiles.FileNameFor(opened.ProfileId));
                Assert.IsTrue(File.Exists(profileFile));
                SaveMigrationV4Tests.AssertCapturedV3Migrated(IgnoringSaveTime(JsonUtility.FromJson<SaveData>(File.ReadAllText(profileFile))));

                Assert.IsFalse(File.Exists(Path.Combine(directory, ProfileFiles.LegacyFileName)));
                Assert.AreEqual(SaveFixtures.V3CapturedProfileJson,
                    File.ReadAllText(Path.Combine(directory, ProfileFiles.LegacyArchiveName)), "kept, never rewritten");
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
        }

        [Test]
        public void SaveData_V4Fields_SurviveJsonUtilityRoundTrip()
        {
            SaveData profile = SaveData.NewProfile("Maria Luz", 1_700_000_000L);
            profile.AvatarId = "tool_basket";
            profile.Challenges.DayIndex = 20_345;
            profile.Challenges.Slots.Add(new ChallengeSlot { Id = "water_3", Target = 3, BaseCount = 57, Claimed = true });
            profile.Challenges.Slots.Add(new ChallengeSlot { Id = "weed_5", Target = 5, BaseCount = 38 });
            profile.Challenges.Slots.Add(new ChallengeSlot { Id = "plant_2", Target = 2, BaseCount = 69 });
            profile.Challenges.BonusClaimed = true;
            profile.Challenges.StreakDays = 2;
            profile.Challenges.LastCompletedDayIndex = 20_344;
            profile.Stats.ChallengesCompleted = 7;
            profile.Stats.BestStreakDays = 3;

            SaveData back = SaveMigrator.Migrate(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(profile)));

            Assert.AreEqual(profile.ProfileId, back.ProfileId);
            Assert.AreEqual("Maria Luz", back.PlayerName);
            Assert.AreEqual("tool_basket", back.AvatarId);
            Assert.AreEqual(20_345, back.Challenges.DayIndex);
            Assert.AreEqual(3, back.Challenges.Slots.Count);
            Assert.AreEqual("weed_5", back.Challenges.Slots[1].Id);
            Assert.AreEqual(5, back.Challenges.Slots[1].Target);
            Assert.AreEqual(38, back.Challenges.Slots[1].BaseCount);
            Assert.IsTrue(back.Challenges.Slots[0].Claimed);
            Assert.IsFalse(back.Challenges.Slots[2].Claimed);
            Assert.IsTrue(back.Challenges.BonusClaimed);
            Assert.AreEqual(2, back.Challenges.StreakDays);
            Assert.AreEqual(20_344, back.Challenges.LastCompletedDayIndex);
            Assert.AreEqual(7, back.Stats.ChallengesCompleted);
            Assert.AreEqual(3, back.Stats.BestStreakDays);
        }

        /// <summary>The import is a save, so LastSavedAtUnix moves; the shape assertion checks the captured value.</summary>
        private static SaveData IgnoringSaveTime(SaveData data)
        {
            data.LastSavedAtUnix = 1789501418;
            return data;
        }

        private static string NewTempDirectory()
        {
            string directory = Path.Combine(Path.GetTempPath(), "lgh-save-json-tests-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }

        [Test]
        public void SaveData_V3Fields_SurviveJsonUtilityRoundTrip()
        {
            SaveData profile = SaveData.NewProfile("Tester", 1_700_000_000L);
            profile.Basket.Add(EconomyTable.Tomato, 2);
            profile.Basket.Add(EconomyTable.Pechay, 5);
            profile.OwnedTools.ItemIds.Add(EconomyTable.WateringCanT2);
            profile.OwnedTools.ItemIds.Add(EconomyTable.WateringCanT3);
            profile.Xp.Xp = 344;
            profile.LevelAnnounced = 7;
            profile.Stats.CoinsEarned = 612;

            SaveData back = SaveMigrator.Migrate(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(profile)));

            Assert.AreEqual(SaveData.CurrentSchemaVersion, back.SchemaVersion);
            Assert.AreEqual(2, back.Basket.CountOf(EconomyTable.Tomato));
            Assert.AreEqual(5, back.Basket.CountOf(EconomyTable.Pechay));
            Assert.AreEqual(2, back.Basket.Stacks.Count);
            CollectionAssert.AreEqual(new[] { EconomyTable.WateringCanT2, EconomyTable.WateringCanT3 }, back.OwnedTools.ItemIds);
            Assert.AreEqual(344, back.Xp.Xp);
            Assert.AreEqual(7, back.LevelAnnounced);
            Assert.AreEqual(612, back.Stats.CoinsEarned);
        }

        private static void AssertCapturedProfileMigrated(SaveData migrated)
        {
            Assert.IsNotNull(migrated);
            Assert.AreEqual(4, migrated.SchemaVersion, "v2 migrates all the way to v4");
            Assert.IsTrue(ProfileFiles.IsValidId(migrated.ProfileId));
            Assert.AreEqual("reward_star", migrated.AvatarId);
            Assert.AreEqual(0, migrated.Challenges.Slots.Count);
            Assert.AreEqual(0, migrated.Stats.ChallengesCompleted);

            Assert.AreEqual("Gardener", migrated.PlayerName);
            Assert.AreEqual(1789053033, migrated.CreatedAtUnix);
            Assert.AreEqual(1375, migrated.Points);
            Assert.AreEqual(289, migrated.Coins);
            Assert.AreEqual("eggplant", migrated.SelectedSeedId);

            Assert.AreEqual(69, migrated.Stats.Planted);
            Assert.AreEqual(53, migrated.Stats.Watered);
            Assert.AreEqual(34, migrated.Stats.Weeded);
            Assert.AreEqual(57, migrated.Stats.Harvested);
            Assert.AreEqual(2, migrated.Stats.QuizzesCompleted);
            Assert.AreEqual(0, migrated.Stats.PerfectQuizzes);
            CollectionAssert.AreEqual(new[] { "tomato", "okra", "pechay", "eggplant" }, migrated.Stats.HarvestedCropIds);
            Assert.AreEqual(289, migrated.Stats.CoinsEarned);

            Assert.AreEqual(4, migrated.Plants.Count);
            Assert.AreEqual(2, migrated.Plants[0].PlotIndex);
            foreach (PlantState plant in migrated.Plants)
            {
                Assert.AreEqual("eggplant", plant.DefinitionId);
                Assert.AreEqual(1, plant.StageIndex);
                Assert.AreEqual(1789487825, plant.LastTickUnix);
                Assert.IsFalse(plant.IsHarvestable);
            }
            Assert.AreEqual(97662f, migrated.Plants[0].SecondsIntoStage);

            CollectionAssert.AreEqual(new[]
            {
                "first-seed", "bookworm", "green-thumb", "first-harvest", "kamatis-king",
                "full-basket", "farmer", "rich-gardener", "weed-warrior"
            }, migrated.UnlockedAchievementIds);
            CollectionAssert.AreEqual(new[] { "garden-basics", "garden-crops" }, migrated.CompletedLessonIds);

            Assert.AreEqual(2, migrated.QuizHistory.Count);
            Assert.AreEqual("garden-basics", migrated.QuizHistory[1].QuizId);
            Assert.AreEqual(7, migrated.QuizHistory[1].CorrectCount);
            Assert.AreEqual(8, migrated.QuizHistory[1].QuestionCount);

            Assert.AreEqual(0, migrated.Basket.Stacks.Count);
            Assert.AreEqual(0, migrated.OwnedTools.ItemIds.Count);
            Assert.AreEqual(204, migrated.Xp.Xp, "LEVELS.md §7.3 back-fill: 20 + 57 + 29 + 39 + 59");
            Assert.AreEqual(1, migrated.LevelAnnounced);
        }
    }
}
