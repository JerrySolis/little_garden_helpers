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
    public class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }

        [Tooltip("Every crop the game can grow. Drag the PlantDefinition assets here.")]
        [SerializeField] private PlantDefinitionAsset[] plantCatalogue;

        [Tooltip("Seconds between periodic autosaves during play.")]
        [SerializeField] private float autosaveIntervalSeconds = 60f;

        private readonly Dictionary<string, PlantDefinition> _definitions = new Dictionary<string, PlantDefinition>();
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
            }
        }

        public PlantDefinition DefinitionFor(string id)
        {
            _definitions.TryGetValue(id ?? "", out PlantDefinition definition);
            return definition;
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
