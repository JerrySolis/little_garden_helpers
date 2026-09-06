using System;
using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>
    /// One run through a quiz: which question we are on, what has been answered,
    /// and how many were right.
    ///
    /// Questions are asked in the order they are authored. Shuffling is
    /// deliberately not done here - the correct answer is stored as an index, so
    /// shuffling the choices means remapping that index, and getting it wrong
    /// marks right answers wrong. If shuffling is wanted later it belongs in one
    /// place with its own tests.
    /// </summary>
    public class QuizSession
    {
        private readonly List<QuizQuestion> _questions;

        public string QuizId { get; }

        /// <summary>Index of the question on screen.</summary>
        public int CurrentIndex { get; private set; }

        public int CorrectCount { get; private set; }

        /// <summary>True once the last question has been answered.</summary>
        public bool IsComplete { get; private set; }

        /// <summary>
        /// True when the current question has been answered and the child is
        /// looking at the feedback. Guards against a second tap counting twice -
        /// children hammer buttons.
        /// </summary>
        public bool HasAnsweredCurrent { get; private set; }

        public int QuestionCount => _questions.Count;

        public QuizQuestion Current =>
            CurrentIndex >= 0 && CurrentIndex < _questions.Count ? _questions[CurrentIndex] : null;

        public QuizSession(string quizId, IEnumerable<QuizQuestion> questions)
        {
            QuizId = quizId ?? "";
            _questions = new List<QuizQuestion>(questions ?? Array.Empty<QuizQuestion>());

            // An empty quiz is finished before it starts, rather than a screen
            // stuck on a question that does not exist.
            IsComplete = _questions.Count == 0;
        }

        /// <summary>
        /// Answers the current question. Returns null if the quiz is finished or
        /// this question was already answered, so a repeated tap changes nothing.
        /// </summary>
        public QuizAnswerResult Answer(int choiceIndex)
        {
            if (IsComplete || HasAnsweredCurrent) return null;

            QuizQuestion question = Current;
            if (question == null) return null;

            QuizAnswerResult result = QuizValidator.Validate(question, choiceIndex);
            if (result.IsCorrect) CorrectCount++;

            HasAnsweredCurrent = true;

            // Answering the last question ends the quiz; the screen then shows
            // the score rather than another question.
            if (CurrentIndex == _questions.Count - 1) IsComplete = true;

            return result;
        }

        /// <summary>
        /// Moves to the next question. Returns false when there is none, either
        /// because the quiz is over or the current question is unanswered.
        /// </summary>
        public bool Next()
        {
            if (!HasAnsweredCurrent) return false;
            if (CurrentIndex >= _questions.Count - 1) return false;

            CurrentIndex++;
            HasAnsweredCurrent = false;
            return true;
        }

        /// <summary>Human-readable position, e.g. "3 of 8", for the header.</summary>
        public string ProgressLabel() => $"{Math.Min(CurrentIndex + 1, QuestionCount)} of {QuestionCount}";
    }
}
