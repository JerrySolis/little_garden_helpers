using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    /// <summary>
    /// Spending coins. Not being able to afford something is a normal moment
    /// for a child, not an error, so a refused purchase is a false return that
    /// leaves the balance exactly as it was.
    /// </summary>
    public class WalletTests
    {
        private const long T0 = 1_700_000_000L;

        // Fixture values, not design values. Real prices come from docs/ECONOMY.md.
        private const int FixtureBalance = 10;
        private const int FixtureCost = 7;

        private static SaveData ProfileWith(int coins)
        {
            SaveData profile = SaveData.NewProfile("Tester", T0);
            profile.Coins = coins;
            return profile;
        }

        [Test]
        public void TrySpend_Affordable_DeductsAndReturnsTrue()
        {
            SaveData profile = ProfileWith(FixtureBalance);

            bool spent = Wallet.TrySpend(profile, FixtureCost);

            Assert.IsTrue(spent);
            Assert.AreEqual(FixtureBalance - FixtureCost, profile.Coins);
        }

        [Test]
        public void TrySpend_ExactBalance_SpendsToZero()
        {
            SaveData profile = ProfileWith(FixtureCost);

            Assert.IsTrue(Wallet.TrySpend(profile, FixtureCost));
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void TrySpend_CostAboveBalance_RefusesAndChangesNothing()
        {
            SaveData profile = ProfileWith(FixtureCost - 1);
            int pointsBefore = profile.Points;

            bool spent = Wallet.TrySpend(profile, FixtureCost);

            Assert.IsFalse(spent);
            Assert.AreEqual(FixtureCost - 1, profile.Coins);
            Assert.AreEqual(pointsBefore, profile.Points);
        }

        [Test]
        public void TrySpend_ZeroBalance_RefusesAnyPositiveCost()
        {
            SaveData profile = ProfileWith(0);

            Assert.IsFalse(Wallet.TrySpend(profile, 1));
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void TrySpend_FreeItem_SucceedsEvenWithNoCoins()
        {
            // A child with 0 coins must never be locked out of something free.
            SaveData profile = ProfileWith(0);

            Assert.IsTrue(Wallet.TrySpend(profile, 0));
            Assert.AreEqual(0, profile.Coins);
        }

        [Test]
        public void TrySpend_NegativeCost_RefusesRatherThanMintingCoins()
        {
            // A mistyped price in authored data must not become a coin faucet.
            SaveData profile = ProfileWith(FixtureBalance);

            Assert.IsFalse(Wallet.TrySpend(profile, -FixtureCost));
            Assert.AreEqual(FixtureBalance, profile.Coins);
        }

        [Test]
        public void TrySpend_NullProfile_RefusesWithoutThrowing()
        {
            Assert.IsFalse(Wallet.TrySpend(null, FixtureCost));
        }

        [Test]
        public void CanAfford_MatchesTrySpendWithoutSpending()
        {
            SaveData profile = ProfileWith(FixtureBalance);

            Assert.IsTrue(Wallet.CanAfford(profile, FixtureBalance));
            Assert.IsFalse(Wallet.CanAfford(profile, FixtureBalance + 1));
            Assert.IsFalse(Wallet.CanAfford(profile, -1));
            Assert.IsFalse(Wallet.CanAfford(null, 0));
            Assert.AreEqual(FixtureBalance, profile.Coins);
        }

        [Test]
        public void Earn_AddsAndReturnsTheAmount()
        {
            SaveData profile = ProfileWith(FixtureBalance);

            Assert.AreEqual(FixtureCost, Wallet.Earn(profile, FixtureCost));
            Assert.AreEqual(FixtureBalance + FixtureCost, profile.Coins);
        }

        [Test]
        public void Earn_PastTheCap_StopsAtTheCapAndReturnsWhatFit()
        {
            SaveData profile = ProfileWith(EconomyTable.WalletCap - 3);

            Assert.AreEqual(3, Wallet.Earn(profile, FixtureCost));
            Assert.AreEqual(EconomyTable.WalletCap, profile.Coins);
            Assert.AreEqual(0, Wallet.Earn(profile, FixtureCost));
            Assert.AreEqual(EconomyTable.WalletCap, profile.Coins);
        }

        [Test]
        public void Earn_IntMaxValue_NeverOverflows()
        {
            SaveData profile = ProfileWith(FixtureBalance);

            Wallet.Earn(profile, int.MaxValue);

            Assert.AreEqual(EconomyTable.WalletCap, profile.Coins);
        }

        [Test]
        public void Earn_BalanceAlreadyAboveCap_IsNeverTakenAway()
        {
            // Coins a child holds are never confiscated (ECONOMY.md §8), cap or not.
            SaveData profile = ProfileWith(EconomyTable.WalletCap + 5);

            Assert.AreEqual(0, Wallet.Earn(profile, FixtureCost));
            Assert.AreEqual(EconomyTable.WalletCap + 5, profile.Coins);
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Earn_NonPositiveAmount_ChangesNothing(int amount)
        {
            SaveData profile = ProfileWith(FixtureBalance);

            Assert.AreEqual(0, Wallet.Earn(profile, amount));
            Assert.AreEqual(FixtureBalance, profile.Coins);
        }

        [Test]
        public void Earn_NullProfile_ReturnsZeroWithoutThrowing()
        {
            Assert.AreEqual(0, Wallet.Earn(null, FixtureCost));
        }

        /// <summary>ECONOMY.md §11: the lifetime counter is what reached the wallet, and spending never lowers it.</summary>
        [Test]
        public void Earn_AddsToCoinsEarned_OnlyWhatFit_AndSpendingNeverLowersIt()
        {
            SaveData profile = ProfileWith(EconomyTable.WalletCap - 3);

            Wallet.Earn(profile, FixtureCost);
            Assert.AreEqual(3, profile.Stats.CoinsEarned);

            Assert.IsTrue(Wallet.TrySpend(profile, FixtureCost));
            Assert.AreEqual(3, profile.Stats.CoinsEarned);

            Wallet.Earn(profile, FixtureCost);
            Wallet.Earn(profile, -5);
            Assert.AreEqual(3 + FixtureCost, profile.Stats.CoinsEarned);
        }

        [Test]
        public void TrySpend_RepeatedUntilBroke_StopsAtTheLastAffordablePurchase()
        {
            SaveData profile = ProfileWith(FixtureBalance);
            int purchases = 0;

            while (Wallet.TrySpend(profile, FixtureCost / 2)) purchases++;

            Assert.AreEqual(FixtureBalance / (FixtureCost / 2), purchases);
            Assert.AreEqual(FixtureBalance % (FixtureCost / 2), profile.Coins);
        }
    }
}
