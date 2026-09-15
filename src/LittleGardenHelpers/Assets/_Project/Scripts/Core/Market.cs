using System.Collections.Generic;
using System.Globalization;

namespace LGH.Core
{
    public enum MarketTab
    {
        Sell,
        Buy
    }

    /// <summary>Where a Buy row stands for this child. docs/UI.md §6.10 "Buy tab".</summary>
    public enum BuyRowState
    {
        CanBuy,
        CannotAfford,
        /// <summary>The tool is at its top tier. Nothing is offered.</summary>
        Owned
    }

    /// <summary>One Buy row, as the Market panel draws it.</summary>
    public readonly struct BuyOffer
    {
        public readonly ToolId Tool;

        /// <summary>The shop item on offer, or null when the tool is at its top tier.</summary>
        public readonly string ItemId;

        public readonly int Price;
        public readonly BuyRowState State;

        /// <summary>Coins still needed. Zero unless <see cref="State"/> is CannotAfford.</summary>
        public readonly int Shortfall;

        /// <summary>Tier pips: one per tier above T1, and how many of those are owned.</summary>
        public readonly int PipSlots;
        public readonly int PipsFilled;

        public BuyOffer(ToolId tool, string itemId, int price, BuyRowState state, int shortfall,
            int pipSlots, int pipsFilled)
        {
            Tool = tool;
            ItemId = itemId;
            Price = price;
            State = state;
            Shortfall = shortfall;
            PipSlots = pipSlots;
            PipsFilled = pipsFilled;
        }
    }

    /// <summary>
    /// The decisions the Market panel would otherwise make on its own: which
    /// tier a Buy row offers, which tab opens, what "Sell all" pays. The panel
    /// only draws what these return and calls Shop.Buy / Shop.Sell, so every
    /// rule here is covered by an EditMode test. docs/UI.md §6.10.
    /// </summary>
    public static class Market
    {
        private static readonly ToolId[] BuyRows = { ToolId.Glove, ToolId.Can, ToolId.Basket };

        private static readonly string[] SellRows =
        {
            EconomyTable.Pechay, EconomyTable.Okra, EconomyTable.Tomato, EconomyTable.Eggplant
        };

        /// <summary>Glove, watering can, basket - ECONOMY S1-S3's order, never reshuffled.</summary>
        public static IReadOnlyList<ToolId> BuyOrder => BuyRows;

        /// <summary>Cheapest first, so reading down the list is "slower is worth more".</summary>
        public static IReadOnlyList<string> SellOrder => SellRows;

        /// <summary>
        /// The next tier this child does not own, or null at the top tier. The
        /// can checks T3 first, so a save holding T3 without T2 reads as the
        /// top tier - "T3 implies T2", as ToolTable.TierOf has it.
        /// </summary>
        public static string NextOfferId(OwnedTools owned, ToolId tool)
        {
            switch (tool)
            {
                case ToolId.Can:
                    if (Owns(owned, EconomyTable.WateringCanT3)) return null;
                    return Owns(owned, EconomyTable.WateringCanT2) ? EconomyTable.WateringCanT3 : EconomyTable.WateringCanT2;
                case ToolId.Glove:
                    return Owns(owned, EconomyTable.GloveT2) ? null : EconomyTable.GloveT2;
                case ToolId.Basket:
                    return Owns(owned, EconomyTable.BasketT2) ? null : EconomyTable.BasketT2;
                default:
                    return null;
            }
        }

        public static int PipSlots(ToolId tool) => ToolTable.MaxTier(tool) - 1;

        public static int PipsFilled(OwnedTools owned, ToolId tool) => ToolTable.TierOf(owned, tool) - 1;

        public static BuyOffer OfferFor(int coins, OwnedTools owned, IShopCatalogue catalogue, ToolId tool)
        {
            int slots = PipSlots(tool);
            int filled = PipsFilled(owned, tool);
            ShopItem item = catalogue?.Get(NextOfferId(owned, tool));

            if (item == null) return new BuyOffer(tool, null, 0, BuyRowState.Owned, 0, slots, slots);

            int shortfall = item.PriceCoins - coins;
            return shortfall > 0
                ? new BuyOffer(tool, item.Id, item.PriceCoins, BuyRowState.CannotAfford, shortfall, slots, filled)
                : new BuyOffer(tool, item.Id, item.PriceCoins, BuyRowState.CanBuy, 0, slots, filled);
        }

        /// <summary>
        /// The cheapest price on the Buy tab right now, or -1 when every tool is
        /// at its top tier. Only what is on offer counts: can T3 is not a price
        /// until T2 is owned.
        /// </summary>
        public static int CheapestOfferPrice(OwnedTools owned, IShopCatalogue catalogue)
        {
            int cheapest = -1;
            foreach (ToolId tool in BuyRows)
            {
                ShopItem item = catalogue?.Get(NextOfferId(owned, tool));
                if (item != null && (cheapest < 0 || item.PriceCoins < cheapest)) cheapest = item.PriceCoins;
            }
            return cheapest;
        }

