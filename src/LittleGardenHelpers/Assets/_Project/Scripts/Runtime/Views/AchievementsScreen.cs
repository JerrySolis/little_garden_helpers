using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The badge cabinet: every achievement, earned or not.
    ///
    /// Locked badges are shown rather than hidden, with what to do and how far
    /// along the child is. A locked badge nobody can see is not a goal.
    /// </summary>
    public class AchievementsScreen : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text summaryLabel;

        [Header("Cells")]
        [SerializeField] private RectTransform grid;

        [Tooltip("The fill for a badge that has not been earned yet.")]
        [SerializeField] private Sprite cellSprite;

        [Tooltip("The fill for an earned badge. Locked and earned differ by " +
                 "this sprite, the icon and the progress count, so the text " +
                 "itself can stay fully readable in both.")]
        [SerializeField] private Sprite earnedCellSprite;
        [SerializeField] private Sprite lockedSprite;

        [Tooltip("Indexed by AchievementDefinition.BadgeStyle: star, badge, heart, coin.")]
        [SerializeField] private Sprite[] badgeSprites;

        // The art pack's ink, #3A3226. Kept in step with SampleGardenBuilder
        // and SeedPicker; see docs/UI.md §1.
        //
        // There is deliberately no muted variant any more. A locked badge's
        // detail line used to be Ink at 45% over a cell already at 55% alpha,
        // which measured 2.27:1 - so the "what to do next" text that is the
        // whole reason for showing locked badges was unreadable.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);

        private readonly List<GameObject> _cells = new List<GameObject>();

        private GameManager _game;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            // Nothing hides the panel here. The builder saves it inactive, so
            // Unity defers this Awake to the first Open(), and hiding it here
            // would switch off the SetActive(true) that ran it.
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiBack);
                    Close();
                });
            }
        }

        public void Open()
        {
            _game = GameManager.Instance;
            if (_game == null)
            {
                Debug.LogError("[AchievementsScreen] No GameManager in the scene.");
                return;
            }

            if (panel != null) panel.SetActive(true);
            Rebuild();
        }

        /// <summary>
        /// The close button. Asks the game to go back to the garden instead of
        /// hiding itself - see QuizScreen.Close for why.
        /// </summary>
        public void Close()
        {
            if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.Garden);
            else Hide();
        }

        /// <summary>Actually hides the panel. Driven by the state change.</summary>
        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Rebuild()
        {
            foreach (GameObject cell in _cells)
            {
                if (cell != null) Destroy(cell);
            }
            _cells.Clear();

            SaveData profile = _game.Profile;
            IReadOnlyList<AchievementDefinition> definitions = _game.Achievements;
            IReadOnlyList<string> cropIds = _game.CropIds;

            int earned = 0;
            foreach (AchievementDefinition definition in definitions)
            {
                bool unlocked = profile.UnlockedAchievementIds.Contains(definition.Id);
                if (unlocked) earned++;
                BuildCell(definition, unlocked, profile, cropIds);
            }

            if (summaryLabel != null)
                summaryLabel.text = $"{earned} of {definitions.Count} badges earned";
        }

        private void BuildCell(AchievementDefinition definition, bool unlocked,
            SaveData profile, IReadOnlyList<string> cropIds)
        {
            var cellGo = new GameObject($"Badge_{definition.Id}", typeof(RectTransform), typeof(Image));
            RectTransform rect = cellGo.GetComponent<RectTransform>();
            rect.SetParent(grid, false);

            Image background = cellGo.GetComponent<Image>();
            background.sprite = unlocked && earnedCellSprite != null ? earnedCellSprite : cellSprite;
            background.type = Image.Type.Sliced;
            // button_cream and button_green both carry a 64 border, which would
            // want 128 of a 120 cell; Unity squashes it and the face outline
            // strikes through the Detail line. docs/UI.md §6.9.
            background.pixelsPerUnitMultiplier = 2f;
            background.color = Color.white;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.SetParent(rect, false);
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(24, 0);
            iconRect.sizeDelta = new Vector2(88, 88);

            Image icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.sprite = unlocked ? BadgeSprite(definition.BadgeStyle) : lockedSprite;

            TMP_Text title = Label("Title", rect, 2, 54, 40, TextAlignmentOptions.Left);
            title.text = definition.Title;
            title.color = Ink;

            TMP_Text detail = Label("Detail", rect, -54, -2, 32, TextAlignmentOptions.Left);
            detail.color = Ink;

            // An earned badge says what it was for; a locked one says what to do
            // and how far along you are.
            if (unlocked)
            {
                detail.text = definition.Description;
            }
            else
            {
                int progress = AchievementService.Progress(profile, definition, cropIds);
                int target = AchievementService.Target(definition, cropIds);

                detail.text = target > 1 && target != int.MaxValue
                    ? $"{definition.Description}  ({progress} / {target})"
                    : definition.Description;
            }

            _cells.Add(cellGo);
        }

        private Sprite BadgeSprite(int style)
        {
            if (badgeSprites == null || badgeSprites.Length == 0) return null;
            return badgeSprites[Mathf.Clamp(style, 0, badgeSprites.Length - 1)];
        }

        /// <summary>
        /// One line of a badge row, stretched across the cell between the icon
        /// and the right edge. The two y offsets are given rather than a centre
        /// and a height because the two lines stack: the title occupies 2..54
        /// above the cell's middle and the detail -54..-2 below it.
        /// </summary>
        private static TMP_Text Label(string name, RectTransform parent, float yMin, float yMax,
            float fontSize, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(132, yMin);
            rect.offsetMax = new Vector2(-24, yMax);

            var label = go.AddComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }
    }
}
