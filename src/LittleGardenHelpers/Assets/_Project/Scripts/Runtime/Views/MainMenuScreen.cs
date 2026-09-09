using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The screen the app opens on: the game's name, what the garden needs,
    /// and one green button.
    ///
    /// A state and a panel, not a scene. A second scene would need its own
    /// camera, EventSystem, canvas and builder function, and would cost a
    /// scene load - a visible hitch on the i3 / 4 GB floor - to reach a garden
    /// that is already built and already caught up. This panel costs one
    /// SetActive.
    ///
    /// It is a launch screen, not a hub. Play is the only way off it and
    /// nothing leads back to it, so there is no close button: a close disc
    /// here would be a control whose only honest behaviour is to do what Play
    /// already does. It also does not duplicate the garden's buttons - one
    /// route to each thing.
    ///
    /// The chips are what the menu pays for its tap with. GameManager.Awake
    /// has already run CatchUpAllPlants by the time this opens, so the row is
    /// the first place in the build where a child sees what the closed app
    /// did.
    ///
    /// Modelled on <see cref="ProgressScreen"/>: read-only, rebuilt from
    /// scratch on every Open, so there is nothing to keep in step.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text captionLabel;

        [Header("What the garden needs")]
        [SerializeField] private RectTransform statusRow;

        [Tooltip("One per kind of chip, in the order they are laid out: " +
                 "harvest, water, weed, plant. The same hint glyphs the plots " +
                 "use, so the picture a child learns on a plot is the picture " +
                 "that counts it here.")]
        [SerializeField] private Sprite[] needGlyphs;

        [Tooltip("How many plots the garden has. Kept in step with " +
                 "PlotManager.plotCount by the builder.")]
        [SerializeField] private int plotCount = 4;

        /// <summary>
        /// Where the caption sits when there are chips under it, and where it
        /// sits when there are none. Without chips it re-centres over the
        /// whole 340..552 band, which is what keeps the all-growing state from
        /// reading as a layout bug. docs/UI.md §6.
        /// </summary>
        private const float CaptionYWithChips = -368f;
        private const float CaptionYAlone = -446f;

        // The art pack's ink, #3A3226. Kept in step with SampleGardenBuilder,
        // SeedPicker, AchievementsScreen and ProgressScreen; see docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);

        private readonly List<GameObject> _chips = new List<GameObject>();

        private GameManager _game;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);

            if (playButton != null)
            {
                playButton.onClick.RemoveAllListeners();
                playButton.onClick.AddListener(() =>
                {
                    // UiConfirm, not UiPanel. Every other button in the game
                    // opens something and gets the panel sound; this one is
                    // the child saying yes and leaving.
                    AudioManager.Play(SoundId.UiConfirm);
                    if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.Garden);
                });
            }
        }

        public void Open()
        {
            _game = GameManager.Instance;
            if (_game == null)
            {
                Debug.LogError("[MainMenuScreen] No GameManager in the scene.");
                return;
            }

            Rebuild();

            if (panel != null) panel.SetActive(true);
        }

        /// <summary>Hides the panel. Driven by the state change, like every other panel.</summary>
        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Rebuild()
        {
            foreach (GameObject chip in _chips)
            {
                if (chip != null) Destroy(chip);
            }
            _chips.Clear();

            SaveData profile = _game.Profile;

            // Four counters, indexed the way needGlyphs is: harvest, water,
            // weed, plant. NextAction is the same call the plot hints use, so
            // the menu and the plots can never tell a child two different
            // stories - including while the growth cycle is still untuned
            // (NEXT_TASKS.md §2), which is why there is no second threshold
            // here.
            var counts = new int[4];
            for (int i = 0; i < plotCount; i++)
            {
                int kind = KindFor(GardenService.NextAction(profile, i, _game));
                if (kind >= 0) counts[kind]++;
            }

            int first = -1;
            for (int kind = 0; kind < counts.Length; kind++)
            {
                if (counts[kind] == 0) continue;
                if (first < 0) first = kind;
                BuildChip(kind, counts[kind]);
            }

            SetCaption(first, first >= 0 ? counts[first] : 0, profile.Stats.Planted == 0);
        }

        /// <summary>
        /// Which chip an action belongs to, or -1 for none. StillGrowing gets
        /// no chip: growing is the one silent state, and it is silent so that
        /// "nothing to do here" is legible without reading. It follows that
        /// the counts are a list of what the garden needs, not a census - they
        /// do not add up to the plot count and should not.
        /// </summary>
        private static int KindFor(PlotAction action)
        {
            switch (action)
            {
                case PlotAction.Harvested: return 0;
                case PlotAction.Watered: return 1;
                case PlotAction.Weeded: return 2;
                case PlotAction.Planted: return 3;
                default: return -1;
            }
        }

        /// <summary>
        /// The caption names the first chip, so the sentence and the row are
        /// the same statement twice - once in words and once in pictures. The
        /// glyphs are unambiguous only to a child who has already used the
        /// plots, and the sentence is what teaches them.
        /// </summary>
        private void SetCaption(int firstKind, int count, bool freshProfile)
        {
            if (captionLabel == null) return;

            string text;
            if (freshProfile) text = "Welcome! Let's plant a seed.";
            else if (firstKind < 0) text = "Everything is growing well.";
            else text = CaptionFor(firstKind, count);

            captionLabel.text = text;
            captionLabel.color = Ink;

            RectTransform rect = captionLabel.rectTransform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x,
                firstKind < 0 ? CaptionYAlone : CaptionYWithChips);
        }

        private static string CaptionFor(int kind, int count)
        {
            switch (kind)
            {
                case 0:
                    return count == 1
                        ? "1 plant is ready to pick!"
                        : $"{count} plants are ready to pick!";
                case 1:
                    return count == 1
                        ? "1 plant is thirsty."
                        : $"{count} plants are thirsty.";
                case 2:
                    return count == 1
                        ? "1 plant has weeds."
                        : $"{count} plants have weeds.";
                default:
                    return "Let's plant a seed!";
            }
        }

        /// <summary>
        /// One 208 x 132 cell: a glyph and a number, and no background.
        ///
        /// The chips have no plate on purpose. With one they read at true size
        /// as a row of buttons - four targets that do nothing when a
        /// six-year-old taps them - and a false affordance is worse than a
        /// weak grouping. The card is already the cream surface, and the 84
        /// glyph and the 48 number sitting 8 apart are grouping enough.
        /// </summary>
        private void BuildChip(int kind, int count)
        {
            if (statusRow == null) return;

            var chipGo = new GameObject($"Chip_{kind}", typeof(RectTransform));
            RectTransform rect = chipGo.GetComponent<RectTransform>();
            rect.SetParent(statusRow, false);

            var glyphGo = new GameObject("Glyph", typeof(RectTransform), typeof(Image));
            RectTransform glyphRect = glyphGo.GetComponent<RectTransform>();
            glyphRect.SetParent(rect, false);
            glyphRect.anchorMin = new Vector2(0f, 0.5f);
            glyphRect.anchorMax = new Vector2(0f, 0.5f);
            glyphRect.pivot = new Vector2(0.5f, 0.5f);
            glyphRect.anchoredPosition = new Vector2(82, 0);
            glyphRect.sizeDelta = new Vector2(84, 84);

            Image glyph = glyphGo.GetComponent<Image>();
            glyph.sprite = GlyphFor(kind);
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;

            var countGo = new GameObject("Count", typeof(RectTransform));
            RectTransform countRect = countGo.GetComponent<RectTransform>();
            countRect.SetParent(rect, false);
            countRect.anchorMin = Vector2.zero;
            countRect.anchorMax = Vector2.one;
            countRect.pivot = new Vector2(0.5f, 0.5f);
            countRect.offsetMin = new Vector2(124, 14);
            countRect.offsetMax = new Vector2(-16, -14);

            var label = countGo.AddComponent<TextMeshProUGUI>();
            label.text = count.ToString();
            label.fontSize = 48;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Ink;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;

            _chips.Add(chipGo);
        }

        private Sprite GlyphFor(int kind)
        {
            if (needGlyphs == null || needGlyphs.Length == 0) return null;
            return needGlyphs[Mathf.Clamp(kind, 0, needGlyphs.Length - 1)];
        }
    }
}
