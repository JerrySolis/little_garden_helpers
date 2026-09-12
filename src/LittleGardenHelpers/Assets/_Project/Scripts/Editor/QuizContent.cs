using System.Collections.Generic;
using LGH.Core;
using LGH.Runtime;
using UnityEditor;
using UnityEngine;

namespace LGH.EditorTools
{
    /// <summary>
    /// The starter learning content: three lessons of four pages and eight
    /// questions each, on the basics of caring for a garden, the four crops the
    /// art pack ships, and the growth cycle the simulation actually runs.
    ///
    /// Written for Filipino elementary pupils in plain English and tied to what
    /// is growing on screen. Every question carries an explanation, because the
    /// screen shows it whether the answer was right or wrong - a wrong answer
    /// should still teach something. Every string here is docs/LESSONS.md §2-§3
    /// verbatim; they were written to a measured string budget (§5), so change
    /// the document first and this file second.
    ///
    /// THREE IS THE CEILING, AND A FOURTH LESSON IS NOT A CONTENT EDIT.
    /// The picker is the learning panel's three answer rows wearing a different
    /// hat (docs/UI.md §6.8), so a fourth lesson is authored, imported, loaded -
    /// and unreachable. It needs a ScrollRect on that panel first; QuizScreen
    /// logs a loud error rather than silently hiding one. docs/LESSONS.md §1.
    ///
    /// This seeds the assets. Once they exist, teammates edit them in the
    /// Inspector - but a rebuild overwrites that, so lasting edits come here.
    /// </summary>
    public static class QuizContent
    {
        private const string Folder = "Assets/_Project/Resources/Content";

        public const string AssetPath = Folder + "/Quiz_GardenBasics.asset";
        public const string CropsAssetPath = Folder + "/Quiz_GardenCrops.asset";
        public const string SeedToHarvestAssetPath = Folder + "/Quiz_SeedToHarvest.asset";

        /// <summary>
        /// Creates or updates every lesson, in picker order. The first entry is
        /// Garden Basics, which is what a caller wanting "the" quiz means.
        /// </summary>
        public static QuizAsset[] CreateAll() => new[]
        {
            CreateOrUpdate(),
            CreateCrops(),
            CreateSeedToHarvest()
        };

        public static QuizAsset CreateOrUpdate()
        {
            QuizAsset quiz = LoadOrCreate(AssetPath);

            quiz.id = "garden-basics";
            quiz.title = "Garden Basics";
            quiz.displayOrder = 0;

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
            // lesson, and the quiz would measure nothing. The three lessons use
            // three different sequences - docs/LESSONS.md §1.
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

            return Save(quiz, AssetPath);
        }

        // ---------------------------------------------------------------------
        // Lesson 2 - the four crops the art pack ships and the seed picker offers.
        // Facts and their hedges: docs/LESSONS.md §4.
        // ---------------------------------------------------------------------
        public static QuizAsset CreateCrops()
        {
            QuizAsset quiz = LoadOrCreate(CropsAssetPath);

            quiz.id = "garden-crops";
            quiz.title = "Our Four Vegetables";
            quiz.displayOrder = 1;

            quiz.lessonPages = new[]
            {
                "Our garden grows four vegetables: tomato, eggplant, okra and pechay. " +
                "Many Filipino families grow all four at home.",

                "A tomato starts out green. It turns red when it is ripe. A tomato plant " +
                "needs plenty of sun. We eat the red fruit.",

                "Eggplant is called talong. Its fruit is long, purple and shiny. Okra " +
                "grows green pods. We pick okra while the pods are still small.",

                "Pechay is a leafy vegetable. We eat its green leaves and white stalks. " +
                "It grows fastest of the four. It is ready in about one month."
            };

            quiz.questions = new List<QuizQuestion>
            {
                Q("c-tomato", "Which vegetable turns from green to red?",
                    new[] { "Pechay", "Tomato", "Okra" }, 1,
                    "A tomato is green first. It turns red when it is ripe."),

                Q("c-talong", "What is the Filipino name for eggplant?",
                    new[] { "Okra", "Pechay", "Talong" }, 2,
                    "Eggplant is called talong. Its fruit is long and purple."),

                Q("c-pechay-part", "Which part of pechay do we eat?",
                    new[] { "The leaves and stalks", "The roots", "The seeds" }, 0,
                    "Pechay is leafy. We eat its green leaves and white stalks."),

                Q("c-okra-pick", "When is okra best to pick?",
                    new[] { "When it is very long", "When it turns brown", "When the pod is still small" }, 2,
                    "Small okra pods are soft to eat. Big ones get tough."),

                Q("c-fastest", "Which of these is ready to eat first?",
                    new[] { "Eggplant", "Pechay", "Tomato" }, 1,
                    "Pechay is ready in about one month. The others take longer."),

                Q("c-talong-colour", "What colour is the talong in our garden?",
                    new[] { "Purple", "Orange", "Blue" }, 0,
                    "The talong in our garden is deep purple and shiny."),

                Q("c-okra-pod", "Which vegetable gives us a green pod?",
                    new[] { "Pechay", "Okra", "Tomato" }, 1,
                    "The green okra pod grows after its flower falls off."),

                Q("c-why", "Why is it good to grow vegetables at home?",
                    new[] { "They cost more money", "They take a long time", "We get fresh, healthy food" }, 2,
                    "Food from your own garden is fresh, healthy and cheap.")
            };

            return Save(quiz, CropsAssetPath);
        }

