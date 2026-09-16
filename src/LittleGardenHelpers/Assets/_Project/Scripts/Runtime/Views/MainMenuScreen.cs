using System.Collections;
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
    /// It is a launch screen, not a hub. There is no close button: a close
    /// disc here would be a control whose only honest behaviour is to do what
    /// Play already does. It also does not duplicate the garden's buttons -
    /// one route to each thing.
    ///
    /// Four things lead off it. Play goes to the garden. Market, Settings and
    /// "Who made this?" open the three panels in the game that return *here*
    /// rather than to the garden - see <see cref="MarketScreen"/>,
    /// <see cref="SettingsScreen"/>, <see cref="DevelopersScreen"/> and
    /// docs/ARCHITECTURE.md §2.2. Android Back on the garden also comes here.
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

        [Header("Did you know?")]
        [Tooltip("The whole tip board. Hidden, and the buttons below it moved " +
                 "up, when no tip set was authored.")]
        [SerializeField] private Button tipBoard;

        [SerializeField] private Image tipGlyph;
        [SerializeField] private TMP_Text tipText;

        [Header("Layout")]
        [Tooltip("The menu card, so the tip board's absence can shrink it " +
                 "rather than leaving a hole.")]
        [SerializeField] private RectTransform card;

        [SerializeField] private Button makersButton;

        [Tooltip("The right half of the Market row. Opens the Settings card.")]
        [SerializeField] private Button settingsButton;

        [Tooltip("The left half of the row beside Settings. Opens the Market. " +
                 "Never carries a badge, dot or count - docs/UI.md §6.10.")]
        [SerializeField] private Button marketButton;

        [Tooltip("The 560-wide row directly under Play. Opens Today's Jobs.")]
        [SerializeField] private Button challengeButton;

        [Tooltip("Today's Jobs' glyph, swapped when all three are done.")]
        [SerializeField] private Image challengeGlyph;

        [Tooltip("reward_badge. Shown while any of today's jobs is unfinished.")]
        [SerializeField] private Sprite challengeTodoSprite;

        [Tooltip("mark_correct. Shown once all three of today's jobs are done.")]
        [SerializeField] private Sprite challengeDoneSprite;

        /// <summary>
        /// The menu card with the Market row, docs/UI.md §6.10, plus Today's
        /// Jobs under Play (docs/GROWTH.md §8.2). Half-height 790 against the
        /// 16:10 floor device's 910.8, so it clears by 120.8.
        /// </summary>
        public const float CardHeight = 1580f;

        /// <summary>The same card with the economy off: no Market row.</summary>
        public const float CardHeightNoMarket = 1416f;

        /// <summary>
        /// The y the builder gives each row below the tip board, so the number
        /// lives in one place and MenuLayoutTests can hold it to the budget in
        /// BuildMainMenuPanel's header. Top-anchored, pivot centred, so each is
        /// -(top + height / 2).
        /// </summary>
        public const float PlayY = -932f;

        /// <summary>Today's Jobs, 1072..1204. docs/GROWTH.md §8.2.</summary>
        public const float ChallengeY = -1138f;

        /// <summary>Market | Settings, or Makers | Settings with the economy off. 1244..1376.</summary>
        public const float UtilityRowY = -1310f;

        /// <summary>"Who made this?" on its own row, economy on only. 1408..1540.</summary>
        public const float MakersWideY = -1474f;

        /// <summary>
        /// Where the caption sits when there are chips under it, and where it
        /// sits when there are none. Without chips it re-centres over the
        /// whole 340..552 band, which is what keeps the all-growing state from
        /// reading as a layout bug. docs/UI.md §6.
        /// </summary>
        private const float CaptionYWithChips = -368f;
        private const float CaptionYAlone = -446f;

        /// <summary>
        /// The tip board's band, 592..792 plus its 40 gap. With no tip set the
        /// board hides and everything below it rises by this much, so the card
        /// is 1340 rather than 1580 and the layout still reads as designed
        /// instead of as a bug. docs/UI.md §6.3.
        /// </summary>
        private const float TipBoardBand = 240f;

        /// <summary>How long the tip text takes to pop when the board is tapped.</summary>
        private const float PopSeconds = 0.15f;

        /// <summary>How small the tip text starts at the bottom of the pop.</summary>
        private const float PopFrom = 0.96f;

        // The art pack's ink, #3A3226. Kept in step with SampleGardenBuilder,
        // SeedPicker, AchievementsScreen, ProgressScreen and DevelopersScreen;
        // see docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);

        private readonly List<GameObject> _chips = new List<GameObject>();

        private GameManager _game;

        private RectTransform _playRect;
        private RectTransform _makersRect;
        private RectTransform _settingsRect;
        private RectTransform _marketRect;
        private RectTransform _challengeRect;
        private float _playY;
        private float _makersY;
        private float _settingsY;
        private float _marketY;
        private float _challengeY;
        private float _cardHeight;
        private bool _measured;

        /// <summary>
        /// Reads the positions and the card height the builder authored, once,
        /// before anything has moved them.
        ///
        /// It has to be lazy rather than done in Awake. This component lives
        /// on MainMenuPanel, which the generator saves **inactive**, and Unity
        /// does not run Awake on an inactive GameObject - it defers it to the
        /// first SetActive(true). Open() fills the card before it shows it, so
        /// at that moment Awake has not run yet. Measuring in Awake therefore
        /// measured a card this method had already resized to zero, cached the
        /// zero, and collapsed the menu permanently from the first launch.
        ///
        /// Lazy also makes the no-tips reflow idempotent, which is the reason
        /// the designed values are cached at all: Open runs again every time
        /// the child comes back from the credits card.
        /// </summary>
        private void Measure()
        {
            if (_measured) return;
            _measured = true;

            if (playButton != null)
            {
                _playRect = (RectTransform)playButton.transform;
                _playY = _playRect.anchoredPosition.y;
            }

            if (makersButton != null)
            {
                _makersRect = (RectTransform)makersButton.transform;
                _makersY = _makersRect.anchoredPosition.y;
            }

            if (settingsButton != null)
            {
                _settingsRect = (RectTransform)settingsButton.transform;
                _settingsY = _settingsRect.anchoredPosition.y;
            }

            if (marketButton != null)
            {
                _marketRect = (RectTransform)marketButton.transform;
                _marketY = _marketRect.anchoredPosition.y;
            }

            if (challengeButton != null)
            {
                _challengeRect = (RectTransform)challengeButton.transform;
                _challengeY = _challengeRect.anchoredPosition.y;
            }

            if (card != null) _cardHeight = card.sizeDelta.y;
        }

        private void Awake()
        {
            // Nothing hides the panel here, deliberately. The builder saves it
            // inactive, so Unity defers this Awake to the first Open() - and
            // hiding it here would switch off the very SetActive(true) that ran
            // it. Awake wires buttons; the state machine does the showing.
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

            if (makersButton != null)
            {
                makersButton.onClick.RemoveAllListeners();
                makersButton.onClick.AddListener(() =>
                {
                    // UiPanel, not UiConfirm. This button opens something,
                    // which is the rule for every button in the game except
                    // Play.
                    AudioManager.Play(SoundId.UiPanel);
                    if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.Developers);
                });
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiPanel);
                    if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.Settings);
                });
            }

            if (marketButton != null)
            {
                // The builder only adds this button when the economy is on;
                // this keeps a scene built before the switch was flipped from
                // offering a Market that GardenScreen would refuse to open.
                marketButton.gameObject.SetActive(EconomySettings.EconomyEnabled);
                marketButton.onClick.RemoveAllListeners();
                marketButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiPanel);
                    if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.Market);
                });
            }

            if (challengeButton != null)
            {
                challengeButton.onClick.RemoveAllListeners();
                challengeButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiPanel);
                    if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.Challenge);
                });
            }

            if (tipBoard != null)
            {
                tipBoard.onClick.RemoveAllListeners();
                tipBoard.onClick.AddListener(NextTip);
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
            ShowTip();

            if (panel != null) panel.SetActive(true);
        }

        /// <summary>Hides the panel. Driven by the state change, like every other panel.</summary>
        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        /// <summary>
        /// Puts the tip the loading screen showed on the board, where the
        /// child's dwell is their own and they can finish reading it.
        ///
        /// It asks the store rather than drawing, so the two screens can never
        /// show different sentences. Pressing Play on Garden.unity directly -
        /// which is what every editor session does - has no loading screen
        /// behind it, so there is nothing stored yet and the store draws one
        /// instead of leaving a blank plank.
        /// </summary>
        private void ShowTip()
        {
            TipsAsset tips = ResourceSystem.Tips;
            int index = tips != null ? TipStore.CurrentOrDraw(tips.Count) : TipBag.NoTip;

            SetTip(index != TipBag.NoTip ? tips.At(index) : null);
        }

        /// <summary>
        /// Tapping the board gives the next tip. That is what makes the board
        /// worth the touch target: it is something to tap on the one screen in
        /// the game whose whole job is to be waited on, and a child who wants
        /// to read all twenty can.
        /// </summary>
        private void NextTip()
        {
            TipsAsset tips = ResourceSystem.Tips;
            if (tips == null || tips.Count == 0) return;

            AudioManager.Play(SoundId.UiTap);
            SetTip(tips.At(TipStore.Draw(tips.Count)));

            if (tipText != null) StartCoroutine(Pop(tipText.rectTransform));
        }

        /// <summary>
        /// Fills the board, or folds it away if there is nothing to put on it.
        ///
        /// A clone that has never had the scene generated gets a shorter card
        /// rather than a plank with a hole in it - the same shape as
        /// AudioManager no-oping on a missing clip.
        /// </summary>
        private void SetTip(Tip tip)
        {
            Measure();

            bool hasTip = tip != null;

            if (tipBoard != null) tipBoard.gameObject.SetActive(hasTip);

            if (hasTip)
            {
                if (tipGlyph != null) tipGlyph.sprite = tip.glyph;

                if (tipText != null)
                {
                    tipText.text = tip.text;

                    // Closing the panel kills a running Pop, so reset rather
                    // than trusting the coroutine to have finished.
                    tipText.rectTransform.localScale = Vector3.one;
                }
            }

            // Absolute positions rather than an offset, so re-opening the menu
            // twenty times cannot walk the buttons off the card.
            float rise = hasTip ? 0f : TipBoardBand;
            MoveUp(_playRect, _playY, rise);
            MoveUp(_challengeRect, _challengeY, rise);
            MoveUp(_makersRect, _makersY, rise);
            MoveUp(_settingsRect, _settingsY, rise);
            MoveUp(_marketRect, _marketY, rise);

            if (card != null)
            {
                card.sizeDelta = new Vector2(card.sizeDelta.x, _cardHeight - rise);
            }
        }

        /// <summary>
        /// Puts a top-anchored button back at the y the builder gave it, less
        /// whatever the missing tip board freed up.
        ///
        /// The designed y is read off the rect by Measure rather than written
        /// here as a second copy of -932, -1138 and -1310: two places holding
        /// the same layout number is how a card ends up with a gap nobody can
        /// explain.
        /// </summary>
        private static void MoveUp(RectTransform rect, float designedY, float rise)
        {
            if (rect == null) return;

            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, designedY + rise);
        }

        /// <summary>
        /// 0.96 to 1.0 over 150 ms, ease-out - just enough that the sentence
        /// changing is something that happened rather than something that
        /// blinked.
        ///
        /// A coroutine, not a tween: DOTween is planned but not in the project
        /// (docs/TECH_STACK.md), and one pop does not justify a package on a
        /// 4 GB build machine.
        /// </summary>
        private static IEnumerator Pop(RectTransform rect)
        {
            float elapsed = 0f;

            while (elapsed < PopSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / PopSeconds);
                float scale = Mathf.Lerp(PopFrom, 1f, 1f - (1f - t) * (1f - t));

                rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            rect.localScale = Vector3.one;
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

            // A sprite swap, never a tint (docs/UI.md §1): a tick inside a disc
            // against a badge outline is a different silhouette, so it survives
            // greyscale and every form of colour blindness. docs/GROWTH.md §8.2.
            if (challengeGlyph != null)
            {
                challengeGlyph.sprite = Challenges.AllDone(profile) ? challengeDoneSprite : challengeTodoSprite;
            }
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
