using System.Collections;
using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// What a Settings row does. Values are appended, never reordered; the
    /// order rows appear on the card is SampleGardenBuilder.SettingsRows.
    /// docs/UI.md §6.9.
    /// </summary>
    public enum SettingsRowKind
    {
        Sound,
        NewGarden,
        SwitchGardener,
        Gardeners
    }

    /// <summary>
    /// The Settings card: mute, Switch gardener, "Start a new garden" behind
    /// the shared <see cref="ConfirmDialog"/>, and the teacher's "Gardeners"
    /// behind a 2000 ms hold. Opened from the menu, so both exits go back
    /// to MainMenu - the same edge as <see cref="DevelopersScreen"/>, and the
    /// same way to get it wrong.
    ///
    /// The card is built from <see cref="rows"/>, not from hard-coded
    /// children, and sizes itself from the row count. That is what lets it
    /// ship with two rows before profiles exist and grow to four without
    /// anyone re-laying it out.
    ///
    /// It owns no settings. The Sound row asks AudioManager, exactly as the HUD
    /// MuteToggle does, so the two can never disagree; the reset asks
    /// GameManager, which asks LGH.Core.
    /// </summary>
    public class SettingsScreen : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform card;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backButton;

        [Header("Rows")]
        [SerializeField] private RectTransform grid;

        [Tooltip("The rows, top to bottom. The card's height follows the count. " +
                 "Filled from SampleGardenBuilder.SettingsRows.")]
        [SerializeField] private SettingsRowKind[] rows;

        [Tooltip("button_cream, drawn at pixelsPerUnitMultiplier 2 - see docs/UI.md §6.9.")]
        [SerializeField] private Sprite rowSprite;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;
        [SerializeField] private Sprite newGardenSprite;

        [Tooltip("The eight avatars, in AvatarAssignment.List order. Switch gardener's glyph is the child's own.")]
        [SerializeField] private Sprite[] avatarSprites;

        [SerializeField] private Sprite lockedSprite;
        [SerializeField] private Sprite meterFrameSprite;
        [SerializeField] private Sprite meterFillSprite;

        [Header("Gardeners")]
        [Tooltip("Where Switch gardener and the Gardeners hold lead. docs/UI.md §6.11.")]
        [SerializeField] private ProfilePickerScreen profilePicker;

        [Header("Confirmation")]
        [Tooltip("The canvas-level dialog shared with the Market. docs/UI.md §6.10.")]
        [SerializeField] private ConfirmDialog confirmDialog;

        public const float RowHeight = 120f;
        public const float RowGap = 10f;

        /// <summary>
        /// Everything on the card that is not the grid: 34 margin, title,
        /// subtitle, the gaps, Back and its margin. 432 + a four-row grid of
        /// 510 is the specified 942; two rows give 682.
        /// </summary>
        public const float CardChrome = 432f;

        private const float BounceSeconds = 0.2f;
        private const float BouncePeak = 1.06f;

        private const string ResetPromise = "Your points and badges stay.";
        private const string ConfirmTitle = "Start a new garden?";
        private const string ConfirmLine = "This empties your garden.";
        private const string KeepLabel = "Keep my garden";
        private const string StartLabel = "Start again";
        private const string NothingToClear = "Nothing to clear yet.";
        private const string HoldToOpen = "Hold to open.";

        /// <summary>The teacher gate. docs/UI.md §6.9: 2000, not 3000, and linear.</summary>
        public const float GateSeconds = 2f;

        // The art pack's ink, #3A3226. Kept in step with SampleGardenBuilder,
        // SeedPicker, AchievementsScreen, ProgressScreen, MainMenuScreen and
        // DevelopersScreen; see docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);
        private static readonly Color MutedInk = new Color(0.227f, 0.196f, 0.149f, 0.80f);

        private sealed class Row
        {
            public SettingsRowKind Kind;
            public RectTransform Rect;
            public Image Icon;
            public TMP_Text Detail;
            public HoldGate Gate;
        }

        private readonly List<Row> _rows = new List<Row>();

        public bool IsOpen => panel != null && panel.activeSelf;

        public static float GridHeightFor(int rowCount) =>
            rowCount <= 0 ? 0f : rowCount * RowHeight + (rowCount - 1) * RowGap;

        public static float CardHeightFor(int rowCount) => CardChrome + GridHeightFor(rowCount);

        private void Awake()
        {
            // Nothing hides the panel here. The builder saves it inactive, so
            // Unity defers this Awake to the first Open(), and hiding it here
            // would switch off the SetActive(true) that ran it.
            WireExit(closeButton);
            WireExit(backButton);
        }

        private static void WireExit(Button button)
        {
            if (button == null) return;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(SoundId.UiBack);
                if (GameManager.Instance != null) GameManager.Instance.GoTo(GameState.MainMenu);
            });
        }

        public void Open()
        {
            if (panel != null) panel.SetActive(true);
            SetConfirmOpen(false);

            if (_rows.Count == 0) BuildRows();
            Redraw();
        }

        /// <summary>Hides the panel. Driven by the state change, like every other panel.</summary>
        public void Hide()
        {
            SetConfirmOpen(false);
            if (panel != null) panel.SetActive(false);
        }

        private void BuildRows()
        {
            if (grid == null || rows == null) return;

            foreach (SettingsRowKind kind in rows) _rows.Add(BuildRow(kind));

            float gridHeight = GridHeightFor(rows.Length);
            grid.sizeDelta = new Vector2(grid.sizeDelta.x, gridHeight);
            if (card != null) card.sizeDelta = new Vector2(card.sizeDelta.x, CardHeightFor(rows.Length));
        }

        /// <summary>Puts the current state on every row. Cheap, and only on open or tap.</summary>
        private void Redraw()
        {
            foreach (Row row in _rows)
            {
                // Rows are built once, so a Hide during a bounce would
                // otherwise leave one stuck at 1.06 on the next open.
                row.Rect.localScale = Vector3.one;
                if (row.Gate != null) row.Gate.Cancel();

                switch (row.Kind)
                {
                    case SettingsRowKind.Sound:
                        bool muted = AudioManager.IsMuted;
                        row.Icon.sprite = muted ? soundOffSprite : soundOnSprite;
                        row.Detail.text = muted ? "Off" : "On";
                        break;
                    case SettingsRowKind.NewGarden:
                        row.Detail.text = GardenIsEmpty() ? NothingToClear : ResetPromise;
                        break;
                    case SettingsRowKind.SwitchGardener:
                        SaveData profile = GameManager.Instance != null ? GameManager.Instance.Profile : null;
                        row.Icon.sprite = AvatarSprite(profile != null ? profile.AvatarId : "");
                        row.Detail.text = profile != null ? profile.PlayerName : "";
                        break;
                }
            }
        }

        /// <summary>The pack sprite for an avatar id; the first avatar for an empty or unknown one.</summary>
        private Sprite AvatarSprite(string avatarId)
        {
            if (avatarSprites == null || avatarSprites.Length == 0) return null;

            int index = AvatarAssignment.IndexOf(AvatarAssignment.Resolve(avatarId, 0));
            return avatarSprites[Mathf.Clamp(index, 0, avatarSprites.Length - 1)];
        }

        private void OnRowTapped(Row row)
        {
            switch (row.Kind)
            {
                case SettingsRowKind.Sound:
                    AudioManager.ToggleMute();
                    Redraw();
                    // After the change, so unmuting is confirmed by a sound and
                    // muting by silence - MuteToggle's rule.
                    AudioManager.Play(SoundId.UiTap);
                    StartCoroutine(Bounce(row.Rect));
                    break;

                case SettingsRowKind.NewGarden:
                    // An empty garden still answers the tap, but never asks the
                    // question: there is nothing to lose. §6.9 "Garden already empty".
                    if (GardenIsEmpty())
                    {
                        AudioManager.Play(SoundId.UiTap);
                        StartCoroutine(Bounce(row.Rect));
                        break;
                    }

                    AudioManager.Play(SoundId.UiPanel);
                    SetConfirmOpen(true);
                    break;

                // Non-destructive and child-safe, so no gate: it opens the
                // picker at any gardener count. docs/UI.md §6.9 row 2.
                case SettingsRowKind.SwitchGardener:
                    AudioManager.Play(SoundId.UiPanel);
                    OpenPicker(ProfilePickerMode.SwitchGardener);
                    break;
            }
        }

        /// <summary>The hold completed: the teacher's add, rename and remove. §6.9 "Full".</summary>
        private void OnGateOpened()
        {
            AudioManager.Play(SoundId.UiConfirm);
            OpenPicker(ProfilePickerMode.Teacher);
        }

        private void OpenPicker(ProfilePickerMode mode)
        {
            GameManager game = GameManager.Instance;
            if (profilePicker == null || game == null) return;

            profilePicker.Request(mode);
            game.GoTo(GameState.ProfilePicker);
        }

        private static bool GardenIsEmpty()
        {
            GameManager game = GameManager.Instance;
            return game == null || game.Profile == null || game.Profile.Plants.Count == 0;
        }

        private void SetConfirmOpen(bool open)
        {
            if (confirmDialog == null) return;

            if (!open)
            {
                confirmDialog.Hide();
                return;
            }

            // The name gets its own line; with no name the dialog leaves the
            // empty line out, so the body reads exactly as it always has.
            SaveData profile = GameManager.Instance != null ? GameManager.Instance.Profile : null;
            string name = profile != null ? profile.PlayerName : "";
            confirmDialog.Show(ConfirmTitle, name, ConfirmLine, ResetPromise,
                KeepLabel, StartLabel, newGardenSprite, StartNewGarden);
        }

        /// <summary>
        /// Empty the plots, then land in the garden so the child sees four
        /// empty plots and the seed picker - what happened, and that it was
        /// their doing. GardenScreen hears GardenReset and says so. The dialog
        /// has already closed itself before this runs.
        /// </summary>
        private void StartNewGarden()
        {
            AudioManager.Play(SoundId.UiConfirm);

            GameManager game = GameManager.Instance;
            if (game == null) return;

            game.ResetGarden();
            game.GoTo(GameState.Garden);
        }

        /// <summary>
        /// 860 x 120, AchievementsScreen.BuildCell's row: an 88 glyph and the
        /// 40 / 32 type pair. The whole row is the Button.
        /// </summary>
        private Row BuildRow(SettingsRowKind kind)
        {
            var rowGo = new GameObject($"Row_{kind}", typeof(RectTransform), typeof(Image));
            RectTransform rect = rowGo.GetComponent<RectTransform>();
            rect.SetParent(grid, false);

            Image background = rowGo.GetComponent<Image>();
            background.sprite = rowSprite;
            background.type = Image.Type.Sliced;
            // button_cream's 64 border would want 128 of a 120 row and Unity
            // would squash it through the detail line. docs/UI.md §6.9.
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

            TMP_Text title = Label("Title", rect, 2, 54, 40);
            title.color = Ink;

            TMP_Text detail = Label("Detail", rect, -54, -2, 32);
            detail.color = MutedInk;

            switch (kind)
            {
                case SettingsRowKind.Sound:
                    title.text = "Sound";
                    break;
                case SettingsRowKind.NewGarden:
                    title.text = "Start a new garden";
                    icon.sprite = newGardenSprite;
                    break;
                case SettingsRowKind.SwitchGardener:
                    title.text = "Switch gardener";
                    break;
                case SettingsRowKind.Gardeners:
                    title.text = "Gardeners";
                    icon.sprite = lockedSprite;
                    detail.text = HoldToOpen;
                    break;
            }

            var row = new Row { Kind = kind, Rect = rect, Icon = icon, Detail = detail };

            // The hold row is not a Button: a tap, or a hold let go early, must
            // do nothing and make no sound, or the gate becomes a toy. §6.9.
            if (kind == SettingsRowKind.Gardeners)
            {
                row.Gate = BuildGate(rowGo, rect, detail);
                return row;
            }

            // Never interactable = false, including on an empty garden: every
            // tap gets an answer inside 100 ms. docs/UI.md §2 and §6.9.
            var button = rowGo.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => OnRowTapped(row));

            return row;
        }

        /// <summary>
        /// The meter in the row's own Detail band: HoldTrack at (132, -28), 208
        /// x 52 - 4:1, because a Filled image does not slice and any other ratio
        /// squashes the caps - with HoldFill filling it left to right. §6.9.
        /// </summary>
        private HoldGate BuildGate(GameObject rowGo, RectTransform rect, TMP_Text detail)
        {
            var trackGo = new GameObject("HoldTrack", typeof(RectTransform), typeof(Image));
            RectTransform trackRect = trackGo.GetComponent<RectTransform>();
            trackRect.SetParent(rect, false);
            trackRect.anchorMin = new Vector2(0f, 0.5f);
            trackRect.anchorMax = new Vector2(0f, 0.5f);
            trackRect.pivot = new Vector2(0f, 0.5f);
            trackRect.anchoredPosition = new Vector2(132, -28);
            trackRect.sizeDelta = new Vector2(208, 52);

            Image track = trackGo.GetComponent<Image>();
            track.sprite = meterFrameSprite;
            track.raycastTarget = false;

            var fillGo = new GameObject("HoldFill", typeof(RectTransform), typeof(Image));
            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.SetParent(trackRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            Image fill = fillGo.GetComponent<Image>();
            fill.sprite = meterFillSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.raycastTarget = false;

            var gate = rowGo.AddComponent<HoldGate>();
            gate.Initialise(trackGo, fill, detail.gameObject, GateSeconds, OnGateOpened);
            return gate;
        }

        /// <summary>
        /// 1.0 to 1.06 and back over 200 ms - DevelopersScreen's bounce. A
        /// coroutine, not a tween: DOTween is not in the project.
        /// </summary>
        private static IEnumerator Bounce(RectTransform rect)
        {
            float elapsed = 0f;

            while (elapsed < BounceSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / BounceSeconds);
                float scale = Mathf.Lerp(1f, BouncePeak, Mathf.Sin(t * Mathf.PI));

                rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            rect.localScale = Vector3.one;
        }

        private static TMP_Text Label(string name, RectTransform parent, float yMin, float yMax, float fontSize)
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
            label.alignment = TextAlignmentOptions.Left;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }
    }
}
