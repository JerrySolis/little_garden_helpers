using System.Collections.Generic;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Which screen the child is looking at.
    ///
    /// Boot lasts only until the garden has finished wiring itself up, and
    /// leads into MainMenu, which is what a launch shows. The game is in
    /// Garden for almost all of its life after that, with Quiz, Badges,
    /// Progress and the menu as panels laid over it.
    ///
    /// Developers, Settings and Market are the panels opened from the menu
    /// rather than from the garden, and therefore the ones whose exits go back
    /// to MainMenu. Settings has one further edge: starting a new garden lands
    /// in Garden. Android Back on Garden goes to MainMenu, which is how a child
    /// reaches the Market to sell what they just picked.
    ///
    /// ProfilePicker ("Who is playing?") comes before the menu on a cold start
    /// with two or more gardeners, and from Settings for Switch gardener and
    /// teacher mode. Its tiles lead to MainMenu; its close disc to Settings.
    /// See docs/UI.md §6.1, §6.9, §6.10, §6.11 and docs/ARCHITECTURE.md §2.2.
    ///
    /// Append new states; never reorder. Nothing serializes a GameState today,
    /// but the values show up in logs and in anything that reads them by
    /// number, and renumbering them silently rewrites that history.
    /// </summary>
    public enum GameState
    {
        Boot,
        Garden,
        Quiz,
        Badges,
        Progress,
        MainMenu,
        Developers,
        Settings,
        Market,
        ProfilePicker,
        Challenge
    }

    /// <summary>
    /// Owns the game's state and its lifecycle: loads the profile, catches
    /// every plant up to the present, drives autosave, and says which screen
    /// the game is on.
    ///
    /// It owns state, not rules. Every rule lives in LGH.Core, which has no
    /// engine reference and is covered by edit-mode tests - this class decides
    /// nothing about growth, scoring or badges, it only asks.
    ///
    /// Screens never open or close each other. They call GoTo, and whatever is
    /// listening reacts, so CurrentState is always the truth about what the
    /// child is looking at.
    /// </summary>
    public class GameManager : MonoBehaviour, IPlantCatalogue
    {
        public static GameManager Instance { get; private set; }

        /// <summary>Frames per second the game asks Android for. See Awake.</summary>
        private const int TargetFrameRate = 60;

        [Tooltip("Optional override. Leave this empty and every Plant Definition " +
                 "under Assets/_Project/Resources/ is used automatically. Fill it " +
                 "only to test the game with a deliberately shorter crop list.")]
        [SerializeField] private PlantDefinitionAsset[] plantCatalogue;

        [Tooltip("Optional override. Leave this empty and the badge catalogue " +
                 "under Assets/_Project/Resources/ is used automatically.")]
        [SerializeField] private AchievementCatalogueAsset achievementsOverride;

        [Tooltip("Seconds between periodic autosaves during play.")]
        [SerializeField] private float autosaveIntervalSeconds = 60f;

        [Tooltip("How many plots the garden has. Passed in by the builder so this " +
                 "and PlotManager's count can never drift; the daily jobs need it " +
                 "to skip a job the garden cannot do (docs/GROWTH.md §7.2).")]
        [SerializeField] private int plotCount = 4;

        private readonly Dictionary<string, PlantDefinition> _definitions = new Dictionary<string, PlantDefinition>();
        private readonly Dictionary<string, PlantDefinitionAsset> _assets = new Dictionary<string, PlantDefinitionAsset>();
        private readonly List<PlantDefinitionAsset> _orderedAssets = new List<PlantDefinitionAsset>();
        private readonly IClock _clock = new SystemClock();
        private AchievementCatalogueAsset _achievements;
        private ProfileSession _profiles;
        private float _timeSinceAutosave;

        /// <summary>
        /// The open gardener. Null only while "Who is playing?" is up on a cold
        /// start with two or more gardeners, or after teacher mode removed the
        /// open one - saving, autosave and catch-up all do nothing until a pick.
        /// </summary>
        public SaveData Profile => _profiles?.Active;

        /// <summary>
        /// Raised after the open gardener is replaced (a pick) or unloaded (it
        /// was removed), with the new profile or null. Anything that caches
        /// something read from the profile must rebind here. docs/UI.md §6.11.
        /// </summary>
        public event System.Action<SaveData> ProfileChanged;

        /// <summary>What the child is looking at right now.</summary>
        public GameState CurrentState { get; private set; } = GameState.Boot;

        /// <summary>
        /// Raised before CurrentState changes, with (from, to). Use this to
        /// tear down what is on screen - CurrentState is still the old value.
        /// </summary>
        public event System.Action<GameState, GameState> StateChanging;

        /// <summary>
        /// Raised after CurrentState changes, with (from, to). Use this to put
        /// the new screen up - CurrentState is already the new value.
        /// </summary>
        public event System.Action<GameState, GameState> StateChanged;

        /// <summary>
        /// Moves the game to another screen. Asking for the state it is already
        /// in does nothing and raises nothing, so a double tap on a button is
        /// harmless.
        ///
        /// Nothing here opens or closes a panel. This raises the events and the
        /// screens react, which is what keeps CurrentState honest: there is no
        /// way to show a panel without the state saying so.
        /// </summary>
        public void GoTo(GameState next)
        {
            if (next == CurrentState) return;

            // The menu is the screen a returning child sees first, so it is
            // where a new day's jobs arrive. Not on every tap: GardenService.Tap
            // has no UTC offset to pass, and a session that genuinely spans
            // local midnight keeps yesterday's jobs until the next launch
            // (docs/GROWTH.md §8.3).
            if (next == GameState.MainMenu) RollOverChallenges();

            GameState previous = CurrentState;
            StateChanging?.Invoke(previous, next);
            CurrentState = next;
            StateChanged?.Invoke(previous, next);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // The generated scene parents this under "--- SYSTEMS ---" so the
            // Hierarchy reads well, but DontDestroyOnLoad silently does nothing
            // for a non-root object. Detach first, keep both.
            transform.SetParent(null, false);
            DontDestroyOnLoad(gameObject);

            // Android defaults to 30 fps when nothing asks for more, so the
            // garden was running at half its budget without anyone choosing
            // that. 60 is the target on a mid tablet; the i3 / 4 GB floor is
            // allowed to fall to 30 and will, because this is a ceiling, not a
            // promise. It costs battery, which is the trade for animation that
            // does not judder.
            Application.targetFrameRate = TargetFrameRate;

            BuildCatalogue();

            // One save per child (docs/PROFILES.md). An old profile.json is
            // imported first. Zero gardeners creates "Gardener" and one opens
            // directly, both caught up here; two or more leave Profile null and
            // GardenScreen puts up "Who is playing?" (UI.md §6.11).
            _profiles = new ProfileSession(new FileSaveStore(), this);
            _profiles.Changed += OnActiveProfileChanged;
            _profiles.ColdStart(_clock.UtcNowUnix);

            // After ColdStart, because the jobs are picked against the garden
            // as it is now - and ColdStart has just caught every plant up, which
            // is what decides whether "Pick a ripe plant" is doable today.
            RollOverChallenges();
        }

        /// <summary>
        /// A pick, a new gardener, or the open one being removed. The new
        /// gardener's day rolls over before anything reads it, so the picker
        /// and the menu never show yesterday's jobs.
        /// </summary>
        private void OnActiveProfileChanged(SaveData profile)
        {
            RollOverChallenges();
            ProfileChanged?.Invoke(profile);
        }

        /// <summary>
        /// Starts today's three jobs if the local day has moved on, and saves
        /// if it did. Does nothing while no gardener is open, and nothing at
        /// all when the clock has moved backwards (docs/GROWTH.md §7.3).
        /// </summary>
        public void RollOverChallenges()
        {
            if (Profile == null) return;
            if (!Challenges.RollOver(Profile, plotCount, _clock.UtcNowUnix, UtcOffsetSeconds)) return;

            SaveNow();
        }

        /// <summary>
        /// The device's offset from UTC, in seconds. LGH.Core stays engine-free,
        /// so it is injected rather than read there. The Philippines has no
        /// daylight saving, so this is one fixed number in practice.
        /// </summary>
        private static int UtcOffsetSeconds
        {
            get
            {
                try
                {
                    return (int)System.TimeZoneInfo.Local.GetUtcOffset(System.DateTime.UtcNow).TotalSeconds;
                }
                catch (System.Exception)
                {
                    // Android's Mono can throw TimeZoneNotFoundException or
                    // InvalidTimeZoneException off a tablet with no zone data.
                    // A device boundary, so it is caught wide and falls back to
                    // the one offset the Philippines ever has.
                    return Challenges.PhilippinesUtcOffsetSeconds;
                }
            }
        }

        /// <summary>Every gardener file on the tablet, readable or not, in picker order.</summary>
        public List<ProfileSummary> ListProfiles() => _profiles.ListProfiles();

        /// <summary>
        /// Opens a gardener: saves the one that was open to its own file, loads
        /// this one, catches its plants up, and raises ProfileChanged. False if
        /// the file will not load; the open gardener then stays open.
        /// </summary>
        public bool SelectProfile(string profileId) => _profiles.Select(profileId, _clock.UtcNowUnix);

        /// <summary>Teacher mode: a new, saved gardener. Null if the tablet is full or the name is invalid.</summary>
        public SaveData CreateProfile(string rawName, string avatarId) =>
            _profiles.Create(rawName, avatarId, _clock.UtcNowUnix);

        /// <summary>Teacher mode: rename a gardener and change their avatar.</summary>
        public bool EditProfile(string profileId, string rawName, string avatarId) =>
            _profiles.Edit(profileId, rawName, avatarId, _clock.UtcNowUnix);

        /// <summary>
        /// Teacher mode: moves a gardener's files to profiles/removed/. Removing
        /// the open gardener unloads it and raises ProfileChanged(null).
        /// </summary>
        public bool RemoveProfile(string profileId) => _profiles.Remove(profileId, _clock.UtcNowUnix);

        /// <summary>
        /// Fills the catalogue from the ResourceSystem, so a crop is added by
        /// creating the asset rather than by remembering to drag it into a
        /// list. The serialized fields stay as a deliberate override for
        /// testing; empty - the normal state - means "use everything found".
        /// </summary>
        private void BuildCatalogue()
        {
            IReadOnlyList<PlantDefinitionAsset> source =
                plantCatalogue != null && plantCatalogue.Length > 0
                    ? (IReadOnlyList<PlantDefinitionAsset>)plantCatalogue
                    : ResourceSystem.AllPlants;

            _achievements = achievementsOverride != null
                ? achievementsOverride
                : ResourceSystem.Achievements;

            if (source.Count == 0)
            {
                Debug.LogError(
                    "[Catalogue] No crops found. Plant Definition assets must live under " +
                    "Assets/_Project/Resources/ for the game to find them.");
            }

            foreach (PlantDefinitionAsset asset in source)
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
            _achievements != null
                ? (IReadOnlyList<AchievementDefinition>)_achievements.achievements
                : System.Array.Empty<AchievementDefinition>();

        /// <summary>
        /// Raised once per badge, the moment it is earned, and once per
        /// level-up with the synthetic definition from <see cref="LevelToast.For"/>.
        /// </summary>
        public event System.Action<AchievementDefinition> AchievementUnlocked;

        /// <summary>
        /// Announces a new level, then any badge the same event earned, and
        /// saves if either changed the profile (docs/LEVELS.md §6.2).
        /// Call after anything that changes the player's stats; it is cheap and
        /// only fires for genuinely new unlocks.
        /// </summary>
        /// <summary>
        /// Raised once per Evaluate that finished at least one of today's jobs,
        /// so the garden can put "Job done!" on the message line. The all-three
        /// bonus rides the badge toast instead and is not repeated here.
        /// </summary>
        public event System.Action<ChallengeOutcome> ChallengeCompleted;

        public void CheckAchievements()
        {
            if (Profile == null) return;
            bool changed = false;

            // Before the badges, not after: challenge_first is a badge on
            // Stats.ChallengesCompleted, and evaluating badges first would leave
            // it locked until the next tap.
            Challenges.Evaluate(Profile, out ChallengeOutcome jobs);
            if (jobs.AnythingHappened)
            {
                changed = true;
                if (jobs.JobsClaimed > 0) ChallengeCompleted?.Invoke(jobs);
                if (jobs.BonusClaimed) AchievementUnlocked?.Invoke(ChallengeCopy.AllThreeToast(jobs));
            }

            // With the economy off there is no level row to show and no XP
            // accrues (LEVELS.md, decisions table, D22). LevelAnnounced is left alone
            // so a migrated child still gets their one "your old work counted"
            // toast in the build where levels exist. A local, not the const,
            // so the other branch is not flagged unreachable.
            bool levelsShown = EconomySettings.EconomyEnabled;
            int level = levelsShown ? LevelToast.ShouldAnnounce(Profile.Xp.Xp, Profile.LevelAnnounced) : 0;
            if (level > 0)
            {
                Profile.LevelAnnounced = level;
                AchievementUnlocked?.Invoke(LevelToast.For(level));
                changed = true;
            }

            if (_achievements != null)
            {
                List<string> newlyUnlocked = AchievementService.Evaluate(Profile, Achievements, CropIds);
                foreach (string id in newlyUnlocked)
                {
                    AchievementDefinition definition = _achievements.Find(id);
                    if (definition != null) AchievementUnlocked?.Invoke(definition);
                }
                if (newlyUnlocked.Count > 0) changed = true;
            }

            if (changed) SaveNow();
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
        public void CatchUpAllPlants() => _profiles?.CatchUp(_clock.UtcNowUnix);

        private void Update()
        {
            _timeSinceAutosave += Time.unscaledDeltaTime;
            if (_timeSinceAutosave < autosaveIntervalSeconds) return;

            _timeSinceAutosave = 0f;
            SaveNow();
        }

        /// <summary>Raised after "Start a new garden" has emptied the plots and saved.</summary>
        public event System.Action GardenReset;

        /// <summary>
        /// Empties every plot and saves at once. Points, badges and everything
        /// else the child has earned stay - GardenService.ResetGarden holds
        /// that rule and its test proves it. Only the open profile's garden, written
        /// to only that profile's file.
        /// </summary>
        public void ResetGarden()
        {
            if (!GardenService.ResetGarden(Profile)) return;

            SaveNow();
            GardenReset?.Invoke();
        }

        /// <summary>Writes the open gardener. Does nothing while nobody is open.</summary>
        public void SaveNow() => _profiles?.Save(_clock.UtcNowUnix);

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
