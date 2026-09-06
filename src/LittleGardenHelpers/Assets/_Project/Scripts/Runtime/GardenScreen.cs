using LGH.Core;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Drives the garden: routes taps into GardenService, keeps the plots and
    /// the HUD in step with the profile, and saves whenever something changes.
    ///
    /// Growth is caught up on a shared timer rather than per plot per frame -
    /// plants move on a scale of minutes, so twice a second is plenty and costs
    /// almost nothing on a low-end tablet.
    /// </summary>
    public class GardenScreen : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private SeedPicker seedPicker;
        [SerializeField] private GardenPlotView[] plots;
        [SerializeField] private TMP_Text pointsLabel;
        [SerializeField] private TMP_Text coinsLabel;
        [SerializeField] private TMP_Text messageLabel;

        [Header("Learning")]
        [SerializeField] private Button learnButton;
        [SerializeField] private QuizScreen quizScreen;
        [SerializeField] private QuizAsset quiz;

        [Header("Badges")]
        [SerializeField] private Button badgesButton;
        [SerializeField] private AchievementsScreen achievementsScreen;
        [SerializeField] private AchievementToast achievementToast;

        [Header("Timing")]
        [Tooltip("Seconds between growth catch-ups. Plants change slowly.")]
        [SerializeField] private float refreshIntervalSeconds = 0.5f;
        [SerializeField] private float messageSeconds = 2f;

        private GameBootstrap _game;
        private float _timeSinceRefresh;
        private float _messageTimer;

        private void Start()
        {
            // GameBootstrap loads the profile in Awake, so read it in Start to
            // guarantee it exists no matter which script executes first.
            _game = GameBootstrap.Instance;

            if (_game == null)
            {
                Debug.LogError("[GardenScreen] No GameBootstrap in the scene. Add one, or the garden has no profile to draw.");
                enabled = false;
                return;
            }

            if (_game.Catalogue.Count == 0)
            {
                Debug.LogError("[GardenScreen] GameBootstrap has no crops. Add Plant Definition assets to its Plant Catalogue list.");
                enabled = false;
                return;
            }

            if (seedPicker != null)
            {
                // Restore the seed the child last chose, so the garden opens
                // the way they left it.
                seedPicker.Initialise(_game.Catalogue, _game.Profile.SelectedSeedId);
                seedPicker.SelectionChanged += OnSeedChanged;
                _game.Profile.SelectedSeedId = seedPicker.SelectedId;
            }

            for (int i = 0; i < plots.Length; i++)
            {
                if (plots[i] == null) continue;
                plots[i].Initialise(i, OnPlotTapped);
            }

            if (learnButton != null)
            {
                learnButton.onClick.RemoveAllListeners();
                learnButton.onClick.AddListener(OpenQuiz);
            }

            if (badgesButton != null)
            {
                badgesButton.onClick.RemoveAllListeners();
                badgesButton.onClick.AddListener(OpenBadges);
            }

            // One subscription for the whole game: whatever earns a badge -
            // gardening or the quiz - is announced the same way.
            if (achievementToast != null) _game.AchievementUnlocked += achievementToast.Show;

            // Catch up badges the profile already qualifies for, so a save made
            // before a badge existed is not stuck locked forever.
            _game.CheckAchievements();

            RefreshAll();
        }

        private void OnSeedChanged(string seedId)
        {
            _game.Profile.SelectedSeedId = seedId;
            _game.SaveNow();
            RefreshAll();
        }

        private void OnPlotTapped(int plotIndex)
        {
            string seedId = seedPicker != null ? seedPicker.SelectedId : _game.Catalogue[0].id;
            PlotAction action = GardenService.Tap(_game.Profile, plotIndex, _game, seedId, UtcNow());

            ShowMessage(action);

            if (action != PlotAction.StillGrowing)
            {
                _game.CheckAchievements();

                // A tap is worth persisting immediately. Children close apps by
                // pulling the tablet's power, not by backing out politely.
                _game.SaveNow();
            }

            RefreshAll();
        }

        private void OpenBadges()
        {
            if (achievementsScreen == null)
            {
                Debug.LogError("[GardenScreen] Badges button pressed but no achievements screen is assigned.");
                return;
            }

            achievementsScreen.Open();
        }

        private void OnDestroy()
        {
            if (_game != null && achievementToast != null) _game.AchievementUnlocked -= achievementToast.Show;
        }

        private void OpenQuiz()
        {
            if (quizScreen == null || quiz == null)
            {
                Debug.LogError("[GardenScreen] Learn button pressed but no quiz screen or quiz asset is assigned.");
                return;
            }

            quizScreen.Open(quiz);
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;

            foreach (GardenPlotView plot in plots)
            {
                if (plot != null) plot.TickFeedback(delta);
            }

            if (_messageTimer > 0f)
            {
                _messageTimer -= delta;
                if (_messageTimer <= 0f && messageLabel != null) messageLabel.text = "";
            }

            _timeSinceRefresh += delta;
            if (_timeSinceRefresh < refreshIntervalSeconds) return;

            _timeSinceRefresh = 0f;
            _game.CatchUpAllPlants();
            RefreshAll();
        }

        private void RefreshAll()
        {
            SaveData profile = _game.Profile;

            for (int i = 0; i < plots.Length; i++)
            {
                if (plots[i] == null) continue;

                PlantState plant = GardenService.PlantAt(profile, i);
                PlotAction next = GardenService.NextAction(profile, i, _game);

                // Each plot draws its own crop, so a garden of four different
                // vegetables looks like four different vegetables.
                PlantDefinitionAsset asset = plant != null ? _game.AssetFor(plant.DefinitionId) : null;
                plots[i].Refresh(plant, asset, next);
            }

            if (pointsLabel != null) pointsLabel.text = profile.Points.ToString();
            if (coinsLabel != null) coinsLabel.text = profile.Coins.ToString();
        }

        private void ShowMessage(PlotAction action)
        {
            if (messageLabel == null) return;

            messageLabel.text = MessageFor(action);
            _messageTimer = messageSeconds;
        }

        /// <summary>
        /// Short, warm, and past tense so the child reads what just happened.
        /// "Still growing" is encouragement, not an error.
        /// </summary>
        private string MessageFor(PlotAction action)
        {
            switch (action)
            {
                case PlotAction.Planted: return "You planted a seed!";
                case PlotAction.Watered: return "Nice watering!";
                case PlotAction.Weeded: return "Weed pulled!";
                case PlotAction.Harvested: return "Harvested! Well done!";
                default: return "It is still growing. Come back soon!";
            }
        }

        private static long UtcNow() => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
