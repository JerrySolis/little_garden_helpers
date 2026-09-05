using System.Collections.Generic;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    public class QuizValidatorTests
    {
        private static QuizQuestion SampleQuestion() => new QuizQuestion
        {
            Id = "q-water",
            Prompt = "What do plants need to grow?",
            Choices = new List<string> { "Water and sunlight", "Only darkness", "Nothing at all" },
            CorrectChoiceIndex = 0,
            Explanation = "Plants need water and sunlight to make their own food."
        };

        [Test]
        public void Validate_CorrectChoice_IsMarkedCorrect()
        {
            QuizAnswerResult result = QuizValidator.Validate(SampleQuestion(), 0);

            Assert.IsTrue(result.IsCorrect);
            Assert.AreEqual(0, result.CorrectChoiceIndex);
            Assert.IsNotEmpty(result.Explanation);
        }

        [Test]
        public void Validate_WrongChoice_StillReturnsTheExplanation()
        {
            QuizAnswerResult result = QuizValidator.Validate(SampleQuestion(), 2);

            Assert.IsFalse(result.IsCorrect);
            Assert.IsNotEmpty(result.Explanation);
        }

        [Test]
        public void Validate_OutOfRangeChoice_IsWrongRatherThanThrowing()
        {
            Assert.IsFalse(QuizValidator.Validate(SampleQuestion(), -1).IsCorrect);
            Assert.IsFalse(QuizValidator.Validate(SampleQuestion(), 99).IsCorrect);
        }

        [Test]
        public void Score_CountsOnlyCorrectAnswers()
        {
            var questions = new List<QuizQuestion> { SampleQuestion(), SampleQuestion(), SampleQuestion() };
            var answers = new List<int> { 0, 1, 0 };

            Assert.AreEqual(2, QuizValidator.Score(questions, answers));
        }

        [Test]
        public void Score_WithFewerAnswersThanQuestions_ScoresWhatWasAnswered()
        {
            var questions = new List<QuizQuestion> { SampleQuestion(), SampleQuestion() };
            var answers = new List<int> { 0 };

            Assert.AreEqual(1, QuizValidator.Score(questions, answers));
        }
    }

    public class RewardCalculatorTests
    {
        [Test]
        public void ForHarvest_PaysPointsAndCoins()
        {
            Reward reward = RewardCalculator.ForHarvest();

            Assert.AreEqual(RewardCalculator.PointsPerHarvest, reward.Points);
            Assert.AreEqual(RewardCalculator.CoinsPerHarvest, reward.Coins);
        }

        [Test]
        public void ForQuiz_PerfectRun_AddsTheBonus()
        {
            Reward reward = RewardCalculator.ForQuiz(correctCount: 5, questionCount: 5);

            Assert.AreEqual(5 * RewardCalculator.PointsPerCorrectAnswer + RewardCalculator.PerfectQuizBonus,
                reward.Points);
        }

        [Test]
        public void ForQuiz_PartialRun_StillPaysSomething()
        {
            Reward reward = RewardCalculator.ForQuiz(correctCount: 2, questionCount: 5);

            Assert.AreEqual(2 * RewardCalculator.PointsPerCorrectAnswer, reward.Points);
            Assert.Greater(reward.Points, 0);
        }

        [Test]
        public void ForQuiz_ZeroCorrect_PaysNothingButDoesNotGoNegative()
        {
            Reward reward = RewardCalculator.ForQuiz(correctCount: 0, questionCount: 5);

            Assert.AreEqual(0, reward.Points);
            Assert.AreEqual(0, reward.Coins);
        }

        [Test]
        public void ForQuiz_NonsenseInput_IsClampedInsteadOfExploited()
        {
            Reward reward = RewardCalculator.ForQuiz(correctCount: 999, questionCount: 5);

            Assert.AreEqual(5 * RewardCalculator.PointsPerCorrectAnswer + RewardCalculator.PerfectQuizBonus,
                reward.Points);
            Assert.AreEqual(Reward.None.Points, RewardCalculator.ForQuiz(3, 0).Points);
        }
    }

    public class SaveMigratorTests
    {
        [Test]
        public void Migrate_LegacySaveWithoutVersion_IsBroughtToCurrent()
        {
            var legacy = new SaveData { SchemaVersion = 0 };

            SaveData migrated = SaveMigrator.Migrate(legacy);

            Assert.AreEqual(SaveData.CurrentSchemaVersion, migrated.SchemaVersion);
        }

        [Test]
        public void Migrate_NullCollections_AreReplacedWithEmptyOnes()
        {
            var data = new SaveData
            {
                Plants = null,
                UnlockedAchievementIds = null,
                CompletedLessonIds = null,
                QuizHistory = null
            };

            SaveData migrated = SaveMigrator.Migrate(data);

            Assert.IsNotNull(migrated.Plants);
            Assert.IsNotNull(migrated.UnlockedAchievementIds);
            Assert.IsNotNull(migrated.CompletedLessonIds);
            Assert.IsNotNull(migrated.QuizHistory);
        }
    }
}
