namespace LGH.Core
{
    /// <summary>
    /// The one switch for the shop economy (D22).
    ///
    /// On: a harvest goes into the profile's basket and pays no coins, taps
    /// use the profile's bought tools, and XP accrues on the profile.
    /// Off: exactly the pre-economy game - a harvest pays 5 coins, every tool
    /// is tier 1, no XP. Flipping this to false is the beta-build step.
    ///
    /// A const, read only as an argument to GardenService.Tap and
    /// GardenService.CompleteQuiz. Branching on it in a screen would make the
    /// other branch unreachable and untested; passed as data, both paths stay
    /// in Core where EditMode tests drive them with true and false.
    /// </summary>
    public static class EconomySettings
    {
        public const bool EconomyEnabled = true;
    }
}
