using System.Collections.Generic;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LGH.Tests.Content
{
    /// <summary>
    /// Holds the SHIPPED crop assets to the growth rule, not a crop invented by
    /// the test. GrowthSimulatorTests proves the simulator obeys its own rules;
    /// this proves the four .asset files under Resources/Content are tuned so
    /// those rules actually bite. The two are different failures: the numbers in
    /// the assets once said one thing while every document said another, and
    /// nothing caught it.
    ///
    /// This lives in its own assembly because it needs LGH.Runtime to read a
    /// ScriptableObject, and LGH.Tests.EditMode is deliberately Core-only so it
    /// can also be compiled and run outside Unity.
    ///
    /// The numbers are docs/GROWTH.md §3.1 and they live in exactly one place -
    /// the Crops table in SampleGardenBuilder. Nothing below hard-codes a
    /// duration, so re-tuning the game is a one-table edit and these tests
    /// re-derive themselves against it.
    /// </summary>
    public class CropAssetTests
    {
        private const long T0 = 1_700_000_000L;

        private static IEnumerable<string> EveryCropId()
        {
            var ids = new List<string>();
            foreach (PlantDefinitionAsset asset in Resources.LoadAll<PlantDefinitionAsset>(""))
            {
                ids.Add(asset.id);
            }
            ids.Sort();
            return ids;
        }

        private static PlantDefinitionAsset Load(string id)
        {
            foreach (PlantDefinitionAsset asset in Resources.LoadAll<PlantDefinitionAsset>(""))
            {
                if (asset.id == id) return asset;
            }
            Assert.Fail("No crop asset with id '" + id + "' under Resources/. " +
                        "Run 'Little Garden Helpers > Rebuild Crop Assets'.");
            return null;
        }

        /// <summary>Total effective growth seconds the crop needs - GROWTH.md's G.</summary>
        private static int CycleSeconds(PlantDefinitionAsset crop)
        {
            int total = 0;
            foreach (int stage in crop.stageDurationsSeconds) total += stage;
            return total;
        }

        /// <summary>Real seconds from a clean bed to a stalled one - GROWTH.md's S.</summary>
        private static int SecondsToStall(PlantDefinitionAsset crop)
            => crop.weedSpawnIntervalSeconds * crop.maxWeedsBeforeStall;

        [Test]
        public void FourCrops_AreShipped()
        {
            CollectionAssert.AreEquivalent(
                new[] { "eggplant", "okra", "pechay", "tomato" },
                new List<string>(EveryCropId()),
                "The manuscript names exactly these four crops.");
        }

        /// <summary>
        /// The rule the whole re-tune exists for: G > max(D, S). A plant left
        /// alone runs dry AND chokes on weeds before it could possibly ripen, so
        /// watering alone cannot save it and weeding alone cannot save it -
        /// each mechanic is independently load-bearing. GROWTH.md §1.
        /// </summary>
        [Test, TestCaseSource(nameof(EveryCropId))]
        public void Neglect_OutrunsGrowth_OnBothMechanics(string id)
        {
            PlantDefinitionAsset crop = Load(id);

            int g = CycleSeconds(crop);
            int d = crop.secondsToDryOut;
            int s = SecondsToStall(crop);

            Assert.Greater(g, d,
                $"{id}: the cycle is {g}s but the meter lasts {d}s, so a single " +
                "watering carries the plant to ripe and watering is decorative.");
            Assert.Greater(g, s,
                $"{id}: the cycle is {g}s but weeds only stall at {s}s, so the " +
                "plant ripens before the weeds matter and weeding is decorative.");
        }

        /// <summary>
        /// The manuscript's central claim as an assertion, against the assets a
        /// child will actually play. GROWTH.md §5.1.
        /// </summary>
        [Test, TestCaseSource(nameof(EveryCropId))]
        public void LeftAlone_NeverRipens_AndShowsWhy(string id)
        {
            PlantDefinitionAsset crop = Load(id);
            PlantDefinition def = crop.ToDefinition();
            PlantState plant = GardenActions.Plant(0, def, T0);
            long cycle = CycleSeconds(crop);

            GrowthSimulator.Advance(plant, def, T0 + cycle);
            Assert.IsFalse(plant.IsHarvestable, id + " ripened untouched");

            // Ten times over, because "not yet" must not mean "not quite".
            GrowthSimulator.Advance(plant, def, T0 + cycle * 10);
            Assert.IsFalse(plant.IsHarvestable, id + " ripened untouched, eventually");
            Assert.IsFalse(GardenActions.TryHarvest(plant, def, T0 + cycle * 10));

            Assert.AreEqual(0f, plant.WaterLevel01, 0.0001f, id + ": water never ran out");
            Assert.GreaterOrEqual(plant.WeedCount, def.MaxWeedsBeforeStall,
                                  id + ": weeds never reached the stall threshold");
        }

        /// <summary>
        /// The test that stops the fix going too far. A crop that can NEVER
        /// ripen also passes the test above, so this is its pair: a child who
        /// tends the plot twice per dry-out finishes the crop, and finishes it
        /// in about the time the stage table promises rather than much later.
        /// GROWTH.md §5.2.
        ///
        /// The visit gap is derived, not typed, so re-tuning §3.1 does not touch
        /// this file: half of whichever wall the crop hits first.
        /// </summary>
        [Test, TestCaseSource(nameof(EveryCropId))]
        public void TendedAtEveryVisit_Ripens_OnRoughlyItsCycle(string id)
        {
            PlantDefinitionAsset crop = Load(id);
            PlantDefinition def = crop.ToDefinition();

            int gap = Mathf.Min(crop.secondsToDryOut, SecondsToStall(crop)) / 2;
            int cycle = CycleSeconds(crop);
            int maxVisits = cycle / gap + 4;

            PlantState plant = GardenActions.Plant(0, def, T0);
            long elapsed = 0;

            for (int visit = 0; visit < maxVisits && !plant.IsHarvestable; visit++)
            {
                elapsed += gap;
                GardenActions.Water(plant, def, T0 + elapsed);
                while (GardenActions.RemoveWeed(plant, def, T0 + elapsed)) { }
            }

            Assert.IsTrue(plant.IsHarvestable,
                $"{id}: tended every {gap}s it still had not ripened after " +
                $"{maxVisits} visits. A crop nobody can finish also passes the neglect test.");
            Assert.GreaterOrEqual(elapsed, cycle,
                id + ": ripened in less real time than its own stage table needs.");
            Assert.LessOrEqual(elapsed, cycle + gap,
                $"{id}: took {elapsed}s of tended real time for a {cycle}s cycle, so " +
                "a child who does everything right is still losing growth.");
        }

        /// <summary>
        /// A fresh profile must open on the crop whose whole plant-water-weed-
        /// harvest loop fits inside one session, or a child's first sight of the
        /// game is a plot that does nothing for hours. GROWTH.md §3.1, §4.
        /// </summary>
        [Test]
        public void SeedPicker_OpensOnPechay_AndPechayStaysAThreeMinuteDemo()
        {
            PlantDefinitionAsset first = null;
            var orders = new List<int>();

            foreach (PlantDefinitionAsset crop in Resources.LoadAll<PlantDefinitionAsset>(""))
            {
                orders.Add(crop.displayOrder);
                if (first == null || crop.displayOrder < first.displayOrder) first = crop;
            }

            Assert.AreEqual("pechay", first.id,
                "The seed picker sorts by displayOrder and opens on the first packet.");

            orders.Sort();
            for (int i = 1; i < orders.Count; i++)
            {
                Assert.AreNotEqual(orders[i - 1], orders[i],
                    "Two crops share a displayOrder, so the packet row can differ between machines.");
            }

            Assert.LessOrEqual(CycleSeconds(Load("pechay")), 180,
                "Pechay is the demo crop: three minutes end to end, or it stops " +
                "being the thing a five-minute defence can show.");
        }

        /// <summary>
        /// ArtPack.Load returns null on a misspelled sprite name without
        /// throwing, so a rebuild can quietly produce invisible plants.
        /// </summary>
        [Test, TestCaseSource(nameof(EveryCropId))]
        public void StageSprites_AreOnePerStagePlusTheRipePlant(string id)
        {
            PlantDefinitionAsset crop = Load(id);

            Assert.AreEqual(crop.stageDurationsSeconds.Length + 1, crop.StageSpriteCount,
                id + ": index 0 is the seed and the last index is the ripe plant.");

            for (int i = 0; i < crop.StageSpriteCount; i++)
            {
                Assert.IsNotNull(crop.stageSprites[i],
                    $"{id}: stage sprite {i} is missing. Check the name in the art pack.");
            }
        }
    }
}
