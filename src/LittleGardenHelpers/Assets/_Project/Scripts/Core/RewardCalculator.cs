using System;

namespace LGH.Core
{
    /// <summary>What the player earned from a single completed activity.</summary>
    public struct Reward
    {
        public int Points;
        public int Coins;

        public static Reward None => new Reward { Points = 0, Coins = 0 };
    }

    /// <summary>
    /// Turns completed activities into points and coins. Kept in one place so
    /// the numbers can be balanced without hunting through gameplay scripts.
    /// </summary>
    public static class RewardCalculator
    {
        public const int PointsPerWatering = 2;
        public const int PointsPerWeedRemoved = 3;
        public const int PointsPerHarvest = 20;
        public const int CoinsPerHarvest = 5;
        public const int PointsPerCorrectAnswer = 5;
        public const int PerfectQuizBonus = 10;

        // Daily jobs: points per docs/GROWTH.md §7.4, coins as repriced by
        // docs/ECONOMY.md E15-E16 (5 a day, not GROWTH's 10). No XP (LEVELS.md §1.2).
        public const int PointsPerChallenge = 15;
        public const int CoinsPerChallenge = 1;
        public const int AllChallengesBonusPoints = 25;
        public const int AllChallengesBonusCoins = 2;

        public static Reward ForChallenge() =>
            new Reward { Points = PointsPerChallenge, Coins = CoinsPerChallenge };

        public static Reward ForAllChallenges() =>
            new Reward { Points = AllChallengesBonusPoints, Coins = AllChallengesBonusCoins };

        public static Reward ForWatering() => new Reward { Points = PointsPerWatering };

        public static Reward ForWeedRemoved() => new Reward { Points = PointsPerWeedRemoved };

        public static Reward ForHarvest() =>
            new Reward { Points = PointsPerHarvest, Coins = CoinsPerHarvest };

        /// <summary>
        /// A harvest that goes into the basket to be sold. It pays no coins,
        /// because the market pays for the crop (docs/ECONOMY.md §2) and paying
        /// at both ends would pay twice. Used only when a basket is passed to
        /// GardenService.Tap, which the garden screen does only while
        /// EconomySettings.EconomyEnabled is on (D22).
        /// </summary>
        public static Reward ForHarvestIntoBasket() => new Reward { Points = PointsPerHarvest, Coins = 0 };

        /// <summary>
        /// Points for a finished quiz. A clean run earns a bonus, but a partly
        /// correct run still pays - children should not leave empty-handed.
        /// </summary>
        public static Reward ForQuiz(int correctCount, int questionCount)
        {
            if (questionCount <= 0) return Reward.None;

            int correct = Clamp(correctCount, questionCount);
            int points = correct * PointsPerCorrectAnswer;
            if (correct == questionCount) points += PerfectQuizBonus;

            return new Reward { Points = points, Coins = correct };
        }

        /// <summary>
        /// Payout for retaking a quiz already completed. Practice should still
        /// be worth something, but not as much as learning it the first time -
        /// otherwise the shortest quiz becomes a coin farm and the garden, which
        /// takes real time to grow, stops being worth playing.
        /// </summary>
        public static Reward ForQuizRepeat(int correctCount, int questionCount)
        {
            if (questionCount <= 0) return Reward.None;

            return new Reward { Points = Clamp(correctCount, questionCount), Coins = 0 };
        }

        private static int Clamp(int correct, int questionCount) =>
            Math.Max(0, Math.Min(correct, questionCount));
    }
}
