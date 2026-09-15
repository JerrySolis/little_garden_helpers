using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// The Market panel's decisions (docs/UI.md §6.10), against the real
    /// EconomyTable: which tier a row offers, which tab opens, what "Sell all"
    /// pays, and the exact Grade 3 sentences the panel shows.
    /// </summary>
    public class MarketRulesTests
    {
        private static readonly IShopCatalogue Table = EconomyTable.Catalogue();

        private static OwnedTools Owning(params string[] ids)
        {
            var owned = new OwnedTools();
            owned.ItemIds.AddRange(ids);
            return owned;
        }

        private static Inventory Holding(params (string Id, int Count)[] stacks)
        {
            var basket = new Inventory();
            foreach ((string id, int count) in stacks) basket.Add(id, count);
            return basket;
        }

        // ---- Which tier a row offers -------------------------------------

        [Test]
        public void NextOffer_NothingOwned_OffersEachToolsT2()
        {
            var owned = new OwnedTools();

            Assert.AreEqual(EconomyTable.GloveT2, Market.NextOfferId(owned, ToolId.Glove));
            Assert.AreEqual(EconomyTable.WateringCanT2, Market.NextOfferId(owned, ToolId.Can));
            Assert.AreEqual(EconomyTable.BasketT2, Market.NextOfferId(owned, ToolId.Basket));
        }

        [Test]
        public void NextOffer_CanT2Owned_OffersCanT3()
        {
            Assert.AreEqual(EconomyTable.WateringCanT3,
                Market.NextOfferId(Owning(EconomyTable.WateringCanT2), ToolId.Can));
        }

        [Test]
        public void NextOffer_TopTierOwned_OffersNothing()
        {
            OwnedTools owned = Owning(EconomyTable.GloveT2, EconomyTable.WateringCanT2,
                EconomyTable.WateringCanT3, EconomyTable.BasketT2);

            Assert.IsNull(Market.NextOfferId(owned, ToolId.Glove));
            Assert.IsNull(Market.NextOfferId(owned, ToolId.Can));
            Assert.IsNull(Market.NextOfferId(owned, ToolId.Basket));
        }

        [Test]
        public void NextOffer_CanT3WithoutT2_IsTheTopTier()
        {
            OwnedTools owned = Owning(EconomyTable.WateringCanT3);

            Assert.IsNull(Market.NextOfferId(owned, ToolId.Can));
            Assert.AreEqual(BuyRowState.Owned, Market.OfferFor(500, owned, Table, ToolId.Can).State);
        }

        [Test]
        public void NextOffer_NullOwned_OffersT2()
        {
            Assert.AreEqual(EconomyTable.GloveT2, Market.NextOfferId(null, ToolId.Glove));
        }

        [Test]
        public void BuyOrder_IsGloveCanBasket()
        {
            CollectionAssert.AreEqual(new[] { ToolId.Glove, ToolId.Can, ToolId.Basket }, Market.BuyOrder);
        }

        // ---- A Buy row's state ------------------------------------------

        [Test]
        public void Offer_ExactlyEnoughCoins_CanBuy()
        {
            BuyOffer offer = Market.OfferFor(EconomyTable.GloveT2Price, new OwnedTools(), Table, ToolId.Glove);

            Assert.AreEqual(BuyRowState.CanBuy, offer.State);
            Assert.AreEqual(EconomyTable.GloveT2Price, offer.Price);
            Assert.AreEqual(0, offer.Shortfall);
        }

        [Test]
        public void Offer_TooFewCoins_CannotAffordWithTheShortfall()
        {
            BuyOffer offer = Market.OfferFor(23, new OwnedTools(), Table, ToolId.Basket);

            Assert.AreEqual(BuyRowState.CannotAfford, offer.State);
            Assert.AreEqual(EconomyTable.BasketT2Price - 23, offer.Shortfall);
        }

        [Test]
        public void Offer_Pips_GloveAndBasketHaveOneSlotAndCanTwo()
        {
            var none = new OwnedTools();

            Assert.AreEqual(1, Market.OfferFor(0, none, Table, ToolId.Glove).PipSlots);
            Assert.AreEqual(2, Market.OfferFor(0, none, Table, ToolId.Can).PipSlots);
            Assert.AreEqual(1, Market.OfferFor(0, none, Table, ToolId.Basket).PipSlots);
            Assert.AreEqual(0, Market.OfferFor(0, none, Table, ToolId.Can).PipsFilled);
        }

        [Test]
        public void Offer_CanT2Owned_OffersT3At100WithOnePipOfTwo()
        {
            BuyOffer offer = Market.OfferFor(0, Owning(EconomyTable.WateringCanT2), Table, ToolId.Can);

            Assert.AreEqual(EconomyTable.WateringCanT3, offer.ItemId);
            Assert.AreEqual(EconomyTable.WateringCanT3Price, offer.Price);
            Assert.AreEqual(1, offer.PipsFilled);
            Assert.AreEqual(2, offer.PipSlots);
        }

        [Test]
        public void Offer_TopTier_IsOwnedWithEveryPipFilled()
        {
            BuyOffer offer = Market.OfferFor(0,
                Owning(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3), Table, ToolId.Can);

            Assert.AreEqual(BuyRowState.Owned, offer.State);
            Assert.IsNull(offer.ItemId);
            Assert.AreEqual(2, offer.PipsFilled);
        }

        // ---- Which tab opens ---------------------------------------------

        [Test]
        public void OpeningTab_SomethingInTheBasket_OpensSell()
        {
            Assert.AreEqual(MarketTab.Sell,
                Market.OpeningTab(999, Holding((EconomyTable.Pechay, 1)), new OwnedTools(), Table));
        }

        [Test]
        public void OpeningTab_EmptyBasketAndEnoughForTheGlove_OpensBuy()
        {
            Assert.AreEqual(MarketTab.Buy,
                Market.OpeningTab(EconomyTable.GloveT2Price, new Inventory(), new OwnedTools(), Table));
        }

        [Test]
        public void OpeningTab_FreshProfile_OpensSell()
        {
            Assert.AreEqual(MarketTab.Sell, Market.OpeningTab(0, new Inventory(), new OwnedTools(), Table));
        }

        [Test]
        public void OpeningTab_EverythingOwned_OpensSell()
        {
            OwnedTools owned = Owning(EconomyTable.GloveT2, EconomyTable.WateringCanT2,
                EconomyTable.WateringCanT3, EconomyTable.BasketT2);

            Assert.AreEqual(MarketTab.Sell, Market.OpeningTab(99_999, new Inventory(), owned, Table));
        }

        [Test]
        public void CheapestOffer_CanT3IsNotAPriceUntilT2IsOwned()
        {
            // Glove and basket owned, can T2 not: the only offer is can T2 at 30, never T3's 100.
            OwnedTools owned = Owning(EconomyTable.GloveT2, EconomyTable.BasketT2);

            Assert.AreEqual(EconomyTable.WateringCanT2Price, Market.CheapestOfferPrice(owned, Table));
            Assert.AreEqual(MarketTab.Buy,
                Market.OpeningTab(EconomyTable.WateringCanT2Price, new Inventory(), owned, Table));
        }

        // ---- Selling -----------------------------------------------------

        [Test]
        public void SellOrder_IsCheapestFirst()
        {
            CollectionAssert.AreEqual(
                new[] { EconomyTable.Pechay, EconomyTable.Okra, EconomyTable.Tomato, EconomyTable.Eggplant },
                Market.SellOrder);

            for (int i = 1; i < Market.SellOrder.Count; i++)
            {
                Assert.Less(Table.GetSellOffer(Market.SellOrder[i - 1]).PriceCoins,
                    Table.GetSellOffer(Market.SellOrder[i]).PriceCoins);
            }
        }

        [Test]
        public void BasketCount_AddsTheFourRows()
        {
            Inventory basket = Holding((EconomyTable.Pechay, 12), (EconomyTable.Tomato, 3), ("not_a_crop", 5));

            Assert.AreEqual(15, Market.BasketCount(basket));
            Assert.AreEqual(0, Market.BasketCount(null));
        }

        [Test]
        public void SellAllTotal_WithoutBasketT2_IsCountTimesPrice()
        {
            Inventory basket = Holding((EconomyTable.Pechay, 12), (EconomyTable.Okra, 1), (EconomyTable.Eggplant, 2));

            Assert.AreEqual(12 * 1 + 15 + 2 * 30, Market.SellAllTotal(basket, new OwnedTools(), Table));
        }

        [Test]
        public void SellAllTotal_WithBasketT2_AddsTheBonusOnSlowCropsOnly()
        {
            Inventory basket = Holding((EconomyTable.Pechay, 12), (EconomyTable.Tomato, 3));

            Assert.AreEqual(12 * 1 + 3 * (20 + 5),
                Market.SellAllTotal(basket, Owning(EconomyTable.BasketT2), Table));
        }

        [Test]
        public void SellAllTotal_MatchesWhatShopSellPaysRowByRow()
        {
            Inventory basket = Holding((EconomyTable.Pechay, 4), (EconomyTable.Okra, 2),
                (EconomyTable.Tomato, 3), (EconomyTable.Eggplant, 1));
            OwnedTools owned = Owning(EconomyTable.BasketT2);
            long expected = Market.SellAllTotal(basket, owned, Table);

            SaveData profile = SaveData.NewProfile("Tester", 0);
            long paid = 0;
            foreach (string cropId in Market.SellOrder)
            {
                int count = basket.CountOf(cropId);
                if (count > 0) paid += Shop.Sell(profile, basket, owned, Table, cropId, count).CoinsPaid;
            }

            Assert.AreEqual(expected, paid);
            Assert.AreEqual(0, Market.BasketCount(basket));
        }

        [Test]
        public void BonusApplies_OnlyOnOkraTomatoEggplantWhileBasketT2IsOwned()
        {
            OwnedTools owned = Owning(EconomyTable.BasketT2);

            Assert.IsFalse(Market.BonusApplies(owned, Table, EconomyTable.Pechay));
            Assert.IsTrue(Market.BonusApplies(owned, Table, EconomyTable.Okra));
            Assert.IsTrue(Market.BonusApplies(owned, Table, EconomyTable.Tomato));
            Assert.IsTrue(Market.BonusApplies(owned, Table, EconomyTable.Eggplant));
            Assert.IsFalse(Market.BonusApplies(new OwnedTools(), Table, EconomyTable.Tomato));
        }

        // ---- The words, verbatim from UI.md §6.10 -----------------------

        [Test]
        public void Copy_Numbers_UseOneThousandsFormat()
        {
            Assert.AreEqual("1,240", MarketCopy.Number(1240));
            Assert.AreEqual("99,999", MarketCopy.Number(EconomyTable.WalletCap));
            Assert.AreEqual("You have 1,234.", MarketCopy.Holding(1234));
            Assert.AreEqual("Sell all for 12,345", MarketCopy.SellAll(12_345));
        }

        [Test]
        public void Copy_BuyRows()
        {
            Assert.AreEqual("Pulls 2 weeds.", MarketCopy.ToolLine(ToolId.Glove, new OwnedTools()));
            Assert.AreEqual("Waters 2 plants.", MarketCopy.ToolLine(ToolId.Can, new OwnedTools()));
            Assert.AreEqual("Waters all plants.",
                MarketCopy.ToolLine(ToolId.Can, Owning(EconomyTable.WateringCanT2)));
            Assert.AreEqual("Waters all plants.",
                MarketCopy.ToolLine(ToolId.Can, Owning(EconomyTable.WateringCanT2, EconomyTable.WateringCanT3)));
            Assert.AreEqual("+5 for slow crops.", MarketCopy.ToolLine(ToolId.Basket, new OwnedTools()));
            Assert.AreEqual("Watering can", MarketCopy.ToolName(ToolId.Can));
        }

        [Test]
        public void Copy_Status_ByRowState()
        {
            Assert.AreEqual("You have enough.",
                MarketCopy.Status(Market.OfferFor(10, new OwnedTools(), Table, ToolId.Glove)));
            Assert.AreEqual("You need 7 more.",
                MarketCopy.Status(Market.OfferFor(3, new OwnedTools(), Table, ToolId.Glove)));
            Assert.AreEqual("It is yours!",
                MarketCopy.Status(Market.OfferFor(0, Owning(EconomyTable.GloveT2), Table, ToolId.Glove)));
        }

        [Test]
        public void Copy_SellRows()
        {
            Assert.AreEqual("1 coin each", MarketCopy.PriceEach(1));
            Assert.AreEqual("30 coins each", MarketCopy.PriceEach(30));
            Assert.AreEqual("You have none yet.", MarketCopy.Holding(0));
            Assert.AreEqual("You have 3.", MarketCopy.Holding(3));
            Assert.AreEqual("+5", MarketCopy.Gain(EconomyTable.BasketBonusCoins));
            Assert.AreEqual("-30", MarketCopy.Spent(30));
        }

        [Test]
        public void Copy_Confirmation()
        {
            Assert.AreEqual("Buy the watering can?", MarketCopy.ConfirmTitle(ToolId.Can));
            Assert.AreEqual("It waters all your plants.", MarketCopy.ConfirmEffect(EconomyTable.WateringCanT3));
            Assert.AreEqual("+5 for okra, tomato, eggplant.", MarketCopy.ConfirmEffect(EconomyTable.BasketT2));
            Assert.AreEqual("It costs 100 coins.", MarketCopy.ConfirmCost(100));
            Assert.AreEqual("You will have 99,899 left.", MarketCopy.ConfirmLeft(99_999, 100));
            Assert.AreEqual("Buy for 30", MarketCopy.BuyFor(30));
            Assert.AreEqual("Keep my coins", MarketCopy.KeepCoins);
        }
    }
}
