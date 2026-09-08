using System;
using LGH.Core;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Owns the garden's units - the plots and the plants growing in them.
    ///
    /// A "unit" here is one plot: its soil, the plant in it, its water meter
    /// and its weeds. This class creates them, keeps them drawn correctly, and
    /// reports taps. It decides nothing: GardenService in LGH.Core works out
    /// what a tap does, and GardenScreen applies the result.
    ///
    /// It lives on the GardenGrid object so the units are its own children in
    /// the Hierarchy - click the grid and you are looking at the manager and
    /// the four plots it owns.
    ///
    /// Growth is caught up on one shared timer rather than per plot per frame.
    /// Plants move on a scale of minutes, so twice a second is plenty and costs
    /// almost nothing on a low-end tablet.
    /// </summary>
    public class PlotManager : MonoBehaviour
    {
        [Header("Units")]
        [Tooltip("The plots, in order. The scene builder fills this. Leave it " +
                 "empty and Plot Count plots are spawned from the prefab instead.")]
        [SerializeField] private GardenPlotView[] plots;

        [Tooltip("Used only when Plots above is empty.")]
        [SerializeField] private GameObject plotPrefab;

        [Tooltip("How many plots to spawn when Plots above is empty.")]
        [SerializeField] private int plotCount = 4;

        [Header("Timing")]
        [Tooltip("Seconds between growth catch-ups. Plants change slowly.")]
        [SerializeField] private float refreshIntervalSeconds = 0.5f;

        private GameManager _game;
        private float _timeSinceRefresh;

        /// <summary>Raised when a plot is tapped, with its index.</summary>
        public event Action<int> PlotTapped;

        /// <summary>
        /// Raised after every refresh, so whatever draws the score can update
        /// on the same beat as the plots instead of running its own timer.
        /// </summary>
        public event Action Refreshed;

        public int PlotCount => plots != null ? plots.Length : 0;

        /// <summary>
        /// The plot at this index, or null if there is none. GardenScreen uses
        /// it to play feedback on the plot that was just tapped.
        /// </summary>
        public GardenPlotView PlotAt(int index) =>
            plots != null && index >= 0 && index < plots.Length ? plots[index] : null;

        private void Awake()
        {
            // Spawning and wiring need nothing from GameManager, so they happen
            // here. Reading GameManager.Instance does not - Awake order between
            // two MonoBehaviours is undefined - so that waits for Start.
            EnsurePlots();

            for (int i = 0; i < plots.Length; i++)
            {
                if (plots[i] != null) plots[i].Initialise(i, OnPlotTapped);
            }
        }

        private void Start()
        {
            _game = GameManager.Instance;
            if (_game == null)
            {
                Debug.LogError("[PlotManager] No GameManager in the scene. The garden has no profile to draw.");
                enabled = false;
                return;
            }

            RefreshPlots();
        }

        /// <summary>
        /// Uses the plots the scene already has, or builds them from the
        /// prefab. The scene builder fills the array, so the garden is visible
        /// in the editor without pressing Play; the spawn path is what lets a
        /// hand-built scene, or a different plot count, work anyway.
        /// </summary>
        private void EnsurePlots()
        {
            if (plots != null && plots.Length > 0) return;

            if (plotPrefab == null)
            {
                Debug.LogError("[PlotManager] No plots assigned and no plot prefab to spawn from.");
                plots = Array.Empty<GardenPlotView>();
                return;
            }

            plots = new GardenPlotView[Mathf.Max(0, plotCount)];
            for (int i = 0; i < plots.Length; i++)
            {
                GameObject instance = Instantiate(plotPrefab, transform);
                instance.name = $"GardenPlot_{i}";
                plots[i] = instance.GetComponent<GardenPlotView>();
            }
        }

        private void OnPlotTapped(int plotIndex) => PlotTapped?.Invoke(plotIndex);

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;

            foreach (GardenPlotView plot in plots)
            {
                if (plot != null) plot.TickFeedback(delta);
            }

            _timeSinceRefresh += delta;
            if (_timeSinceRefresh < refreshIntervalSeconds) return;

            _timeSinceRefresh = 0f;
            _game.CatchUpAllPlants();
            RefreshPlots();
        }

        /// <summary>
        /// Redraws every plot from the profile. Call it after anything that
        /// changes the garden.
        /// </summary>
        public void RefreshPlots()
        {
            // Resolved lazily as well as in Start, because GardenScreen.Start
            // may run first and ask for a refresh before this object's Start.
            if (_game == null) _game = GameManager.Instance;
            if (_game == null) return;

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

            Refreshed?.Invoke();
        }
    }
}
