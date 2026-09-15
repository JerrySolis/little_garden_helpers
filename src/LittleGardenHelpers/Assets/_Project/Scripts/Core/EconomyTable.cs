namespace LGH.Core
{
    /// <summary>
    /// docs/ECONOMY.md v1 (2f53037), transcribed. This is the only file in the
    /// project that holds a sell or shop price; if it and the doc disagree, the
    /// doc gets a dated revision first. EconomyTableTests holds these numbers to
    /// the design invariants in ECONOMY.md §11, so a price edit that breaks the
    /// design fails a test.
    ///
    /// It lives in Core rather than in an asset for the reason GROWTH.md §3.4
    /// gives: numbers the tests cannot read drift from the doc unnoticed.
    /// </summary>
    public static class EconomyTable
    {
        // Crop ids, as the shipped PlantDefinitionAssets name them.
        public const string Pechay = "pechay";
        public const string Okra = "okra";
        public const string Tomato = "tomato";
        public const string Eggplant = "eggplant";

        // Tool tiers the shop sells. T1 of each tool is owned from the start and never sold.
        public const string GloveT2 = "glove_t2";
        public const string WateringCanT2 = "watering_can_t2";
        public const string BasketT2 = "basket_t2";
        public const string WateringCanT3 = "watering_can_t3";

        /// <summary>E6-E9.</summary>
        public const int PechaySellPrice = 1;
        public const int OkraSellPrice = 15;
        public const int TomatoSellPrice = 20;
        public const int EggplantSellPrice = 30;

        /// <summary>E10: per okra, tomato or eggplant sold while basket T2 is owned. Pechay earns none.</summary>
        public const int BasketBonusCoins = 5;

        /// <summary>S1-S4.</summary>
        public const int GloveT2Price = 10;
        public const int WateringCanT2Price = 30;
        public const int BasketT2Price = 60;
        public const int WateringCanT3Price = 100;

        /// <summary>§6. Integer safety, not a design limit: unreachable in play, and a sale at the cap still goes through.</summary>
        public const int WalletCap = 99_999;

        public static ShopItem[] ShopItems() => new[]
        {
            new ShopItem { Id = GloveT2, PriceCoins = GloveT2Price },
            new ShopItem { Id = WateringCanT2, PriceCoins = WateringCanT2Price },
            new ShopItem { Id = BasketT2, PriceCoins = BasketT2Price },
            new ShopItem { Id = WateringCanT3, PriceCoins = WateringCanT3Price, RequiresId = WateringCanT2 }
        };

        public static SellOffer[] SellOffers() => new[]
        {
            new SellOffer { ItemId = Pechay, PriceCoins = PechaySellPrice },
            new SellOffer { ItemId = Okra, PriceCoins = OkraSellPrice, BonusCoins = BasketBonusCoins, BonusRequiresId = BasketT2 },
            new SellOffer { ItemId = Tomato, PriceCoins = TomatoSellPrice, BonusCoins = BasketBonusCoins, BonusRequiresId = BasketT2 },
            new SellOffer { ItemId = Eggplant, PriceCoins = EggplantSellPrice, BonusCoins = BasketBonusCoins, BonusRequiresId = BasketT2 }
        };

        public static IShopCatalogue Catalogue() => new DictionaryShopCatalogue(ShopItems(), SellOffers());
    }
}
