using System;
using System.Collections.Generic;
using System.Reflection;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Where XP is paid, and where level is never read. docs/LEVELS.md §1,
    /// §4.3 and §7.2-§7.4 (6ff6560); the test names are §7.4's.
    ///
    /// XP lives in a PlayerXp passed to GardenService, the way OwnedTools and
    /// Inventory are, because SaveData.Xp is LGH-8's v4 schema bump.
    /// </summary>
    public class XpGrantTests
    {
        private const long T0 = 1_700_000_000L;

        private static readonly string[] FourCrops =
            { EconomyTable.Pechay, EconomyTable.Okra, EconomyTable.Tomato, EconomyTable.Eggplant };

        /// <summary>Slow enough never to ripen by accident, so a tap's own Advance at T0 is a no-op.</summary>
        private static PlantDefinition SlowCrop(string id) => new PlantDefinition
        {
            Id = id,
            StageDurationsSeconds = new[] { 36_000, 36_000, 36_000 },
            WaterDecayPerSecond = 1f / 7200f,
            WeedSpawnIntervalSeconds = 1800,
            MaxWeedsBeforeStall = 3
        };

        /// <summary>Ripens in 300 effective seconds, dries and weeds within minutes.</summary>
        private static PlantDefinition FastCrop(string id) => new PlantDefinition
        {
            Id = id,
            StageDurationsSeconds = new[] { 100, 100, 100 },
            WaterDecayPerSecond = 1f / 1000f,
            WeedSpawnIntervalSeconds = 120,
            MaxWeedsBeforeStall = 3
        };

        private static IPlantCatalogue Catalogue(Func<string, PlantDefinition> crop, params string[] extraIds)
        {
            var definitions = new List<PlantDefinition>();
            foreach (string id in FourCrops) definitions.Add(crop(id));
            foreach (string id in extraIds) definitions.Add(crop(id));
            return new DictionaryPlantCatalogue(definitions.ToArray());
        }

        private static readonly IPlantCatalogue Slow = Catalogue(SlowCrop, "mystery");

        private static OwnedTools Owning(params string[] ids)
        {
            var owned = new OwnedTools();
            owned.ItemIds.AddRange(ids);
            return owned;
        }

        private static OwnedTools CanT3AndGloveT2() =>
            Owning(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3, EconomyTable.GloveT2);

        private static SaveData EmptyGarden() => SaveData.NewProfile("Tester", T0);

        private static PlantState Put(SaveData profile, int plot, string cropId, float water = 1f,
            int weeds = 0, bool ripe = false)
        {
            var plant = new PlantState
            {
                PlotIndex = plot,
                DefinitionId = cropId,
                StageIndex = ripe ? 3 : 1,
                WaterLevel01 = water,
                WeedCount = weeds,
                LastTickUnix = T0,
                IsHarvestable = ripe
            };
            profile.Plants.Add(plant);
            return plant;
        }

        private static TapResult TapAt(SaveData profile, int plot, PlayerXp xp, OwnedTools owned = null,
            IPlantCatalogue catalogue = null, string seedId = EconomyTable.Pechay, long now = T0,
            Inventory basket = null) =>
            GardenService.TapWithTools(profile, plot, catalogue ?? Slow, seedId, now, basket, owned, xp);

        // ---- The named no-gating test ---------------------------------

        private static readonly int[] XpProbes = { 0, 3, 1200, XpTable.XpCap };

        /// <summary>
        /// Issue #7's no-gating criterion, by name. At every XP, including the
        /// cap: every crop plants in every plot, every empty plot offers
        /// planting, and a whole plant-water-weed-grow-harvest session plays
        /// out identically. A non-null ledger is passed at every probe so a
        /// gate that read level would have a level to read.
        /// </summary>
        [Test]
        public void Levels_NeverGateCropsOrPlots()
        {
            IPlantCatalogue catalogue = Catalogue(FastCrop);

            foreach (int startXp in XpProbes)
            {
                string at = $"at XP {startXp} (Level {LevelCurve.LevelFor(startXp)})";

                foreach (string crop in FourCrops)
                {
                    Assert.IsNotNull(catalogue.Get(crop), $"{crop} missing from the listing {at}");

                    for (int plot = 0; plot < 4; plot++)
                    {
                        SaveData profile = EmptyGarden();
                        var xp = new PlayerXp { Xp = startXp };

                        Assert.AreEqual(PlotAction.Planted, GardenService.NextAction(profile, plot, catalogue),
                            $"empty plot {plot} must offer planting {at}");
                        Assert.AreEqual(PlotAction.Planted,
                            TapAt(profile, plot, xp, null, catalogue, crop).Action, $"{crop} in plot {plot} {at}");
                        Assert.AreEqual(crop, GardenService.PlantAt(profile, plot).DefinitionId, $"{crop} in plot {plot} {at}");
                    }
                }
            }

            SaveData baseline = PlayScriptedSession(catalogue, new PlayerXp { Xp = 0 });
            Assert.Greater(baseline.Stats.Harvested, 4, "precondition: the session harvests every plot at least once");
            Assert.Greater(baseline.Stats.Watered, 0, "precondition: the session waters");
            Assert.Greater(baseline.Stats.Weeded, 0, "precondition: the session weeds");

            foreach (int startXp in XpProbes)
            {
                SaveData played = PlayScriptedSession(catalogue, new PlayerXp { Xp = startXp });
                string at = $"at XP {startXp}";

                Assert.AreEqual(baseline.Points, played.Points, "Points " + at);
                Assert.AreEqual(baseline.Coins, played.Coins, "Coins " + at);
                Assert.AreEqual(baseline.Stats.Planted, played.Stats.Planted, "Planted " + at);
                Assert.AreEqual(baseline.Stats.Watered, played.Stats.Watered, "Watered " + at);
                Assert.AreEqual(baseline.Stats.Weeded, played.Stats.Weeded, "Weeded " + at);
                Assert.AreEqual(baseline.Stats.Harvested, played.Stats.Harvested, "Harvested " + at);
                CollectionAssert.AreEqual(baseline.Stats.HarvestedCropIds, played.Stats.HarvestedCropIds, "HarvestedCropIds " + at);

                Assert.AreEqual(baseline.Plants.Count, played.Plants.Count, "plant count " + at);
                for (int i = 0; i < baseline.Plants.Count; i++)
                {
                    PlantState expected = baseline.Plants[i];
                    PlantState actual = played.Plants[i];
                    string because = $"plant {i} {at}";
                    Assert.AreEqual(expected.PlotIndex, actual.PlotIndex, because + ": PlotIndex");
                    Assert.AreEqual(expected.DefinitionId, actual.DefinitionId, because + ": DefinitionId");
                    Assert.AreEqual(expected.StageIndex, actual.StageIndex, because + ": StageIndex");
                    Assert.AreEqual(expected.SecondsIntoStage, actual.SecondsIntoStage, because + ": SecondsIntoStage");
                    Assert.AreEqual(expected.WaterLevel01, actual.WaterLevel01, because + ": WaterLevel01");
                    Assert.AreEqual(expected.WeedCount, actual.WeedCount, because + ": WeedCount");
                    Assert.AreEqual(expected.SecondsTowardNextWeed, actual.SecondsTowardNextWeed, because + ": SecondsTowardNextWeed");
                    Assert.AreEqual(expected.LastTickUnix, actual.LastTickUnix, because + ": LastTickUnix");
                    Assert.AreEqual(expected.IsHarvestable, actual.IsHarvestable, because + ": IsHarvestable");
                }
            }
        }

        /// <summary>
        /// Plant a different crop in each plot, then visit every 50 s for 40
        /// minutes and tap each plot until it has nothing to do, replanting the
        /// same crop after a harvest.
        /// </summary>
        private static SaveData PlayScriptedSession(IPlantCatalogue catalogue, PlayerXp xp)
        {
            SaveData profile = EmptyGarden();
            OwnedTools owned = Owning(EconomyTable.GloveT2);

            for (long now = T0; now <= T0 + 2400; now += 50)
            {
                for (int plot = 0; plot < 4; plot++)
                {
                    for (int tap = 0; tap < 4; tap++)
                    {
                        PlotAction done = TapAt(profile, plot, xp, owned, catalogue, FourCrops[plot], now).Action;
                        if (done == PlotAction.StillGrowing || done == PlotAction.Planted) break;
                    }
                }
            }
            return profile;
        }

        // ---- No gating anywhere else ----------------------------------

        [Test]
        public void Levels_NeverGateShop()
        {
            foreach (ShopItem item in EconomyTable.ShopItems())
            {
                BuyOutcome? first = null;
                foreach (int xp in new[] { 0, 1200 })
                {
                    SaveData profile = EmptyGarden();
                    profile.Coins = item.PriceCoins;
                    OwnedTools owned = string.IsNullOrEmpty(item.RequiresId) ? new OwnedTools() : Owning(item.RequiresId);
                    var ledger = new PlayerXp { Xp = xp };

                    BuyOutcome outcome = Shop.Buy(profile, owned, EconomyTable.Catalogue(), item.Id);

                    Assert.AreEqual(BuyOutcome.Bought, outcome, $"{item.Id} at XP {xp}");
                    Assert.AreEqual(0, profile.Coins, $"{item.Id} at XP {xp}");
                    Assert.AreEqual(xp, ledger.Xp, "buying pays no XP");
                    if (first == null) first = outcome;
                    Assert.AreEqual(first, outcome, $"{item.Id} at XP {xp}");
                }
            }

            foreach (MemberInfo member in typeof(ShopItem).GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
            {
                AssertNotAboutLevels(member.Name, "ShopItem." + member.Name);
            }
            AssertNoLevelParameters(typeof(Shop));
            AssertNoLevelParameters(typeof(Wallet));
        }

        /// <summary>§4.3's v1 column: every tier is buyable from a fresh profile, coins permitting.</summary>
        [TestCase(EconomyTable.GloveT2, EconomyTable.GloveT2Price, "")]
        [TestCase(EconomyTable.WateringCanT2, EconomyTable.WateringCanT2Price, "")]
        [TestCase(EconomyTable.BasketT2, EconomyTable.BasketT2Price, "")]
        [TestCase(EconomyTable.WateringCanT3, EconomyTable.WateringCanT3Price, EconomyTable.WateringCanT2)]
        public void LevelShop_UnlockLevelIsOneForEveryTier(string itemId, int price, string alreadyOwned)
        {
            var xp = new PlayerXp { Xp = 0 };
            Assert.AreEqual(1, LevelCurve.LevelFor(xp.Xp), "precondition: Level 1");

            SaveData profile = EmptyGarden();
            profile.Coins = price;
            OwnedTools owned = alreadyOwned == "" ? new OwnedTools() : Owning(alreadyOwned);

            Assert.AreEqual(BuyOutcome.Bought, Shop.Buy(profile, owned, EconomyTable.Catalogue(), itemId));
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void Levels_NeverChangeGrowth()
        {
            foreach (FieldInfo field in typeof(PlantDefinition).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
            {
                AssertNotAboutLevels(field.Name, "PlantDefinition." + field.Name);
                AssertNotAboutLevels(field.FieldType.Name, "PlantDefinition." + field.Name + " type");
            }
            AssertNoLevelParameters(typeof(GrowthSimulator));
            AssertNoLevelParameters(typeof(GardenActions));
            AssertNoLevelParameters(typeof(IPlantCatalogue));
        }

        private static void AssertNoLevelParameters(Type type)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (MethodInfo method in type.GetMethods(all))
            {
                foreach (ParameterInfo parameter in method.GetParameters())
                {
                    string where = $"{type.Name}.{method.Name}({parameter.Name})";
                    AssertNotAboutLevels(parameter.Name, where);
                    AssertNotAboutLevels(parameter.ParameterType.Name, where + " type");
                }
            }
        }

        private static void AssertNotAboutLevels(string name, string where)
        {
            // PascalCase "Xp"/"Level" anywhere, or camelCase at the start, so
            // "expected" or "elapsed" cannot trip it.
            bool aboutLevels = name.IndexOf("Xp", StringComparison.Ordinal) >= 0
                               || name.IndexOf("Level", StringComparison.Ordinal) >= 0
                               || name.StartsWith("xp", StringComparison.Ordinal)
                               || name.StartsWith("level", StringComparison.Ordinal);
            Assert.IsFalse(aboutLevels, where + " mentions XP or level; levels must never reach this rule");
        }

        // ---- What pays, and how much ----------------------------------

        [Test]
        public void Harvest_AddsCropXp_UnknownCropZero()
        {
            foreach (string crop in FourCrops)
            {
                SaveData profile = EmptyGarden();
                Put(profile, 0, crop, ripe: true);
                var xp = new PlayerXp();

                Assert.AreEqual(PlotAction.Harvested, TapAt(profile, 0, xp).Action);
                Assert.AreEqual(XpTable.HarvestXp(crop), xp.Xp, crop);
            }

            SaveData mystery = EmptyGarden();
            Put(mystery, 0, "mystery", ripe: true);
            var mysteryXp = new PlayerXp();
            Assert.AreEqual(PlotAction.Harvested, TapAt(mystery, 0, mysteryXp).Action, "precondition: the harvest happened");
            Assert.AreEqual(0, mysteryXp.Xp, "a crop the XP table does not know pays 0");

            SaveData removed = EmptyGarden();
            Put(removed, 0, "removed-from-catalogue", ripe: true);
            var removedXp = new PlayerXp();
            TapAt(removed, 0, removedXp);
            Assert.AreEqual(0, removedXp.Xp, "a crop removed from the catalogue pays 0");
        }

        [Test]
        public void Harvest_IntoBasket_PaysTheSameXp()
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, EconomyTable.Tomato, ripe: true);
            var xp = new PlayerXp();

            Assert.AreEqual(PlotAction.Harvested, TapAt(profile, 0, xp, basket: new Inventory()).Action);
            Assert.AreEqual(40, xp.Xp);
        }

        [Test]
        public void Planting_PaysZero()
        {
            foreach (string crop in FourCrops)
            {
                var xp = new PlayerXp();
                Assert.AreEqual(PlotAction.Planted, TapAt(EmptyGarden(), 0, xp, seedId: crop).Action);
                Assert.AreEqual(0, xp.Xp, crop);
            }
        }

        [Test]
        public void Water_LongCropTwo_PechayZero_PerPlantWithCanT3()
        {
            // Tapped on a long crop, and tapped on the pechay: the watered
            // plants' crops pay, never the tapped one's.
            foreach (int tappedPlot in new[] { 0, 3 })
            {
                SaveData profile = EmptyGarden();
                Put(profile, 0, EconomyTable.Okra, 0.5f);
                Put(profile, 1, EconomyTable.Tomato, 0.5f);
                Put(profile, 2, EconomyTable.Eggplant, 0.5f);
                Put(profile, 3, EconomyTable.Pechay, 0.5f);
                var xp = new PlayerXp();

                TapResult result = TapAt(profile, tappedPlot, xp, Owning(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3));

                Assert.AreEqual(4, result.WateredCount, "precondition: the can reached every plot");
                Assert.AreEqual(6, xp.Xp, $"2 + 2 + 2 + 0, tapped plot {tappedPlot}");
            }

            SaveData pechayOnly = EmptyGarden();
            Put(pechayOnly, 0, EconomyTable.Pechay, 0.5f);
            var pechayXp = new PlayerXp();
            Assert.AreEqual(PlotAction.Watered, TapAt(pechayOnly, 0, pechayXp).Action);
            Assert.AreEqual(0, pechayXp.Xp, "X7: pechay water pays 0");
        }

        [Test]
        public void Weed_GloveT2_PaysPerWeed()
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, EconomyTable.Tomato, weeds: 2);
            var xp = new PlayerXp();

            Assert.AreEqual(2, TapAt(profile, 0, xp, Owning(EconomyTable.GloveT2)).WeedsPulled);
            Assert.AreEqual(4, xp.Xp);

            SaveData pechay = EmptyGarden();
            Put(pechay, 0, EconomyTable.Pechay, weeds: 2);
            var pechayXp = new PlayerXp();
            Assert.AreEqual(2, TapAt(pechay, 0, pechayXp, Owning(EconomyTable.GloveT2)).WeedsPulled);
            Assert.AreEqual(0, pechayXp.Xp, "X7: pechay weeds pay 0");
        }

        [TestCase(0)]
        [TestCase(5)]
        [TestCase(8)]
        public void Quiz_FirstCompletionPays20_AnyScore_RepeatPaysZero(int correct)
        {
            SaveData profile = EmptyGarden();
            var xp = new PlayerXp();

            Reward first = GardenService.CompleteQuiz(profile, "quiz-a", correct, 8, T0, xp);
            Assert.AreEqual(20, xp.Xp, "first completion, any score");
            Assert.AreEqual(RewardCalculator.ForQuiz(correct, 8).Points, first.Points, "D19: quiz points unchanged");
            Assert.AreEqual(RewardCalculator.ForQuiz(correct, 8).Coins, first.Coins, "D19: quiz coins unchanged");

            GardenService.CompleteQuiz(profile, "quiz-a", 8, 8, T0 + 60, xp);
            Assert.AreEqual(20, xp.Xp, "a repeat pays 0, even a perfect one");

            GardenService.CompleteQuiz(profile, "quiz-empty", 0, 0, T0 + 120, xp);
            Assert.AreEqual(20, xp.Xp, "a quiz with no questions pays 0");
        }

        [Test]
        public void NullLedger_RecordsNothing_AndChangesNothingElse()
        {
            SaveData withLedger = EmptyGarden();
            SaveData without = EmptyGarden();
            Put(withLedger, 0, EconomyTable.Eggplant, ripe: true);
            Put(without, 0, EconomyTable.Eggplant, ripe: true);

            TapAt(withLedger, 0, new PlayerXp());
            Assert.AreEqual(PlotAction.Harvested, GardenService.Tap(without, 0, Slow, EconomyTable.Pechay, T0));

            Assert.AreEqual(withLedger.Points, without.Points);
            Assert.AreEqual(withLedger.Coins, without.Coins);
            Assert.AreEqual(withLedger.Stats.Harvested, without.Stats.Harvested);
        }

        // ---- Invariants -----------------------------------------------

        [Test]
        public void Xp_NeverDecreases_AcrossBuySellAndTaps()
        {
            SaveData profile = EmptyGarden();
            profile.Coins = 500;
            var owned = new OwnedTools();
            var basket = new Inventory();
            var xp = new PlayerXp { Xp = 50 };
            int before = xp.Xp;

            void Check(string step)
            {
                Assert.GreaterOrEqual(xp.Xp, before, step);
                before = xp.Xp;
            }

            TapAt(profile, 0, xp, owned, seedId: EconomyTable.Okra); Check("plant");
            GardenService.PlantAt(profile, 0).WaterLevel01 = 0.5f;
            TapAt(profile, 0, xp, owned); Check("water");
            GardenService.PlantAt(profile, 0).WeedCount = 2;
            TapAt(profile, 0, xp, owned); Check("weed");
            Shop.Buy(profile, owned, EconomyTable.Catalogue(), EconomyTable.GloveT2); Check("buy");
            Shop.Buy(profile, owned, EconomyTable.Catalogue(), EconomyTable.WateringCanT3); Check("refused buy");
            GardenService.PlantAt(profile, 0).StageIndex = 3;
            GardenService.PlantAt(profile, 0).IsHarvestable = true;
            TapAt(profile, 0, xp, owned, basket: basket); Check("harvest into basket");
            Shop.Sell(profile, basket, owned, EconomyTable.Catalogue(), EconomyTable.Okra); Check("sell");
            Shop.Sell(profile, basket, owned, EconomyTable.Catalogue(), EconomyTable.Okra); Check("refused sell");
            Wallet.TrySpend(profile, 100); Check("spend");
            GardenService.CompleteQuiz(profile, "quiz-a", 3, 8, T0, xp); Check("quiz");
            GardenService.CompleteQuiz(profile, "quiz-a", 3, 8, T0, xp); Check("quiz repeat");
            TapAt(profile, 1, xp, owned, seedId: "unknown-seed"); Check("unknown seed");
            TapAt(profile, 0, xp, owned, now: T0 - 86_400); Check("clock jumped backwards");

            Assert.AreEqual(50 + 2 + 2 + 30 + 20, xp.Xp, "water, weed, okra harvest, first quiz");
        }

        [Test]
        public void Xp_ClampsAtCap()
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, EconomyTable.Eggplant, ripe: true);
            var xp = new PlayerXp { Xp = 999_990 };

            TapAt(profile, 0, xp);
            Assert.AreEqual(999_999, xp.Xp);

            GardenService.CompleteQuiz(profile, "quiz-a", 8, 8, T0, xp);
            Assert.AreEqual(999_999, xp.Xp, "nothing passes the cap");
        }

        /// <summary>
        /// §1.4's inequality after a mixed session with every tool that reaches
        /// more than one plant or weed, and §1.1's exact sum.
        /// </summary>
        [Test]
        public void Xp_BoundedByCounters()
        {
            SaveData profile = EmptyGarden();
            OwnedTools tools = CanT3AndGloveT2();
            var xp = new PlayerXp();
            int expected = 0;

            Put(profile, 0, EconomyTable.Okra, 0.5f);
            Put(profile, 1, EconomyTable.Tomato, 0.5f, weeds: 3);
            Put(profile, 2, EconomyTable.Eggplant, 0.5f);
            Put(profile, 3, EconomyTable.Pechay, 0.5f, weeds: 2);

            // Can T3 on the okra: the weedy tomato and pechay are watered too.
            Assert.AreEqual(4, TapAt(profile, 0, xp, tools).WateredCount);
            expected += 2 + 2 + 2 + 0;

            // Glove T2 on the tomato: 2 weeds, then 1.
            Assert.AreEqual(2, TapAt(profile, 1, xp, tools).WeedsPulled);
            Assert.AreEqual(1, TapAt(profile, 1, xp, tools).WeedsPulled);
            expected += 2 * 2 + 1 * 2;

            // Glove T2 on the pechay: 2 weeds, 0 XP.
            Assert.AreEqual(2, TapAt(profile, 3, xp, tools).WeedsPulled);

            // Every crop ripens and is picked, one into the basket.
            foreach (PlantState plant in profile.Plants)
            {
                plant.StageIndex = 3;
                plant.IsHarvestable = true;
            }
            Assert.AreEqual(PlotAction.Harvested, TapAt(profile, 0, xp, tools).Action);
            Assert.AreEqual(PlotAction.Harvested, TapAt(profile, 1, xp, tools, basket: new Inventory()).Action);
            Assert.AreEqual(PlotAction.Harvested, TapAt(profile, 2, xp, tools).Action);
            Assert.AreEqual(PlotAction.Harvested, TapAt(profile, 3, xp, tools).Action);
            expected += 30 + 40 + 60 + 1;

            // Replant two plots.
            Assert.AreEqual(PlotAction.Planted, TapAt(profile, 0, xp, tools, seedId: EconomyTable.Eggplant).Action);
            Assert.AreEqual(PlotAction.Planted, TapAt(profile, 3, xp, tools, seedId: EconomyTable.Pechay).Action);

            // Two quizzes and one repeat.
            GardenService.CompleteQuiz(profile, "quiz-a", 2, 8, T0, xp);
            GardenService.CompleteQuiz(profile, "quiz-b", 8, 8, T0, xp);
            GardenService.CompleteQuiz(profile, "quiz-a", 8, 8, T0, xp);
            expected += 20 + 20;

            Assert.AreEqual(expected, xp.Xp, "§1.1 sum");

            var distinctQuizzes = new HashSet<string>();
            foreach (QuizRecord record in profile.QuizHistory) distinctQuizzes.Add(record.QuizId);
            PlayerStats stats = profile.Stats;
            int bound = 60 * stats.Harvested + 2 * (stats.Watered + stats.Weeded) + 20 * distinctQuizzes.Count;

            Assert.AreEqual(4, stats.Harvested);
            Assert.AreEqual(4, stats.Watered);
            Assert.AreEqual(5, stats.Weeded);
            Assert.LessOrEqual(xp.Xp, bound, "§1.4: XP is bounded by the counters");
        }

        [Test]
        public void Xp_ToolTiersDoNotChangeXpPerPlant()
        {
            SaveData ThreeThirstyLongCrops()
            {
                SaveData garden = EmptyGarden();
                Put(garden, 0, EconomyTable.Okra, 0.5f);
                Put(garden, 1, EconomyTable.Tomato, 0.5f);
                Put(garden, 2, EconomyTable.Eggplant, 0.5f);
                return garden;
            }

            SaveData oneT3Tap = ThreeThirstyLongCrops();
            var t3Xp = new PlayerXp();
            Assert.AreEqual(3, TapAt(oneT3Tap, 0, t3Xp, Owning(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3)).WateredCount);

            SaveData threeT1Taps = ThreeThirstyLongCrops();
            var t1Xp = new PlayerXp();
            for (int plot = 0; plot < 3; plot++)
            {
                Assert.AreEqual(1, TapAt(threeT1Taps, plot, t1Xp, new OwnedTools()).WateredCount);
            }

            Assert.AreEqual(t1Xp.Xp, t3Xp.Xp);
            Assert.AreEqual(6, t3Xp.Xp);
        }

        [Test]
        public void Xp_ClockAdvanceAloneGrantsNothing()
        {
            SaveData profile = EmptyGarden();
            Put(profile, 0, EconomyTable.Okra);
            Put(profile, 1, EconomyTable.Tomato);
            Put(profile, 2, EconomyTable.Eggplant);
            Put(profile, 3, EconomyTable.Pechay);
            var xp = new PlayerXp { Xp = 42 };

            long later = T0 + 200L * 3600L;
            foreach (PlantState plant in profile.Plants)
            {
                GrowthSimulator.Advance(plant, Slow.Get(plant.DefinitionId), later);
            }
            for (int plot = 0; plot < 4; plot++) GardenService.NextAction(profile, plot, Slow);

            Assert.AreEqual(42, xp.Xp);
        }
    }
}
