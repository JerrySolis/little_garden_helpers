namespace LGH.Core
{
    public enum BuyOutcome
    {
        Bought,
        /// <summary>A missing profile or owned-tools list, or an id the catalogue does not sell.</summary>
        NotSold,
        /// <summary>Purchases are permanent (ECONOMY.md §7.4), so an item is bought once.</summary>
        AlreadyOwned,
        /// <summary>Another item must be owned first - watering can T3 needs T2.</summary>
        RequiresMissing,
        CannotAfford
    }

    public enum SellOutcome
    {
        Sold,
        /// <summary>The child is not holding that many of the item.</summary>
        NotHeld,
        /// <summary>A missing profile or inventory, a count below one, or an item the market does not buy.</summary>
        NotBought
    }

    public readonly struct SellResult
    {
        public readonly SellOutcome Outcome;

        /// <summary>Coins that reached the wallet. Below price x count only at the wallet cap.</summary>
        public readonly int CoinsPaid;

        public SellResult(SellOutcome outcome, int coinsPaid)
        {
            Outcome = outcome;
            CoinsPaid = coinsPaid;
        }
    }

    /// <summary>
    /// The shop (buying tools) and the market (selling harvested crops).
    /// Neither throws and every refusal changes nothing: a child who cannot
    /// buy something yet has done nothing wrong.
    ///
    /// Inventory and OwnedTools are passed in rather than read off SaveData so
    /// the rules can be tested without a whole profile; callers pass
    /// profile.Basket and profile.OwnedTools.
    /// </summary>
    public static class Shop
    {
        public static BuyOutcome Buy(SaveData profile, OwnedTools owned, IShopCatalogue catalogue, string itemId)
        {
            ShopItem item = catalogue?.Get(itemId);
            if (profile == null || owned == null || item == null) return BuyOutcome.NotSold;
            if (owned.Owns(item.Id)) return BuyOutcome.AlreadyOwned;
            if (!string.IsNullOrEmpty(item.RequiresId) && !owned.Owns(item.RequiresId)) return BuyOutcome.RequiresMissing;
            if (!Wallet.TrySpend(profile, item.PriceCoins)) return BuyOutcome.CannotAfford;

            owned.ItemIds.Add(item.Id);
            return BuyOutcome.Bought;
        }

        /// <summary>
        /// Sells <paramref name="count"/> of one item at the listed price, plus
        /// its bonus while the bonus tool is owned. Prices never move (ECONOMY.md
        /// §2), so selling ten pays exactly ten times one.
        /// </summary>
        public static SellResult Sell(SaveData profile, Inventory inventory, OwnedTools owned,
            IShopCatalogue catalogue, string itemId, int count = 1)
        {
            SellOffer offer = catalogue?.GetSellOffer(itemId);
            if (profile == null || inventory == null || offer == null || count <= 0 || offer.PriceCoins < 0)
            {
                return new SellResult(SellOutcome.NotBought, 0);
            }

            if (!inventory.TryRemove(itemId, count)) return new SellResult(SellOutcome.NotHeld, 0);

            int perItem = offer.PriceCoins;
            if (offer.BonusCoins > 0 && owned != null && owned.Owns(offer.BonusRequiresId)) perItem += offer.BonusCoins;

            // long, so a huge count clamps at the cap instead of overflowing negative.
            long due = (long)perItem * count;
            int paid = Wallet.Earn(profile, due > int.MaxValue ? int.MaxValue : (int)due);
            return new SellResult(SellOutcome.Sold, paid);
        }
    }
}
