using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// Today's three jobs, read back to the child. docs/GROWTH.md §8.1.
    ///
    /// A window onto the profile, like <see cref="ProgressScreen"/>: it adds no
    /// data and decides nothing. <see cref="Challenges"/> picks the jobs and
    /// pays for them; <see cref="ChallengeCopy"/> owns every sentence. This
    /// builds three rows from whatever is stored and rebuilds them on every
    /// Open, so there is nothing to keep in step.
    ///
    /// There is no empty state: RollOver runs before anything reaches this
    /// panel, so there is always a set of three (§8.3).
    ///
    /// Done is a sprite swap, never a tint (docs/UI.md §1): mark_correct
    /// against star_empty is a different silhouette, so it survives greyscale
    /// and every form of colour blindness.
    /// </summary>
    public class ChallengeScreen : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text streakLabel;

        [Header("Today's jobs")]
        [SerializeField] private RectTransform challengeList;
        [SerializeField] private Sprite rowSprite;

        [Tooltip("One per ChallengeVerb, in the enum's order: water, weed, plant, harvest, quiz.")]
        [SerializeField] private Sprite[] verbIcons;

        [Tooltip("mark_correct. Shown on a job that is finished.")]
        [SerializeField] private Sprite tickDoneSprite;

        [Tooltip("star_empty. Shown on a job that is not finished yet.")]
        [SerializeField] private Sprite tickTodoSprite;

        [Header("All three")]
        [SerializeField] private Image bonusGlyph;
        [SerializeField] private TMP_Text bonusLabel;

        [Tooltip("reward_badge. Shown once the all-three bonus has been paid.")]
        [SerializeField] private Sprite bonusDoneSprite;

        /// <summary>Card height for the fixed three rows, docs/GROWTH.md §8.1.</summary>
        public const float CardHeight = 908f;

        /// <summary>3 x 132 + 2 x 16. SlotCount is 3 and always will be, so there is no ScrollRect.</summary>
        public const float ListHeight = 428f;

        // The art pack's ink, #3A3226. Kept in step with SampleGardenBuilder,
        // ProgressScreen and AchievementsScreen; see docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);
        private static readonly Color MutedInk = new Color(0.227f, 0.196f, 0.149f, 0.80f);

        private readonly List<GameObject> _rows = new List<GameObject>();

        private GameManager _game;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            // Nothing hides the panel here: the builder saves it inactive, so
            // Unity defers this Awake to the first Open().
            if (closeButton == null) return;

            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(() =>
            {
                AudioManager.Play(SoundId.UiBack);
                Close();
            });
        }

        public void Open()
        {
            _game = GameManager.Instance;
            if (_game == null)
            {
                Debug.LogError("[ChallengeScreen] No GameManager in the scene.");
                return;
            }

            if (panel != null) panel.SetActive(true);
            Rebuild();
        }

        /// <summary>
        /// The close button. Asks the game to go back to the menu rather than
        /// hiding itself - the panel is opened from the menu, so that is where
        /// it returns to.
        /// </summary>
        public void Close()
        {
            if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.MainMenu);
            else Hide();
        }

        /// <summary>Actually hides the panel. Driven by the state change.</summary>
        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Rebuild()
        {
            foreach (GameObject row in _rows)
            {
                if (row != null) Destroy(row);
            }
            _rows.Clear();

            SaveData profile = _game.Profile;
            if (profile == null) return;

            if (streakLabel != null) streakLabel.text = ChallengeCopy.StreakLine(profile);

            for (int i = 0; i < Challenges.SlotCount; i++) BuildRow(profile, i);

            bool bonus = profile.Challenges != null && profile.Challenges.BonusClaimed;
            if (bonusGlyph != null) bonusGlyph.sprite = bonus ? bonusDoneSprite : tickTodoSprite;
            if (bonusLabel != null) bonusLabel.text = ChallengeCopy.BonusRow();
        }

        private void BuildRow(SaveData profile, int slotIndex)
        {
            var rowGo = new GameObject("Job_" + slotIndex, typeof(RectTransform), typeof(Image));
            RectTransform rect = rowGo.GetComponent<RectTransform>();
            rect.SetParent(challengeList, false);

            Image background = rowGo.GetComponent<Image>();
            background.sprite = rowSprite;
            background.type = Image.Type.Sliced;
            background.color = Color.white;
            background.raycastTarget = false;

            MakeGlyph("Glyph", rect, new Vector2(0f, 0.5f), new Vector2(76, 0), 84,
                IconFor(profile, slotIndex));

            TMP_Text text = MakeLine("Text", rect, new Vector2(136, 56), new Vector2(-208, -14), 40);
            text.text = ChallengeCopy.RowText(profile, slotIndex);
            text.color = Ink;

            TMP_Text progress = MakeLine("Progress", rect, new Vector2(136, 14), new Vector2(-208, -76), 32);
            progress.text = ChallengeCopy.RowProgress(profile, slotIndex);
            progress.color = MutedInk;

            bool done = Challenges.IsDone(profile, slotIndex);
            MakeGlyph("Tick", rect, new Vector2(1f, 0.5f), new Vector2(-76, 0), 84,
                done ? tickDoneSprite : tickTodoSprite);

            _rows.Add(rowGo);
        }

        private Sprite IconFor(SaveData profile, int slotIndex)
        {
            ChallengeSpec spec = SpecAt(profile, slotIndex);
            if (spec == null || verbIcons == null) return null;

            int index = (int)spec.Verb;
            return index >= 0 && index < verbIcons.Length ? verbIcons[index] : null;
        }

        private static ChallengeSpec SpecAt(SaveData profile, int slotIndex)
        {
            List<ChallengeSlot> slots = profile.Challenges != null ? profile.Challenges.Slots : null;
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Count) return null;

            ChallengeSlot slot = slots[slotIndex];
            return slot != null ? Challenges.SpecOf(slot.Id) : null;
        }

        private static void MakeGlyph(string name, RectTransform parent, Vector2 anchor, Vector2 position,
            float size, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private static TMP_Text MakeLine(string name, RectTransform parent, Vector2 offsetMin, Vector2 offsetMax,
            float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            var text = go.GetComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
