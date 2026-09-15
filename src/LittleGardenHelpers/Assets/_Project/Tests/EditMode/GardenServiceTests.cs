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

        /// <summary>A catalogue holding just these crops.</summary>
        private static IPlantCatalogue Cat(params PlantDefinition[] definitions) =>
            new DictionaryPlantCatalogue(definitions);

        [Test]
        public void Tap_EmptyPlot_PlantsASeed()
        {
            SaveData profile = NewProfile();

            PlantDefinition def = FastCrop();
            PlotAction action = GardenService.Tap(profile, 0, Cat(def), def.Id, T0);

            Assert.AreEqual(PlotAction.Planted, action);
            Assert.AreEqual(1, profile.Plants.Count);
            Assert.AreEqual(0, profile.Plants[0].PlotIndex);
        }

        [Test]
        public void Tap_HealthyPlant_DoesNothingAndPaysNothing()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0);

            PlotAction action = GardenService.Tap(profile, 0, Cat(def), def.Id, T0);

            Assert.AreEqual(PlotAction.StillGrowing, action);
            Assert.AreEqual(0, profile.Points);
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void Tap_ThirstyPlant_WatersItAndPays()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = SlowCrop();
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0);

            // 500s later the meter is half empty and the crop is nowhere near ripe.
            PlotAction action = GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 500);

            Assert.AreEqual(PlotAction.Watered, action);
            Assert.AreEqual(RewardCalculator.PointsPerWatering, profile.Points);
            Assert.AreEqual(1f, GardenService.PlantAt(profile, 0).WaterLevel01, 0.0001f);
        }

        [Test]
        public void Tap_RipePlant_HarvestsAndClearsThePlot()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0);

            PlotAction action = GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 250);

            Assert.AreEqual(PlotAction.Harvested, action);
            Assert.AreEqual(RewardCalculator.PointsPerHarvest, profile.Points);
            Assert.AreEqual(RewardCalculator.CoinsPerHarvest, profile.Coins);

            // The plot must be free again, or the child can never replant it.
            Assert.IsNull(GardenService.PlantAt(profile, 0));
            Assert.AreEqual(0, profile.Plants.Count);
        }

        [Test]
        public void Tap_RipePlant_WithBasket_PutsTheCropInTheBasketAndPaysNoCoins()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            var basket = new Inventory();
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0, basket);

            PlotAction action = GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 250, basket);

            Assert.AreEqual(PlotAction.Harvested, action);
            Assert.AreEqual(1, basket.CountOf(def.Id));
            Assert.AreEqual(0, profile.Coins);
            Assert.AreEqual(RewardCalculator.PointsPerHarvest, profile.Points, "points are unchanged by the basket");
            Assert.AreEqual(1, profile.Stats.Harvested, "badges still count the harvest");
            Assert.IsNull(GardenService.PlantAt(profile, 0));
        }

        [Test]
        public void Tap_WithBasket_PlantingAndWatering_AreUnchanged()
        {
            PlantDefinition def = SlowCrop();
            SaveData without = NewProfile();
            SaveData with = NewProfile();
            var basket = new Inventory();

            foreach (long t in new[] { T0, T0 + 500, T0 + 1500 })
            {
                Assert.AreEqual(GardenService.Tap(without, 0, Cat(def), def.Id, t),
                                GardenService.Tap(with, 0, Cat(def), def.Id, t, basket));
            }

            Assert.AreEqual(without.Points, with.Points);
            Assert.AreEqual(without.Coins, with.Coins);
            Assert.AreEqual(0, basket.Stacks.Count);
        }

        [Test]
        public void Tap_Harvest_NearTheWalletCap_StopsAtTheCap()
        {
            SaveData profile = NewProfile();
            profile.Coins = EconomyTable.WalletCap - 1;
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0);

            GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 250);

            Assert.AreEqual(EconomyTable.WalletCap, profile.Coins);
        }

        [Test]
        public void Tap_AfterHarvest_PlantsAgain()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0);
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 250);

            PlotAction action = GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 260);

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
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0);

            // Long enough to be both weedy and bone dry.
            PlotAction action = GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 2000);

            Assert.AreEqual(PlotAction.Weeded, action);
            Assert.AreEqual(RewardCalculator.PointsPerWeedRemoved, profile.Points);
        }

        [Test]
        public void Tap_OnlyAffectsTheTappedPlot()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0);
            GardenService.Tap(profile, 1, Cat(def), def.Id, T0);

            GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 250);

            Assert.IsNull(GardenService.PlantAt(profile, 0));
            Assert.IsNotNull(GardenService.PlantAt(profile, 1));
        }

        [Test]
        public void NextAction_PredictsWhatTheTapWillDo()
        {
            SaveData profile = NewProfile();
            PlantDefinition slow = SlowCrop();

            Assert.AreEqual(PlotAction.Planted, GardenService.NextAction(profile, 0, Cat(slow)));

            GardenService.Tap(profile, 0, Cat(slow), slow.Id, T0);
            Assert.AreEqual(PlotAction.StillGrowing, GardenService.NextAction(profile, 0, Cat(slow)));

            GrowthSimulator.Advance(GardenService.PlantAt(profile, 0), slow, T0 + 500);
            Assert.AreEqual(PlotAction.Watered, GardenService.NextAction(profile, 0, Cat(slow)));

            // A crop that has finished asks to be harvested instead.
            SaveData ripe = NewProfile();
            PlantDefinition fast = FastCrop();
            GardenService.Tap(ripe, 0, Cat(fast), fast.Id, T0);
            GrowthSimulator.Advance(GardenService.PlantAt(ripe, 0), fast, T0 + 250);
            Assert.AreEqual(PlotAction.Harvested, GardenService.NextAction(ripe, 0, Cat(fast)));
        }

        /// <summary>
        /// The hint and the tap must read the one threshold, or the plot says
        /// "water me" and the tap then does nothing. SlowCrop loses 1/1000 of
        /// its meter a second, so the elapsed seconds below are the water level
        /// read backwards: 50s leaves 0.95, 150s leaves 0.85. docs/GROWTH.md §6.
        /// </summary>
        [TestCase(0, false)]    // just planted, meter full
        [TestCase(50, false)]   // 0.95 - wet enough, and the hint must stay quiet
        [TestCase(150, true)]   // 0.85 - past the threshold
        [TestCase(500, true)]   // 0.50 - the level every other test waters at
        public void Watering_AndTheHintThatPredictsIt_AgreeOnOneThreshold(int elapsed, bool expectWatering)
        {
            SaveData profile = NewProfile();
            PlantDefinition slow = SlowCrop();
            GardenService.Tap(profile, 0, Cat(slow), slow.Id, T0);

            PlantState plant = GardenService.PlantAt(profile, 0);
            GrowthSimulator.Advance(plant, slow, T0 + elapsed);

            PlotAction hint = GardenService.NextAction(profile, 0, Cat(slow));
            bool watered = GardenActions.Water(plant, slow, T0 + elapsed);

            Assert.AreEqual(expectWatering, watered, "GardenActions.Water disagreed");
            Assert.AreEqual(expectWatering ? PlotAction.Watered : PlotAction.StillGrowing, hint,
                            "GardenService.NextAction disagreed");
        }

        /// <summary>
        /// The reason the catalogue exists. With a single shared definition a
        /// slow crop was advanced on a fast crop's timings and ripened early.
        /// </summary>
        [Test]
        public void Tap_UsesThePlantsOwnRules_NotTheSelectedSeeds()
        {
            PlantDefinition fast = FastCrop();  // ripe after 200s of growth
            PlantDefinition slow = SlowCrop();  // one 10,000s stage
            IPlantCatalogue catalogue = Cat(fast, slow);

            SaveData profile = NewProfile();
            GardenService.Tap(profile, 0, catalogue, slow.Id, T0);

            // 250s is long enough to ripen the fast crop. The slow one planted
            // here must be nowhere near ready, even though the fast crop is the
            // seed now selected.
            PlotAction action = GardenService.Tap(profile, 0, catalogue, fast.Id, T0 + 250);

            Assert.AreNotEqual(PlotAction.Harvested, action);
            Assert.IsFalse(GardenService.PlantAt(profile, 0).IsHarvestable);
            Assert.AreEqual(slow.Id, GardenService.PlantAt(profile, 0).DefinitionId);
        }

        [Test]
        public void Tap_OnAnOccupiedPlot_IgnoresTheSelectedSeed()
        {
            PlantDefinition fast = FastCrop();
            PlantDefinition slow = SlowCrop();
            IPlantCatalogue catalogue = Cat(fast, slow);

            SaveData profile = NewProfile();
            GardenService.Tap(profile, 0, catalogue, slow.Id, T0);

            // Tapping with a different seed selected tends the plant that is
            // already there; it must not replace it. The slow crop is still
            // growing at this point, so the tap waters it.
            PlotAction action = GardenService.Tap(profile, 0, catalogue, fast.Id, T0 + 500);

            Assert.AreEqual(PlotAction.Watered, action);
            Assert.AreEqual(1, profile.Plants.Count);
            Assert.AreEqual(slow.Id, GardenService.PlantAt(profile, 0).DefinitionId);
        }

        [Test]
        public void Tap_WithAnUnknownSeed_PlantsNothing()
        {
            SaveData profile = NewProfile();

            PlotAction action = GardenService.Tap(profile, 0, Cat(FastCrop()), "no-such-crop", T0);

            Assert.AreEqual(PlotAction.StillGrowing, action);
            Assert.AreEqual(0, profile.Plants.Count);
        }

        /// <summary>
        /// A save naming a crop that has since been removed must not crash the
        /// garden - the plot simply cannot be tended until the crop returns.
        /// </summary>
        [Test]
        public void Tap_OnAPlantWhoseCropIsGone_IsHarmless()
        {
            PlantDefinition fast = FastCrop();
            SaveData profile = NewProfile();
            GardenService.Tap(profile, 0, Cat(fast), fast.Id, T0);

            IPlantCatalogue emptied = Cat(SlowCrop());

            Assert.AreEqual(PlotAction.StillGrowing, GardenService.Tap(profile, 0, emptied, "slow-crop", T0 + 500));
            Assert.AreEqual(PlotAction.StillGrowing, GardenService.NextAction(profile, 0, emptied));
            Assert.AreEqual(0, profile.Points);
            Assert.AreEqual(1, profile.Plants.Count);
        }

        [Test]
        public void MixedGarden_EachPlotGrowsOnItsOwnSchedule()
        {
            PlantDefinition fast = FastCrop();
            PlantDefinition slow = SlowCrop();
            IPlantCatalogue catalogue = Cat(fast, slow);

            SaveData profile = NewProfile();
            GardenService.Tap(profile, 0, catalogue, fast.Id, T0);
            GardenService.Tap(profile, 1, catalogue, slow.Id, T0);

            Assert.AreEqual(PlotAction.StillGrowing, GardenService.NextAction(profile, 0, catalogue),
                "freshly planted, nothing to do yet");

            GardenService.Tap(profile, 0, catalogue, fast.Id, T0 + 250);
            GardenService.Tap(profile, 1, catalogue, slow.Id, T0 + 250);

            // The fast crop is harvested and gone; the slow one is only watered.
            Assert.IsNull(GardenService.PlantAt(profile, 0));
            Assert.IsNotNull(GardenService.PlantAt(profile, 1));
            Assert.IsFalse(GardenService.PlantAt(profile, 1).IsHarvestable);
        }

        [Test]
        public void NewProfile_HasNoSeedChosenYet()
        {
            Assert.AreEqual("", NewProfile().SelectedSeedId);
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

        [Test]
        public void ResetGarden_EmptiesEveryPlot()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = SlowCrop();
            for (int plot = 0; plot < 4; plot++) GardenService.Tap(profile, plot, Cat(def), def.Id, T0);

            bool cleared = GardenService.ResetGarden(profile);

            Assert.IsTrue(cleared);
            Assert.AreEqual(0, profile.Plants.Count);
            Assert.AreEqual(PlotAction.Planted, GardenService.NextAction(profile, 0, Cat(def)));
        }

        [Test]
        public void ResetGarden_KeepsPointsCoinsBadgesStatsAndHistory()
        {
            SaveData profile = NewProfile();
            PlantDefinition def = FastCrop();
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0);
            GardenService.Tap(profile, 0, Cat(def), def.Id, T0 + 250);
            GardenService.Tap(profile, 1, Cat(def), def.Id, T0 + 250);
            GardenService.CompleteQuiz(profile, "plants-101", 3, 3, T0 + 250);
            GardenService.CompleteLesson(profile, "lesson-1");
            GardenService.UnlockAchievement(profile, "first-harvest");
            profile.SelectedSeedId = def.Id;

            int points = profile.Points;
            int coins = profile.Coins;
            int planted = profile.Stats.Planted;
            int harvested = profile.Stats.Harvested;
            Assert.Greater(points, 0);
            Assert.Greater(harvested, 0);

            GardenService.ResetGarden(profile);

            Assert.AreEqual(0, profile.Plants.Count);
            Assert.AreEqual(points, profile.Points);
            Assert.AreEqual(coins, profile.Coins);
            Assert.AreEqual(planted, profile.Stats.Planted);
            Assert.AreEqual(harvested, profile.Stats.Harvested);
            CollectionAssert.AreEqual(new[] { def.Id }, profile.Stats.HarvestedCropIds);
            CollectionAssert.AreEqual(new[] { "first-harvest" }, profile.UnlockedAchievementIds);
            CollectionAssert.AreEqual(new[] { "lesson-1" }, profile.CompletedLessonIds);
            Assert.AreEqual(1, profile.QuizHistory.Count);
            Assert.AreEqual("Tester", profile.PlayerName);
            Assert.AreEqual(def.Id, profile.SelectedSeedId);
        }

        [Test]
        public void ResetGarden_OnAnEmptyGarden_ReportsNothingCleared()
        {
            Assert.IsFalse(GardenService.ResetGarden(NewProfile()));
            Assert.IsFalse(GardenService.ResetGarden(null));
        }
    }
}
