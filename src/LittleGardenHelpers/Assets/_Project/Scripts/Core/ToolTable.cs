namespace LGH.Core
{
    /// <summary>The three garden tools. Every profile owns all three at tier 1 from the start.</summary>
    public enum ToolId
    {
        Can,
        Glove,
        Basket
    }

    /// <summary>
    /// docs/TOOLS.md §1 (0ee3850), transcribed: what one tap does at each tool
    /// tier. A tool only changes how many plots or weeds one tap reaches; it
    /// never changes how a plant grows (the tool law, TOOLS.md §4), so nothing
    /// here is read by GrowthSimulator.
    ///
    /// Basket T2's +5 is not here: it is EconomyTable.BasketBonusCoins, paid by
    /// Shop.Sell at the moment of sale.
    /// </summary>
    public static class ToolTable
    {
        /// <summary>"Every plot", not a magic 4.</summary>
        public const int AllPlots = int.MaxValue;

        // Index = tier - 1. Private so no caller can overwrite a designed value.
        private static readonly int[] CanPlots = { 1, 2, AllPlots };
        private static readonly int[] GlovePulls = { 1, 2 };

        public static int MaxTier(ToolId id) => id == ToolId.Can ? CanPlots.Length : GlovePulls.Length;

        /// <summary>Plots one watering tap reaches, the tapped plot included.</summary>
        public static int CanPlotsPerWaterTap(int tier) => CanPlots[Clamp(ToolId.Can, tier) - 1];

        /// <summary>The most weeds one glove tap pulls from the tapped plot.</summary>
        public static int GloveWeedsPerPull(int tier) => GlovePulls[Clamp(ToolId.Glove, tier) - 1];

        /// <summary>A corrupt or hand-edited tier plays safe: below 1 as tier 1, above max as max.</summary>
        public static int Clamp(ToolId id, int savedTier)
        {
            if (savedTier < 1) return 1;
            int max = MaxTier(id);
            return savedTier > max ? max : savedTier;
        }

        /// <summary>
        /// The tier a child's shop purchases add up to. T3 implies T2, so a can
        /// T3 with no record of T2 plays as T3. Null means nothing bought.
        /// </summary>
        public static int TierOf(OwnedTools owned, ToolId id)
        {
            if (owned == null) return 1;

            switch (id)
            {
                case ToolId.Can:
                    if (owned.Owns(EconomyTable.WateringCanT3)) return 3;
                    return owned.Owns(EconomyTable.WateringCanT2) ? 2 : 1;
                case ToolId.Glove:
                    return owned.Owns(EconomyTable.GloveT2) ? 2 : 1;
                case ToolId.Basket:
                    return owned.Owns(EconomyTable.BasketT2) ? 2 : 1;
                default:
                    return 1;
            }
        }
    }
}
