namespace LGH.Core
{
    /// <summary>
    /// Every coin in or out of a profile goes through here: Earn is the only
    /// place coins are added (GardenService.Award and Shop.Sell both call it),
    /// TrySpend the only place they are taken. The lifetime
    /// Stats.CoinsEarned counter is added to in Earn, and nowhere else.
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

        /// <summary>
        /// Adds coins, stopping at <see cref="EconomyTable.WalletCap"/>. Returns
        /// the coins actually added, which is less than asked only at the cap.
        /// A negative amount adds nothing: earning never takes coins away, and
        /// neither does the cap - a balance already above it is left alone.
        /// Stats.CoinsEarned counts only what was actually added.
        /// </summary>
        public static int Earn(SaveData profile, int amount)
        {
            if (profile == null || amount <= 0) return 0;

            int room = EconomyTable.WalletCap - profile.Coins;
            if (room <= 0) return 0;

            int added = amount < room ? amount : room;
            profile.Coins += added;
            profile.Stats.CoinsEarned += added;
            return added;
        }
    }
}
