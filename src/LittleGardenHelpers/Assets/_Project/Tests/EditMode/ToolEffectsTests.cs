using System;
using System.Collections.Generic;
using System.Reflection;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// What a bought tool does to a tap, and the tool law: a tool speeds up the
    /// child's hands, never the plant. docs/TOOLS.md §2-§4 (0ee3850); the test
    /// names are §4.1's. Gardens are built with LastTickUnix = the tap time, so
    /// the tap's own Advance is a no-op and the water levels below are exact.
    /// </summary>
    public class ToolEffectsTests
    {
        private const long T0 = 1_700_000_000L;
        private const string CropId = "tool-crop";

        /// <summary>Slow enough never to ripen by accident; weeds and drying are real.</summary>
        private static PlantDefinition Crop(string id = CropId) => new PlantDefinition
        {
            Id = id,
            StageDurationsSeconds = new[] { 36_000, 36_000, 36_000 },
            WaterDecayPerSecond = 1f / 7200f,
            WeedSpawnIntervalSeconds = 1800,
            MaxWeedsBeforeStall = 3
        };

        private static readonly IPlantCatalogue Catalogue = new DictionaryPlantCatalogue(Crop());

        private static OwnedTools NoTools() => new OwnedTools();

        private static OwnedTools AllToolsMax() => Owning(
            EconomyTable.GloveT2, EconomyTable.WateringCanT2, EconomyTable.BasketT2, EconomyTable.WateringCanT3);

        private static OwnedTools Owning(params string[] ids)
        {
            var owned = new OwnedTools();
            owned.ItemIds.AddRange(ids);
            return owned;
        }

        private static SaveData EmptyGarden() => SaveData.NewProfile("Tester", T0);

        private static PlantState Put(SaveData profile, int plot, float water, int weeds = 0,
            bool ripe = false, string cropId = CropId, float secondsIntoStage = 0f)
        {
            var plant = new PlantState
            {
                PlotIndex = plot,
                DefinitionId = cropId,
                StageIndex = ripe ? 3 : 1,
                SecondsIntoStage = ripe ? 0f : secondsIntoStage,
                WaterLevel01 = water,
                WeedCount = weeds,
                LastTickUnix = T0,
                IsHarvestable = ripe
            };
            profile.Plants.Add(plant);
            return plant;
        }

        private static PlantState At(SaveData profile, int plot) => GardenService.PlantAt(profile, plot);

        private static TapResult TapWith(SaveData profile, int plot, OwnedTools owned, long now = T0) =>
            GardenService.TapWithTools(profile, plot, Catalogue, CropId, now, null, owned);

        private static void AssertSamePlant(PlantState expected, PlantState actual, string because)
        {
            Assert.AreEqual(expected.StageIndex, actual.StageIndex, because + ": StageIndex");
            Assert.AreEqual(expected.SecondsIntoStage, actual.SecondsIntoStage, because + ": SecondsIntoStage");
            Assert.AreEqual(expected.WaterLevel01, actual.WaterLevel01, because + ": WaterLevel01");
            Assert.AreEqual(expected.WeedCount, actual.WeedCount, because + ": WeedCount");
            Assert.AreEqual(expected.SecondsTowardNextWeed, actual.SecondsTowardNextWeed, because + ": SecondsTowardNextWeed");
            Assert.AreEqual(expected.LastTickUnix, actual.LastTickUnix, because + ": LastTickUnix");
            Assert.AreEqual(expected.IsHarvestable, actual.IsHarvestable, because + ": IsHarvestable");
        }

        private static void AssertSameRules(PlantDefinition expected, PlantDefinition actual)
        {
            CollectionAssert.AreEqual(expected.StageDurationsSeconds, actual.StageDurationsSeconds, "StageDurationsSeconds");
            Assert.AreEqual(expected.WaterDecayPerSecond, actual.WaterDecayPerSecond, "WaterDecayPerSecond");
            Assert.AreEqual(expected.WeedSpawnIntervalSeconds, actual.WeedSpawnIntervalSeconds, "WeedSpawnIntervalSeconds");
            Assert.AreEqual(expected.MaxWeedsBeforeStall, actual.MaxWeedsBeforeStall, "MaxWeedsBeforeStall");
        }

        /// <summary>
        /// GrowthSimulator.EffectiveGrowthSeconds is private and GrowthSimulator
        /// stays untouched, so the tool-law test reaches it by reflection.
        /// </summary>
        private static double EffectiveGrowthSeconds(PlantState state, PlantDefinition definition, double elapsed)
        {
            MethodInfo method = typeof(GrowthSimulator).GetMethod("EffectiveGrowthSeconds",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method, "GrowthSimulator.EffectiveGrowthSeconds was renamed; update the tool-law test");
            return (double)method.Invoke(null, new object[] { state, definition, elapsed });
        }

        // ---- The tool law ----------------------------------------------

        /// <summary>
        /// The named test. GrowthSimulator.EffectiveGrowthSeconds is private and
        /// GrowthSimulator is frozen, so the law is measured through Advance, as
        /// TOOLS.md §4.1 states it: a plant cared for by max-tier tools and the
        /// same plant given the same care by tier-1 taps grow identically, to
        /// the float, at every later moment - including the weed-stalled one.
        /// </summary>
        [Test]
        public void ToolLaw_EffectiveGrowthUnchanged_AllToolsMax()
        {
            SaveData withTools = Garden();
            SaveData withoutTools = Garden();

            // One can T3 tap on the tools garden.
            TapResult can = TapWith(withTools, 0, AllToolsMax());
            Assert.AreEqual(4, can.WateredCount, "precondition: the can reached every plot");

            // The same care, one plot at a time, the way a tier-1 child gives it.
            GardenService.Tap(withoutTools, 0, Catalogue, CropId, T0);
            for (int plot = 1; plot < 4; plot++)
            {
                Assert.IsTrue(GardenActions.Water(At(withoutTools, plot), Crop(), T0));
            }

            // One glove T2 tap against two tier-1 taps, a minute later.
            long weedTime = T0 + 60;
            SaveData weedsWithTools = WeedyPlot();
            SaveData weedsWithoutTools = WeedyPlot();
            Assert.AreEqual(2, TapWith(weedsWithTools, 0, AllToolsMax(), weedTime).WeedsPulled);
            GardenService.Tap(weedsWithoutTools, 0, Catalogue, CropId, weedTime);
            GardenService.Tap(weedsWithoutTools, 0, Catalogue, CropId, weedTime);

            // A tool must not reach the crop's own rules either. Advancing with the
            // catalogue's definition below is what lets a rewritten stage or
            // weed value show up as different growth.
            PlantDefinition played = Catalogue.Get(CropId);
            AssertSameRules(Crop(), played);

            // The AC's own words: identical inputs, identical growth window.
            for (int plot = 0; plot < 4; plot++)
            {
                foreach (double elapsed in new[] { 60d, 3_600d, 86_400d })
                {
                    Assert.AreEqual(EffectiveGrowthSeconds(At(withoutTools, plot), Crop(), elapsed),
                        EffectiveGrowthSeconds(At(withTools, plot), played, elapsed),
                        $"EffectiveGrowthSeconds, plot {plot} over {elapsed}s");
                }
            }

            foreach (long later in new[] { T0 + 60, T0 + 3_600, T0 + 6 * 3_600, T0 + 86_400, T0 + 7 * 86_400 })
            {
                for (int plot = 0; plot < 4; plot++)
                {
                    GrowthSimulator.Advance(At(withTools, plot), played, later);
                    GrowthSimulator.Advance(At(withoutTools, plot), Crop(), later);
                    AssertSamePlant(At(withoutTools, plot), At(withTools, plot), $"can, plot {plot} at +{later - T0}s");
                }

                GrowthSimulator.Advance(At(weedsWithTools, 0), played, later);
                GrowthSimulator.Advance(At(weedsWithoutTools, 0), Crop(), later);
                AssertSamePlant(At(weedsWithoutTools, 0), At(weedsWithTools, 0), $"glove at +{later - T0}s");
            }

            Assert.Greater(At(withTools, 0).SecondsIntoStage, 100f, "precondition: the healthy plot really grew");
            Assert.AreEqual(300f, At(withTools, 2).SecondsIntoStage, "the stalled plot stayed stalled with every tool");

            SaveData Garden()
            {
                SaveData profile = EmptyGarden();
                Put(profile, 0, water: 0.30f, secondsIntoStage: 100f);
                Put(profile, 1, water: 0.20f, weeds: 2, secondsIntoStage: 200f);
                Put(profile, 2, water: 0.00f, weeds: 3, secondsIntoStage: 300f); // stalled
                Put(profile, 3, water: 0.50f, secondsIntoStage: 400f);
                return profile;
            }

            SaveData WeedyPlot()
            {
                SaveData profile = EmptyGarden();
                Put(profile, 0, water: 0.40f, weeds: 3, secondsIntoStage: 500f);
                return profile;
            }
        }

        [Test]
        public void ToolLaw_GrowthSimulatorHasNoToolInput()
        {
            Type[] toolTypes = { typeof(ToolId), typeof(ToolTable), typeof(OwnedTools), typeof(TapResult) };
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                     BindingFlags.Instance | BindingFlags.DeclaredOnly;

            foreach (MethodInfo method in typeof(GrowthSimulator).GetMethods(all))
            {
                AssertNotToolish(method.ReturnType, method.Name, $"GrowthSimulator.{method.Name} return");
                foreach (ParameterInfo parameter in method.GetParameters())
                {
                    AssertNotToolish(parameter.ParameterType, parameter.Name, $"GrowthSimulator.{method.Name}({parameter.Name})");
                }
            }

            foreach (FieldInfo field in typeof(PlantDefinition).GetFields(all))
            {
                AssertNotToolish(field.FieldType, field.Name, $"PlantDefinition.{field.Name}");
            }

            Assert.AreEqual(3, typeof(GrowthSimulator).GetMethod(nameof(GrowthSimulator.Advance)).GetParameters().Length,
                "Advance takes a plant, its crop and the time - nothing else");

            void AssertNotToolish(Type type, string name, string where)
            {
                Type element = type.IsArray || type.IsByRef ? type.GetElementType() : type;
                CollectionAssert.DoesNotContain(toolTypes, element, where);
                StringAssert.DoesNotContain("tool", name.ToLowerInvariant(), where);
                StringAssert.DoesNotContain("tier", name.ToLowerInvariant(), where);
            }
        }

        // ---- Watering can ----------------------------------------------

        [Test]
        public void Can_Spill_NeverChangesStageWeedsOrPlanting()
        {
            long tapTime = T0 + 600;
            SaveData tapped = Garden();
            SaveData control = Garden();

            TapResult result = TapWith(tapped, 0, AllToolsMax(), tapTime);
            Assert.AreEqual(PlotAction.Watered, result.Action);
            Assert.AreEqual(3, result.WateredCount, "precondition: plot 0 plus both thirsty plants");

            foreach (PlantState plant in control.Plants) GrowthSimulator.Advance(plant, Crop(), tapTime);

            Assert.AreEqual(control.Plants.Count, tapped.Plants.Count, "nothing planted, nothing harvested");
            for (int plot = 0; plot < 5; plot++)
            {
                PlantState expected = At(control, plot);
                PlantState actual = At(tapped, plot);
                if (expected == null)
                {
                    Assert.IsNull(actual, $"plot {plot} stays empty");
                    continue;
                }

                Assert.AreEqual(expected.StageIndex, actual.StageIndex, $"plot {plot} StageIndex");
                Assert.AreEqual(expected.SecondsIntoStage, actual.SecondsIntoStage, $"plot {plot} SecondsIntoStage");
                Assert.AreEqual(expected.WeedCount, actual.WeedCount, $"plot {plot} WeedCount");
                Assert.AreEqual(expected.IsHarvestable, actual.IsHarvestable, $"plot {plot} IsHarvestable");
            }

            SaveData Garden()
            {
                SaveData profile = EmptyGarden();
                Put(profile, 0, water: 0.30f, secondsIntoStage: 50f);
                Put(profile, 1, water: 0.20f, weeds: 2, secondsIntoStage: 70f);
                Put(profile, 3, water: 0.10f, ripe: true);
                Put(profile, 4, water: 0.60f, weeds: 3, secondsIntoStage: 90f);
                return profile;
            }
        }

        [Test]
        public void Can_T3_FourThirsty_WatersFour_Pays8()
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, water: 0.50f);
            Put(profile, 1, water: 0.40f);
            Put(profile, 2, water: 0.30f);
            Put(profile, 3, water: 0.20f);

            TapResult result = TapWith(profile, 0, Owning(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3));

            Assert.AreEqual(PlotAction.Watered, result.Action);
            Assert.AreEqual(4, result.WateredCount);
            Assert.AreEqual(0b1111, result.WateredMask);
            Assert.AreEqual(0, result.WeedsPulled);
            Assert.AreEqual(4 * RewardCalculator.PointsPerWatering, profile.Points);
            Assert.AreEqual(8, profile.Points);
            Assert.AreEqual(4, profile.Stats.Watered);
            Assert.AreEqual(0, profile.Coins);
            foreach (PlantState plant in profile.Plants) Assert.AreEqual(1f, plant.WaterLevel01);
        }

        [Test]
        public void Can_T3_StalledPlot_StaysStalled()
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, water: 0.30f);
            PlantState stalled = Put(profile, 1, water: 0f, weeds: 3, secondsIntoStage: 1_234f);

            TapResult result = TapWith(profile, 0, AllToolsMax());

            Assert.AreEqual(0b11, result.WateredMask);
            Assert.AreEqual(1f, stalled.WaterLevel01, "the can watered it");
            Assert.AreEqual(3, stalled.WeedCount, "and pulled nothing");

            GrowthSimulator.Advance(stalled, Crop(), T0 + 3_600);

            Assert.AreEqual(1, stalled.StageIndex);
            Assert.AreEqual(1_234f, stalled.SecondsIntoStage, "an hour banked 0 growth seconds");
            Assert.IsTrue(GrowthSimulator.IsChokedByWeeds(stalled, Crop()));
        }

        /// <summary>TOOLS.md §3.2, the first table.</summary>
        [Test]
        public void Can_Spill_SkipsWetEmptyRipe()
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, water: 0.30f);
            Put(profile, 1, water: 0.95f);
            Put(profile, 3, water: 0.10f, ripe: true);

            TapResult result = TapWith(profile, 0, AllToolsMax());

            Assert.AreEqual(PlotAction.Watered, result.Action);
            Assert.AreEqual(1, result.WateredCount);
            Assert.AreEqual(0b0001, result.WateredMask);
            Assert.AreEqual(RewardCalculator.PointsPerWatering, profile.Points);

            Assert.AreEqual(1f, At(profile, 0).WaterLevel01);
            Assert.AreEqual(0.95f, At(profile, 1).WaterLevel01, "wet plot unchanged");
            Assert.IsNull(At(profile, 2), "empty soil is never planted");
            Assert.AreEqual(3, profile.Plants.Count);
            Assert.IsTrue(At(profile, 3).IsHarvestable, "ripe plot is never harvested");
            Assert.AreEqual(0.10f, At(profile, 3).WaterLevel01, "ripe plot is not watered");
            Assert.AreEqual(0, profile.Stats.Harvested);
        }

        /// <summary>TOOLS.md §3.2, the second table: each state swapped into plot 1.</summary>
        [TestCase(0.20f, 2, true, TestName = "Can_Spill_WeedyPlot_IsWateredAndKeepsItsWeeds")]
        [TestCase(0.00f, 3, true, TestName = "Can_Spill_StalledPlot_IsWatered")]
        [TestCase(0.89f, 0, true, TestName = "Can_Spill_JustBelowThreshold_IsWatered")]
        [TestCase(0.90f, 0, false, TestName = "Can_Spill_ExactlyAtThreshold_IsNotWatered")]
        public void Can_Spill_SwappedPlotStates(float water, int weeds, bool expectWatered)
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, water: 0.30f);
            PlantState other = Put(profile, 1, water: water, weeds: weeds);

            TapResult result = TapWith(profile, 0, AllToolsMax());

            Assert.AreEqual(expectWatered ? 0b11 : 0b01, result.WateredMask);
            Assert.AreEqual(expectWatered ? 1f : water, other.WaterLevel01);
            Assert.AreEqual(weeds, other.WeedCount, "weeds stay");
            Assert.AreEqual((expectWatered ? 2 : 1) * RewardCalculator.PointsPerWatering, profile.Points);
        }

        [Test]
        public void Can_Spill_SkipsAPlantWhoseCropIsGone()
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, water: 0.30f);
            PlantState orphan = Put(profile, 1, water: 0.10f, cropId: "removed-crop");

            TapResult result = TapWith(profile, 0, AllToolsMax());

            Assert.AreEqual(0b01, result.WateredMask);
            Assert.AreEqual(0.10f, orphan.WaterLevel01);
            Assert.AreEqual(T0, orphan.LastTickUnix);
        }

        /// <summary>TOOLS.md §3.2: plots 1/2/3 at 0.50 / 0.20 / 0.20, can T2 reaches plot 2.</summary>
        [Test]
        public void Can_T2_DriestFirst_TieLowerIndex()
        {
            SaveData profile = EmptyGarden();
            // Planted out of plot order, so list order cannot pass the test by luck.
            Put(profile, 3, water: 0.20f);
            Put(profile, 0, water: 0.30f);
            Put(profile, 2, water: 0.20f);
            Put(profile, 1, water: 0.50f);

            TapResult result = TapWith(profile, 0, Owning(EconomyTable.WateringCanT2));

            Assert.AreEqual(2, result.WateredCount);
            Assert.AreEqual(0b0101, result.WateredMask);
            Assert.AreEqual(1f, At(profile, 2).WaterLevel01);
            Assert.AreEqual(0.50f, At(profile, 1).WaterLevel01);
            Assert.AreEqual(0.20f, At(profile, 3).WaterLevel01);
        }

        public enum TappedPlot { Weedy, Ripe, Empty, Wet, AtTopUpThreshold }

        [TestCase(TappedPlot.Weedy, PlotAction.Weeded)]
        [TestCase(TappedPlot.Ripe, PlotAction.Harvested)]
        [TestCase(TappedPlot.Empty, PlotAction.Planted)]
        [TestCase(TappedPlot.Wet, PlotAction.StillGrowing)]
        [TestCase(TappedPlot.AtTopUpThreshold, PlotAction.StillGrowing)]
        public void Can_DoesNotFire_OnWeededHarvestedPlantedStillGrowing(TappedPlot state, PlotAction expected)
        {
            SaveData profile = EmptyGarden();
            if (state == TappedPlot.Weedy) Put(profile, 0, water: 0.20f, weeds: 1);
            if (state == TappedPlot.Ripe) Put(profile, 0, water: 0.20f, ripe: true);
            if (state == TappedPlot.Wet) Put(profile, 0, water: 0.95f);
            // The best can does not lift the refusal: the threshold governs, not the tier.
            if (state == TappedPlot.AtTopUpThreshold) Put(profile, 0, water: GardenActions.WaterTopUpThreshold);
            Put(profile, 1, water: 0.20f);
            Put(profile, 2, water: 0.20f);
            Put(profile, 3, water: 0.20f);

            TapResult result = TapWith(profile, 0, AllToolsMax());

            Assert.AreEqual(expected, result.Action);
            Assert.AreEqual(0, result.WateredCount);
            Assert.AreEqual(0, result.WateredMask);
            Assert.AreEqual(0, profile.Stats.Watered);
            for (int plot = 1; plot < 4; plot++)
            {
                Assert.AreEqual(0.20f, At(profile, plot).WaterLevel01, $"plot {plot} untouched");
            }
        }

        // ---- Glove -----------------------------------------------------

        /// <summary>TOOLS.md §3.3. The plot is bone dry, so a glove that watered would show.</summary>
        [TestCase(1, 1, 0)]
        [TestCase(2, 2, 0)]
        [TestCase(3, 2, 1)]
        [TestCase(5, 2, 3)]
        public void Glove_T2_PullsMinOf2AndCount(int weedsBefore, int expectPulled, int expectLeft)
        {
            SaveData profile = EmptyGarden();
            PlantState plant = Put(profile, 0, water: 0f, weeds: weedsBefore);
            PlantState neighbour = Put(profile, 1, water: 0f, weeds: 2);

            TapResult result = TapWith(profile, 0, AllToolsMax());

            Assert.AreEqual(PlotAction.Weeded, result.Action);
            Assert.AreEqual(expectPulled, result.WeedsPulled);
            Assert.AreEqual(expectLeft, plant.WeedCount);
            Assert.AreEqual(expectPulled * RewardCalculator.PointsPerWeedRemoved, profile.Points);
            Assert.AreEqual(expectPulled, profile.Stats.Weeded);

            Assert.AreEqual(0f, plant.WaterLevel01, "the glove never waters");
            Assert.AreEqual(0, result.WateredCount);
            Assert.AreEqual(0, profile.Stats.Watered);
            Assert.AreEqual(2, neighbour.WeedCount, "the glove never spills");
        }

        [Test]
        public void Glove_CappedPatch_ClearsInFiveTapsAtT1_ThreeAtT2()
        {
            Assert.AreEqual(new[] { 1, 1, 1, 1, 1 }, PullsToClear(NoTools()));
            Assert.AreEqual(new[] { 2, 2, 1 }, PullsToClear(Owning(EconomyTable.GloveT2)));

            int[] PullsToClear(OwnedTools owned)
            {
                SaveData profile = EmptyGarden();
                PlantState plant = Put(profile, 0, water: 1f, weeds: 5);
                var pulls = new List<int>();
                while (plant.WeedCount > 0) pulls.Add(TapWith(profile, 0, owned).WeedsPulled);
                return pulls.ToArray();
            }
        }

        // ---- Basket ----------------------------------------------------

        /// <summary>
        /// TOOLS.md §2.4: the bonus uses the basket tier at the moment of sale,
        /// so a crop harvested before the basket was bought still earns it, and
        /// the harvest itself paid nothing extra.
        /// </summary>
        [TestCase(EconomyTable.Okra, 20)]
        [TestCase(EconomyTable.Tomato, 25)]
        [TestCase(EconomyTable.Eggplant, 35)]
        [TestCase(EconomyTable.Pechay, 1)]
        public void Basket_T2_LongCropsPlus5_PechayZero_AtSaleTime(string cropId, int expectCoins)
        {
            SaveData profile = EmptyGarden();
            var catalogue = new DictionaryPlantCatalogue(Crop(cropId));
            var inventory = new Inventory();
            OwnedTools owned = NoTools();
            IShopCatalogue shop = EconomyTable.Catalogue();

            Put(profile, 0, water: 1f, ripe: true, cropId: cropId);
            TapResult harvest = GardenService.TapWithTools(profile, 0, catalogue, cropId, T0, inventory, owned);
            Assert.AreEqual(PlotAction.Harvested, harvest.Action);
            Assert.AreEqual(0, profile.Coins, "the harvest tap pays no coins");
            Assert.AreEqual(RewardCalculator.PointsPerHarvest, profile.Points, "and no bonus points");

            profile.Coins = EconomyTable.BasketT2Price;
            Assert.AreEqual(BuyOutcome.Bought, Shop.Buy(profile, owned, shop, EconomyTable.BasketT2));
            Assert.AreEqual(2, ToolTable.TierOf(owned, ToolId.Basket));

            SellResult sale = Shop.Sell(profile, inventory, owned, shop, cropId);

            Assert.AreEqual(SellOutcome.Sold, sale.Outcome);
            Assert.AreEqual(expectCoins, sale.CoinsPaid);
            Assert.AreEqual(expectCoins, profile.Coins);
            Assert.AreEqual(RewardCalculator.PointsPerHarvest, profile.Points, "the basket pays coins only");
        }

        // ---- ToolTable -------------------------------------------------

        [Test]
        public void ToolTable_ClampsCorruptTiers()
        {
            foreach (ToolId id in new[] { ToolId.Can, ToolId.Glove, ToolId.Basket })
            {
                Assert.AreEqual(1, ToolTable.Clamp(id, 0), $"{id} tier 0");
                Assert.AreEqual(1, ToolTable.Clamp(id, -7), $"{id} tier -7");
                Assert.AreEqual(ToolTable.MaxTier(id), ToolTable.Clamp(id, 9), $"{id} tier 9");
                Assert.AreEqual(2, ToolTable.Clamp(id, 2), $"{id} tier 2 is valid");
            }

            Assert.AreEqual(3, ToolTable.MaxTier(ToolId.Can));
            Assert.AreEqual(2, ToolTable.MaxTier(ToolId.Glove));
            Assert.AreEqual(2, ToolTable.MaxTier(ToolId.Basket));

            // TOOLS.md §1, the designed values, and what a corrupt tier reads.
            Assert.AreEqual(1, ToolTable.CanPlotsPerWaterTap(1));
            Assert.AreEqual(2, ToolTable.CanPlotsPerWaterTap(2));
            Assert.AreEqual(ToolTable.AllPlots, ToolTable.CanPlotsPerWaterTap(3));
            Assert.AreEqual(1, ToolTable.CanPlotsPerWaterTap(0));
            Assert.AreEqual(ToolTable.AllPlots, ToolTable.CanPlotsPerWaterTap(9));
            Assert.AreEqual(1, ToolTable.GloveWeedsPerPull(1));
            Assert.AreEqual(2, ToolTable.GloveWeedsPerPull(2));
            Assert.AreEqual(2, ToolTable.GloveWeedsPerPull(9));
        }

        [Test]
        public void ToolTable_TierOf_ReadsShopPurchases()
        {
            Assert.AreEqual(1, ToolTable.TierOf(null, ToolId.Can), "nothing bought");
            Assert.AreEqual(1, ToolTable.TierOf(NoTools(), ToolId.Glove));
            Assert.AreEqual(2, ToolTable.TierOf(Owning(EconomyTable.WateringCanT2), ToolId.Can));
            Assert.AreEqual(3, ToolTable.TierOf(Owning(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3), ToolId.Can));
            Assert.AreEqual(3, ToolTable.TierOf(Owning(EconomyTable.WateringCanT3), ToolId.Can), "T3 implies T2");
            Assert.AreEqual(2, ToolTable.TierOf(Owning(EconomyTable.GloveT2), ToolId.Glove));
            Assert.AreEqual(2, ToolTable.TierOf(Owning(EconomyTable.BasketT2), ToolId.Basket));
            Assert.AreEqual(1, ToolTable.TierOf(Owning(EconomyTable.BasketT2), ToolId.Can), "one tool never raises another");
        }

        // ---- Tier 1 is today's game ------------------------------------

        /// <summary>
        /// Every shipped caller uses Tap, which is TapWithTools with nothing
        /// bought. Beyond GardenServiceTests passing unchanged, a tier-1 water
        /// tap must not so much as advance another plot's clock.
        /// </summary>
        [Test]
        public void Tap_LegacySignature_UnchangedAtT1()
        {
            SaveData legacy = Garden();
            SaveData noneOwned = Garden();
            SaveData nullOwned = Garden();

            var taps = new[] { (0, T0 + 10), (1, T0 + 20), (2, T0 + 30), (3, T0 + 40), (2, T0 + 50), (4, T0 + 60), (1, T0 + 5_000) };
            foreach ((int plot, long time) in taps)
            {
                PlotAction expected = GardenService.Tap(legacy, plot, Catalogue, CropId, time);
                Assert.AreEqual(expected, TapWith(noneOwned, plot, NoTools(), time).Action, $"plot {plot} at {time}");
                Assert.AreEqual(expected, TapWith(nullOwned, plot, null, time).Action, $"plot {plot} at {time}");
            }

            foreach (SaveData other in new[] { noneOwned, nullOwned })
            {
                Assert.AreEqual(legacy.Points, other.Points);
                Assert.AreEqual(legacy.Coins, other.Coins);
                Assert.AreEqual(legacy.Stats.Watered, other.Stats.Watered);
                Assert.AreEqual(legacy.Stats.Weeded, other.Stats.Weeded);
                Assert.AreEqual(legacy.Stats.Planted, other.Stats.Planted);
                Assert.AreEqual(legacy.Stats.Harvested, other.Stats.Harvested);
                Assert.AreEqual(legacy.Plants.Count, other.Plants.Count);
                for (int plot = 0; plot < 5; plot++)
                {
                    if (At(legacy, plot) == null) Assert.IsNull(At(other, plot));
                    else AssertSamePlant(At(legacy, plot), At(other, plot), $"plot {plot}");
                }
            }

            // A tier-1 water tap waters one plot and leaves every other plant exactly as it was.
            SaveData garden = EmptyGarden();
            Put(garden, 0, water: 0.30f);
            PlantState dryNeighbour = Put(garden, 1, water: 0.20f);
            TapResult water = TapWith(garden, 0, NoTools(), T0 + 100);
            Assert.AreEqual(1, water.WateredCount);
            Assert.AreEqual(0b01, water.WateredMask);
            Assert.AreEqual(0.20f, dryNeighbour.WaterLevel01);
            Assert.AreEqual(T0, dryNeighbour.LastTickUnix, "the neighbour was not even advanced");

            // A tier-1 weed tap pulls exactly one.
            SaveData weedy = EmptyGarden();
            Put(weedy, 0, water: 1f, weeds: 3);
            Assert.AreEqual(1, TapWith(weedy, 0, NoTools()).WeedsPulled);
            Assert.AreEqual(2, At(weedy, 0).WeedCount);

            SaveData Garden()
            {
                SaveData profile = EmptyGarden();
                Put(profile, 0, water: 0.30f);
                Put(profile, 1, water: 0.20f);
                Put(profile, 2, water: 0.10f, weeds: 3);
                Put(profile, 3, water: 0.40f, ripe: true);
                return profile;
            }
        }
    }
}
