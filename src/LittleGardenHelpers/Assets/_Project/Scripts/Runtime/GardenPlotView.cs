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
    /// It has no Update of its own - GardenScreen refreshes every plot on a
    /// shared timer, so a garden of twenty plots still costs one tick.
    /// </summary>
    public class GardenPlotView : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private Button button;
        [SerializeField] private Image soilImage;
        [SerializeField] private Image plantImage;
        [SerializeField] private Image waterFill;
        [SerializeField] private Image hintIcon;
        [SerializeField] private TMP_Text weedLabel;

        [Header("Hints")]
        [Tooltip("Icon shown for the action the next tap will perform, indexed " +
                 "by PlotAction: StillGrowing, Planted, Watered, Weeded, Harvested.")]
        [SerializeField] private Sprite[] hintSprites;

        [Header("Feedback")]
        [SerializeField] private float pressScale = 0.92f;
        [SerializeField] private float pressRecoverySeconds = 0.12f;

        private int _plotIndex;
        private Action<int> _onTap;
        private float _pressTimer;

        public int PlotIndex => _plotIndex;

        public void Initialise(int plotIndex, Action<int> onTap)
        {
            _plotIndex = plotIndex;
            _onTap = onTap;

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

            if (waterFill != null)
            {
                // The meter is meaningless on bare soil, so hide it entirely
                // rather than showing an empty bar the child might try to fill.
                waterFill.transform.parent.gameObject.SetActive(hasPlant);
                if (hasPlant) waterFill.fillAmount = Mathf.Clamp01(plant.WaterLevel01);
            }

            if (weedLabel != null)
            {
                bool weedy = hasPlant && plant.WeedCount > 0;
                weedLabel.gameObject.SetActive(weedy);
                if (weedy) weedLabel.text = plant.WeedCount.ToString();
            }

            if (hintIcon != null)
            {
                int index = (int)nextAction;
                bool showHint = nextAction != PlotAction.StillGrowing
                                && hintSprites != null
                                && index >= 0 && index < hintSprites.Length
                                && hintSprites[index] != null;

                hintIcon.gameObject.SetActive(showHint);
                if (showHint) hintIcon.sprite = hintSprites[index];
            }

            if (soilImage != null)
            {
                // Dry soil reads a shade darker, so a thirsty plot is legible
                // even to a child who has not worked out the water meter yet.
                float dryness = hasPlant ? 1f - Mathf.Clamp01(plant.WaterLevel01) : 0f;
                soilImage.color = Color.Lerp(Color.white, new Color(0.78f, 0.68f, 0.55f), dryness);
            }
        }

        /// <summary>
        /// Eases the button back after a press. Driven by GardenScreen so this
        /// component never registers its own per-frame callback.
        /// </summary>
        public void TickFeedback(float deltaTime)
        {
            if (_pressTimer <= 0f)
            {
                if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
                return;
            }

            _pressTimer -= deltaTime;
            float remaining = Mathf.Clamp01(_pressTimer / pressRecoverySeconds);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, pressScale, remaining);
        }
    }
}
