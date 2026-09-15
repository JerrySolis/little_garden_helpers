using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// What the child sees for a tap once tools reach further (docs/TOOLS.md §5):
    /// which plots splash, how many weeds rise, and the exact sentence on the
    /// message card - plus the switch-off guarantee that nothing changes.
    /// </summary>
    public class TapFeedbackTests
    {
        private const long T0 = 1_700_000_000L;
        private const string CropId = "feedback-crop";
        private const int PlotCount = 4;

        private static readonly IPlantCatalogue Catalogue = new DictionaryPlantCatalogue(new PlantDefinition
        {
            Id = CropId,
            StageDurationsSeconds = new[] { 36_000, 36_000, 36_000 },
            WaterDecayPerSecond = 1f / 7200f,
            WeedSpawnIntervalSeconds = 1800,
            MaxWeedsBeforeStall = 3
        });

        private static SaveData Garden(params string[] ownedTools)
        {
            SaveData profile = SaveData.NewProfile("Tester", T0);
            profile.OwnedTools.ItemIds.AddRange(ownedTools);
            return profile;
        }

        private static void Put(SaveData profile, int plot, float water, int weeds = 0, bool ripe = false) =>
            profile.Plants.Add(new PlantState
            {
                PlotIndex = plot,
                DefinitionId = CropId,
                StageIndex = ripe ? 3 : 1,
                WaterLevel01 = water,
                WeedCount = weeds,
                LastTickUnix = T0,
                IsHarvestable = ripe
            });

        private static TapResult Tap(SaveData profile, int plot, bool economyEnabled = true) =>
            GardenService.TapDetailed(profile, plot, Catalogue, CropId, T0, economyEnabled);

        private static int CountSplashes(TapResult result)
        {
            int splashes = 0;
            for (int i = 0; i < PlotCount; i++) if (TapFeedback.Splashes(result, i)) splashes++;
            return splashes;
        }

        // ---- Message card -------------------------------------------------

        [TestCase(PlotAction.Watered, 1, 0, "Nice watering!")]
        [TestCase(PlotAction.Watered, 2, 0, "You watered 2 plants!")]
        [TestCase(PlotAction.Watered, 3, 0, "You watered 3 plants!")]
        [TestCase(PlotAction.Watered, 4, 0, "You watered 4 plants!")]
        [TestCase(PlotAction.Weeded, 0, 1, "Weed pulled!")]
        [TestCase(PlotAction.Weeded, 0, 2, "2 weeds pulled!")]
        [TestCase(PlotAction.Planted, 0, 0, "You planted a seed!")]
        [TestCase(PlotAction.Harvested, 0, 0, "Harvested! Well done!")]
        [TestCase(PlotAction.StillGrowing, 0, 0, "It is still growing. Come back soon!")]
        public void Message_IsTheExactSentence(PlotAction action, int watered, int weeds, string expected)
        {
            var result = new TapResult { Action = action, WateredCount = watered, WeedsPulled = weeds };

            Assert.AreEqual(expected, TapFeedback.Message(result));
        }

        [Test]
        public void Message_EveryTapSentence_FitsTheCard()
        {
            string[] all =
            {
                TapFeedback.Planted, TapFeedback.WateredOne, TapFeedback.WateredTwo, TapFeedback.WateredThree,
                TapFeedback.WateredFour, TapFeedback.WeededOne, TapFeedback.WeededTwo, TapFeedback.Harvested
            };

            // TOOLS.md §5: TMP 40 on the message card fits 36 characters.
            foreach (string line in all) Assert.LessOrEqual(line.Length, 36, line);
        }

        // ---- Which plots splash ------------------------------------------

        [Test]
        public void CanT2_SplashesAndPopsTheTwoWateredPlots_NotTheOthers()
        {
            SaveData profile = Garden(EconomyTable.WateringCanT2);
            Put(profile, 0, water: 0.50f);
            Put(profile, 1, water: 0.95f);
            Put(profile, 2, water: 0.20f);
            Put(profile, 3, water: 0.40f);

            TapResult result = Tap(profile, 0);

            Assert.AreEqual(2, CountSplashes(result));
            Assert.IsTrue(TapFeedback.Splashes(result, 0), "the tapped plot");
            Assert.IsTrue(TapFeedback.Splashes(result, 2), "the driest other plot");
            for (int i = 0; i < PlotCount; i++)
            {
                Assert.AreEqual(TapFeedback.Splashes(result, i), TapFeedback.Pops(result, 0, i), $"plot {i}");
            }
            Assert.AreEqual("You watered 2 plants!", TapFeedback.Message(result));
        }

        [Test]
        public void CanT3_FourThirsty_SplashesAllFour()
        {
            SaveData profile = Garden(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3);
            for (int i = 0; i < PlotCount; i++) Put(profile, i, water: 0.10f * (i + 1));

            TapResult result = Tap(profile, 3);

            Assert.AreEqual(4, CountSplashes(result));
            Assert.AreEqual("You watered 4 plants!", TapFeedback.Message(result));
        }

        [Test]
        public void CanT3_StalledPlot_IsSplashedAndStaysStalled()
        {
            SaveData profile = Garden(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3);
            Put(profile, 0, water: 0.30f);
            Put(profile, 1, water: 0.10f, weeds: 3);

            TapResult result = Tap(profile, 0);

            Assert.IsTrue(TapFeedback.Splashes(result, 1), "watered, so it splashes");
            Assert.AreEqual(3, GardenService.PlantAt(profile, 1).WeedCount, "weeds untouched");
        }

        [Test]
        public void PlantedAndHarvested_PopOnlyTheTappedPlot_AndSplashNothing()
        {
            SaveData profile = Garden(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3);
            Put(profile, 1, water: 0.10f);
            Put(profile, 2, water: 0.10f, ripe: true);

            TapResult planted = Tap(profile, 0);
            TapResult harvested = Tap(profile, 2);

            foreach (TapResult result in new[] { planted, harvested })
            {
                Assert.AreEqual(0, CountSplashes(result), result.Action.ToString());
            }
            for (int i = 0; i < PlotCount; i++)
            {
                Assert.AreEqual(i == 0, TapFeedback.Pops(planted, 0, i), $"planted, plot {i}");
                Assert.AreEqual(i == 2, TapFeedback.Pops(harvested, 2, i), $"harvested, plot {i}");
            }
        }

        [Test]
        public void StillGrowing_ShowsNothing()
        {
            SaveData profile = Garden(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3);
            Put(profile, 0, water: 1f);
            Put(profile, 1, water: 0.10f);

            TapResult result = Tap(profile, 0);

            Assert.AreEqual(PlotAction.StillGrowing, result.Action);
            for (int i = 0; i < PlotCount; i++) Assert.IsFalse(TapFeedback.Pops(result, 0, i));
            Assert.AreEqual(0, CountSplashes(result));
        }

        // ---- Weeds rising ---------------------------------------------------

        [TestCase(1, false, 1, TestName = "Glove_T1_OneWeed_OneRises")]
        [TestCase(3, true, 2, TestName = "Glove_T2_ThreeWeeds_TwoRise")]
        [TestCase(1, true, 1, TestName = "Glove_T2_OneWeed_OneRises")]
        public void Glove_WeedsRise_OnePerWeedPulled(int weeds, bool gloveT2, int expected)
        {
            SaveData profile = gloveT2 ? Garden(EconomyTable.GloveT2) : Garden();
            Put(profile, 0, water: 0.10f, weeds: weeds);

            TapResult result = Tap(profile, 0);

            Assert.AreEqual(expected, TapFeedback.WeedsToShow(result, economyEnabled: true));
            Assert.AreEqual(0, CountSplashes(result), "weeding never waters");
            for (int i = 0; i < PlotCount; i++) Assert.IsFalse(TapFeedback.Pops(result, 0, i), "no pop on a weeding");
            Assert.AreEqual(expected == 2 ? "2 weeds pulled!" : "Weed pulled!", TapFeedback.Message(result));
        }

        [Test]
        public void WeedsToShow_IsZero_ForAnyOtherAction()
        {
            var watered = new TapResult { Action = PlotAction.Watered, WateredCount = 1, WateredMask = 1, WeedsPulled = 2 };

            Assert.AreEqual(0, TapFeedback.WeedsToShow(watered, economyEnabled: true));
        }

        // ---- Economy off: today's feedback ---------------------------------

        [Test]
        public void EconomyOff_OwningEveryTool_FeedbackIsTodays()
        {
            SaveData profile = Garden(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3, EconomyTable.GloveT2);
            for (int i = 0; i < 3; i++) Put(profile, i, water: 0.10f);
            Put(profile, 3, water: 0.10f, weeds: 2);

            TapResult watered = Tap(profile, 1, economyEnabled: false);
            TapResult weeded = Tap(profile, 3, economyEnabled: false);

            Assert.AreEqual(1 << 1, watered.WateredMask, "only the tapped plot");
            Assert.AreEqual(1, CountSplashes(watered));
            Assert.AreEqual("Nice watering!", TapFeedback.Message(watered));
            Assert.AreEqual(1, weeded.WeedsPulled);
            Assert.AreEqual("Weed pulled!", TapFeedback.Message(weeded));
            Assert.AreEqual(0, TapFeedback.WeedsToShow(weeded, economyEnabled: false), "no rising weed");
        }

        [Test]
        public void TapDetailed_ActionMatchesTap_BothWays()
        {
            foreach (bool enabled in new[] { false, true })
            {
                SaveData viaTap = Garden(EconomyTable.WateringCanT2, EconomyTable.GloveT2);
                SaveData viaDetailed = Garden(EconomyTable.WateringCanT2, EconomyTable.GloveT2);
                foreach (SaveData profile in new[] { viaTap, viaDetailed })
                {
                    Put(profile, 0, water: 0.10f);
                    Put(profile, 1, water: 0.10f, weeds: 2);
                    Put(profile, 2, water: 0.10f, ripe: true);
                }

                for (int plot = 0; plot < PlotCount; plot++)
                {
                    Assert.AreEqual(GardenService.Tap(viaTap, plot, Catalogue, CropId, T0, enabled),
                                    Tap(viaDetailed, plot, enabled).Action, $"economy {enabled}, plot {plot}");
                }
                Assert.AreEqual(viaTap.Points, viaDetailed.Points);
                Assert.AreEqual(viaTap.Stats.Watered, viaDetailed.Stats.Watered);
            }
        }
    }
}
