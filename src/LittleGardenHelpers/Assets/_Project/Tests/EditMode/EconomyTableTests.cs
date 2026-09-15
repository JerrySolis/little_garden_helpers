using System;
using System.Collections.Generic;
using System.Reflection;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Holds EconomyTable to docs/ECONOMY.md (2f53037). The Invariant tests are
    /// §11's list, so a price edit that breaks the design fails here rather
    /// than in a playtest. Invariant 1 needs the shipped growth times, so it
    /// lives beside the crop assets in LGH.Tests.Content (EconomyCropPriceTests).
    /// </summary>
    public class EconomyTableTests
    {
        private static readonly string[] LongCrops = { EconomyTable.Okra, EconomyTable.Tomato, EconomyTable.Eggplant };

        private static int SellPrice(string cropId) => EconomyTable.Catalogue().GetSellOffer(cropId).PriceCoins;

        [Test]
        public void Table_MatchesEconomyDocSection1()
        {
            IShopCatalogue table = EconomyTable.Catalogue();

            Assert.AreEqual(1, table.GetSellOffer("pechay").PriceCoins, "E6");
            Assert.AreEqual(15, table.GetSellOffer("okra").PriceCoins, "E7");
            Assert.AreEqual(20, table.GetSellOffer("tomato").PriceCoins, "E8");
            Assert.AreEqual(30, table.GetSellOffer("eggplant").PriceCoins, "E9");
            Assert.AreEqual(10, table.Get("glove_t2").PriceCoins, "S1");
            Assert.AreEqual(30, table.Get("watering_can_t2").PriceCoins, "S2");
            Assert.AreEqual(60, table.Get("basket_t2").PriceCoins, "S3");
            Assert.AreEqual(100, table.Get("watering_can_t3").PriceCoins, "S4");
            Assert.AreEqual("watering_can_t2", table.Get("watering_can_t3").RequiresId, "S4 requires S2");
            Assert.AreEqual(99_999, EconomyTable.WalletCap, "§6");
        }

        [Test]
        public void BasketBonus_IsFivePerLongCrop_AndNoneOnPechay()
        {
            IShopCatalogue table = EconomyTable.Catalogue();

            foreach (string crop in LongCrops)
            {
                SellOffer offer = table.GetSellOffer(crop);
                Assert.AreEqual(5, offer.BonusCoins, crop);
                Assert.AreEqual(EconomyTable.BasketT2, offer.BonusRequiresId, crop);
            }
            Assert.AreEqual(0, table.GetSellOffer(EconomyTable.Pechay).BonusCoins, "E10: 0 on pechay");
        }

        [Test]
        public void OnlyWateringCanT3_HasAPrerequisite()
        {
            foreach (ShopItem item in EconomyTable.ShopItems())
            {
                string expected = item.Id == EconomyTable.WateringCanT3 ? EconomyTable.WateringCanT2 : "";
                Assert.AreEqual(expected, item.RequiresId, item.Id);
            }
        }

        /// <summary>§11 invariant 2: every long crop earns the same 60 per plot over the ten-session calendar.</summary>
        [TestCase(EconomyTable.Okra, 4)]
        [TestCase(EconomyTable.Tomato, 3)]
        [TestCase(EconomyTable.Eggplant, 2)]
        public void Invariant2_LongCrop_PriceTimesTenSessionHarvests_IsSixty(string cropId, int harvestsInTenSessions)
        {
            // Harvest counts are GROWTH.md §3.3's ten daily sessions, restated.
            Assert.AreEqual(60, SellPrice(cropId) * harvestsInTenSessions);
        }

        /// <summary>§11 invariant 3: pechay stays cheap, because no tool may shorten its 180 s cycle (§4.2).</summary>
        [Test]
        public void Invariant3_PechaySellPrice_IsAtMostOne()
        {
            Assert.LessOrEqual(SellPrice(EconomyTable.Pechay), 1);
        }

        /// <summary>
        /// §11 invariant 4: the cheapest tool is reachable in about ten garden
        /// minutes, which is what keeps "first purchase inside two sessions"
        /// true for a child who skips every quiz (§9.3, 1-coin margin).
        /// </summary>
        [Test]
        public void Invariant4_CheapestShopPrice_IsAtMostTen()
        {
            int cheapest = int.MaxValue;
            foreach (ShopItem item in EconomyTable.ShopItems()) cheapest = Math.Min(cheapest, item.PriceCoins);

            Assert.LessOrEqual(cheapest, 10);
        }

        /// <summary>§11 invariant 5: nothing above 100 without re-running §9, and the whole shop is 200.</summary>
        [Test]
        public void Invariant5_DearestShopPrice_IsAtMostHundred_AndShopTotalIsTwoHundred()
        {
            int dearest = 0;
            int total = 0;
            foreach (ShopItem item in EconomyTable.ShopItems())
            {
                dearest = Math.Max(dearest, item.PriceCoins);
                total += item.PriceCoins;
            }

            Assert.LessOrEqual(dearest, 100);
            Assert.AreEqual(200, total);
        }

        /// <summary>
        /// §11 invariant 6, the Core half of the tool law: a shop item cannot
        /// carry a growth value, because ShopItem has nowhere to put one. The
        /// full test, with every tool effect applied, is LGH-6's.
        /// </summary>
        [Test]
        public void Invariant6_NoShopItem_CarriesAGrowthEffect()
        {
            // PlantDefinition's growth values are its non-string fields; Id and DisplayName are just names.
            var plantFields = new HashSet<string>();
            foreach (FieldInfo field in typeof(PlantDefinition).GetFields())
            {
                if (field.FieldType != typeof(string)) plantFields.Add(field.Name);
            }
            Assert.IsNotEmpty(plantFields);

            string[] growthWords = { "Growth", "Stage", "Duration", "Decay", "DryOut", "Stall", "Spawn" };
            foreach (FieldInfo field in typeof(ShopItem).GetFields())
            {
                Assert.IsFalse(plantFields.Contains(field.Name),
                    $"ShopItem.{field.Name} shadows a PlantDefinition field - tools may not change growth.");
                foreach (string word in growthWords)
                {
                    StringAssert.DoesNotContain(word, field.Name,
                        $"ShopItem.{field.Name} looks like a growth effect - tools may not change growth.");
                }
            }

            foreach (ShopItem item in EconomyTable.ShopItems())
            {
                Assert.IsNull(EconomyTable.Catalogue().GetSellOffer(item.Id), item.Id + " is both a tool and a crop");
            }
        }

        [Test]
        public void Catalogue_IsANewCopyEachTime_SoOneCallerCannotRepriceAnother()
        {
            EconomyTable.Catalogue().Get(EconomyTable.GloveT2).PriceCoins = 0;

            Assert.AreEqual(EconomyTable.GloveT2Price, EconomyTable.Catalogue().Get(EconomyTable.GloveT2).PriceCoins);
        }
    }
}
