using System;
using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>
    /// One thing with a price. Plain data so a Runtime asset can supply it
    /// without LGH.Core knowing anything about Unity.
    /// </summary>
    [Serializable]
    public class ShopItem
    {
        public string Id = "";
        public int PriceCoins;
    }

    /// <summary>
    /// Looks up a price by item id. Prices arrive through this as data -
    /// authored from docs/ECONOMY.md - so no rule in Core ever carries a price
    /// as a literal, and the tests can supply their own.
    /// </summary>
    public interface IShopCatalogue
    {
        /// <summary>The item with this id, or null if it is not sold.</summary>
        ShopItem Get(string id);
    }

    /// <summary>A plain in-memory catalogue. Used by the tests.</summary>
    public class DictionaryShopCatalogue : IShopCatalogue
    {
        private readonly Dictionary<string, ShopItem> _byId = new Dictionary<string, ShopItem>();

        public DictionaryShopCatalogue(params ShopItem[] items)
        {
            foreach (ShopItem item in items)
            {
                if (item != null) _byId[item.Id] = item;
            }
        }

        public ShopItem Get(string id) =>
            id != null && _byId.TryGetValue(id, out ShopItem item) ? item : null;
    }
}
