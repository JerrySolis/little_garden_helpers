using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// The one-tap interaction: an empty plot gets planted, a ripe one gets
    /// harvested, and every reward reaches the profile exactly once.
    /// </summary>
    public class GardenServiceTests
    {
        private const long T0 = 1_700_000_000L;

        private static PlantDefinition FastCrop() => new PlantDefinition
        {
            Id = "test-crop",
            StageDurationsSeconds = new[] { 100, 100 },
            WaterDecayPerSecond = 1f / 1000f,
            WeedSpawnIntervalSeconds = 100_000,
            MaxWeedsBeforeStall = 3
        };

        /// <summary>
        /// Slow enough that it is still growing long after it gets thirsty, so
        /// watering - not harvesting - is the action a tap should choose.
        /// </summary>
        private static PlantDefinition SlowCrop() => new PlantDefinition
        {
            Id = "slow-crop",
            StageDurationsSeconds = new[] { 10_000 },
            WaterDecayPerSecond = 1f / 1000f,
            WeedSpawnIntervalSeconds = 100_000,
            MaxWeedsBeforeStall = 3
        };

        private static SaveData NewProfile() => SaveData.NewProfile("Tester", T0);

        [Test]
        public void Tap_EmptyPlot_PlantsASeed()
        {
            SaveData profile = NewProfile();

            PlotAction action = GardenService.Tap(profile, 0, FastCrop(), T0);

            Assert.AreEqual(PlotAction.Planted, action);
            Assert.AreEqual(1, profile.Plants.Count);
            Assert.AreEqual(0, profile.Plants[0].PlotIndex);
        }

        [Test]
        public void Tap_HealthyPlant_DoesNothingAndPaysNothing()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, def, T0);

            PlotAction action = GardenService.Tap(profile, 0, def, T0);

            Assert.AreEqual(PlotAction.StillGrowing, action);
            Assert.AreEqual(0, profile.Points);
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void Tap_ThirstyPlant_WatersItAndPays()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = SlowCrop();
            GardenService.Tap(profile, 0, def, T0);

            // 500s later the meter is half empty and the crop is nowhere near ripe.
            PlotAction action = GardenService.Tap(profile, 0, def, T0 + 500);

            Assert.AreEqual(PlotAction.Watered, action);
            Assert.AreEqual(RewardCalculator.PointsPerWatering, profile.Points);
            Assert.AreEqual(1f, GardenService.PlantAt(profile, 0).WaterLevel01, 0.0001f);
        }

        [Test]
        public void Tap_RipePlant_HarvestsAndClearsThePlot()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, def, T0);

            PlotAction action = GardenService.Tap(profile, 0, def, T0 + 250);

            Assert.AreEqual(PlotAction.Harvested, action);
            Assert.AreEqual(RewardCalculator.PointsPerHarvest, profile.Points);
            Assert.AreEqual(RewardCalculator.CoinsPerHarvest, profile.Coins);

            // The plot must be free again, or the child can never replant it.
            Assert.IsNull(GardenService.PlantAt(profile, 0));
            Assert.AreEqual(0, profile.Plants.Count);
        }

        [Test]
        public void Tap_AfterHarvest_PlantsAgain()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, def, T0);
            GardenService.Tap(profile, 0, def, T0 + 250);

            PlotAction action = GardenService.Tap(profile, 0, def, T0 + 260);

            Assert.AreEqual(PlotAction.Planted, action);
            Assert.AreEqual(1, profile.Plants.Count);
        }

        [Test]
        public void Tap_WeedyPlant_PullsAWeedBeforeWatering()
        {
            var def = new PlantDefinition
            {
                Id = "weedy",
                StageDurationsSeconds = new[] { 10_000 },
                WaterDecayPerSecond = 1f / 1000f,
                WeedSpawnIntervalSeconds = 100,
                MaxWeedsBeforeStall = 3
            };
            SaveData profile = NewProfile();
            GardenService.Tap(profile, 0, def, T0);

            // Long enough to be both weedy and bone dry.
            PlotAction action = GardenService.Tap(profile, 0, def, T0 + 2000);

            Assert.AreEqual(PlotAction.Weeded, action);
            Assert.AreEqual(RewardCalculator.PointsPerWeedRemoved, profile.Points);
        }

        [Test]
        public void Tap_OnlyAffectsTheTappedPlot()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, def, T0);
            GardenService.Tap(profile, 1, def, T0);

            GardenService.Tap(profile, 0, def, T0 + 250);

            Assert.IsNull(GardenService.PlantAt(profile, 0));
            Assert.IsNotNull(GardenService.PlantAt(profile, 1));
        }

        [Test]
        public void NextAction_PredictsWhatTheTapWillDo()
        {
            SaveData profile = NewProfile();
            PlantDefinition slow = SlowCrop();

            Assert.AreEqual(PlotAction.Planted, GardenService.NextAction(profile, 0, slow));

            GardenService.Tap(profile, 0, slow, T0);
            Assert.AreEqual(PlotAction.StillGrowing, GardenService.NextAction(profile, 0, slow));

            GrowthSimulator.Advance(GardenService.PlantAt(profile, 0), slow, T0 + 500);
            Assert.AreEqual(PlotAction.Watered, GardenService.NextAction(profile, 0, slow));

            // A crop that has finished asks to be harvested instead.
            SaveData ripe = NewProfile();
            PlantDefinition fast = FastCrop();
            GardenService.Tap(ripe, 0, fast, T0);
            GrowthSimulator.Advance(GardenService.PlantAt(ripe, 0), fast, T0 + 250);
            Assert.AreEqual(PlotAction.Harvested, GardenService.NextAction(ripe, 0, fast));
        }

        [Test]
        public void CompleteQuiz_RecordsTheAttemptAndPaysOnce()
        {
            SaveData profile = NewProfile();

            GardenService.CompleteQuiz(profile, "plants-101", correctCount: 3, questionCount: 3, nowUnix: T0);

            Assert.AreEqual(1, profile.QuizHistory.Count);
            Assert.AreEqual("plants-101", profile.QuizHistory[0].QuizId);
            Assert.AreEqual(
                3 * RewardCalculator.PointsPerCorrectAnswer + RewardCalculator.PerfectQuizBonus,
                profile.Points);
        }

        [Test]
        public void UnlockAchievement_IsIdempotent()
        {
            SaveData profile = NewProfile();

            Assert.IsTrue(GardenService.UnlockAchievement(profile, "first-harvest"));
            Assert.IsFalse(GardenService.UnlockAchievement(profile, "first-harvest"));
            Assert.AreEqual(1, profile.UnlockedAchievementIds.Count);
        }
    }
}
