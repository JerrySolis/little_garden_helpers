using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Guards the pacing of the crops the game actually ships.
    ///
    /// GrowthSimulatorTests proves the growth rules work. This proves the
    /// numbers handed to them are worth having: that every shipped crop needs a
    /// child, and that a child who turns up can still finish one.
    ///
    /// It exists because the first set of numbers failed exactly that. Every
    /// crop ripened with no interaction at all - water lasted five minutes, the
    /// weed stall needed six, and the longest crop was done in four - so the
    /// watering can was decorative and the game was a timer with a garden drawn
    /// on it. Nothing failed; it simply was not the thing the manuscript
    /// describes.
    ///
    /// The values below are copied from SampleGardenBuilder.Crops rather than
    /// read back from the ScriptableObjects, because LGH.Core has
    /// noEngineReferences and cannot see a Unity asset. The duplication is the
    /// point: re-tune the builder without re-tuning this file and these tests
    /// fail, which is the only warning anyone gets that watering has quietly
    /// become decorative again.
    /// </summary>
    public class ShippedCropPacingTests
    {
        private const long T0 = 1_700_000_000L;
        private const int MaxWeeds = 3;
        private const long ThirtyDays = 30L * 24L * 60L * 60L;

        // --- the shipped table, mirrored from SampleGardenBuilder.Crops ------

        private static PlantDefinition Pechay() =>
            Crop("pechay", new[] { 20, 45, 70 }, dryOut: 60, weedInterval: 40);

        private static PlantDefinition Tomato() =>
            Crop("tomato", new[] { 7200, 10800, 10800 }, dryOut: 14400, weedInterval: 28800);

        private static PlantDefinition Okra() =>
            Crop("okra", new[] { 10800, 14400, 18000 }, dryOut: 14400, weedInterval: 28800);

        private static PlantDefinition Eggplant() =>
            Crop("eggplant", new[] { 14400, 18000, 25200 }, dryOut: 14400, weedInterval: 28800);

        private static PlantDefinition Crop(string id, int[] stages, int dryOut, int weedInterval) =>
            new PlantDefinition
            {
                Id = id,
                StageDurationsSeconds = stages,
                WaterDecayPerSecond = 1f / dryOut,
                WeedSpawnIntervalSeconds = weedInterval,
                MaxWeedsBeforeStall = MaxWeeds
            };

        /// <summary>Plants one and does not come back for a month.</summary>
        private static PlantState LeftAloneForAMonth(PlantDefinition definition)
        {
            PlantState plant = GardenActions.Plant(0, definition, T0);
            GrowthSimulator.Advance(plant, definition, T0 + ThirtyDays);
            return plant;
        }

        /// <summary>
        /// The whole claim in one place, for one crop: a month of being ignored
        /// produces no harvest, and leaves the plant visibly the worse for it
        /// rather than merely unfinished.
        /// </summary>
        private static void AssertNeedsAChild(PlantDefinition definition)
        {
            PlantState plant = LeftAloneForAMonth(definition);

            Assert.IsFalse(plant.IsHarvestable,
                definition.Id + " ripened with nobody looking after it");
            Assert.AreEqual(0f, plant.WaterLevel01, 0.0001f,
                definition.Id + " never even got thirsty");
            Assert.GreaterOrEqual(plant.WeedCount, MaxWeeds,
                definition.Id + " never got weedy enough to stall");
        }

        [Test]
        public void Pechay_LeftAlone_NeedsAChild() => AssertNeedsAChild(Pechay());

        [Test]
        public void Tomato_LeftAlone_NeedsAChild() => AssertNeedsAChild(Tomato());

        [Test]
        public void Okra_LeftAlone_NeedsAChild() => AssertNeedsAChild(Okra());

        [Test]
        public void Eggplant_LeftAlone_NeedsAChild() => AssertNeedsAChild(Eggplant());

        /// <summary>
        /// The other half of it. Without this, every test above would pass just
        /// as happily for a crop that is impossible to grow - which is the
        /// obvious way to satisfy them and the wrong one.
        ///
        /// Pechay is the demonstration crop: its whole loop is meant to fit in
        /// the couple of minutes a panel demo or a first playtest has.
        /// </summary>
        [Test]
        public void Pechay_WateredAndWeeded_RipensInAFewMinutes()
        {
            PlantDefinition definition = Pechay();
            PlantState plant = GardenActions.Plant(0, definition, T0);

            const int StepSeconds = 5;
            const int GiveUpAfter = 600;

            int elapsed = 0;

            while (!plant.IsHarvestable && elapsed < GiveUpAfter)
            {
                elapsed += StepSeconds;
                long now = T0 + elapsed;

                GrowthSimulator.Advance(plant, definition, now);

                // An attentive child: tops the water up and pulls whatever has
                // sprouted, every time they look at the plot.
                GardenActions.Water(plant, definition, now);
                while (plant.WeedCount > 0) GardenActions.RemoveWeed(plant, definition, now);
            }

            Assert.IsTrue(plant.IsHarvestable, "an attended pechay should ripen");
            Assert.Less(elapsed, GiveUpAfter);
        }

        /// <summary>
        /// Pechay has to be watered more than once even when it is never
        /// neglected. Otherwise the demonstration crop teaches the loop without
        /// ever exercising it, which is how the old numbers passed for a game
        /// nobody had to play.
        /// </summary>
        [Test]
        public void Pechay_RunsDryBeforeItCouldPossiblyRipen()
        {
            PlantDefinition definition = Pechay();

            int growthNeeded = 0;
            foreach (int stage in definition.StageDurationsSeconds) growthNeeded += stage;

            int secondsPerCan = (int)(1f / definition.WaterDecayPerSecond);

            Assert.Less(secondsPerCan, growthNeeded,
                "one watering covers the whole crop, so the child never has to water twice");
        }
    }
}
