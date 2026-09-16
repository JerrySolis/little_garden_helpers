using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Drives the garden screen: routes taps into GardenService, keeps the HUD
    /// in step with the profile, shows the "you watered it" line, and reacts to
    /// the game changing state by opening or closing a panel.
    ///
    /// It does not own the plots. PlotManager does - it creates them, redraws
    /// them and reports taps, and this class listens.
    /// </summary>
    public class GardenScreen : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private SeedPicker seedPicker;
        [SerializeField] private PlotManager plotManager;
        [SerializeField] private TMP_Text pointsLabel;
        [SerializeField] private TMP_Text coinsLabel;

        // The card and the line inside it are wired separately rather than
        // reaching from the label up to transform.parent: in a scene built
        // before the card existed, that parent is the UI Canvas, and hiding it
        // two seconds after the first tap would take the whole interface with
        // it - silently, with nothing in the Console.
        [SerializeField] private GameObject messagePanel;
        [SerializeField] private TMP_Text messageLabel;

        [Header("Learning")]
        [SerializeField] private Button learnButton;
        [SerializeField] private QuizScreen quizScreen;
        [SerializeField] private QuizAsset quiz;

        [Header("Badges")]
        [SerializeField] private Button badgesButton;
        [SerializeField] private AchievementsScreen achievementsScreen;
        [SerializeField] private AchievementToast achievementToast;

        [Header("Progress")]
        [SerializeField] private Button progressButton;
        [SerializeField] private ProgressScreen progressScreen;

        [Header("Main menu")]
        [SerializeField] private MainMenuScreen mainMenuScreen;

        [Header("Developers")]
        [Tooltip("The credits card. Opened from the menu, and its exits go " +
                 "back to the menu rather than to the garden.")]
        [SerializeField] private DevelopersScreen developersScreen;

        [Header("Settings")]
        [Tooltip("Mute, Switch gardener, \"Start a new garden\" and the Gardeners " +
                 "hold. Opened from the menu; its exits go back to the menu, and " +
                 "a reset lands in the garden.")]
        [SerializeField] private SettingsScreen settingsScreen;

        [Header("Market")]
        [Tooltip("Sell the harvest, buy tool tiers. Opened from the menu; its " +
                 "exit goes back to the menu. Not built while the economy is off.")]
        [SerializeField] private MarketScreen marketScreen;

        [Header("Daily jobs")]
        [Tooltip("Today's three jobs. Opened from the menu's Today's Jobs row; " +
                 "its close disc goes back to the menu (docs/GROWTH.md §8.2).")]
        [SerializeField] private ChallengeScreen challengeScreen;

        [Header("Gardeners")]
        [Tooltip("\"Who is playing?\" and teacher mode. Opened on a cold start " +
                 "with two or more gardeners, and from Settings.")]
        [SerializeField] private ProfilePickerScreen profilePickerScreen;

        [Tooltip("MarketFx, the Market card's own pooled coins. Ticked here " +
                 "beside the garden's layer so no view has its own Update.")]
        [SerializeField] private FeedbackLayer marketFx;

        [Header("Feedback")]
        [Tooltip("Pooled water drops and flying rewards. Optional: without it " +
                 "the garden still plays, just more quietly.")]
        [SerializeField] private FeedbackLayer feedbackLayer;

        [Tooltip("The butterfly drifting over the world art. Optional.")]
        [SerializeField] private ButterflyDrift butterfly;

        [Header("Timing")]
        [SerializeField] private float messageSeconds = 2f;

        private GameManager _game;
        private float _messageTimer;

        /// <summary>
        /// Jobs finished while a panel was open, waiting for the garden to come
        /// back. Default - nothing claimed - is the empty state, which is what
        /// AnythingHappened already reads.
        /// </summary>
        private ChallengeOutcome _pendingJob;

        private void Start()
        {
            // GameManager loads the profile in Awake, so read it in Start to
            // guarantee it exists no matter which script executes first.
            _game = GameManager.Instance;

            if (_game == null)
            {
                Debug.LogError("[GardenScreen] No GameManager in the scene. Add one, or the garden has no profile to draw.");
                enabled = false;
                return;
            }

            if (_game.Catalogue.Count == 0)
            {
                Debug.LogError("[GardenScreen] GameManager has no crops. Add Plant Definition assets to its Plant Catalogue list.");
                enabled = false;
                return;
            }

            if (seedPicker != null)
            {
                // The cells only. Which one is chosen is the gardener's, and is
                // set in OnProfileChanged once there is a gardener.
                seedPicker.Initialise(_game.Catalogue, "");
                seedPicker.SelectionChanged += OnSeedChanged;
            }

            if (plotManager == null)
            {
                Debug.LogError("[GardenScreen] No PlotManager assigned. The garden has no plots to drive.");
                enabled = false;
                return;
            }

            plotManager.PlotTapped += OnPlotTapped;
            plotManager.Refreshed += RefreshHud;

            // Buttons ask the game to change state; they never open a panel
            // themselves. GardenScreen is the one thing that reacts.
            // Both of these open a panel, so both play the panel sound rather
            // than a tap. One press, one sound - a tap on top of it would just
            // read as a stutter.
            if (learnButton != null)
            {
                learnButton.onClick.RemoveAllListeners();
                learnButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiPanel);
                    _game.GoTo(GameState.Quiz);
                });
            }

            if (badgesButton != null)
            {
                badgesButton.onClick.RemoveAllListeners();
                badgesButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiPanel);
                    _game.GoTo(GameState.Badges);
                });
            }

            if (progressButton != null)
            {
                progressButton.onClick.RemoveAllListeners();
                progressButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiPanel);
                    _game.GoTo(GameState.Progress);
                });
            }

            _game.StateChanged += OnStateChanged;
            _game.GardenReset += OnGardenReset;

            // One subscription for the whole game: whatever earns a badge -
            // gardening or the quiz - is announced the same way.
            if (achievementToast != null) _game.AchievementUnlocked += achievementToast.Show;

            // The daily jobs' only mid-session feedback: the panel is
            // launch-only, so a finished job has to say so where the child is
            // (docs/GROWTH.md §8.2).
            _game.ChallengeCompleted += OnChallengeCompleted;

            _game.ProfileChanged += OnProfileChanged;

            // A hand-built scene with no picker still plays: open the first
            // gardener rather than sit on a garden that belongs to nobody.
            bool selectedHere = false;
            if (_game.Profile == null && profilePickerScreen == null)
            {
                ProfileSummary first = ProfileRoster.OpenWithoutPicker(_game.ListProfiles());
                selectedHere = first != null && _game.SelectProfile(first.ProfileId);
            }

            // At zero or one gardener GameManager opened one in Awake, before
            // anything here was subscribed, so bind to it by hand. At two or
            // more there is nobody yet: the garden behind the picker draws empty
            // soil and a blank HUD until a tile is tapped.
            if (!selectedHere) OnProfileChanged(_game.Profile);

            // Everything is wired, so leave Boot. Done last on purpose: the
            // subscription above has to exist before the first transition, or
            // nothing would be listening to it - which is also why a badge the
            // profile already qualified for can be announced over the menu.
            //
            // The picker comes before the menu, not after it: the menu's chips
            // read the gardener (UI.md §6.11). A scene without a menu wired goes
            // straight to the garden. A hand-built scene still plays.
            if (_game.Profile == null && profilePickerScreen != null) _game.GoTo(GameState.ProfilePicker);
            else _game.GoTo(mainMenuScreen != null ? GameState.MainMenu : GameState.Garden);
        }

        /// <summary>
        /// A different gardener, or none. Everything that read the old one is
        /// rebound: queued toasts are dropped first so child A's badge is not
        /// shown to child B, the seed packet is the new child's own, badges they
        /// already qualify for are caught up, and plots and HUD are redrawn.
        /// docs/UI.md §6.11, "Every way back". A new view that caches anything
        /// from the profile must subscribe to ProfileChanged too.
        /// </summary>
        private void OnProfileChanged(SaveData profile)
        {
            if (achievementToast != null) achievementToast.Clear();

            // Before the CheckAchievements below, not after: one gardener's
            // held line must never reach the next, and that call can claim a
            // job for the gardener arriving. Same reason the toast queue is
            // cleared on the line above.
            _pendingJob = default;

            if (profile == null)
            {
                if (seedPicker != null) seedPicker.ClearSelection();
                RefreshAll();
                return;
            }

            if (seedPicker != null)
            {
                // Restore the seed the child last chose, so the garden opens
                // the way they left it.
                int index = seedPicker.IndexOf(profile.SelectedSeedId);
                seedPicker.Select(index >= 0 ? index : 0, notify: false);
                profile.SelectedSeedId = seedPicker.SelectedId;
            }

            // Catch up badges the profile already qualifies for, so a save made
            // before a badge existed is not stuck locked forever.
            _game.CheckAchievements();

            RefreshAll();
        }

        /// <summary>
        /// The one place panels are opened and closed. Whatever the game moved
        /// away from is hidden, and whatever it moved to is shown.
        /// </summary>
        private void OnStateChanged(GameState previous, GameState next)
        {
            if (previous == GameState.Quiz && quizScreen != null) quizScreen.Hide();
            if (previous == GameState.Badges && achievementsScreen != null) achievementsScreen.Hide();
            if (previous == GameState.Progress && progressScreen != null) progressScreen.Hide();
            if (previous == GameState.MainMenu && mainMenuScreen != null) mainMenuScreen.Hide();
            if (previous == GameState.Developers && developersScreen != null) developersScreen.Hide();
            if (previous == GameState.Settings && settingsScreen != null) settingsScreen.Hide();
            if (previous == GameState.Market && marketScreen != null) marketScreen.Hide();
            if (previous == GameState.ProfilePicker && profilePickerScreen != null) profilePickerScreen.Hide();
            if (previous == GameState.Challenge && challengeScreen != null) challengeScreen.Hide();

            switch (next)
            {
                // A panel that changed the garden must not leave the plots
                // drawing what it deleted. docs/UI.md §6.9.
                case GameState.Garden:
                    RefreshAll();
                    ShowPendingJob();
                    break;
                case GameState.Quiz:
                    OpenQuiz();
                    break;
                case GameState.Badges:
                    OpenBadges();
                    break;
                case GameState.Progress:
                    OpenProgress();
                    break;
                case GameState.MainMenu:
                    OpenMainMenu();
                    break;
                case GameState.Developers:
                    OpenDevelopers();
                    break;
                case GameState.Settings:
                    OpenSettings();
                    break;
                case GameState.Market:
                    OpenMarket();
                    break;
                case GameState.ProfilePicker:
                    OpenProfilePicker();
                    break;
                case GameState.Challenge:
                    OpenChallenges();
                    break;
            }
        }

        private void OnGardenReset()
        {
            // "Start a new garden" is the one message that must not be talked
            // over, and a job finished before the reset is not what the child
            // just asked about.
            _pendingJob = default;

            RefreshAll();
            ShowMessage("Your garden is ready for new seeds!");
        }

        /// <summary>
        /// Says what was earned behind a panel, now that the garden is back.
        /// The message gets its full two seconds because the timer only starts
        /// here, and it is not stale: it names a payout that is still true and
        /// still on the HUD the child is looking at.
        /// </summary>
        private void ShowPendingJob()
        {
            if (!_pendingJob.AnythingHappened) return;

            ShowMessage(ChallengeCopy.JobDone(_pendingJob));
            _pendingJob = default;
        }

        /// <summary>
        /// "Job done! +15 points and 1 coin". The message line, not a toast:
        /// the toast belongs to the third job of the day, which the badge queue
        /// shows on its own.
        ///
        /// A job can finish behind an open panel - the quiz is one of the three
        /// slots, so a quiz_1 day ends exactly that way - and the message line
        /// sits at the bottom of the garden under the panel's dimmer, where its
        /// two seconds run out unread. On the third job the bonus toast still
        /// fires, but on the first or second nothing does and the child is paid
        /// with no feedback at all. So the line is held and shown on the way
        /// back to the garden.
        ///
        /// The HUD is refreshed either way: the counters have to be right the
        /// moment the panel closes, whether or not anything is said.
        /// </summary>
        private void OnChallengeCompleted(ChallengeOutcome outcome)
        {
            if (_game.CurrentState == GameState.Garden) ShowMessage(ChallengeCopy.JobDone(outcome));
            else _pendingJob = _pendingJob.Plus(outcome);

            RefreshHud();
        }

        private void OnSeedChanged(string seedId)
        {
            if (_game.Profile == null) return;

            _game.Profile.SelectedSeedId = seedId;
            _game.SaveNow();
            RefreshAll();
        }

        private void OnPlotTapped(int plotIndex)
        {
            string seedId = seedPicker != null ? seedPicker.SelectedId : _game.Catalogue[0].id;
            bool economyEnabled = EconomySettings.EconomyEnabled;
            TapResult result = GardenService.TapDetailed(_game.Profile, plotIndex, _game, seedId, UtcNow(),
                economyEnabled);
            PlotAction action = result.Action;

            ShowMessage(TapFeedback.Message(result));
            // Once per tap, not per plot: four overlapping splashes on a tablet
            // speaker is noise. docs/TOOLS.md §5.
            AudioManager.Play(SoundForAction(action));
            PlayFeedback(result, plotIndex, economyEnabled);

            if (action != PlotAction.StillGrowing)
            {
                _game.CheckAchievements();

                // A tap is worth persisting immediately. Children close apps by
                // pulling the tablet's power, not by backing out politely.
                _game.SaveNow();
            }

            plotManager.RefreshPlots();
        }

        private void OpenBadges()
        {
            if (achievementsScreen == null)
            {
                Debug.LogError("[GardenScreen] Badges requested but no achievements screen is assigned.");
                _game.GoTo(GameState.Garden);
                return;
            }

            achievementsScreen.Open();
        }

        /// <summary>
        /// The progress panel reads the profile and writes nothing, so unlike
        /// the quiz there is no state to hand it - it takes what GameManager
        /// already holds.
        /// </summary>
        private void OpenProgress()
        {
            if (progressScreen == null)
            {
                Debug.LogError("[GardenScreen] Progress requested but no progress screen is assigned.");
                _game.GoTo(GameState.Garden);
                return;
            }

            progressScreen.Open();
        }

        /// <summary>
        /// The launch screen. Like the progress panel it reads the profile and
        /// writes nothing, so there is no state to hand it.
        /// </summary>
        private void OpenMainMenu()
        {
            if (mainMenuScreen == null)
            {
                Debug.LogError("[GardenScreen] Main menu requested but no main menu screen is assigned.");
                _game.GoTo(GameState.Garden);
                return;
            }

            mainMenuScreen.Open();
        }

        /// <summary>
        /// The credits card. Static content, so like the progress panel and
        /// the menu there is no state to hand it.
        ///
        /// The fallback goes to MainMenu, not Garden: this is only reachable
        /// from the menu, so a child left stranded by a missing panel belongs
        /// back where they tapped.
        /// </summary>
        private void OpenDevelopers()
        {
            if (developersScreen == null)
            {
                Debug.LogError("[GardenScreen] Developers requested but no developers screen is assigned.");
                _game.GoTo(GameState.MainMenu);
                return;
            }

            developersScreen.Open();
        }

        /// <summary>Opened from the menu, so a missing panel falls back to the menu.</summary>
        private void OpenSettings()
        {
            if (settingsScreen == null)
            {
                Debug.LogError("[GardenScreen] Settings requested but no settings screen is assigned.");
                _game.GoTo(GameState.MainMenu);
                return;
            }

            settingsScreen.Open();
        }

        /// <summary>
        /// Opened from the menu, so a missing panel falls back to the menu. With
        /// the economy switched off there is no Market to reach, whatever the
        /// scene holds.
        /// </summary>
        private void OpenMarket()
        {
            if (marketScreen == null || !EconomySettings.EconomyEnabled)
            {
                Debug.LogError("[GardenScreen] Market requested but no market screen is assigned, or the economy is off.");
                _game.GoTo(GameState.MainMenu);
                return;
            }

            marketScreen.Open();
        }

        /// <summary>
        /// Which picker - a cold start, Switch gardener or teacher mode - is
        /// the picker's own to work out from what Settings asked for. Without a
        /// picker Start has already opened a gardener, so the menu is safe.
        /// </summary>
        private void OpenProfilePicker()
        {
            if (profilePickerScreen == null)
            {
                Debug.LogError("[GardenScreen] Profile picker requested but no picker screen is assigned.");
                _game.GoTo(mainMenuScreen != null ? GameState.MainMenu : GameState.Garden);
                return;
            }

            profilePickerScreen.Open();
        }

        /// <summary>
        /// Opened from the menu's Today's Jobs row, so a missing panel falls
        /// back to the menu (docs/GROWTH.md §8.2).
        /// </summary>
        private void OpenChallenges()
        {
            if (challengeScreen == null)
            {
                Debug.LogError("[GardenScreen] Today's Jobs requested but no challenge screen is assigned.");
                _game.GoTo(GameState.MainMenu);
                return;
            }

            challengeScreen.Open();
        }

        private void OnDestroy()
        {
            if (_game == null) return;

            _game.ProfileChanged -= OnProfileChanged;

            if (achievementToast != null) _game.AchievementUnlocked -= achievementToast.Show;
            _game.ChallengeCompleted -= OnChallengeCompleted;
            _game.StateChanged -= OnStateChanged;
            _game.GardenReset -= OnGardenReset;

            if (plotManager != null)
            {
                plotManager.PlotTapped -= OnPlotTapped;
                plotManager.Refreshed -= RefreshHud;
            }
        }

        private void OpenQuiz()
        {
            if (quizScreen == null)
            {
                Debug.LogError("[GardenScreen] Learn requested but there is no quiz screen.");
                _game.GoTo(GameState.Garden);
                return;
            }

            // Every lesson under Resources/, in picker order. QuizScreen shows a
            // chooser when there is more than one and opens straight into the
            // lesson when there is not, so a second quiz asset is reachable the
            // moment it exists - docs/LESSONS.md §6.
            IReadOnlyList<QuizAsset> lessons = ResourceSystem.AllQuizzes;

            if (lessons.Count > 0)
            {
                quizScreen.Open(lessons);
                return;
            }

            // Nothing under Resources/: fall back to the asset the builder wired
            // in, so a hand-built scene still works.
            if (quiz == null)
            {
                Debug.LogError("[GardenScreen] Learn requested but no quiz asset is available.");
                _game.GoTo(GameState.Garden);
                return;
            }

            quizScreen.Open(quiz);
        }

        /// <summary>
        /// The reward for a tap that worked: the plot swells, watering throws
        /// drops, and a harvest sends a coin and a star to the counters they
        /// add to. "Still growing" gets nothing, on purpose - the child should
        /// be able to tell the difference without reading.
        ///
        /// A can that reached several plots splashes every one of them in this
        /// frame, and a glove that pulled two weeds sends two weeds up: the
        /// count is the channel (docs/TOOLS.md §5). Which plots, and how many
        /// weeds, is TapFeedback's decision; this only plays it.
        /// </summary>
        private void PlayFeedback(in TapResult result, int plotIndex, bool economyEnabled)
        {
            if (result.Action == PlotAction.StillGrowing) return;

            GardenPlotView plot = plotManager.PlotAt(plotIndex);
            if (plot == null) return;

            for (int i = 0; i < plotManager.PlotCount; i++)
            {
                if (!TapFeedback.Pops(result, plotIndex, i)) continue;

                GardenPlotView reached = plotManager.PlotAt(i);
                if (reached == null) continue;

                reached.PlayPop();
                if (feedbackLayer != null && TapFeedback.Splashes(result, i))
                {
                    feedbackLayer.PlayDrops(feedbackLayer.ToLocal(reached.transform));
                }
            }

            if (feedbackLayer == null) return;

            switch (result.Action)
            {
                case PlotAction.Harvested:
                    feedbackLayer.PlayHarvest(feedbackLayer.ToLocal(plot.transform));
                    break;
                case PlotAction.Weeded:
                    int weeds = TapFeedback.WeedsToShow(result, economyEnabled);
                    if (weeds == 0) break;
                    feedbackLayer.UseWeedSpriteIfMissing(plot.WeedSprite);
                    feedbackLayer.PlayWeedPull(feedbackLayer.ToLocal(plot.transform), weeds);
                    break;
            }
        }

        private void Update()
        {
            // The growth catch-up and the plot redraw belong to PlotManager;
            // this screen drives the animations that are not owned by a plot,
            // and times how long the message shows.
            float delta = Time.unscaledDeltaTime;

            if (feedbackLayer != null) feedbackLayer.Tick(delta);
            if (marketFx != null) marketFx.Tick(delta);
            if (butterfly != null) butterfly.Tick(delta);

            // Android Back arrives as the Escape key under the Input System.
            // On the garden it goes to the menu - the route to the Market for
            // a child holding a fresh harvest (docs/UI.md §6.10, route (b)).
            // Every other state ignores it: panels keep their own exits.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && _game.CurrentState == GameState.Garden)
            {
                AudioManager.Play(SoundId.UiBack);
                _game.GoTo(GameState.MainMenu);
            }

            if (_messageTimer <= 0f) return;

            _messageTimer -= delta;
            if (_messageTimer > 0f) return;

            if (messageLabel != null) messageLabel.text = "";
            if (messagePanel != null) messagePanel.SetActive(false);
        }

        /// <summary>
        /// Redraws the score. Runs on PlotManager's beat rather than a timer of
        /// its own, so the HUD and the plots never disagree.
        /// </summary>
        private void RefreshHud()
        {
            SaveData profile = _game.Profile;

            // Blank, never the last child's numbers, while nobody is picked.
            if (pointsLabel != null) pointsLabel.text = profile != null ? profile.Points.ToString() : "";
            if (coinsLabel != null) coinsLabel.text = profile != null ? profile.Coins.ToString() : "";
        }

        private void RefreshAll()
        {
            plotManager.RefreshPlots();
            RefreshHud();
        }

        private void ShowMessage(string text)
        {
            if (messageLabel == null) return;

            messageLabel.text = text;
            // The card appearing is itself the feedback; an empty cream bar
            // sitting under the garden permanently would just be clutter.
            if (messagePanel != null) messagePanel.SetActive(true);
            _messageTimer = messageSeconds;
        }

        /// <summary>
        /// The sound a tap earns. Null for "still growing" - nothing happened,
        /// so nothing should be heard.
        /// </summary>
        private static string SoundForAction(PlotAction action)
        {
            switch (action)
            {
                case PlotAction.Planted: return SoundId.Plant;
                case PlotAction.Watered: return SoundId.Water;
                case PlotAction.Weeded: return SoundId.Weed;
                case PlotAction.Harvested: return SoundId.Harvest;
                default: return null;
            }
        }

        private static long UtcNow() => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
