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

        private static PlantState FreshPlant(PlantDefinition definition) =>
            GardenActions.Plant(0, definition, T0);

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
