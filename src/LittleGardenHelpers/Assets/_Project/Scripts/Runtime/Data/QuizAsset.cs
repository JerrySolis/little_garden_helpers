using System.Collections.Generic;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// One learning activity: a short lesson to read, then questions about it.
    ///
    /// Lesson and quiz live in the same asset because they are the same
    /// activity to a child - read about watering, then answer about watering.
    /// Teammates author these in the Inspector; no code change adds a quiz.
    /// </summary>
    [CreateAssetMenu(menuName = "Little Garden Helpers/Quiz", fileName = "Quiz_")]
    public class QuizAsset : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id written into save files. Never rename after release.")]
        public string id = "garden-basics";

        public string title = "Garden Basics";

        [Tooltip("Where this lesson sits in the picker, lowest first. Ties are " +
                 "broken by title, so the rows never change order between two " +
                 "machines. Authoring data, not save data - changing it is safe.")]
        public int displayOrder;

        [Header("Lesson")]
        [Tooltip("Shown one page at a time before the questions start. " +
                 "Keep each page to a couple of short sentences.")]
        [TextArea(2, 5)]
        public string[] lessonPages;

        [Header("Questions")]
        [Tooltip("Asked in this order. Give every question an explanation - it " +
                 "is shown after answering, so a wrong answer still teaches.")]
        public List<QuizQuestion> questions = new List<QuizQuestion>();

        /// <summary>Builds a fresh run through this quiz.</summary>
        public QuizSession NewSession() => new QuizSession(id, questions);
    }
}
