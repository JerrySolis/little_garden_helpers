using System.Collections.Generic;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    public class AchievementServiceTests
    {
        private const long T0 = 1_700_000_000L;

        private static readonly string[] AllCrops = { "tomato", "eggplant", "okra", "pechay" };

        private static SaveData NewProfile() => SaveData.NewProfile("Tester", T0);

        private static AchievementDefinition Def(string id, AchievementCondition condition,
            int threshold = 1, string cropId = "") => new AchievementDefinition
        {
            Id = id,
            Title = id,
            Description = id,
            Condition = condition,
            Threshold = threshold,
            CropId = cropId
        };

        private static List<string> Evaluate(SaveData profile, params AchievementDefinition[] defs) =>
            AchievementService.Evaluate(profile, defs, AllCrops);

        [Test]
        public void CountCondition_UnlocksOnlyOnceTheThresholdIsMet()
        {
            SaveData profile = NewProfile();
            AchievementDefinition def = Def("weeder", AchievementCondition.Weeded, threshold: 3);

            profile.Stats.Weeded = 2;
            Assert.IsEmpty(Evaluate(profile, def));

            profile.Stats.Weeded = 3;
            CollectionAssert.AreEqual(new[] { "weeder" }, Evaluate(profile, def));
        }

        [Test]
        public void Evaluate_IsIdempotent_SoTapsDoNotRepeatTheToast()
        {
            SaveData profile = NewProfile();
            AchievementDefinition def = Def("first-seed", AchievementCondition.Planted);
            profile.Stats.Planted = 1;

            CollectionAssert.AreEqual(new[] { "first-seed" }, Evaluate(profile, def));
            Assert.IsEmpty(Evaluate(profile, def));
            Assert.AreEqual(1, profile.UnlockedAchievementIds.Count);
        }

        [Test]
        public void HarvestedCrop_NeedsThatParticularCrop()
        {
            SaveData profile = NewProfile();
            AchievementDefinition def = Def("kamatis", AchievementCondition.HarvestedCrop, cropId: "tomato");

            profile.Stats.RecordHarvest("okra");
            Assert.IsEmpty(Evaluate(profile, def));

            profile.Stats.RecordHarvest("tomato");
            CollectionAssert.AreEqual(new[] { "kamatis" }, Evaluate(profile, def));
        }

        [Test]
        public void HarvestedEveryCrop_NeedsTheWholeCatalogue()
        {
            SaveData profile = NewProfile();
            AchievementDefinition def = Def("basket", AchievementCondition.HarvestedEveryCrop);

            profile.Stats.RecordHarvest("tomato");
            profile.Stats.RecordHarvest("eggplant");
            profile.Stats.RecordHarvest("okra");
            Assert.IsEmpty(Evaluate(profile, def), "three of four is not the whole basket");

            profile.Stats.RecordHarvest("pechay");
            CollectionAssert.AreEqual(new[] { "basket" }, Evaluate(profile, def));
        }

        [Test]
        public void HarvestedEveryCrop_WithNoCatalogue_StaysLocked()
        {
            SaveData profile = NewProfile();
            AchievementDefinition def = Def("basket", AchievementCondition.HarvestedEveryCrop);

            Assert.IsEmpty(AchievementService.Evaluate(profile, new[] { def }, new string[0]));
            Assert.IsEmpty(AchievementService.Evaluate(profile, new[] { def }, null));
        }

        [Test]
        public void HarvestedCrop_WithNoCropId_NeverUnlocks()
        {
            SaveData profile = NewProfile();
            AchievementDefinition def = Def("broken", AchievementCondition.HarvestedCrop);

            profile.Stats.RecordHarvest("tomato");
            profile.Stats.RecordHarvest("okra");

            Assert.IsEmpty(Evaluate(profile, def));
        }

        [Test]
        public void Points_ReadFromTheProfile()
        {
            SaveData profile = NewProfile();
            profile.Points = 50;

            CollectionAssert.AreEqual(new[] { "points" },
                Evaluate(profile, Def("points", AchievementCondition.PointsReached, threshold: 50)));
        }

        // ECONOMY.md §11: lifetime coins, not the balance, so buying a tool
        // never re-locks or delays "Rich Gardener" and hoarding is not rewarded.
        [Test]
        public void CoinsReached_ReadsLifetimeCoinsEarned_NotTheBalance()
        {
            AchievementDefinition rich = Def("rich", AchievementCondition.CoinsReached, threshold: 50);

            SaveData spent = NewProfile();
            spent.Stats.CoinsEarned = 50;
            spent.Coins = 0;
            CollectionAssert.AreEqual(new[] { "rich" }, Evaluate(spent, rich));

            SaveData balanceOnly = NewProfile();
            balanceOnly.Coins = 50;
            balanceOnly.Stats.CoinsEarned = 0;
            Assert.IsEmpty(Evaluate(balanceOnly, rich));
        }

        [Test]
        public void LessonRead_CountsCompletedLessons()
        {
            SaveData profile = NewProfile();
            AchievementDefinition def = Def("bookworm", AchievementCondition.LessonRead);

            Assert.IsEmpty(Evaluate(profile, def));

            GardenService.CompleteLesson(profile, "garden-basics");
            CollectionAssert.AreEqual(new[] { "bookworm" }, Evaluate(profile, def));
        }

        [Test]
        public void PerfectQuiz_NeedsAFullScore()
        {
            SaveData profile = NewProfile();
            AchievementDefinition def = Def("quiz-star", AchievementCondition.PerfectQuiz);

            GardenService.CompleteQuiz(profile, "basics", 2, 3, T0);
            Assert.IsEmpty(Evaluate(profile, def));

            GardenService.CompleteQuiz(profile, "basics", 3, 3, T0 + 60);
            CollectionAssert.AreEqual(new[] { "quiz-star" }, Evaluate(profile, def));
        }

        [Test]
        public void Evaluate_ReturnsEveryBadgeEarnedAtOnce()
        {
            SaveData profile = NewProfile();
            profile.Stats.Harvested = 10;

            List<string> unlocked = Evaluate(profile,
                Def("first-harvest", AchievementCondition.Harvested),
                Def("farmer", AchievementCondition.Harvested, threshold: 10));

            CollectionAssert.AreEqual(new[] { "first-harvest", "farmer" }, unlocked);
        }

        [Test]
        public void Progress01_ReportsPartialProgress()
        {
            SaveData profile = NewProfile();
            profile.Stats.Watered = 5;
            AchievementDefinition def = Def("green-thumb", AchievementCondition.Watered, threshold: 10);

            Assert.AreEqual(0.5f, AchievementService.Progress01(profile, def, AllCrops), 0.001f);
            Assert.AreEqual(5, AchievementService.Progress(profile, def, AllCrops));
            Assert.AreEqual(10, AchievementService.Target(def, AllCrops));
        }

        [Test]
        public void Progress01_NeverExceedsOne()
        {
            SaveData profile = NewProfile();
            profile.Stats.Watered = 999;

            Assert.AreEqual(1f,
                AchievementService.Progress01(profile, Def("t", AchievementCondition.Watered, 10), AllCrops),
                0.001f);
        }
    }

    public class PlayerStatsTests
    {
        private const long T0 = 1_700_000_000L;

        /// <summary>
        /// Dry after 250s, not 1000s, so that 50 seconds in it is thirsty
        /// enough for a tap to water it - GardenActions.WaterTopUpThreshold is
        /// 0.9, and at 1/1000 a 100s stage would ripen before the meter ever
        /// fell that far.
        /// </summary>
        private static readonly IPlantCatalogue Catalogue = new DictionaryPlantCatalogue(
            new PlantDefinition
            {
                Id = "quick",
                StageDurationsSeconds = new[] { 100 },
                WaterDecayPerSecond = 1f / 250f,
                WeedSpawnIntervalSeconds = 100_000,
                MaxWeedsBeforeStall = 3
            });

        [Test]
        public void Tap_RecordsWhatTheChildActuallyDid()
        {
            SaveData profile = SaveData.NewProfile("Tester", T0);

            GardenService.Tap(profile, 0, Catalogue, "quick", T0);
            Assert.AreEqual(1, profile.Stats.Planted);

            GardenService.Tap(profile, 0, Catalogue, "quick", T0 + 50);
            Assert.AreEqual(1, profile.Stats.Watered);

            GardenService.Tap(profile, 0, Catalogue, "quick", T0 + 150);
            Assert.AreEqual(1, profile.Stats.Harvested);
            CollectionAssert.Contains(profile.Stats.HarvestedCropIds, "quick");
        }

        [Test]
        public void HarvestStats_SurviveThePlotBeingCleared()
        {
            SaveData profile = SaveData.NewProfile("Tester", T0);

            GardenService.Tap(profile, 0, Catalogue, "quick", T0);
            GardenService.Tap(profile, 0, Catalogue, "quick", T0 + 150);

            // The plant is gone but the achievement progress it earned is not.
            Assert.IsNull(GardenService.PlantAt(profile, 0));
            Assert.AreEqual(1, profile.Stats.Harvested);
        }

        [Test]
        public void RecordHarvest_KeepsCropIdsUnique()
        {
            var stats = new PlayerStats();

            stats.RecordHarvest("tomato");
            stats.RecordHarvest("tomato");

            Assert.AreEqual(2, stats.Harvested);
            Assert.AreEqual(1, stats.HarvestedCropIds.Count);
        }

        [Test]
        public void Migrate_OldSaveWithoutStats_GetsAnEmptySetOfThem()
        {
            var legacy = new SaveData { SchemaVersion = 1, Stats = null };

            SaveData migrated = SaveMigrator.Migrate(legacy);

            Assert.AreEqual(SaveData.CurrentSchemaVersion, migrated.SchemaVersion);
            Assert.IsNotNull(migrated.Stats);
            Assert.IsNotNull(migrated.Stats.HarvestedCropIds);
            Assert.AreEqual(0, migrated.Stats.Harvested);
        }
    }
}
