using System.Collections.Generic;
using LGH.Core;
using LGH.Runtime;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// The starter learning content: one lesson and eight questions on the
    /// basics of caring for a garden.
    ///
    /// Written for Filipino elementary pupils in plain English, and tied to the
    /// four crops the art pack ships so the questions match what is growing on
    /// screen. Every question carries an explanation, because the screen shows
    /// it whether the answer was right or wrong - a wrong answer should still
    /// teach something.
    ///
    /// This seeds the asset. Once it exists, teammates edit it in the Inspector.
    /// </summary>
    public static class QuizContent
    {
        public const string AssetPath = "Assets/_Project/Resources/Content/Quiz_GardenBasics.asset";

        public static QuizAsset CreateOrUpdate()
        {
            var quiz = AssetDatabase.LoadAssetAtPath<QuizAsset>(AssetPath);
            bool isNew = quiz == null;
            if (isNew) quiz = ScriptableObject.CreateInstance<QuizAsset>();

            quiz.id = "garden-basics";
            quiz.title = "Garden Basics";

            quiz.lessonPages = new[]
            {
                "Plants are living things, just like us. They need water, sunlight, " +
                "air and healthy soil to grow big and strong.",

                "A seed is small, but a whole plant is hiding inside it. When you " +
                "water a seed and give it sunlight, it wakes up and begins to grow.",

                "Weeds are plants we did not plant. They drink the water and take " +
                "the food from the soil, so our vegetables get less. Pulling weeds " +
                "helps our plants grow.",

                "Plants take time. A tomato does not grow in one day. Caring for it " +
                "a little every day is what makes it ready to harvest."
            };

            // The correct answer deliberately moves around. If it always sat in
            // the same place a child would learn the position instead of the
            // lesson, and the quiz would measure nothing.
            quiz.questions = new List<QuizQuestion>
            {
                Q("q-needs", "What do plants need to grow?",
                    new[] { "Only darkness", "Water, sunlight and soil", "Nothing at all" }, 1,
                    "Plants need water, sunlight, air and healthy soil to grow."),

                Q("q-dry", "The soil in your plot looks dry. What should you do?",
                    new[] { "Water the plant", "Pull the plant out", "Wait for it to dry more" }, 0,
                    "Dry soil means the plant is thirsty. Watering it helps it keep growing."),

                Q("q-weeds", "Why do we pull out weeds?",
                    new[] { "They are a nice colour", "They help the plant grow", "They take water and food from our plants" }, 2,
                    "Weeds drink the water and take the food our vegetables need."),

                Q("q-sun", "Where does a plant get the energy to make its own food?",
                    new[] { "From the moon", "From the sun", "From the wind" }, 1,
                    "Leaves use sunlight to make food for the plant. That is why plants need sun."),

                Q("q-time", "Your tomato is still small. What is the best thing to do?",
                    new[] { "Pull it up to check it", "Give it no water", "Care for it every day and wait" }, 2,
                    "Plants need time. Watering and weeding a little each day is what helps them grow."),

                Q("q-harvest", "When is a vegetable ready to harvest?",
                    new[] { "When it is fully grown and ripe", "As soon as it is planted", "When the leaves first appear" }, 0,
                    "We harvest when the plant is fully grown. Picking too early means less to eat."),

                Q("q-pechay", "Pechay, okra and talong are all examples of what?",
                    new[] { "Kinds of rocks", "Vegetables we can grow and eat", "Types of weather" }, 1,
                    "Pechay, okra and talong (eggplant) are vegetables grown in many Filipino gardens."),

                Q("q-care", "What is the kindest way to treat a growing plant?",
                    new[] { "Step on it", "Forget about it", "Water it, weed it and be patient" }, 2,
                    "Caring for a plant a little every day is how it grows well. Gardening teaches patience.")
            };

            if (isNew) AssetDatabase.CreateAsset(quiz, AssetPath);
            EditorUtility.SetDirty(quiz);
            return quiz;
        }

        private static QuizQuestion Q(string id, string prompt, string[] choices, int correct, string explanation) =>
            new QuizQuestion
            {
                Id = id,
                Prompt = prompt,
                Choices = new List<string>(choices),
                CorrectChoiceIndex = correct,
                Explanation = explanation
            };
    }
}
