using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Buying tools and selling harvested crops, against the real EconomyTable.
    /// Every refusal is a return value and leaves coins, basket and tools
    /// exactly as they were.
    /// </summary>
    public class ShopTests
    {
        private const long T0 = 1_700_000_000L;

        private static readonly IShopCatalogue Table = EconomyTable.Catalogue();

        private static SaveData ProfileWith(int coins)
        {
            SaveData profile = SaveData.NewProfile("Tester", T0);
            profile.Coins = coins;
            return profile;
        }

        private static Inventory BasketWith(string itemId, int count)
        {
            var basket = new Inventory();
            basket.Add(itemId, count);
            return basket;
        }

        // ---- Buy -------------------------------------------------------

        [Test]
        public void Buy_Affordable_SpendsThePriceAndOwnsTheTool()
        {
            SaveData profile = ProfileWith(25);
            var owned = new OwnedTools();

            BuyOutcome outcome = Shop.Buy(profile, owned, Table, EconomyTable.GloveT2);

            Assert.AreEqual(BuyOutcome.Bought, outcome);
            Assert.AreEqual(25 - EconomyTable.GloveT2Price, profile.Coins);
            Assert.IsTrue(owned.Owns(EconomyTable.GloveT2));
        }

        [Test]
        public void Buy_ExactBalance_SpendsToZero()
        {
            SaveData profile = ProfileWith(EconomyTable.BasketT2Price);
            var owned = new OwnedTools();

            Assert.AreEqual(BuyOutcome.Bought, Shop.Buy(profile, owned, Table, EconomyTable.BasketT2));
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void Buy_CostAboveBalance_IsRefusedAndNothingChanges()
        {
            SaveData profile = ProfileWith(EconomyTable.WateringCanT2Price - 1);
            var owned = new OwnedTools();
            int pointsBefore = profile.Points;

            BuyOutcome outcome = Shop.Buy(profile, owned, Table, EconomyTable.WateringCanT2);

            Assert.AreEqual(BuyOutcome.CannotAfford, outcome);
            Assert.AreEqual(EconomyTable.WateringCanT2Price - 1, profile.Coins);
            Assert.AreEqual(pointsBefore, profile.Points);
            Assert.AreEqual(0, owned.ItemIds.Count);
        }

        [Test]
        public void Buy_ZeroCoins_RefusesEveryShopItem()
        {
            // A fresh profile starts at 0 (§6) and every tool costs something.
            foreach (ShopItem item in EconomyTable.ShopItems())
            {
                SaveData profile = ProfileWith(0);
                var owned = new OwnedTools();
                if (!string.IsNullOrEmpty(item.RequiresId)) owned.ItemIds.Add(item.RequiresId);
                int ownedBefore = owned.ItemIds.Count;

                Assert.AreEqual(BuyOutcome.CannotAfford, Shop.Buy(profile, owned, Table, item.Id), item.Id);
                Assert.AreEqual(0, profile.Coins, item.Id);
                Assert.AreEqual(ownedBefore, owned.ItemIds.Count, item.Id);
            }
        }

        [Test]
        public void Buy_WateringCanT3_WithoutT2_IsRefusedEvenWhenAffordable()
        {
            SaveData profile = ProfileWith(500);
            var owned = new OwnedTools();

            BuyOutcome outcome = Shop.Buy(profile, owned, Table, EconomyTable.WateringCanT3);

            Assert.AreEqual(BuyOutcome.RequiresMissing, outcome);
            Assert.AreEqual(500, profile.Coins);
            Assert.IsFalse(owned.Owns(EconomyTable.WateringCanT3));
        }

        [Test]
        public void Buy_WateringCanT3_AfterT2_IsAllowed()
        {
            SaveData profile = ProfileWith(EconomyTable.WateringCanT2Price + EconomyTable.WateringCanT3Price);
            var owned = new OwnedTools();

            Assert.AreEqual(BuyOutcome.Bought, Shop.Buy(profile, owned, Table, EconomyTable.WateringCanT2));
            Assert.AreEqual(BuyOutcome.Bought, Shop.Buy(profile, owned, Table, EconomyTable.WateringCanT3));

            Assert.AreEqual(0, profile.Coins);
            Assert.IsTrue(owned.Owns(EconomyTable.WateringCanT3));
        }

        [Test]
        public void Buy_AlreadyOwned_IsRefusedAndNotChargedTwice()
        {
            SaveData profile = ProfileWith(50);
            var owned = new OwnedTools();
            Shop.Buy(profile, owned, Table, EconomyTable.GloveT2);

            BuyOutcome outcome = Shop.Buy(profile, owned, Table, EconomyTable.GloveT2);

            Assert.AreEqual(BuyOutcome.AlreadyOwned, outcome);
            Assert.AreEqual(50 - EconomyTable.GloveT2Price, profile.Coins);
            Assert.AreEqual(1, owned.ItemIds.Count);
        }

        [TestCase("not-a-tool")]
        [TestCase(EconomyTable.Tomato)]
        [TestCase("")]
        [TestCase(null)]
        public void Buy_SomethingTheShopDoesNotSell_IsRefused(string itemId)
        {
            SaveData profile = ProfileWith(500);
            var owned = new OwnedTools();

            Assert.AreEqual(BuyOutcome.NotSold, Shop.Buy(profile, owned, Table, itemId));
            Assert.AreEqual(500, profile.Coins);
            Assert.AreEqual(0, owned.ItemIds.Count);
        }

        [Test]
        public void Buy_MissingArguments_RefuseWithoutThrowing()
        {
            Assert.AreEqual(BuyOutcome.NotSold, Shop.Buy(null, new OwnedTools(), Table, EconomyTable.GloveT2));
            Assert.AreEqual(BuyOutcome.NotSold, Shop.Buy(ProfileWith(50), null, Table, EconomyTable.GloveT2));
            Assert.AreEqual(BuyOutcome.NotSold, Shop.Buy(ProfileWith(50), new OwnedTools(), null, EconomyTable.GloveT2));
        }

        [Test]
        public void Buy_NegativePriceInAuthoredData_IsRefusedRatherThanPayingTheChild()
        {
            var badData = new DictionaryShopCatalogue(new ShopItem { Id = "typo", PriceCoins = -10 });
            SaveData profile = ProfileWith(5);
            var owned = new OwnedTools();

            Assert.AreEqual(BuyOutcome.CannotAfford, Shop.Buy(profile, owned, badData, "typo"));
            Assert.AreEqual(5, profile.Coins);
        }

        // ---- Sell ------------------------------------------------------

        [TestCase(EconomyTable.Pechay, 1)]
        [TestCase(EconomyTable.Okra, 15)]
        [TestCase(EconomyTable.Tomato, 20)]
        [TestCase(EconomyTable.Eggplant, 30)]
        public void Sell_OneItem_PaysTheListedPriceAndRemovesIt(string cropId, int listedPrice)
        {
            SaveData profile = ProfileWith(7);
            Inventory basket = BasketWith(cropId, 1);

            SellResult result = Shop.Sell(profile, basket, new OwnedTools(), Table, cropId);

            Assert.AreEqual(SellOutcome.Sold, result.Outcome);
            Assert.AreEqual(listedPrice, result.CoinsPaid);
            Assert.AreEqual(7 + listedPrice, profile.Coins);
            Assert.AreEqual(0, basket.CountOf(cropId));
        }

        [Test]
        public void Sell_Several_PaysExactlyCountTimesPrice()
        {
            // §7.3: "sell all" pays count x price, no bulk bonus, no bulk discount.
            SaveData profile = ProfileWith(0);
            Inventory basket = BasketWith(EconomyTable.Tomato, 5);

            SellResult result = Shop.Sell(profile, basket, new OwnedTools(), Table, EconomyTable.Tomato, 3);

            Assert.AreEqual(3 * EconomyTable.TomatoSellPrice, result.CoinsPaid);
            Assert.AreEqual(3 * EconomyTable.TomatoSellPrice, profile.Coins);
            Assert.AreEqual(2, basket.CountOf(EconomyTable.Tomato));
        }

        [TestCase(EconomyTable.Okra)]
        [TestCase(EconomyTable.Tomato)]
        [TestCase(EconomyTable.Eggplant)]
        public void Sell_LongCrop_WithBasketT2_PaysFiveMore(string cropId)
        {
            SaveData profile = ProfileWith(0);
            var owned = new OwnedTools();
            owned.ItemIds.Add(EconomyTable.BasketT2);

            SellResult result = Shop.Sell(profile, BasketWith(cropId, 1), owned, Table, cropId);

            Assert.AreEqual(Table.GetSellOffer(cropId).PriceCoins + 5, result.CoinsPaid);
        }

        [Test]
        public void Sell_Pechay_WithBasketT2_PaysNoBonus()
        {
            SaveData profile = ProfileWith(0);
            var owned = new OwnedTools();
            owned.ItemIds.Add(EconomyTable.BasketT2);

            SellResult result = Shop.Sell(profile, BasketWith(EconomyTable.Pechay, 1), owned, Table, EconomyTable.Pechay);

            Assert.AreEqual(EconomyTable.PechaySellPrice, result.CoinsPaid);
        }

        [Test]
        public void Sell_OtherToolsOwned_DoNotTriggerTheBasketBonus()
        {
            SaveData profile = ProfileWith(0);
            var owned = new OwnedTools();
            owned.ItemIds.Add(EconomyTable.GloveT2);
            owned.ItemIds.Add(EconomyTable.WateringCanT2);

            SellResult result = Shop.Sell(profile, BasketWith(EconomyTable.Okra, 1), owned, Table, EconomyTable.Okra);

            Assert.AreEqual(EconomyTable.OkraSellPrice, result.CoinsPaid);
        }

        [Test]
        public void Sell_MoreThanHeld_IsRefusedAndNothingChanges()
        {
            SaveData profile = ProfileWith(3);
            Inventory basket = BasketWith(EconomyTable.Okra, 1);

            SellResult result = Shop.Sell(profile, basket, new OwnedTools(), Table, EconomyTable.Okra, 2);

            Assert.AreEqual(SellOutcome.NotHeld, result.Outcome);
            Assert.AreEqual(0, result.CoinsPaid);
            Assert.AreEqual(3, profile.Coins);
            Assert.AreEqual(1, basket.CountOf(EconomyTable.Okra));
        }

        [Test]
        public void Sell_EmptyBasket_IsRefused()
        {
            SaveData profile = ProfileWith(0);

            SellResult result = Shop.Sell(profile, new Inventory(), new OwnedTools(), Table, EconomyTable.Eggplant);

            Assert.AreEqual(SellOutcome.NotHeld, result.Outcome);
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void Sell_ItemTheMarketDoesNotBuy_IsRefusedAndKeptInTheBasket()
        {
            SaveData profile = ProfileWith(0);
            Inventory basket = BasketWith("mystery-crop", 1);

            SellResult result = Shop.Sell(profile, basket, new OwnedTools(), Table, "mystery-crop");

            Assert.AreEqual(SellOutcome.NotBought, result.Outcome);
            Assert.AreEqual(1, basket.CountOf("mystery-crop"));
            Assert.AreEqual(0, profile.Coins);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Sell_NonPositiveCount_IsRefused(int count)
        {
            SaveData profile = ProfileWith(0);
            Inventory basket = BasketWith(EconomyTable.Tomato, 2);

            SellResult result = Shop.Sell(profile, basket, new OwnedTools(), Table, EconomyTable.Tomato, count);

            Assert.AreEqual(SellOutcome.NotBought, result.Outcome);
            Assert.AreEqual(2, basket.CountOf(EconomyTable.Tomato));
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void Sell_NegativePriceInAuthoredData_IsRefusedRatherThanTakingCoins()
        {
            var badData = new DictionaryShopCatalogue(null, new[] { new SellOffer { ItemId = "typo", PriceCoins = -10 } });
            SaveData profile = ProfileWith(5);
            Inventory basket = BasketWith("typo", 1);

            SellResult result = Shop.Sell(profile, basket, new OwnedTools(), badData, "typo");

            Assert.AreEqual(SellOutcome.NotBought, result.Outcome);
            Assert.AreEqual(0, result.CoinsPaid);
            Assert.AreEqual(5, profile.Coins);
            Assert.AreEqual(1, basket.CountOf("typo"));
        }

        [Test]
        public void Sell_MissingArguments_RefuseWithoutThrowing()
        {
            Inventory basket = BasketWith(EconomyTable.Tomato, 1);

            Assert.AreEqual(SellOutcome.NotBought, Shop.Sell(null, basket, null, Table, EconomyTable.Tomato).Outcome);
            Assert.AreEqual(SellOutcome.NotBought, Shop.Sell(ProfileWith(0), null, null, Table, EconomyTable.Tomato).Outcome);
            Assert.AreEqual(SellOutcome.NotBought, Shop.Sell(ProfileWith(0), basket, null, null, EconomyTable.Tomato).Outcome);
            Assert.AreEqual(1, basket.CountOf(EconomyTable.Tomato));
        }

        [Test]
        public void Sell_WithNoOwnedToolsList_PaysThePlainPrice()
        {
            SaveData profile = ProfileWith(0);

            SellResult result = Shop.Sell(profile, BasketWith(EconomyTable.Okra, 1), null, Table, EconomyTable.Okra);

            Assert.AreEqual(EconomyTable.OkraSellPrice, result.CoinsPaid);
        }

        // ---- Wallet cap (§6) -------------------------------------------

        [Test]
        public void Sell_AtTheWalletCap_StillSellsAndClampsTheBalance()
        {
            SaveData profile = ProfileWith(EconomyTable.WalletCap - 10);
            Inventory basket = BasketWith(EconomyTable.Eggplant, 1);

            SellResult result = Shop.Sell(profile, basket, new OwnedTools(), Table, EconomyTable.Eggplant);

            Assert.AreEqual(SellOutcome.Sold, result.Outcome);
            Assert.AreEqual(10, result.CoinsPaid);
            Assert.AreEqual(EconomyTable.WalletCap, profile.Coins);
            Assert.AreEqual(0, basket.CountOf(EconomyTable.Eggplant));
        }

        [Test]
        public void Sell_HugeCount_NeverOverflowsPastTheCap()
        {
            SaveData profile = ProfileWith(0);
            Inventory basket = BasketWith(EconomyTable.Eggplant, int.MaxValue);

            SellResult result = Shop.Sell(profile, basket, new OwnedTools(), Table, EconomyTable.Eggplant, int.MaxValue);

            Assert.AreEqual(EconomyTable.WalletCap, profile.Coins);
            Assert.AreEqual(EconomyTable.WalletCap, result.CoinsPaid);
        }

        // ---- The loop, end to end --------------------------------------

        [Test]
        public void HarvestSellBuy_FreshProfile_BuysTheGloveFromTheMarketNotTheHarvest()
        {
            var crop = new PlantDefinition
            {
                Id = EconomyTable.Okra,
                StageDurationsSeconds = new[] { 100 },
                WaterDecayPerSecond = 1f / 1000f,
                WeedSpawnIntervalSeconds = 100_000,
                MaxWeedsBeforeStall = 3
            };
            var plants = new DictionaryPlantCatalogue(crop);
            SaveData profile = SaveData.NewProfile("Tester", T0);
            var basket = new Inventory();
            var owned = new OwnedTools();

            GardenService.Tap(profile, 0, plants, crop.Id, T0, basket);
            GardenService.Tap(profile, 0, plants, crop.Id, T0 + 150, basket);
            Assert.AreEqual(0, profile.Coins, "harvesting into the basket pays nothing");
            Assert.AreEqual(1, basket.CountOf(EconomyTable.Okra));

            Assert.AreEqual(SellOutcome.Sold, Shop.Sell(profile, basket, owned, Table, EconomyTable.Okra).Outcome);
            Assert.AreEqual(BuyOutcome.Bought, Shop.Buy(profile, owned, Table, EconomyTable.GloveT2));

            Assert.AreEqual(EconomyTable.OkraSellPrice - EconomyTable.GloveT2Price, profile.Coins);
            Assert.IsTrue(owned.Owns(EconomyTable.GloveT2));
            Assert.AreEqual(0, basket.Stacks.Count);
        }
    }
}