        /// <summary>
        /// Which tab opens, worked out on every open and never saved: something
        /// in the basket opens Sell; otherwise enough coins for the cheapest
        /// offer opens Buy; otherwise Sell, whose note says what to do next.
        /// </summary>
        public static MarketTab OpeningTab(int coins, Inventory basket, OwnedTools owned, IShopCatalogue catalogue)
        {
            if (BasketCount(basket) > 0) return MarketTab.Sell;

            int cheapest = CheapestOfferPrice(owned, catalogue);
            return cheapest >= 0 && coins >= cheapest ? MarketTab.Buy : MarketTab.Sell;
        }

        /// <summary>Items the Market buys that are in the basket - the four Sell rows added up.</summary>
        public static int BasketCount(Inventory basket)
        {
            if (basket == null) return 0;

            int total = 0;
            foreach (string cropId in SellRows) total += basket.CountOf(cropId);
            return total;
        }

        /// <summary>True while this crop's bonus tool is owned. Pechay never has one.</summary>
        public static bool BonusApplies(OwnedTools owned, IShopCatalogue catalogue, string cropId)
        {
            SellOffer offer = catalogue?.GetSellOffer(cropId);
            return offer != null && offer.BonusCoins > 0 && Owns(owned, offer.BonusRequiresId);
        }

        /// <summary>
        /// What "Sell all" is worth: every Sell row's count times its price plus
        /// any bonus. No bulk bonus. The same sum Shop.Sell pays row by row,
        /// below the wallet cap.
        /// </summary>
        public static long SellAllTotal(Inventory basket, OwnedTools owned, IShopCatalogue catalogue)
        {
            if (basket == null || catalogue == null) return 0;

            long total = 0;
            foreach (string cropId in SellRows)
            {
                SellOffer offer = catalogue.GetSellOffer(cropId);
                int count = basket.CountOf(cropId);
                if (offer == null || count <= 0) continue;

                int perItem = offer.PriceCoins + (BonusApplies(owned, catalogue, cropId) ? offer.BonusCoins : 0);
                total += (long)perItem * count;
            }
            return total;
        }

        private static bool Owns(OwnedTools owned, string itemId) => owned != null && owned.Owns(itemId);
    }

    /// <summary>
    /// Every sentence on the Market panel and its confirmation, verbatim from
    /// docs/UI.md §6.10 and held there by MarketRulesTests. Grade 3 words, and
    /// every number in one format: "1,240".
    /// </summary>
    public static class MarketCopy
    {
        public const string Title = "Market";
        public const string SellTab = "Sell";
        public const string BuyTab = "Buy";
        public const string SellPill = "Sell";
        public const string EmptyBasket = "Your basket is empty.\nPick ripe food in your garden.";
        public const string BuyNote = "Tools make your work faster.\nPlants still grow at their own speed.";
        public const string Enough = "You have enough.";
        public const string Yours = "It is yours!";
        public const string NoneYet = "You have none yet.";
        public const string KeepCoins = "Keep my coins";

        public static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

        public static string Shortfall(int coins) => $"You need {Number(coins)} more.";

        public static string Status(BuyOffer offer)
        {
            switch (offer.State)
            {
                case BuyRowState.CanBuy: return Enough;
                case BuyRowState.CannotAfford: return Shortfall(offer.Shortfall);
                default: return Yours;
            }
        }

        public static string ToolName(ToolId tool)
        {
            switch (tool)
            {
                case ToolId.Glove: return "Glove";
                case ToolId.Can: return "Watering can";
                default: return "Basket";
            }
        }

        /// <summary>What the row's tool does at the tier on offer, or at the top tier once owned.</summary>
        public static string ToolLine(ToolId tool, OwnedTools owned)
        {
            switch (tool)
            {
                case ToolId.Glove:
                    return "Pulls 2 weeds.";
                case ToolId.Can:
                    return Market.NextOfferId(owned, ToolId.Can) == EconomyTable.WateringCanT2
                        ? "Waters 2 plants."
                        : "Waters all plants.";
                default:
                    return $"+{EconomyTable.BasketBonusCoins} for slow crops.";
            }
        }

        public static string PriceEach(int price) => price == 1 ? "1 coin each" : $"{Number(price)} coins each";

        public static string Holding(int count) => count > 0 ? $"You have {Number(count)}." : NoneYet;

        public static string SellAll(long total) => $"Sell all for {Number(total)}";

        public static string Gain(int coins) => $"+{Number(coins)}";

        public static string Spent(int coins) => $"-{Number(coins)}";

        public static string BuyFor(int price) => $"Buy for {Number(price)}";

        public static string ConfirmTitle(ToolId tool)
        {
            switch (tool)
            {
                case ToolId.Glove: return "Buy the glove?";
                case ToolId.Can: return "Buy the watering can?";
                default: return "Buy the basket?";
            }
        }

        /// <summary>Body line 1: the effect of exactly the tier being bought.</summary>
        public static string ConfirmEffect(string itemId)
        {
            switch (itemId)
            {
                case EconomyTable.GloveT2: return "It pulls 2 weeds at once.";
                case EconomyTable.WateringCanT2: return "It waters 2 plants at once.";
                case EconomyTable.WateringCanT3: return "It waters all your plants.";
                case EconomyTable.BasketT2: return $"+{EconomyTable.BasketBonusCoins} for okra, tomato, eggplant.";
                default: return "";
            }
        }

        public static string ConfirmCost(int price) => price == 1 ? "It costs 1 coin." : $"It costs {Number(price)} coins.";

        public static string ConfirmLeft(int coins, int price) => $"You will have {Number(coins - price)} left.";
    }
}
