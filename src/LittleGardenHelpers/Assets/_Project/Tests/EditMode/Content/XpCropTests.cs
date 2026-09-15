using System.Collections.Generic;
using LGH.Core;
using LGH.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LGH.Tests.Content
{
    /// <summary>
    /// docs/LEVELS.md §7.4, against the SHIPPED crop assets: a slower crop
    /// always pays more harvest XP. Here rather than in LevelCurveTests because
    /// growth time lives in the .asset files (see EconomyCropPriceTests).
    /// </summary>
    public class XpCropTests
    {
        private static int CycleSeconds(PlantDefinitionAsset crop)
        {
            int total = 0;
            foreach (int stage in crop.stageDurationsSeconds) total += stage;
            return total;
        }

        [Test]
        public void XpTable_HarvestXpIncreasesWithGrowthTime()
        {
            var crops = new List<PlantDefinitionAsset>(Resources.LoadAll<PlantDefinitionAsset>(""));
            Assert.AreEqual(4, crops.Count, "expected the four shipped crops under Resources/");
            crops.Sort((a, b) => CycleSeconds(a).CompareTo(CycleSeconds(b)));

            foreach (PlantDefinitionAsset crop in crops)
            {
                Assert.Greater(XpTable.HarvestXp(crop.id), 0, crop.id + " is shipped but pays no harvest XP.");
            }

            for (int i = 1; i < crops.Count; i++)
            {
                PlantDefinitionAsset faster = crops[i - 1];
                PlantDefinitionAsset slower = crops[i];

                Assert.Greater(CycleSeconds(slower), CycleSeconds(faster),
                    $"{faster.id} and {slower.id} take equally long, so neither can pay more XP.");
                Assert.Greater(XpTable.HarvestXp(slower.id), XpTable.HarvestXp(faster.id),
                    $"{slower.id} ({CycleSeconds(slower)} s) must pay more XP than {faster.id} ({CycleSeconds(faster)} s).");
            }
        }
    }
}
