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
        private static readonly List<QuizAsset> OrderedQuizzes = new List<QuizAsset>();

        private static AchievementCatalogueAsset _achievements;
        private static SoundLibrary _sounds;
        private static TipsAsset _tips;
        private static bool _loaded;
        private static int _stepsDone;

        /// <summary>
        /// How many steps the content load is broken into.
        ///
        /// Resources.LoadAll is synchronous - the frame does not return until
        /// it comes back - so a single call cannot be shown as progress. Broken
        /// into steps, a caller can run one per frame and draw a bar between
        /// them. See <see cref="LoadNextStep"/> and docs/UI.md §6.2.
        /// </summary>
        public const int StepCount = 5;

        /// <summary>Content steps finished so far, 0 to <see cref="StepCount"/>.</summary>
        public static int StepsDone => _stepsDone;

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

        /// <summary>
        /// Every lesson, in the order the picker draws them: displayOrder
        /// first, title to break ties. Same shape and same reason as
        /// <see cref="AllPlants"/> - Resources.LoadAll promises no ordering,
        /// and rows swapping places between two tablets looks like a bug.
        /// </summary>
        public static IReadOnlyList<QuizAsset> AllQuizzes
        {
            get { EnsureLoaded(); return OrderedQuizzes; }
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
        /// The "Did you know?" tips, or null if none have been authored.
        ///
        /// The loading screen and the menu's tip board share this one asset
        /// rather than each running its own Resources.Load - which is also why
        /// they can never disagree about which tip is the current one.
        /// </summary>
        public static TipsAsset Tips
        {
            get { EnsureLoaded(); return _tips; }
        }

        /// <summary>
        /// The tip set already loaded, without forcing the rest of the content
        /// to load with it.
        ///
        /// The loading screen is the one caller that wants this, because it is
        /// *driving* the load a step at a time. Asking through <see cref="Tips"/>
        /// finishes the whole load on the spot - exactly right for every other
        /// caller - which would collapse the content phase into frame one and
        /// leave the bar with nothing left to report.
        /// </summary>
        public static TipsAsset LoadedTips => _tips;

        /// <summary>
        /// Loads once. Safe to call from anywhere, as often as you like.
        ///
        /// Finishes whatever <see cref="LoadNextStep"/> has not got to yet, so
        /// a script that asks for a crop while the loading screen is still
        /// stepping gets a complete catalogue rather than a half-filled one.
        /// This is the contract the class comment promises: whichever script
        /// asks first triggers the load, and nothing can read it too early.
        /// </summary>
        public static void EnsureLoaded()
        {
            while (!_loaded) LoadNextStep();
        }

        /// <summary>
        /// Runs the next content step and returns true once they are all done.
        ///
        /// Called once a frame by the loading screen so the bar can move
        /// between two blocking Resources.LoadAll calls. Running it after the
        /// last step is a no-op, so a caller may keep calling it.
        /// </summary>
        public static bool LoadNextStep()
        {
            if (_loaded) return true;

            switch (_stepsDone)
            {
                // Tips first: it is the only piece of content the loading
                // screen itself puts on screen, and it wants it on frame one.
                case 0: _tips = LoadSingle<TipsAsset>("tip set"); break;
                case 1: LoadPlants(); break;
                case 2: LoadQuizzes(); break;
                case 3: _achievements = LoadSingle<AchievementCatalogueAsset>("badge catalogue"); break;

                // Last: 20 clips behind a 12 MB pack, and nothing needs a sound
                // until the child's first tap, which is a whole scene away.
                case 4: _sounds = LoadSingle<SoundLibrary>("sound library"); break;
            }

            _stepsDone++;
            _loaded = _stepsDone >= StepCount;
            return _loaded;
        }

        /// <summary>
        /// Clears and re-reads everything under Resources/, right now.
        /// </summary>
        public static void Reload()
        {
            Unload();
            EnsureLoaded();
        }

        /// <summary>
        /// Forgets everything, so the next read loads it again.
        ///
        /// Runs before any scene object's Awake. It does not load anything any
        /// more - that is the loading screen's job now, under a moving bar -
        /// but it still has to run, because entering Play mode with domain
        /// reload turned off leaves the previous session's contents in place
        /// and the static dictionaries would never be re-read.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Unload()
        {
            Plants.Clear();
            OrderedPlants.Clear();
            Quizzes.Clear();
            OrderedQuizzes.Clear();
            _achievements = null;
            _sounds = null;
            _tips = null;
            _stepsDone = 0;
            _loaded = false;
        }

        private static void LoadPlants()
        {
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
        }

        private static void LoadQuizzes()
        {
            foreach (QuizAsset asset in Resources.LoadAll<QuizAsset>(""))
            {
                if (asset == null || Quizzes.ContainsKey(asset.id)) continue;
                Quizzes[asset.id] = asset;
                OrderedQuizzes.Add(asset);
            }

            OrderedQuizzes.Sort((a, b) =>
            {
                int byOrder = a.displayOrder.CompareTo(b.displayOrder);
                return byOrder != 0 ? byOrder : string.CompareOrdinal(a.title, b.title);
            });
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
                $"{(_sounds != null ? _sounds.Count : 0)} sound(s), " +
                $"{(_tips != null ? _tips.Count : 0)} tip(s).");
#endif
        }
    }
}
