using System.IO;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LGH.Tests.Content
{
    /// <summary>
    /// The save schema through the real serializer. JsonUtility needs the
    /// editor, so these run only in Unity's Test Runner; the engine-free half
    /// is LGH.Tests.SaveMigrationV3Tests.
    /// </summary>
    public class SaveJsonTests
    {
        [Test]
        public void Migration_V2ToV3_CapturedFixture_JsonUtility()
        {
            SaveData loaded = JsonUtility.FromJson<SaveData>(SaveFixtures.V2CapturedProfileJson);
            Assert.AreEqual(2, loaded.SchemaVersion, "precondition: the fixture is a v2 save");

            SaveData migrated = SaveMigrator.Migrate(loaded);

            AssertCapturedProfileMigrated(migrated);
        }

        /// <summary>The same fixture read from disk by the shipped store, which migrates on load.</summary>
        [Test]
        public void Migration_V2ToV3_CapturedFixture_ThroughFileSaveStore()
        {
            string directory = Path.Combine(Path.GetTempPath(), "lgh-save-json-tests-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "profile.json"), SaveFixtures.V2CapturedProfileJson);

                AssertCapturedProfileMigrated(new FileSaveStore(directory).Load());
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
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
            Assert.AreEqual(3, migrated.SchemaVersion);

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
