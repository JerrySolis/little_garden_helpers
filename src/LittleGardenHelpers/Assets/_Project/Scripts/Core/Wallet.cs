namespace LGH.Core
{
    /// <summary>
    /// Spends coins. GardenService.Award is the only place coins are earned;
    /// this is the only place they are spent.
    ///
    /// A child who cannot afford something has done nothing wrong, so refusal
    /// is a false return, never an exception, and a refused spend changes
    /// nothing. Prices are data (see IShopCatalogue), so a negative cost is
    /// treated as bad data and refused - otherwise one mistyped price would
    /// pay the child for "buying" it.
    /// </summary>
    public static class Wallet
    {
        public static bool CanAfford(SaveData profile, int cost) =>
            profile != null && cost >= 0 && cost <= profile.Coins;

        /// <summary>Deducts <paramref name="cost"/> if affordable. Returns false and changes nothing otherwise.</summary>
        public static bool TrySpend(SaveData profile, int cost)
        {
            if (!CanAfford(profile, cost)) return false;

            profile.Coins -= cost;
            return true;
        }
    }
}
