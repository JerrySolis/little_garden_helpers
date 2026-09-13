using System;
using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>
    /// One thing the shop sells. Plain data so a Runtime asset can supply it
    /// without LGH.Core knowing anything about Unity.
    /// </summary>
    [Serializable]
    public class ShopItem
    {
        public string Id = "";
        public int PriceCoins;

        /// <summary>An item that must already be owned before this one can be bought. Empty means none.</summary>
        public string RequiresId = "";
    }

    /// <summary>What the market pays for one harvested item.</summary>
    [Serializable]
    public class SellOffer
    {
        public string ItemId = "";
        public int PriceCoins;

        /// <summary>Extra coins per item, paid only while <see cref="BonusRequiresId"/> is owned.</summary>
        public int BonusCoins;

        public string BonusRequiresId = "";
    }

    /// <summary>
    /// Prices by id. The rules in Shop read prices only through this, so the
    /// tests can supply fixture prices; the real ones are EconomyTable,
    /// transcribed from docs/ECONOMY.md.
    /// </summary>
    public interface IShopCatalogue
    {
        /// <summary>The shop item with this id, or null if it is not sold.</summary>
        ShopItem Get(string id);

        /// <summary>What the market pays for this item, or null if the market does not buy it.</summary>
        SellOffer GetSellOffer(string itemId);
    }

    /// <summary>A plain in-memory catalogue. Used by EconomyTable and the tests.</summary>
    public class DictionaryShopCatalogue : IShopCatalogue
    {
        private readonly Dictionary<string, ShopItem> _byId = new Dictionary<string, ShopItem>();
        private readonly Dictionary<string, SellOffer> _offersByItemId = new Dictionary<string, SellOffer>();

        public DictionaryShopCatalogue(params ShopItem[] items) : this(items, null)
        {
        }

        public DictionaryShopCatalogue(ShopItem[] items, SellOffer[] sellOffers)
        {
            if (items != null)
            {
                foreach (ShopItem item in items)
                {
                    if (item != null) _byId[item.Id] = item;
                }
            }

            if (sellOffers != null)
            {
                foreach (SellOffer offer in sellOffers)
                {
                    if (offer != null) _offersByItemId[offer.ItemId] = offer;
                }
            }
        }

        public ShopItem Get(string id) =>
            id != null && _byId.TryGetValue(id, out ShopItem item) ? item : null;

        public SellOffer GetSellOffer(string itemId) =>
            itemId != null && _offersByItemId.TryGetValue(itemId, out SellOffer offer) ? offer : null;
    }
}
