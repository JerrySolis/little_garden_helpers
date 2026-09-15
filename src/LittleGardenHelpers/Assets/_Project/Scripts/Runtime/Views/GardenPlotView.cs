using System;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// One garden plot on screen.
    ///
    /// Purely a display: it never decides what a tap means, it reports the tap
    /// and redraws whatever state it is handed. All the deciding happens in
    /// LGH.Core.GardenService, which is unit-tested.
    ///
    /// It has no Update of its own - PlotManager ticks every plot on a shared
    /// timer, so a garden of twenty plots still costs one Update.
    /// </summary>
    public class GardenPlotView : MonoBehaviour
    {
        // One full cycle of a sine wave. Kept as a constant so the pulse below
        // can count in cycles (0..1) instead of radians, which makes wrapping
        // the timer a plain subtraction.
        private const float Tau = 6.2831853f;

        [Header("Wiring")]
        [SerializeField] private Button button;
        [SerializeField] private Image soilImage;
        [SerializeField] private Image dryOverlay;
        [SerializeField] private Image holeImage;
        [SerializeField] private Image weedImage;
        [SerializeField] private Image plantImage;
        [SerializeField] private Image hintIcon;

        // The meter and the weed chip are each a wrapper with a child that
        // carries the value. Both the wrapper and the child are wired here,
        // rather than reaching from the child up to transform.parent, so this
        // view never depends on a hierarchy shape only the scene generator
        // knows about. Hiding the wrong level is silent and looks like the
        // whole plot - or the whole canvas - disappearing.
        [SerializeField] private GameObject waterMeter;
        [SerializeField] private Image waterFill;
        [SerializeField] private GameObject weedBadge;
        [SerializeField] private TMP_Text weedLabel;

        [Header("Hints")]
        [Tooltip("Icon shown for the action the next tap will perform, indexed " +
                 "by PlotAction: StillGrowing, Planted, Watered, Weeded, Harvested.")]
        [SerializeField] private Sprite[] hintSprites;

        [Header("Weeds")]
        [Tooltip("Shown for one or two weeds.")]
        [SerializeField] private Sprite weedSprite;
        [SerializeField] private Vector2 weedSize = new Vector2(170, 170);

        [Tooltip("Shown once the plot has this many weeds or more. It is drawn " +
                 "larger than the single weed, so a neglected plot reads as " +
                 "worse at a glance and not merely different.")]
        [SerializeField] private Sprite weedPatchSprite;
        [SerializeField] private Vector2 weedPatchSize = new Vector2(300, 300);
        [SerializeField] private int weedPatchThreshold = 3;

        [Header("Feedback")]
        [SerializeField] private float pressScale = 0.92f;
        [SerializeField] private float pressRecoverySeconds = 0.12f;

        [Tooltip("How far the plot swells when an action succeeds: 0.15 is the " +
                 "1 -> 1.15 -> 1 pop.")]
        [SerializeField] private float popAmount = 0.15f;
        [SerializeField] private float popSeconds = 0.22f;

        [Tooltip("Idle breathing on the hint icon, in cycles per second. This " +
                 "is what makes a child notice the plot is waiting for them.")]
        [SerializeField] private float hintPulseHz = 1.1f;
        [SerializeField] private float hintPulseAmount = 0.1f;

        private int _plotIndex;
        private Action<int> _onTap;
        private float _pressTimer;
        private float _popTimer;

        // Counts whole pulse cycles, wrapped at 1. The offset staggers the four
        // plots so they breathe out of step, which reads as alive rather than
        // as a machine.
        private float _pulseCycles;
        private float _pulsePhase;

        // The last values written to a transform. Writing a transform marks it
        // dirty and forces the canvas to re-batch, so an unchanged value is
        // never written back.
        private float _appliedScale = 1f;
        private float _appliedHintScale = 1f;
        private float _dryness;

        private RectTransform _rect;
        private RectTransform _hintRect;
        private CanvasRenderer _dryRenderer;

        public int PlotIndex => _plotIndex;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            if (hintIcon != null) _hintRect = hintIcon.rectTransform;
            if (dryOverlay != null) _dryRenderer = dryOverlay.canvasRenderer;
        }

        public void Initialise(int plotIndex, Action<int> onTap)
        {
            _plotIndex = plotIndex;
            _onTap = onTap;
            _pulsePhase = plotIndex * 0.27f;

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(HandleClick);
            }
        }

        private void HandleClick()
        {
            _pressTimer = pressRecoverySeconds;
            _onTap?.Invoke(_plotIndex);
        }

        /// <summary>
        /// Swells the plot once. GardenScreen calls this only when a tap
        /// actually did something, so "nothing happened" stays silent.
        /// </summary>
        public void PlayPop() => _popTimer = popSeconds;

        /// <summary>The single-weed sprite, lent to FeedbackLayer for the pulled-weed particle.</summary>
        public Sprite WeedSprite => weedSprite;

        /// <summary>
        /// Redraws the plot. <paramref name="plant"/> is null for an empty plot.
        /// </summary>
        public void Refresh(PlantState plant, PlantDefinitionAsset crop, PlotAction nextAction)
        {
            bool hasPlant = plant != null;

            if (plantImage != null)
            {
                plantImage.enabled = hasPlant;
                if (hasPlant && crop != null) plantImage.sprite = crop.SpriteForStage(plant.StageIndex);
            }

            // The planting hole is the invitation to tap an empty plot, so it
            // shows exactly when the next tap will plant something.
            if (holeImage != null) holeImage.enabled = !hasPlant && nextAction == PlotAction.Planted;

            // The meter is meaningless on bare soil, so hide it entirely rather
            // than showing an empty bar the child might try to fill.
            if (waterMeter != null) waterMeter.SetActive(hasPlant);
            if (waterFill != null && hasPlant) waterFill.fillAmount = Mathf.Clamp01(plant.WaterLevel01);

            RefreshWeeds(plant, hasPlant);
            RefreshHint(nextAction);
            RefreshDryness(plant, hasPlant);
        }

        /// <summary>
        /// Weeds are drawn twice over: the sprite is what a child reads, the
        /// number is what a teacher reads. One weed or two is a single weed
        /// sprite; three or more is the overgrown patch.
        /// </summary>
        private void RefreshWeeds(PlantState plant, bool hasPlant)
        {
            int weeds = hasPlant ? plant.WeedCount : 0;
            bool weedy = weeds > 0;

            // The label lives inside a cream chip - a green number on bare soil
            // is 1.28:1 - so the chip is what goes away, not the text inside it.
            if (weedBadge != null) weedBadge.SetActive(weedy);
            if (weedLabel != null && weedy) weedLabel.text = weeds.ToString();

            if (weedImage == null) return;

            weedImage.enabled = weedy;
            if (!weedy) return;

            bool overgrown = weeds >= weedPatchThreshold;
            Sprite wanted = overgrown ? weedPatchSprite : weedSprite;
            if (wanted == null) return;

            // Assigning a sprite or a size rebuilds this graphic's mesh, so
            // only do it when the plot has actually crossed the threshold.
            if (weedImage.sprite == wanted) return;

            weedImage.sprite = wanted;
            weedImage.rectTransform.sizeDelta = overgrown ? weedPatchSize : weedSize;
        }

        private void RefreshHint(PlotAction nextAction)
        {
            if (hintIcon == null) return;

            int index = (int)nextAction;
            bool showHint = nextAction != PlotAction.StillGrowing
                            && hintSprites != null
                            && index >= 0 && index < hintSprites.Length
                            && hintSprites[index] != null;

            hintIcon.gameObject.SetActive(showHint);

            if (!showHint)
            {
                // Leave it at rest, or the next hint to appear flashes at
                // whatever size the pulse happened to stop on.
                if (_hintRect != null) _hintRect.localScale = Vector3.one;
                _appliedHintScale = 1f;
                return;
            }

            hintIcon.sprite = hintSprites[index];
        }

        /// <summary>
        /// Dry soil is a second, cracked bed stacked over the watered one and
        /// faded in as the plant gets thirsty, so a thirsty plot is legible
        /// even to a child who has not worked out the water meter yet.
        ///
        /// The fade goes through CanvasRenderer.SetAlpha rather than the Image
        /// colour: setting a colour rebuilds the mesh, setting the renderer's
        /// alpha does not.
        /// </summary>
        private void RefreshDryness(PlantState plant, bool hasPlant)
        {
            if (dryOverlay == null) return;

            _dryness = hasPlant ? 1f - Mathf.Clamp01(plant.WaterLevel01) : 0f;

            // Below this the overlay is invisible but still costs a full plot
            // of overdraw, so take it out of the canvas entirely.
            bool visible = _dryness > 0.02f;
            if (dryOverlay.enabled != visible) dryOverlay.enabled = visible;
        }

        /// <summary>
        /// Advances every animation this plot owns. Driven by PlotManager so
        /// this component never registers its own per-frame callback, and
        /// allocates nothing.
        /// </summary>
        public void TickFeedback(float deltaTime)
        {
            TickScale(deltaTime);
            TickHintPulse(deltaTime);

            // Re-applied every frame rather than once per refresh: re-enabling
            // a Graphic makes uGUI rebuild it later in the same frame, and that
            // rebuild can reset the renderer's alpha to 1 - which shows as the
            // dry soil flashing to full opacity the instant a plot gets
            // thirsty. It is one float write and marks nothing dirty.
            if (_dryRenderer != null && dryOverlay.enabled) _dryRenderer.SetAlpha(_dryness);
        }

        private void TickScale(float deltaTime)
        {
            float scale = 1f;

            if (_pressTimer > 0f)
            {
                _pressTimer -= deltaTime;
                float remaining = Mathf.Clamp01(_pressTimer / pressRecoverySeconds);
                scale *= Mathf.Lerp(1f, pressScale, remaining);
            }

            if (_popTimer > 0f)
            {
                _popTimer -= deltaTime;
                // A half sine over the pop's life: 1 at both ends, widest in
                // the middle. One curve, no keyframes, no tweening library.
                float progress = 1f - Mathf.Clamp01(_popTimer / popSeconds);
                scale *= 1f + popAmount * Mathf.Sin(progress * Mathf.PI);
            }

            if (Mathf.Approximately(scale, _appliedScale)) return;

            _appliedScale = scale;
            _rect.localScale = new Vector3(scale, scale, 1f);
        }

        private void TickHintPulse(float deltaTime)
        {
            if (_hintRect == null || !hintIcon.gameObject.activeSelf) return;

            _pulseCycles += deltaTime * hintPulseHz;
            if (_pulseCycles > 1f) _pulseCycles -= 1f;

            float scale = 1f + hintPulseAmount * Mathf.Sin((_pulseCycles + _pulsePhase) * Tau);
            if (Mathf.Approximately(scale, _appliedHintScale)) return;

            _appliedHintScale = scale;
            _hintRect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
