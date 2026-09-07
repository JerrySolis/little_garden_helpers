using System.Collections.Generic;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Finds every piece of authored content in the game and hands it out by id.
    ///
    /// Anything a teammate drops into Assets/_Project/Resources/ is picked up
    /// automatically - crops, quizzes, the badge catalogue and the sound
    /// library. That is the whole point: adding a fifth vegetable is creating
    /// an asset, not editing a list that somebody has to remember to drag it
    /// into.
    ///
    /// The store is static and self-loading, so it cannot be read too early.
    /// Whichever script asks first triggers the load; every script after that
    /// gets the same populated dictionaries. There is no execution-order
    /// setting to get wrong, and no "did the manager wake up yet" question.
    ///
    /// The ResourceSystem component in the scene is a convenience, not a
    /// requirement - see the class comment on Awake.
    /// </summary>
    public class ResourceSystem : MonoBehaviour
    {
        private static readonly Dictionary<string, PlantDefinitionAsset> Plants =
            new Dictionary<string, PlantDefinitionAsset>();
        private static readonly List<PlantDefinitionAsset> OrderedPlants = new List<PlantDefinitionAsset>();
        private static readonly Dictionary<string, QuizAsset> Quizzes = new Dictionary<string, QuizAsset>();

        private static AchievementCatalogueAsset _achievements;
        private static SoundLibrary _sounds;
        private static bool _loaded;

        /// <summary>
        /// Every crop that can be grown, in the order the seed picker draws
        /// them: displayOrder first, display name to break ties.
        ///
        /// Resources.LoadAll makes no promise about ordering, and the packets
        /// changing places between two machines is exactly the kind of thing
        /// that looks like a bug during a demo. The tie-break keeps the order
        /// total, so two crops left on the default displayOrder still sort
        /// predictably rather than arbitrarily.
        /// </summary>
        public static IReadOnlyList<PlantDefinitionAsset> AllPlants
        {
            get { EnsureLoaded(); return OrderedPlants; }
        }

        public static PlantDefinitionAsset Plant(string id)
        {
            EnsureLoaded();
            Plants.TryGetValue(id ?? "", out PlantDefinitionAsset asset);
            return asset;
        }

        public static QuizAsset Quiz(string id)
        {
            EnsureLoaded();
            Quizzes.TryGetValue(id ?? "", out QuizAsset asset);
            return asset;
        }

        /// <summary>The badge catalogue, or null if none has been authored.</summary>
        public static AchievementCatalogueAsset Achievements
        {
            get { EnsureLoaded(); return _achievements; }
        }

        /// <summary>The sound library, or null if none has been authored.</summary>
        public static SoundLibrary Sounds
        {
            get { EnsureLoaded(); return _sounds; }
        }

        /// <summary>
        /// Loads once. Safe to call from anywhere, as often as you like.
        /// </summary>
        public static void EnsureLoaded()
        {
            if (_loaded) return;
            Reload();
        }

        /// <summary>
        /// Clears and re-reads everything under Resources/.
        ///
        /// Runs before any scene object's Awake, so the first thing to ask for
        /// a crop never waits and never finds an empty catalogue. It clears
        /// first rather than appending, because entering Play mode with domain
        /// reload turned off leaves the previous session's contents in place.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Reload()
        {
            Plants.Clear();
            OrderedPlants.Clear();
            Quizzes.Clear();
            _achievements = null;
            _sounds = null;

            foreach (PlantDefinitionAsset asset in Resources.LoadAll<PlantDefinitionAsset>(""))
            {
                if (asset == null) continue;
                if (Plants.ContainsKey(asset.id))
                {
                    Debug.LogError(
                        $"[ResourceSystem] Two crops share the id '{asset.id}'. Ids go into save files, " +
                        "so they have to be unique. Ignoring the second one.");
                    continue;
                }
                Plants[asset.id] = asset;
                OrderedPlants.Add(asset);
            }

            OrderedPlants.Sort((a, b) =>
            {
                int byOrder = a.displayOrder.CompareTo(b.displayOrder);
                return byOrder != 0 ? byOrder : string.CompareOrdinal(a.displayName, b.displayName);
            });

            foreach (QuizAsset asset in Resources.LoadAll<QuizAsset>(""))
            {
                if (asset == null || Quizzes.ContainsKey(asset.id)) continue;
                Quizzes[asset.id] = asset;
            }

            // One badge catalogue and one sound library. If a second ever turns
            // up it is a mistake, so say so rather than silently picking one.
            _achievements = LoadSingle<AchievementCatalogueAsset>("badge catalogue");
            _sounds = LoadSingle<SoundLibrary>("sound library");

            _loaded = true;
        }

        private static T LoadSingle<T>(string label) where T : Object
        {
            T[] found = Resources.LoadAll<T>("");
            if (found.Length == 0) return null;
            if (found.Length > 1)
            {
                Debug.LogWarning(
                    $"[ResourceSystem] Found {found.Length} assets for the {label}; the game only uses one. " +
                    $"Using '{found[0].name}'. Delete the spare, or move it out of Resources/.");
            }
            return found[0];
        }

        /// <summary>
        /// The component exists so the loader is visible in the Hierarchy under
        /// --- SYSTEMS --- and a teammate can see what it found. Deleting it
        /// would not break the game, because the store above loads itself.
        /// </summary>
        private void Awake()
        {
            EnsureLoaded();
#if UNITY_EDITOR
            Debug.Log(
                $"[ResourceSystem] Loaded {OrderedPlants.Count} crops, {Quizzes.Count} quiz(zes), " +
                $"{(_achievements != null ? 1 : 0)} badge catalogue, " +
                $"{(_sounds != null ? _sounds.Count : 0)} sound(s).");
#endif
        }
    }
}
