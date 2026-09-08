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
        [SerializeField] private Sprite cellSprite;
        [SerializeField] private Sprite lockedSprite;

        [Tooltip("Indexed by AchievementDefinition.BadgeStyle: star, badge, heart, coin.")]
        [SerializeField] private Sprite[] badgeSprites;

        private static readonly Color Ink = new Color(0.22f, 0.28f, 0.20f);
        private static readonly Color Muted = new Color(0.22f, 0.28f, 0.20f, 0.45f);

        private readonly List<GameObject> _cells = new List<GameObject>();

        private GameManager _game;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);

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
            background.sprite = cellSprite;
            background.type = Image.Type.Sliced;
            background.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.55f);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.SetParent(rect, false);
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(20, 0);
            iconRect.sizeDelta = new Vector2(96, 96);

            Image icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.sprite = unlocked ? BadgeSprite(definition.BadgeStyle) : lockedSprite;

            TMP_Text title = Label("Title", rect, new Vector2(0, 26), 34, TextAlignmentOptions.Left);
            title.text = definition.Title;
            title.color = unlocked ? Ink : Muted;

            TMP_Text detail = Label("Detail", rect, new Vector2(0, -22), 26, TextAlignmentOptions.Left);
            detail.color = Muted;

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

        private static TMP_Text Label(string name, RectTransform parent, Vector2 offset,
            float fontSize, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(132, offset.y - 30);
            rect.offsetMax = new Vector2(-20, offset.y + 30);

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
