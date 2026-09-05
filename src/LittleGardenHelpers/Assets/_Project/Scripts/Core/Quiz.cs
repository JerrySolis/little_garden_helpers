using System;
using System.Collections.Generic;

namespace LGH.Core
{
    [Serializable]
    public class QuizQuestion
    {
        public string Id = "";
        public string Prompt = "";
        public List<string> Choices = new List<string>();
        public int CorrectChoiceIndex;

        /// <summary>Shown after answering, right or wrong, so the quiz teaches.</summary>
        public string Explanation = "";
    }

    public class QuizAnswerResult
    {
        public bool IsCorrect;
        public int CorrectChoiceIndex;
        public string Explanation = "";
    }

    public static class QuizValidator
    {
        public static QuizAnswerResult Validate(QuizQuestion question, int chosenIndex)
        {
            if (question == null) throw new ArgumentNullException(nameof(question));

            bool inRange = chosenIndex >= 0 && chosenIndex < question.Choices.Count;

            return new QuizAnswerResult
            {
                IsCorrect = inRange && chosenIndex == question.CorrectChoiceIndex,
                CorrectChoiceIndex = question.CorrectChoiceIndex,
                Explanation = question.Explanation
            };
        }

        /// <summary>Number correct out of the questions answered.</summary>
        public static int Score(IReadOnlyList<QuizQuestion> questions, IReadOnlyList<int> answers)
        {
            if (questions == null || answers == null) return 0;

            int score = 0;
            int count = Math.Min(questions.Count, answers.Count);
            for (int i = 0; i < count; i++)
            {
                if (Validate(questions[i], answers[i]).IsCorrect) score++;
            }
            return score;
        }
    }
}
