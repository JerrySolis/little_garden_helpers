using System.Collections.Generic;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LGH.Tests.Content
{
    /// <summary>
    /// docs/ECONOMY.md §11 invariant 1, against the SHIPPED crop assets: a
    /// slower crop always sells for more. It is here rather than in
    /// EconomyTableTests because growth time lives in the .asset files, and
    /// only this assembly can read them (see CropAssetTests).
    /// </summary>
    public class EconomyCropPriceTests
    {
        private static int CycleSeconds(PlantDefinitionAsset crop)
        {
            int total = 0;
            foreach (int stage in crop.stageDurationsSeconds) total += stage;
            return total;
        }

        [Test]
        public void EveryShippedCrop_HasASellPrice()
        {
            IShopCatalogue table = EconomyTable.Catalogue();

            foreach (PlantDefinitionAsset crop in Resources.LoadAll<PlantDefinitionAsset>(""))
            {
                Assert.IsNotNull(table.GetSellOffer(crop.id),
                    crop.id + " can be harvested into the basket but the market will not buy it.");
            }
        }

        [Test]
        public void Invariant1_SellPrice_StrictlyIncreasesWithGrowthTime()
        {
            var crops = new List<PlantDefinitionAsset>(Resources.LoadAll<PlantDefinitionAsset>(""));
            Assert.AreEqual(4, crops.Count, "expected the four shipped crops under Resources/");
            crops.Sort((a, b) => CycleSeconds(a).CompareTo(CycleSeconds(b)));

            IShopCatalogue table = EconomyTable.Catalogue();
            for (int i = 1; i < crops.Count; i++)
            {
                PlantDefinitionAsset faster = crops[i - 1];
                PlantDefinitionAsset slower = crops[i];

                Assert.Greater(CycleSeconds(slower), CycleSeconds(faster),
                    $"{faster.id} and {slower.id} take equally long, so neither can be worth more.");
                Assert.Greater(table.GetSellOffer(slower.id).PriceCoins, table.GetSellOffer(faster.id).PriceCoins,
                    $"{slower.id} ({CycleSeconds(slower)} s) must sell for more than {faster.id} ({CycleSeconds(faster)} s).");
            }
        }
    }
}
