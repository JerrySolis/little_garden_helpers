using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Covers the behaviour the Alpha Testing table claims: plants progress
    /// through their stages, growth survives the app being closed, and neglect
    /// actually stalls a crop.
    /// </summary>
    public class GrowthSimulatorTests
    {
        private const long T0 = 1_700_000_000L;

        /// <summary>Two 100-second stages; dries out in 1000s; weeds effectively off.</summary>
        private static PlantDefinition FastCrop() => new PlantDefinition
        {
            Id = "test-crop",
            StageDurationsSeconds = new[] { 100, 100 },
            WaterDecayPerSecond = 1f / 1000f,
            WeedSpawnIntervalSeconds = 100_000,
            MaxWeedsBeforeStall = 3
        };

        /// <summary>A crop slow enough that water, not stage length, is the limit.</summary>
        private static PlantDefinition ThirstyCrop() => new PlantDefinition
        {
            Id = "thirsty",
            StageDurationsSeconds = new[] { 10_000 },
            WaterDecayPerSecond = 1f / 1000f, // dry after 1000s
            WeedSpawnIntervalSeconds = 1_000_000,
            MaxWeedsBeforeStall = 3
        };

        /// <summary>A crop where weeds, not water, are the limit.</summary>
        private static PlantDefinition WeedyCrop() => new PlantDefinition
        {
            Id = "weedy",
            StageDurationsSeconds = new[] { 10_000 },
            WaterDecayPerSecond = 1f / 1_000_000f,
            WeedSpawnIntervalSeconds = 100,
            MaxWeedsBeforeStall = 3
        };

        /// <summary>
        /// A crop whose whole cycle outlasts one watering, which is the shape
        /// every shipped crop has to have for watering to mean anything: three
        /// stages needing 3000 effective seconds against 1000 seconds of water.
        /// </summary>
        private static PlantDefinition MultiStageThirstyCrop() => new PlantDefinition
        {
            Id = "thirsty-cycle",
            StageDurationsSeconds = new[] { 600, 900, 1500 },
            WaterDecayPerSecond = 1f / 1000f, // dry after 1000s
            WeedSpawnIntervalSeconds = 1_000_000,
            MaxWeedsBeforeStall = 3
        };

        private static PlantState FreshPlant(PlantDefinition definition) =>
            GardenActions.Plant(0, definition, T0);

        /// <summary>
        /// Effective growth seconds a whole cycle needs, read off the crop
        /// rather than written down here, so these tests keep testing the rule
        /// after the growth times are re-tuned.
        /// </summary>
        private static int CycleSeconds(PlantDefinition definition)
        {
            int total = 0;
            foreach (int stage in definition.StageDurationsSeconds) total += stage;
            return total;
        }

        /// <summary>Real seconds one watering lasts, likewise read off the crop.</summary>
        private static double SecondsToDryOut(PlantDefinition definition) =>
            1d / definition.WaterDecayPerSecond;

        /// <summary>Effective growth banked so far, across every completed stage.</summary>
        private static double GrowthBanked(PlantState state, PlantDefinition definition)
        {
            double total = state.SecondsIntoStage;
            for (int i = 0; i < state.StageIndex && i < definition.StageCount; i++)
            {
                total += definition.DurationOfStage(i);
            }
            return total;
        }

        [Test]
        public void Advance_PartialStage_BanksProgressWithoutAdvancing()
        {
            PlantDefinition def = FastCrop();
            PlantState plant = FreshPlant(def);

            GrowthSimulator.Advance(plant, def, T0 + 60);

            Assert.AreEqual(0, plant.StageIndex);
            Assert.AreEqual(60f, plant.SecondsIntoStage, 0.01f);
            Assert.IsFalse(plant.IsHarvestable);
        }

        [Test]
        public void Advance_AcrossStageBoundary_CarriesRemainderIntoNextStage()
        {
            PlantDefinition def = FastCrop();
            PlantState plant = FreshPlant(def);

            GrowthSimulator.Advance(plant, def, T0 + 150);

            Assert.AreEqual(1, plant.StageIndex);
            Assert.AreEqual(50f, plant.SecondsIntoStage, 0.01f);
            Assert.IsFalse(plant.IsHarvestable);
        }

        [Test]
        public void Advance_WhileAppWasClosed_GrowsOnTheWallClock()
        {
            PlantDefinition def = FastCrop();
            PlantState plant = FreshPlant(def);

            // The app is closed and reopened 250 seconds later: enough watered
            // time for both stages, so the child returns to a ready crop.
            GrowthSimulator.Advance(plant, def, T0 + 250);

            Assert.AreEqual(def.StageCount, plant.StageIndex);
            Assert.IsTrue(plant.IsHarvestable);
        }

        [Test]
        public void Advance_LongAbsence_ClampsAtFinalStage()
        {
            PlantDefinition def = FastCrop();
            PlantState plant = FreshPlant(def);

            GrowthSimulator.Advance(plant, def, T0 + 60 * 60 * 24 * 30);

            Assert.AreEqual(def.StageCount, plant.StageIndex);
            Assert.AreEqual(0f, plant.SecondsIntoStage, 0.01f);
            Assert.IsTrue(plant.IsHarvestable);
        }

        [Test]
        public void Advance_IsIdempotent_OnceCaughtUp()
        {
            PlantDefinition def = FastCrop();
            PlantState plant = FreshPlant(def);

            GrowthSimulator.Advance(plant, def, T0 + 60);
            float afterFirst = plant.SecondsIntoStage;
            GrowthSimulator.Advance(plant, def, T0 + 60);

            Assert.AreEqual(afterFirst, plant.SecondsIntoStage, 0.0001f);
        }

        [Test]
        public void Advance_ClockMovedBackwards_NeverRewindsProgress()
        {
            PlantDefinition def = FastCrop();
            PlantState plant = FreshPlant(def);
            GrowthSimulator.Advance(plant, def, T0 + 150);

            int stage = plant.StageIndex;
            float into = plant.SecondsIntoStage;
            float water = plant.WaterLevel01;

            // Child sets the device clock back a day.
            GrowthSimulator.Advance(plant, def, T0 - 86_400);

            Assert.AreEqual(stage, plant.StageIndex);
            Assert.AreEqual(into, plant.SecondsIntoStage, 0.0001f);
            Assert.AreEqual(water, plant.WaterLevel01, 0.0001f);
        }

        [Test]
        public void Advance_WhenWaterRunsOut_GrowthStopsAtThatMoment()
        {
            PlantDefinition def = ThirstyCrop();
            PlantState plant = FreshPlant(def);

            GrowthSimulator.Advance(plant, def, T0 + 5000);

            // Only the first 1000 watered seconds counted.
            Assert.AreEqual(1000f, plant.SecondsIntoStage, 1f);
            Assert.AreEqual(0f, plant.WaterLevel01, 0.0001f);
            Assert.IsTrue(GrowthSimulator.NeedsWater(plant));
        }

        [Test]
        public void Water_RefillsMeter_AndLetsGrowthResume()
        {
            PlantDefinition def = ThirstyCrop();
            PlantState plant = FreshPlant(def);

            GrowthSimulator.Advance(plant, def, T0 + 5000);
            Assert.IsTrue(GardenActions.Water(plant, def, T0 + 5000));
            GrowthSimulator.Advance(plant, def, T0 + 5500);

            Assert.AreEqual(1500f, plant.SecondsIntoStage, 1f);
            Assert.IsFalse(GrowthSimulator.NeedsWater(plant));
        }

        /// <summary>
        /// The manuscript's central claim, as a test: growth is attention-based,
        /// not a timer that runs to completion on its own. A crop left alone for
        /// twice its whole cycle is still not harvestable, whether the absence
        /// arrives as one long tick (the app was closed) or as many short ones
        /// (the child watched it). Pair this with
        /// Advance_WateredThroughTheSameElapsedTime_Matures: the only difference
        /// between the two is the watering.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void Advance_LeftUnwateredForAWholeCycle_NeverMatures(bool inOneTick)
        {
            PlantDefinition def = MultiStageThirstyCrop();
            int cycle = CycleSeconds(def);
            double dryOut = SecondsToDryOut(def);
            Assert.Less(dryOut, cycle,
                "This crop stays watered for longer than it takes to grow, so it can " +
                "mature untended and the test below proves nothing. Re-tune the crop.");

            PlantState plant = FreshPlant(def);
            long deadline = T0 + 2L * cycle;

            if (inOneTick)
            {
                GrowthSimulator.Advance(plant, def, deadline);
            }
            else
            {
                for (long t = T0 + 60; t <= deadline; t += 60) GrowthSimulator.Advance(plant, def, t);
            }

            Assert.Less(plant.StageIndex, def.StageCount);
            Assert.IsFalse(plant.IsHarvestable);
            Assert.IsFalse(GardenActions.TryHarvest(plant, def, deadline));
            Assert.IsTrue(GrowthSimulator.NeedsWater(plant));

            // Growth stopped the moment the water did, no matter how long the
            // child stayed away afterwards.
            Assert.AreEqual(dryOut, GrowthBanked(plant, def), 2d);
        }

        /// <summary>
        /// The contrast case. Same crop, same elapsed wall-clock time, watered
        /// as it dries - and now it ripens. Together with the test above, this
        /// is what says the crop needs the child.
        /// </summary>
        [Test]
        public void Advance_WateredThroughTheSameElapsedTime_Matures()
        {
            PlantDefinition def = MultiStageThirstyCrop();
            int cycle = CycleSeconds(def);
            long deadline = T0 + 2L * cycle;

            // Half a meter at a time, so the plant is never left standing at
            // exactly zero water while float rounding decides the outcome.
            int wateringInterval = (int)(SecondsToDryOut(def) / 2d);

            PlantState plant = FreshPlant(def);
            for (long t = T0 + wateringInterval; t <= deadline; t += wateringInterval)
            {
                GardenActions.Water(plant, def, t);
            }
            GrowthSimulator.Advance(plant, def, deadline);

            Assert.AreEqual(def.StageCount, plant.StageIndex);
            Assert.IsTrue(plant.IsHarvestable);
        }

        [Test]
        public void Advance_WhenWeedsReachThreshold_GrowthStalls()
        {
            PlantDefinition def = WeedyCrop();
            PlantState plant = FreshPlant(def);

            GrowthSimulator.Advance(plant, def, T0 + 1000);

            // Growth ran for three weed intervals, then stalled.
            Assert.AreEqual(300f, plant.SecondsIntoStage, 1f);
            Assert.IsTrue(GrowthSimulator.IsChokedByWeeds(plant, def));
        }

        [Test]
        public void RemoveWeed_ClearsOneWeed_AndReportsWhenThereAreNone()
        {
            PlantDefinition def = WeedyCrop();
            PlantState plant = FreshPlant(def);
            GrowthSimulator.Advance(plant, def, T0 + 1000);

            int before = plant.WeedCount;
            Assert.IsTrue(GardenActions.RemoveWeed(plant, def, T0 + 1000));
            Assert.AreEqual(before - 1, plant.WeedCount);

            PlantState clean = FreshPlant(def);
            Assert.IsFalse(GardenActions.RemoveWeed(clean, def, T0));
        }

        [Test]
        public void TryHarvest_OnlySucceedsWhenMature()
        {
            PlantDefinition def = FastCrop();
            PlantState plant = FreshPlant(def);

            Assert.IsFalse(GardenActions.TryHarvest(plant, def, T0 + 50));
            Assert.IsTrue(GardenActions.TryHarvest(plant, def, T0 + 250));
        }

        [Test]
        public void StageProgress01_StaysWithinRange()
        {
            PlantDefinition def = FastCrop();
            PlantState plant = FreshPlant(def);

            GrowthSimulator.Advance(plant, def, T0 + 50);
            Assert.AreEqual(0.5f, GrowthSimulator.StageProgress01(plant, def), 0.01f);

            GrowthSimulator.Advance(plant, def, T0 + 250);
            Assert.AreEqual(1f, GrowthSimulator.StageProgress01(plant, def), 0.0001f);
        }
    }
}
