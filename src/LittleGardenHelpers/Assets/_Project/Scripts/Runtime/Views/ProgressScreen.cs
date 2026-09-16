using System.Collections;
using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// Everything the child has done, read back to them.
    ///
    /// All of this was already being saved and none of it was ever shown:
    /// <see cref="PlayerStats"/> has counted planting, watering, weeding,
    /// harvesting and quizzes since schema v2, and
    /// <see cref="SaveData.QuizHistory"/> has kept every attempt. This panel
    /// adds no data and changes none - it is a window onto the profile, which
    /// is why it can be rebuilt from scratch on every Open with nothing to
    /// keep in step.
    ///
    /// Modelled on <see cref="AchievementsScreen"/>: same card, same close
    /// disc, same "cells are built at runtime from the profile" shape. The
    /// difference is what the two answer. Badges say *what you have won*;
    /// this says *what you have done*, including the work that never won
    /// anything.
    /// </summary>
    public class ProgressScreen : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text summaryLabel;

        [Header("My level (docs/LEVELS.md §6.1)")]
        [Tooltip("Left empty by the builder when the economy is off: no row, three quiz rows.")]
        [SerializeField] private TMP_Text levelNumberLabel;
        [SerializeField] private TMP_Text levelTitleLabel;

        [Tooltip("meter_fill_level. Image.Type.Filled, horizontal, from the left.")]
        [SerializeField] private Image levelFill;
        [SerializeField] private TMP_Text levelCaptionLabel;

        [Header("What I have done")]
        [SerializeField] private RectTransform statGrid;
        [SerializeField] private Sprite statCellSprite;

        [Tooltip("One per counter, in the order of ProgressScreen.StatCaptions: " +
                 "planted, watered, weeded, picked, quizzes, perfect.")]
        [SerializeField] private Sprite[] statIcons;

        [Header("Crops I have grown")]
        [Tooltip("meter_fill_growth. Image.Type.Filled, horizontal, from the left.")]
        [SerializeField] private Image cropMeterFill;
        [SerializeField] private TMP_Text cropMeterLabel;
        [SerializeField] private RectTransform cropGrid;
        [SerializeField] private Sprite cropCellSprite;
        [SerializeField] private Sprite cropGrownCellSprite;

        [Header("My last quizzes")]
        [SerializeField] private RectTransform quizList;
        [SerializeField] private Sprite quizRowSprite;

        [Tooltip("Shown on a row where every question was right.")]
        [SerializeField] private Sprite quizPerfectSprite;

        /// <summary>
        /// The six counters, in the order they are laid out and in the order
        /// <see cref="statIcons"/> must be filled. Read left to right, top to
        /// bottom, they tell the story of one plant: put it in, water it, keep
        /// it clean, pick it - then the two learning counters.
        ///
        /// Every caption is at most seven characters because the cell is 280
        /// wide and 108 of that belongs to the icon. "Picked", not
        /// "Harvested": it is shorter, and it is the word a seven-year-old
        /// already owns.
        /// </summary>
        public static readonly string[] StatCaptions =
        {
            "Planted", "Watered", "Weeded", "Picked", "Quizzes", "Perfect"
        };

        /// <summary>
        /// How many past attempts the quiz list has room for: the level row
        /// takes the third row's height (docs/LEVELS.md §6.1, Layout A).
        ///
        /// The cap is enforced in BuildQuizzes' loop, not by the grid clipping
        /// whatever does not fit, so this list needs no ScrollRect - unlike the
        /// badges cabinet, whose length is authored and grew past its grid. The
        /// two ceilings are public so a test can hold them to the grid heights
        /// the builder authors. docs/UI.md §BadgesPanel.
        /// </summary>
        private int MaxQuizRows => levelTitleLabel != null ? QuizRowsWithLevel : QuizRowsWithoutLevel;

        /// <summary>Quiz rows with the level row present, which takes the third row's height.</summary>
        public const int QuizRowsWithLevel = 2;

        /// <summary>Quiz rows with the economy off, so no level row.</summary>
        public const int QuizRowsWithoutLevel = 3;

        /// <summary>The quiz list's grid height for n rows. Cell 132, spacing 12.</summary>
        public static float QuizListHeightFor(int rows) => rows * 132f + (rows - 1) * 12f;

        private const float LevelFillSeconds = 0.3f;

        private Coroutine _levelFillTween;

        // The art pack's ink, #3A3226. Kept in step with SampleGardenBuilder,
        // SeedPicker and AchievementsScreen; see docs/UI.md §1.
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
                Debug.LogError("[ProgressScreen] No GameManager in the scene.");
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
            StopLevelFillTween();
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
            PlayerStats stats = profile.Stats;

            BuildLevel(profile.Xp.Xp);
            BuildSummary(stats);
            BuildStats(stats);
            BuildCrops(stats);
            BuildQuizzes(profile.QuizHistory);
        }

        /// <summary>
        /// The level row. The words come from LevelRow in Core; this only
        /// copies them and eases the bar in from empty, so the child sees it
        /// fill rather than finding it already full.
        /// </summary>
        private void BuildLevel(int xp)
        {
            if (levelTitleLabel == null) return;

            if (levelNumberLabel != null) levelNumberLabel.text = LevelRow.Number(xp);
            levelTitleLabel.text = LevelRow.Title(xp);
            if (levelCaptionLabel != null) levelCaptionLabel.text = LevelRow.Caption(xp);

            if (levelFill == null) return;
            StopLevelFillTween();
            levelFill.fillAmount = 0f;
            _levelFillTween = StartCoroutine(TweenLevelFill(LevelRow.Fill(xp)));
        }

        /// <summary>300 ms, ease-out, unscaled. Deactivating the panel stops it.</summary>
        private IEnumerator TweenLevelFill(float target)
        {
            float elapsed = 0f;
            while (elapsed < LevelFillSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / LevelFillSeconds);
                t = 1f - (1f - t) * (1f - t);
                levelFill.fillAmount = target * t;
                yield return null;
            }

            levelFill.fillAmount = target;
            _levelFillTween = null;
        }

        private void StopLevelFillTween()
        {
            if (_levelFillTween == null) return;
            StopCoroutine(_levelFillTween);
            _levelFillTween = null;
        }

        /// <summary>
        /// One warm line at the top. It counts *garden jobs* rather than
        /// everything, because "you have done 41 things" means nothing - the
        /// child did not do 41 things, they watered and weeded and picked.
        /// </summary>
        private void BuildSummary(PlayerStats stats)
        {
            if (summaryLabel == null) return;

            int jobs = stats.Planted + stats.Watered + stats.Weeded + stats.Harvested;

            summaryLabel.text = jobs == 0
                ? "Your garden is waiting for you!"
                : $"You have done {jobs} garden jobs";
        }

        private void BuildStats(PlayerStats stats)
        {
            if (statGrid == null) return;

            for (int i = 0; i < StatCaptions.Length; i++)
            {
                BuildStatCell(i, StatCaptions[i], StatValue(stats, i));
            }
        }

        /// <summary>
        /// Kept as a switch rather than reflection so a renamed field is a
        /// compile error here, not a silently empty panel on a tablet.
        /// </summary>
        private static int StatValue(PlayerStats stats, int index)
        {
            switch (index)
            {
                case 0: return stats.Planted;
                case 1: return stats.Watered;
                case 2: return stats.Weeded;
                case 3: return stats.Harvested;
                case 4: return stats.QuizzesCompleted;
                case 5: return stats.PerfectQuizzes;
                default: return 0;
            }
        }

        private void BuildStatCell(int index, string caption, int value)
        {
            var cellGo = new GameObject($"Stat_{caption}", typeof(RectTransform), typeof(Image));
            RectTransform rect = cellGo.GetComponent<RectTransform>();
            rect.SetParent(statGrid, false);

            Image background = cellGo.GetComponent<Image>();
            background.sprite = statCellSprite;
            background.type = Image.Type.Sliced;
            background.color = Color.white;
            background.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.SetParent(rect, false);
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(54, 0);
            iconRect.sizeDelta = new Vector2(84, 84);

            Image icon = iconGo.GetComponent<Image>();
            icon.sprite = StatIcon(index);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // The number is Heading 48 and the word under it Label 32: the
            // count is what the child came to see, and the word only says
            // which count it is.
            TMP_Text number = Row("Value", rect, 2, 54, 48, 108);
            number.text = value.ToString();
            number.color = Ink;

            TMP_Text label = Row("Caption", rect, -54, -2, 32, 108);
            label.text = caption;
            label.color = Ink;

            _cells.Add(cellGo);
        }

        private Sprite StatIcon(int index)
        {
            if (statIcons == null || statIcons.Length == 0) return null;
            return statIcons[Mathf.Clamp(index, 0, statIcons.Length - 1)];
        }

        /// <summary>
        /// The crop shelf, and the one place `meter_fill_growth` is used -
        /// docs/UI.md §5 rejects it on the plot and reserves it for here,
        /// where it is wide enough to read and answers a question the garden
        /// screen does not: how much of the whole garden have you grown?
        ///
        /// A crop that has never been harvested shows its *seed* sprite rather
        /// than a greyed ripe one. That is a sprite swap, not a tint, so it
        /// survives greyscale and colour-blindness - and it says something
        /// truer: the eggplant is not locked, it is not grown yet.
        /// </summary>
        private void BuildCrops(PlayerStats stats)
        {
            IReadOnlyList<PlantDefinitionAsset> catalogue = _game.Catalogue;
            int grown = 0;

            foreach (PlantDefinitionAsset asset in catalogue)
            {
                if (asset != null && stats.HarvestedCropIds.Contains(asset.id)) grown++;
            }

            if (cropMeterFill != null)
            {
                cropMeterFill.fillAmount = catalogue.Count > 0
                    ? Mathf.Clamp01((float)grown / catalogue.Count)
                    : 0f;
            }

            if (cropMeterLabel != null)
            {
                cropMeterLabel.text = $"{grown} of {catalogue.Count} crops grown";
                cropMeterLabel.color = Ink;
            }

            if (cropGrid == null) return;

            foreach (PlantDefinitionAsset asset in catalogue)
            {
                if (asset == null) continue;
                BuildCropCell(asset, stats.HarvestedCropIds.Contains(asset.id));
            }
        }

        private void BuildCropCell(PlantDefinitionAsset asset, bool grown)
        {
            var cellGo = new GameObject($"Crop_{asset.id}", typeof(RectTransform), typeof(Image));
            RectTransform rect = cellGo.GetComponent<RectTransform>();
            rect.SetParent(cropGrid, false);

            Image background = cellGo.GetComponent<Image>();
            background.sprite = grown && cropGrownCellSprite != null ? cropGrownCellSprite : cropCellSprite;
            background.type = Image.Type.Sliced;
            background.color = Color.white;
            background.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.SetParent(rect, false);
            iconRect.anchorMin = new Vector2(0.5f, 1f);
            iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.pivot = new Vector2(0.5f, 1f);
            iconRect.anchoredPosition = new Vector2(0, -16);
            iconRect.sizeDelta = new Vector2(120, 120);

            Image icon = iconGo.GetComponent<Image>();
            // Last sprite is the ripe plant, index 0 the seed. SpriteForStage
            // clamps, so a half-authored crop shows something rather than
            // throwing.
            icon.sprite = asset.SpriteForStage(grown ? asset.StageSpriteCount - 1 : 0);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var nameGo = new GameObject("Name", typeof(RectTransform));
            RectTransform nameRect = nameGo.GetComponent<RectTransform>();
            nameRect.SetParent(rect, false);
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(1f, 0f);
            nameRect.pivot = new Vector2(0.5f, 0f);
            nameRect.anchoredPosition = new Vector2(0, 12);
            nameRect.sizeDelta = new Vector2(-16, 40);

            var label = nameGo.AddComponent<TextMeshProUGUI>();
            label.text = asset.displayName;
            label.fontSize = 32;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Ink;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;

            _cells.Add(cellGo);
        }

        /// <summary>
        /// The last few quiz attempts, newest first. History is appended in
        /// play order, so this walks it backwards rather than sorting - a
        /// clock that moved would reorder a sort, and the order a child
        /// remembers is the order they played.
        /// </summary>
        private void BuildQuizzes(List<QuizRecord> history)
        {
            if (quizList == null) return;

            if (history == null || history.Count == 0)
            {
                // The instruction goes on the Reading 40 line, not the
                // Label 32 one under it: docs/UI.md section 7 puts anything a
                // child must read in order to act at 40 or larger.
                BuildQuizRow("Tap Learn and Play!", "No quizzes yet", false);
                return;
            }

            int shown = 0;
            for (int i = history.Count - 1; i >= 0 && shown < MaxQuizRows; i--, shown++)
            {
                QuizRecord record = history[i];
                bool perfect = record.QuestionCount > 0 && record.CorrectCount >= record.QuestionCount;

                BuildQuizRow(TitleFor(record.QuizId),
                    $"{record.CorrectCount} of {record.QuestionCount} right",
                    perfect);
            }
        }

        /// <summary>
        /// The quiz's own title, falling back to its id. A record can outlive
        /// the asset that made it - an old save read by a build where a quiz
        /// was renamed - and an id on screen is better than a blank row.
        /// </summary>
        private static string TitleFor(string quizId)
        {
            QuizAsset asset = ResourceSystem.Quiz(quizId);
            if (asset != null && !string.IsNullOrEmpty(asset.title)) return asset.title;
            return string.IsNullOrEmpty(quizId) ? "Quiz" : quizId;
        }

        private void BuildQuizRow(string title, string detail, bool perfect)
        {
            var rowGo = new GameObject("QuizRow", typeof(RectTransform), typeof(Image));
            RectTransform rect = rowGo.GetComponent<RectTransform>();
            rect.SetParent(quizList, false);

            Image background = rowGo.GetComponent<Image>();
            background.sprite = quizRowSprite;
            background.type = Image.Type.Sliced;
            background.color = Color.white;
            background.raycastTarget = false;

            // The tick is the third channel on a perfect run, alongside the
            // "5 of 5" and the word "Perfect" in the counters above. Colour is
            // never the only thing carrying it - docs/UI.md §8.
            float rightInset = 24;
            if (perfect && quizPerfectSprite != null)
            {
                var tickGo = new GameObject("Perfect", typeof(RectTransform), typeof(Image));
                RectTransform tickRect = tickGo.GetComponent<RectTransform>();
                tickRect.SetParent(rect, false);
                tickRect.anchorMin = new Vector2(1f, 0.5f);
                tickRect.anchorMax = new Vector2(1f, 0.5f);
                tickRect.pivot = new Vector2(0.5f, 0.5f);
                tickRect.anchoredPosition = new Vector2(-64, 0);
                tickRect.sizeDelta = new Vector2(84, 84);

                Image tick = tickGo.GetComponent<Image>();
                tick.sprite = quizPerfectSprite;
                tick.preserveAspect = true;
                tick.raycastTarget = false;

                rightInset = 124;
            }

            // Reading 40 for the quiz name, Label 32 for the score under it.
            TMP_Text titleLabel = Row("Title", rect, 2, 54, 40, 32, rightInset);
            titleLabel.text = title;
            titleLabel.color = Ink;

            TMP_Text detailLabel = Row("Detail", rect, -54, -2, 32, 32, rightInset);
            detailLabel.text = detail;
            detailLabel.color = Ink;

            _cells.Add(rowGo);
        }

        /// <summary>
        /// One line of a cell, stretched between a left inset and the right
        /// edge. The two y offsets are given rather than a centre and a height
        /// because the lines stack in pairs: the upper occupies 2..54 above the
        /// cell's middle and the lower -54..-2 below it. Same shape as
        /// AchievementsScreen.Label, which is where it came from.
        /// </summary>
        private static TMP_Text Row(string name, RectTransform parent, float yMin, float yMax,
            float fontSize, float leftInset, float rightInset = 16)
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(leftInset, yMin);
            rect.offsetMax = new Vector2(-rightInset, yMax);

            var label = go.AddComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Left;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }
    }
}
