using System.Collections.Generic;
using LGH.Core;
using NUnit.Framework;

namespace LGH.Tests
{
    public class QuizSessionTests
    {
        private const long T0 = 1_700_000_000L;

        private static QuizQuestion Question(string id, int correct) => new QuizQuestion
        {
            Id = id,
            Prompt = "Question " + id,
            Choices = new List<string> { "A", "B", "C" },
            CorrectChoiceIndex = correct,
            Explanation = "Because " + id
        };

        private static QuizSession ThreeQuestions() => new QuizSession("garden-basics", new[]
        {
            Question("q1", 0),
            Question("q2", 1),
            Question("q3", 2)
        });

        [Test]
        public void NewSession_StartsOnTheFirstQuestion()
        {
            QuizSession session = ThreeQuestions();

            Assert.AreEqual(0, session.CurrentIndex);
            Assert.AreEqual(3, session.QuestionCount);
            Assert.AreEqual(0, session.CorrectCount);
            Assert.IsFalse(session.IsComplete);
            Assert.IsFalse(session.HasAnsweredCurrent);
            Assert.AreEqual("q1", session.Current.Id);
        }

        [Test]
        public void EmptyQuiz_IsCompleteImmediately()
        {
            var session = new QuizSession("empty", new QuizQuestion[0]);

            Assert.IsTrue(session.IsComplete);
            Assert.IsNull(session.Current);
            Assert.IsNull(session.Answer(0));
        }

        [Test]
        public void Answer_CorrectChoice_CountsOnce()
        {
            QuizSession session = ThreeQuestions();

            QuizAnswerResult result = session.Answer(0);

            Assert.IsNotNull(result);
            Assert.IsTrue(result.IsCorrect);
            Assert.AreEqual(1, session.CorrectCount);
            Assert.IsTrue(session.HasAnsweredCurrent);
        }

        [Test]
        public void Answer_Twice_IsIgnoredSoHammeringCannotFarmPoints()
        {
            QuizSession session = ThreeQuestions();
            session.Answer(0);

            QuizAnswerResult second = session.Answer(0);

            Assert.IsNull(second);
            Assert.AreEqual(1, session.CorrectCount);
        }

        [Test]
        public void Answer_WrongChoice_DoesNotCountButStillExplains()
        {
            QuizSession session = ThreeQuestions();

            QuizAnswerResult result = session.Answer(2);

            Assert.IsFalse(result.IsCorrect);
            Assert.AreEqual(0, result.CorrectChoiceIndex);
            Assert.IsNotEmpty(result.Explanation);
            Assert.AreEqual(0, session.CorrectCount);
        }

        [Test]
        public void Next_RequiresTheCurrentQuestionToBeAnswered()
        {
            QuizSession session = ThreeQuestions();

            Assert.IsFalse(session.Next());
            Assert.AreEqual(0, session.CurrentIndex);

            session.Answer(0);
            Assert.IsTrue(session.Next());
            Assert.AreEqual(1, session.CurrentIndex);
            Assert.IsFalse(session.HasAnsweredCurrent);
        }

        [Test]
        public void AnsweringTheLastQuestion_CompletesTheQuiz()
        {
            QuizSession session = ThreeQuestions();

            session.Answer(0);
            session.Next();
            session.Answer(1);
            session.Next();
            session.Answer(2);

            Assert.IsTrue(session.IsComplete);
            Assert.AreEqual(3, session.CorrectCount);
            Assert.IsFalse(session.Next());
        }

        [Test]
        public void MixedRun_ScoresOnlyTheCorrectAnswers()
        {
            QuizSession session = ThreeQuestions();

            session.Answer(0); // right
            session.Next();
            session.Answer(0); // wrong, q2 wants 1
            session.Next();
            session.Answer(2); // right

            Assert.AreEqual(2, session.CorrectCount);
            Assert.IsTrue(session.IsComplete);
        }

        [Test]
        public void ProgressLabel_ReadsNaturally()
        {
            QuizSession session = ThreeQuestions();
            Assert.AreEqual("1 of 3", session.ProgressLabel());

            session.Answer(0);
            session.Next();
            Assert.AreEqual("2 of 3", session.ProgressLabel());
        }
    }

    public class QuizRewardTests
    {
        private const long T0 = 1_700_000_000L;

        private static SaveData NewProfile() => SaveData.NewProfile("Tester", T0);

        [Test]
        public void FirstCompletion_PaysInFull()
        {
            SaveData profile = NewProfile();

            Reward reward = GardenService.CompleteQuiz(profile, "basics", 3, 3, T0);

            Assert.AreEqual(3 * RewardCalculator.PointsPerCorrectAnswer + RewardCalculator.PerfectQuizBonus,
                reward.Points);
            Assert.AreEqual(3, reward.Coins);
            Assert.AreEqual(reward.Points, profile.Points);
        }

        [Test]
        public void Retake_PaysLessAndNoCoins()
        {
            SaveData profile = NewProfile();
            GardenService.CompleteQuiz(profile, "basics", 3, 3, T0);
            int afterFirst = profile.Points;

            Reward repeat = GardenService.CompleteQuiz(profile, "basics", 3, 3, T0 + 60);

            Assert.AreEqual(3, repeat.Points);
            Assert.AreEqual(0, repeat.Coins);
            Assert.AreEqual(afterFirst + 3, profile.Points);
            Assert.AreEqual(2, profile.QuizHistory.Count);
        }

        [Test]
        public void ADifferentQuiz_StillPaysInFull()
        {
            SaveData profile = NewProfile();
            GardenService.CompleteQuiz(profile, "basics", 3, 3, T0);

            Reward other = GardenService.CompleteQuiz(profile, "water-wise", 2, 2, T0 + 60);

            Assert.AreEqual(2 * RewardCalculator.PointsPerCorrectAnswer + RewardCalculator.PerfectQuizBonus,
                other.Points);
            Assert.AreEqual(2, other.Coins);
        }

        [Test]
        public void HasCompletedQuiz_ReflectsHistory()
        {
            SaveData profile = NewProfile();

            Assert.IsFalse(GardenService.HasCompletedQuiz(profile, "basics"));
            GardenService.CompleteQuiz(profile, "basics", 1, 3, T0);
            Assert.IsTrue(GardenService.HasCompletedQuiz(profile, "basics"));
            Assert.IsFalse(GardenService.HasCompletedQuiz(profile, "other"));
        }

        [Test]
        public void CompleteLesson_IsRecordedOnce()
        {
            SaveData profile = NewProfile();

            Assert.IsTrue(GardenService.CompleteLesson(profile, "basics"));
            Assert.IsFalse(GardenService.CompleteLesson(profile, "basics"));
            Assert.AreEqual(1, profile.CompletedLessonIds.Count);
        }
    }
}