        // ---------------------------------------------------------------------
        // Lesson 3 - the four growth stages the simulation runs, and the rule it
        // enforces: growth accrues only while watered and below the weed stall.
        // Questions 5, 6 and 8 ask the child to predict GrowthSimulator.
        // ---------------------------------------------------------------------
        public static QuizAsset CreateSeedToHarvest()
        {
            QuizAsset quiz = LoadOrCreate(SeedToHarvestAssetPath);

            quiz.id = "seed-to-harvest";
            quiz.title = "From Seed to Harvest";
            quiz.displayOrder = 2;

            quiz.lessonPages = new[]
            {
                "Every plant grows in four steps: seed, sprout, leafy plant, and ripe. " +
                "Watch your plot and you will see all four.",

                "A seed is asleep. Water and warm soil wake it up. A small sprout pushes " +
                "out of the ground and opens its first leaves.",

                "A plant only grows while it has water and no weeds. Dry soil or too many " +
                "weeds make it stop and wait for you.",

                "When the food is ripe it is ready to pick. Pick it gently. On some " +
                "plants, picking the ripe food helps new food grow."
            };

            quiz.questions = new List<QuizQuestion>
            {
                Q("s-first", "What comes first when a plant grows?",
                    new[] { "A seed", "A ripe fruit", "Many leaves" }, 0,
                    "Every plant begins as a seed. The seed grows into a sprout."),

                Q("s-wake", "What wakes a sleeping seed up?",
                    new[] { "A loud noise", "Cold ice", "Water and warm soil" }, 2,
                    "A seed wakes up when the soil is warm and you give it water."),

                Q("s-sprout", "What is a sprout?",
                    new[] { "A weed", "A baby plant with new leaves", "A ripe fruit" }, 1,
                    "A sprout is a baby plant. Its first small leaves have opened."),

                Q("s-leaves", "What do the leaves do for the plant?",
                    new[] { "They make food from sunlight", "They hold the water", "They keep the weeds away" }, 0,
                    "Leaves catch sunlight and turn it into food for the plant."),

                Q("s-dry", "Your plant is dry. Does it keep growing?",
                    new[] { "Yes, it grows faster", "Yes, it grows the same", "No, it waits for water" }, 2,
                    "A plant only grows while it has water. Dry soil makes it wait."),

                Q("s-weeds", "Too many weeds are growing in your plot. What happens?",
                    new[] { "The plant grows faster", "The plant stops growing", "Nothing changes" }, 1,
                    "Weeds take the water and the food. Your plant stops growing."),

                Q("s-pick", "What should you do with ripe food in your garden?",
                    new[] { "Leave it on the plant", "Pull the whole plant out", "Pick it gently" }, 2,
                    "Pick ripe food gently. On some plants, more food then grows."),

                Q("s-care", "You watered and weeded your plot today. What happens next?",
                    new[] { "Your plant keeps growing", "Your plant stops", "Your plant turns into a weed" }, 0,
                    "Watering and weeding are what let a plant keep growing.")
            };

            return Save(quiz, SeedToHarvestAssetPath);
        }

        private static QuizAsset LoadOrCreate(string assetPath)
        {
            QuizAsset quiz = AssetDatabase.LoadAssetAtPath<QuizAsset>(assetPath);
            return quiz != null ? quiz : ScriptableObject.CreateInstance<QuizAsset>();
        }

        private static QuizAsset Save(QuizAsset quiz, string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<QuizAsset>(assetPath) == null)
            {
                AssetDatabase.CreateAsset(quiz, assetPath);
            }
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
