using System.Collections.Generic;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Entry point. Loads the profile, catches every plant up to the present,
    /// and owns saving. Drop one on a GameObject in the first scene.
    ///
    /// This is deliberately thin: the rules live in LGH.Core, which has no
    /// engine reference and is covered by edit-mode tests.
    /// </summary>
    public class GameBootstrap : MonoBehaviour, IPlantCatalogue
    {
        public static GameBootstrap Instance { get; private set; }

        [Tooltip("Every crop the game can grow. Drag the PlantDefinition assets here.")]
        [SerializeField] private PlantDefinitionAsset[] plantCatalogue;

        [Tooltip("Every badge that can be earned.")]
        [SerializeField] private AchievementCatalogueAsset achievements;

        [Tooltip("Seconds between periodic autosaves during play.")]
        [SerializeField] private float autosaveIntervalSeconds = 60f;

        private readonly Dictionary<string, PlantDefinition> _definitions = new Dictionary<string, PlantDefinition>();
        private readonly Dictionary<string, PlantDefinitionAsset> _assets = new Dictionary<string, PlantDefinitionAsset>();
        private readonly List<PlantDefinitionAsset> _orderedAssets = new List<PlantDefinitionAsset>();
        private readonly IClock _clock = new SystemClock();
        private FileSaveStore _store;
        private float _timeSinceAutosave;

        public SaveData Profile { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildCatalogue();

            _store = new FileSaveStore();
            Profile = _store.Load() ?? SaveData.NewProfile("Gardener", _clock.UtcNowUnix);

            CatchUpAllPlants();
        }

        private void BuildCatalogue()
        {
            if (plantCatalogue == null) return;

            foreach (PlantDefinitionAsset asset in plantCatalogue)
            {
                if (asset == null) continue;
                if (_definitions.ContainsKey(asset.id))
                {
                    Debug.LogError($"[Catalogue] Duplicate plant id '{asset.id}'. Ids must be unique.");
                    continue;
                }
                _definitions[asset.id] = asset.ToDefinition();
                _assets[asset.id] = asset;
                _orderedAssets.Add(asset);
            }
        }

        public PlantDefinition DefinitionFor(string id)
        {
            _definitions.TryGetValue(id ?? "", out PlantDefinition definition);
            return definition;
        }

        /// <summary>
        /// The authoring asset for a crop, which is where its sprites live.
        /// Plot views need this per plant, not per screen, so a garden of mixed
        /// crops draws each one correctly.
        /// </summary>
        public PlantDefinitionAsset AssetFor(string id)
        {
            _assets.TryGetValue(id ?? "", out PlantDefinitionAsset asset);
            return asset;
        }

        /// <summary>Every crop that can be grown, in the order authored.</summary>
        public IReadOnlyList<PlantDefinitionAsset> Catalogue => _orderedAssets;

        /// <summary>
        /// IPlantCatalogue. Lets LGH.Core look up a plant's own rules without
        /// knowing anything about Unity assets.
        /// </summary>
        public PlantDefinition Get(string id) => DefinitionFor(id);

        /// <summary>Every badge that can be earned, in display order.</summary>
        public IReadOnlyList<AchievementDefinition> Achievements =>
            achievements != null ? achievements.achievements : new List<AchievementDefinition>();

        /// <summary>Raised once per badge, the moment it is earned.</summary>
        public event System.Action<AchievementDefinition> AchievementUnlocked;

        /// <summary>
        /// Awards any badge the profile has just earned and announces it.
        /// Call after anything that changes the player's stats; it is cheap and
        /// only fires for genuinely new unlocks.
        /// </summary>
        public void CheckAchievements()
        {
            if (achievements == null || Profile == null) return;

            List<string> newlyUnlocked = AchievementService.Evaluate(Profile, Achievements, CropIds);
            if (newlyUnlocked.Count == 0) return;

            foreach (string id in newlyUnlocked)
            {
                AchievementDefinition definition = achievements.Find(id);
                if (definition != null) AchievementUnlocked?.Invoke(definition);
            }

            SaveNow();
        }

        /// <summary>Crop ids, for the "harvest every crop" badge.</summary>
        public IReadOnlyList<string> CropIds
        {
            get
            {
                var ids = new List<string>(_orderedAssets.Count);
                foreach (PlantDefinitionAsset asset in _orderedAssets) ids.Add(asset.id);
                return ids;
            }
        }

        /// <summary>
        /// Advances every plant to now. Run on load and whenever the app comes
        /// back to the foreground, which is when a long absence shows up.
        /// </summary>
        public void CatchUpAllPlants()
        {
            long now = _clock.UtcNowUnix;

            foreach (PlantState plant in Profile.Plants)
            {
                PlantDefinition definition = DefinitionFor(plant.DefinitionId);
                if (definition == null)
                {
                    Debug.LogWarning($"[Catalogue] Save references unknown plant '{plant.DefinitionId}'; skipping.");
                    continue;
                }
                GrowthSimulator.Advance(plant, definition, now);
            }
        }

        private void Update()
        {
            _timeSinceAutosave += Time.unscaledDeltaTime;
            if (_timeSinceAutosave < autosaveIntervalSeconds) return;

            _timeSinceAutosave = 0f;
            SaveNow();
        }

        public void SaveNow()
        {
            if (Profile != null) _store.Save(Profile, _clock.UtcNowUnix);
        }

        private void OnApplicationPause(bool paused)
        {
            // Android may kill a backgrounded app without ever calling
            // OnApplicationQuit, so this is the save that actually matters.
            if (paused)
            {
                CatchUpAllPlants();
                SaveNow();
            }
            else
            {
                CatchUpAllPlants();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SaveNow();
        }

        private void OnApplicationQuit()
        {
            CatchUpAllPlants();
            SaveNow();
        }
    }
}
