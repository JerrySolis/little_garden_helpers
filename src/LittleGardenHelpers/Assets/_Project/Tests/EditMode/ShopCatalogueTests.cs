using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Prices arrive as data through IShopCatalogue, never as literals in a
    /// rule. Every price here is a fixture; the real table is docs/ECONOMY.md.
    /// </summary>
    public class ShopCatalogueTests
    {
        private const long T0 = 1_700_000_000L;

        private const string FixtureItemId = "fixture-item";
        private const int FixturePriceCoins = 7;
        private const string FreeFixtureItemId = "fixture-free-item";

        private static IShopCatalogue FixtureCatalogue() => new DictionaryShopCatalogue(
            new ShopItem { Id = FixtureItemId, PriceCoins = FixturePriceCoins },
            new ShopItem { Id = FreeFixtureItemId, PriceCoins = 0 });

        [Test]
        public void Get_KnownId_ReturnsItsPrice()
        {
            ShopItem item = FixtureCatalogue().Get(FixtureItemId);

            Assert.IsNotNull(item);
            Assert.AreEqual(FixturePriceCoins, item.PriceCoins);
        }

        [TestCase("not-in-the-catalogue")]
        [TestCase("")]
        [TestCase(null)]
        public void Get_UnknownOrMissingId_ReturnsNull(string id)
        {
            Assert.IsNull(FixtureCatalogue().Get(id));
        }

        [Test]
        public void Constructor_SkipsNullEntries()
        {
            var catalogue = new DictionaryShopCatalogue(
                null, new ShopItem { Id = FixtureItemId, PriceCoins = FixturePriceCoins });

            Assert.IsNotNull(catalogue.Get(FixtureItemId));
        }

        [Test]
        public void CataloguePrice_DrivesTheWallet()
        {
            SaveData profile = SaveData.NewProfile("Tester", T0);
            profile.Coins = FixturePriceCoins;
            ShopItem item = FixtureCatalogue().Get(FixtureItemId);

            Assert.IsTrue(Wallet.TrySpend(profile, item.PriceCoins));
            Assert.AreEqual(0, profile.Coins);
            Assert.IsFalse(Wallet.TrySpend(profile, item.PriceCoins));
        }

        [Test]
        public void FreeCatalogueItem_IsAffordableAtZeroCoins()
        {
            SaveData profile = SaveData.NewProfile("Tester", T0);
            ShopItem free = FixtureCatalogue().Get(FreeFixtureItemId);

            Assert.IsTrue(Wallet.CanAfford(profile, free.PriceCoins));
        }
    }
}
