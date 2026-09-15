using System.Collections;
using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>Which of the picker's three faces is up. Not GameStates - one panel, one state.</summary>
    public enum ProfilePickerMode
    {
        /// <summary>Cold start at two or more gardeners: no close disc, a tile is the only way on.</summary>
        ColdStart,

        /// <summary>Settings' Switch gardener: child mode plus the close disc back to Settings.</summary>
        SwitchGardener,

        /// <summary>Behind Settings' 2000 ms hold: add, rename and remove on the same grid.</summary>
        Teacher
    }

    /// <summary>
    /// "Who is playing?" - a child finds their own picture among up to eight,
    /// taps it once, and is in their garden. Behind Settings' hold gate the same
    /// grid is teacher mode, where gardeners are added, renamed and removed.
    /// docs/UI.md §6.11, docs/PROFILES.md.
    ///
    /// The builder makes the frame; tiles and avatar cells are built here once
    /// and reused, because the grid is redrawn on every open and after every
    /// teacher edit. There is no Update: everything happens on a tap.
    ///
    /// It decides nothing about the roster. When to ask, who can be removed,
    /// which avatars are free and what a valid name is are LGH.Core rules;
    /// every change goes through GameManager, whose ProfileSession keeps each
    /// child's progress in that child's own file.
    /// </summary>
    public class ProfilePickerScreen : MonoBehaviour
    {
        [Header("Card")]
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform card;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private RectTransform grid;
        [SerializeField] private CanvasGroup gridGroup;
        [SerializeField] private TMP_Text helpLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Button doneButton;

        [Header("Gardener card")]
        [SerializeField] private GameObject gardenerPanel;
        [SerializeField] private RectTransform gardenerCard;
        [SerializeField] private TMP_Text gardenerTitle;
        [SerializeField] private Button gardenerCloseButton;
        [SerializeField] private TMP_InputField nameField;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private RectTransform avatarGrid;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button removeButton;

        [Header("Sprites")]
        [Tooltip("button_cream, at pixelsPerUnitMultiplier 2 - docs/UI.md §6.11, \"A tile\".")]
        [SerializeField] private Sprite tileSprite;
        [SerializeField] private Sprite pickedTileSprite;
        [SerializeField] private Sprite tickSprite;
        [SerializeField] private Sprite lockedSprite;
        [SerializeField] private Sprite addSprite;
        [SerializeField] private Sprite removeGlyph;

        [Tooltip("The eight avatars, in AvatarAssignment.List order. Filled by the builder.")]
        [SerializeField] private Sprite[] avatarSprites;

        [Header("Remove confirmation")]
        [Tooltip("The canvas-level dialog shared with Settings and the Market.")]
        [SerializeField] private ConfirmDialog confirmDialog;

        // --- Layout, docs/UI.md §6.11. UI constants, not rules. ---

        public const float TileHeight = 296f;
        public const float TileGap = 16f;

        /// <summary>Title, subtitle, gaps, help line and margins around a child-mode grid.</summary>
        public const float ChildChrome = 340f;

        /// <summary>Title, subtitle, gaps, status, Done and margins around a teacher-mode grid.</summary>
        public const float TeacherChrome = 504f;

        public const float EditCardHeight = 1128f;
        public const float NewCardHeight = 940f;

        /// <summary>The tap commits a quarter-second after the finger lands (§11's 150-300 ms band).</summary>
        public const float CommitSeconds = 0.25f;

        /// <summary>1.06, not 1.08: 13 units per side stays inside the 16 gap.</summary>
        public const float PickedScale = 1.06f;

        private const float PickGrowSeconds = 0.15f;
        private const float BounceSeconds = 0.2f;
        private const float FieldBouncePeak = 1.04f;
        private const float TakenAlpha = 0.35f;

        public static int RowsFor(int slots) => Mathf.Max(1, (slots + 1) / 2);

        public static float GridHeightFor(int slots)
        {
            int rows = RowsFor(slots);
            return rows * TileHeight + (rows - 1) * TileGap;
        }

        public static float CardHeightFor(int slots, bool teacher) =>
            (teacher ? TeacherChrome : ChildChrome) + GridHeightFor(slots);

        // --- Strings, §6.11 verbatim. ---

        private const string ChildTitle = "Who is playing?";
        private const string ChildSubtitle = "Tap your picture.";
        private const string TeacherTitle = "Gardeners";
        private const string TeacherSubtitle = "Tap a gardener to change it.";
        private const string Unreadable = "Ask your teacher";
        private const string AddName = "New gardener";
        private const string EditTitle = "Change gardener";
        private const string NameHint = "1 to 14 letters. Two can share a name.";
        private const string EmptyNameHint = "Type a name first.";

        private const string RemoveTitle = "Remove this gardener?";
        private const string RemoveLine2 = "Their garden, points and badges";
        private const string RemoveLine3 = "go away from this tablet.";
        private const string BrokenLine1 = "This gardener will not open.";
        private const string BrokenLine2 = "Remove the tile to free the space.";
        private const string BrokenLine3 = "Ask the team to check the file.";
        private const string KeepLabel = "Keep gardener";
        private const string RemoveLabel = "Remove";

        // The art pack's ink, #3A3226. Kept in step with SampleGardenBuilder and
        // the other screens; see docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);
        private static readonly Color MutedInk = new Color(0.227f, 0.196f, 0.149f, 0.80f);
        private static readonly Color TakenTint = new Color(1f, 1f, 1f, TakenAlpha);

        private sealed class Tile
        {
            public Button Button;
            public RectTransform Rect;
            public Image Background;
            public Image Avatar;
            public TMP_Text Name;
            public GameObject Tick;
        }

        private sealed class Cell
        {
            public RectTransform Rect;
            public Image Background;
            public Image Glyph;
            public Image Badge;
        }

        private readonly List<Tile> _tiles = new List<Tile>();
        private readonly List<Cell> _cells = new List<Cell>();

        private GameManager _game;
        private ProfilePickerMode? _requested;
        private ProfilePickerMode _mode;
        private List<ProfileSummary> _profiles = new List<ProfileSummary>();
        private int _shown;
        private Coroutine _committing;

        private string _editingId;
        private string _editAvatar;
        private List<string> _taken = new List<string>();

        public ProfilePickerMode Mode => _mode;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            // Nothing hides the panel here: the builder saves it inactive, so
            // this Awake runs inside the first Open's SetActive(true).
            Wire(closeButton, ExitWithSound);
            Wire(doneButton, ExitWithSound);
            Wire(gardenerCloseButton, CloseGardenerCardWithSound);
            Wire(saveButton, SaveGardener);
            Wire(removeButton, AskToRemoveEdited);

            if (nameField != null)
            {
                // Enter or the keyboard's Done only lets go of the field. Save is
                // the one commit, so a half-typed name is never saved by a key.
                nameField.onSubmit.RemoveAllListeners();
                nameField.onSubmit.AddListener(_ => ReleaseNameField());
            }
        }

        private static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        /// <summary>
        /// Says which face the next Open shows. Settings calls this and then
        /// GoTo(ProfilePicker); a cold start calls nothing and gets ColdStart.
        /// </summary>
        public void Request(ProfilePickerMode mode) => _requested = mode;

        public void Open()
        {
            _game = GameManager.Instance;
            if (_game == null)
            {
                Debug.LogError("[ProfilePickerScreen] No GameManager in the scene.");
                return;
            }

            _mode = _requested ?? ProfilePickerMode.ColdStart;
            _requested = null;

            if (panel != null) panel.SetActive(true);
            SetGardenerCardOpen(false);
            Rebuild();
        }

        /// <summary>Hides the panel. Driven by the state change, like every other panel.</summary>
        public void Hide()
        {
            if (_committing != null) StopCoroutine(_committing);
            _committing = null;

            SetGardenerCardOpen(false);
            if (panel != null) panel.SetActive(false);
        }

        // ---------------------------------------------------------------
        // The grid
        // ---------------------------------------------------------------

        private void Rebuild()
        {
            _profiles = _game.ListProfiles();
            _shown = Mathf.Min(_profiles.Count, ProfileRoster.MaxProfiles);
            if (_profiles.Count > ProfileRoster.MaxProfiles)
            {
                Debug.LogWarning($"[ProfilePickerScreen] {_profiles.Count} profiles on the tablet; showing the first {ProfileRoster.MaxProfiles}.");
            }

            bool teacher = _mode == ProfilePickerMode.Teacher;
            int slots = teacher ? ProfileRoster.TeacherSlots(_profiles.Count) : _shown;

            while (_tiles.Count < ProfileRoster.MaxProfiles + 1) _tiles.Add(BuildTile(_tiles.Count));

            for (int i = 0; i < _tiles.Count; i++)
            {
                Tile tile = _tiles[i];
                tile.Rect.gameObject.SetActive(i < slots);
                tile.Rect.localScale = Vector3.one;
                tile.Background.sprite = tileSprite;
                tile.Tick.SetActive(false);

                if (i >= slots) continue;
                if (i < _shown) DrawProfile(tile, _profiles[i], i);
                else DrawAdd(tile);
            }

            if (grid != null) grid.sizeDelta = new Vector2(grid.sizeDelta.x, GridHeightFor(slots));
            if (card != null) card.sizeDelta = new Vector2(card.sizeDelta.x, CardHeightFor(slots, teacher));
            if (gridGroup != null) gridGroup.interactable = true;

            DrawChrome(teacher);
        }

        private void DrawProfile(Tile tile, ProfileSummary profile, int position)
        {
            if (profile.Readable)
            {
                tile.Avatar.sprite = AvatarSprite(AvatarAssignment.Resolve(profile.AvatarId, position));
                tile.Name.text = profile.PlayerName;
                tile.Name.color = Ink;
            }
            else
            {
                // PROFILES.md §3: still drawn, file untouched. The avatar is
                // inside the file that will not open, so the padlock stands in.
                tile.Avatar.sprite = lockedSprite;
                tile.Name.text = Unreadable;
                tile.Name.color = MutedInk;
            }
        }

        private void DrawAdd(Tile tile)
        {
            tile.Avatar.sprite = addSprite;
            tile.Name.text = AddName;
            tile.Name.color = MutedInk;
        }

        private void DrawChrome(bool teacher)
        {
            if (titleLabel != null) titleLabel.text = teacher ? TeacherTitle : ChildTitle;

            if (subtitleLabel != null)
            {
                // Child: Reading 40 at full ink - on this card it is the
                // instruction. Teacher: §6.1's Label 32, addressed to an adult.
                RectTransform rect = subtitleLabel.rectTransform;
                rect.anchoredPosition = new Vector2(0, teacher ? -156 : -160);
                rect.sizeDelta = new Vector2(720, teacher ? 48 : 56);
                subtitleLabel.fontSize = teacher ? 32 : 40;
                subtitleLabel.color = teacher ? MutedInk : Ink;
                subtitleLabel.text = teacher ? TeacherSubtitle : ChildSubtitle;
            }

            // No disc on a cold start: there is nothing behind it to go back to.
            if (closeButton != null) closeButton.gameObject.SetActive(_mode != ProfilePickerMode.ColdStart);
            if (helpLabel != null) helpLabel.gameObject.SetActive(!teacher);
            if (doneButton != null) doneButton.gameObject.SetActive(teacher);

            if (statusLabel != null)
            {
                statusLabel.gameObject.SetActive(teacher);
                int count = _profiles.Count;
                statusLabel.text = ProfileRoster.CanAdd(count)
                    ? $"{count} of {ProfileRoster.MaxProfiles} gardeners"
                    : $"{ProfileRoster.MaxProfiles} of {ProfileRoster.MaxProfiles}. This tablet is full.";
            }
        }

        private void OnTileTapped(int index)
        {
            if (_committing != null || index >= _tiles.Count) return;

            Tile tile = _tiles[index];

            if (_mode == ProfilePickerMode.Teacher)
            {
                if (index >= _shown) OpenGardenerCard(null, index);
                else if (!_profiles[index].Readable)
                {
                    AudioManager.Play(SoundId.UiPanel);
                    AskToRemove(_profiles[index]);
                }
                else OpenGardenerCard(_profiles[index], index);
                return;
            }

            if (index >= _shown) return;

            // §6.1's inert row: it answers, and does nothing else.
            if (!_profiles[index].Readable)
            {
                AudioManager.Play(SoundId.UiTap);
                StartCoroutine(Bounce(tile.Rect, PickedScale));
                return;
            }

            _committing = StartCoroutine(Commit(tile, _profiles[index].ProfileId));
        }

        /// <summary>
        /// §6.11 "The tap": sound, grid locked, green and ticked at once; the
        /// tile grows to 1.06 over 150 ms; at 250 ms the gardener opens and the
        /// menu comes up. Killed before 250 ms, nothing was written.
        /// </summary>
        private IEnumerator Commit(Tile tile, string profileId)
        {
            AudioManager.Play(SoundId.UiConfirm);
            if (gridGroup != null) gridGroup.interactable = false;
            tile.Background.sprite = pickedTileSprite;
            tile.Tick.SetActive(true);

            float elapsed = 0f;
            while (elapsed < CommitSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / PickGrowSeconds);
                float scale = Mathf.Lerp(1f, PickedScale, 1f - (1f - t) * (1f - t));
                tile.Rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            _committing = null;

            if (_game.SelectProfile(profileId))
            {
                _game.GoTo(GameState.MainMenu);
                yield break;
            }

            // The file stopped loading between the scan and the tap: redraw,
            // which shows it as the tile it now is.
            Rebuild();
        }

        /// <summary>
        /// Close disc and Done. From Switch gardener, back to Settings. From
        /// teacher mode, back to Settings too - unless the open gardener was
        /// just removed, because a removed profile never stays loaded: then
        /// the child picker (two or more left) or the only gardener opens.
        /// </summary>
        private void ExitWithSound()
        {
            AudioManager.Play(SoundId.UiBack);

            if (_game.Profile != null)
            {
                _game.GoTo(GameState.Settings);
                return;
            }

            List<ProfileSummary> profiles = _game.ListProfiles();
            switch (ProfileRoster.ColdStart(profiles))
            {
                case ColdStartAction.Ask:
                    _mode = ProfilePickerMode.ColdStart;
                    SetGardenerCardOpen(false);
                    Rebuild();
                    break;

                case ColdStartAction.OpenFirst:
                    ProfileSummary only = ProfileRoster.OpenWithoutPicker(profiles);
                    if (only != null && _game.SelectProfile(only.ProfileId)) _game.GoTo(GameState.MainMenu);
                    break;

                default:
                    SaveData created = _game.CreateProfile(ProfileNames.DefaultName,
                        AvatarAssignment.FirstFree(AvatarAssignment.TakenByOthers(profiles, null)));
                    if (created != null && _game.SelectProfile(created.ProfileId)) _game.GoTo(GameState.MainMenu);
                    break;
            }
        }

        // ---------------------------------------------------------------
        // The gardener card
        // ---------------------------------------------------------------

        private void OpenGardenerCard(ProfileSummary profile, int position)
        {
            AudioManager.Play(SoundId.UiPanel);

            _editingId = profile?.ProfileId;
            _taken = AvatarAssignment.TakenByOthers(_profiles, _editingId);
            _editAvatar = profile != null
                ? AvatarAssignment.Resolve(profile.AvatarId, position)
                : AvatarAssignment.FirstFree(_taken);

            bool canRemove = profile != null && ProfileRoster.CanRemoveGardener(_profiles, profile.ProfileId);

            if (gardenerTitle != null) gardenerTitle.text = profile != null ? EditTitle : AddName;
            if (removeButton != null) removeButton.gameObject.SetActive(canRemove);
            if (gardenerCard != null)
            {
                gardenerCard.sizeDelta = new Vector2(gardenerCard.sizeDelta.x, canRemove ? EditCardHeight : NewCardHeight);
            }

            if (nameField != null)
            {
                nameField.text = profile != null ? profile.PlayerName : "";
                nameField.transform.localScale = Vector3.one;
            }
            SetHint(NameHint, MutedInk);

            while (_cells.Count < AvatarAssignment.List.Count) _cells.Add(BuildCell(_cells.Count));
            DrawCells();

            SetGardenerCardOpen(true);
        }

        private void DrawCells()
        {
            for (int i = 0; i < _cells.Count; i++)
            {
                Cell cell = _cells[i];
                AvatarCell state = AvatarAssignment.CellFor(AvatarAssignment.List[i], _editAvatar, _taken);

                cell.Rect.localScale = Vector3.one;
                cell.Background.sprite = state == AvatarCell.Own ? pickedTileSprite : tileSprite;
                cell.Glyph.color = state == AvatarCell.Taken ? TakenTint : Color.white;
                cell.Badge.gameObject.SetActive(state != AvatarCell.Free);
                cell.Badge.sprite = state == AvatarCell.Own ? tickSprite : lockedSprite;
            }
        }

        private void OnCellTapped(int index)
        {
            AudioManager.Play(SoundId.UiTap);

            string avatar = AvatarAssignment.List[index];
            if (AvatarAssignment.CellFor(avatar, _editAvatar, _taken) == AvatarCell.Free)
            {
                _editAvatar = avatar;
                DrawCells();
                return;
            }

            StartCoroutine(Bounce(_cells[index].Rect, PickedScale));
        }

        /// <summary>
        /// Save is never interactable = false (§6.9's rule). A name the Core rule
        /// will not accept bounces the field and says why; a valid one is
        /// written, the card closes and the grid redraws.
        /// </summary>
        private void SaveGardener()
        {
            string raw = nameField != null ? nameField.text : "";

            bool saved = ProfileNames.IsValid(raw) && (_editingId == null
                ? _game.CreateProfile(raw, _editAvatar) != null
                : _game.EditProfile(_editingId, raw, _editAvatar));

            if (!saved)
            {
                AudioManager.Play(SoundId.UiTap);
                SetHint(ProfileNames.Normalize(raw).Length == 0 ? EmptyNameHint : NameHint, Ink);
                if (nameField != null) StartCoroutine(Bounce((RectTransform)nameField.transform, FieldBouncePeak));
                return;
            }

            AudioManager.Play(SoundId.UiConfirm);
            SetGardenerCardOpen(false);
            Rebuild();
        }

        private void CloseGardenerCardWithSound()
        {
            AudioManager.Play(SoundId.UiBack);
            SetGardenerCardOpen(false);
        }

        private void SetGardenerCardOpen(bool open)
        {
            if (!open) ReleaseNameField();
            if (gardenerPanel != null) gardenerPanel.SetActive(open);
        }

        private void ReleaseNameField()
        {
            if (nameField != null) nameField.DeactivateInputField();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void SetHint(string text, Color color)
        {
            if (hintLabel == null) return;

            hintLabel.text = text;
            hintLabel.color = color;
        }

        // ---------------------------------------------------------------
        // Remove
        // ---------------------------------------------------------------

        private void AskToRemoveEdited()
        {
            foreach (ProfileSummary profile in _profiles)
            {
                if (profile.ProfileId == _editingId)
                {
                    AudioManager.Play(SoundId.UiPanel);
                    AskToRemove(profile);
                    return;
                }
            }
        }

        /// <summary>§6.9's confirmation, byte-for-byte, with remove's words. The name gets its own line.</summary>
        private void AskToRemove(ProfileSummary profile)
        {
            if (confirmDialog == null) return;

            string id = profile.ProfileId;
            if (profile.Readable)
            {
                confirmDialog.Show(RemoveTitle, profile.PlayerName, RemoveLine2, RemoveLine3,
                    KeepLabel, RemoveLabel, removeGlyph, () => Remove(id));
            }
            else
            {
                confirmDialog.Show(RemoveTitle, BrokenLine1, BrokenLine2, BrokenLine3,
                    KeepLabel, RemoveLabel, removeGlyph, () => Remove(id));
            }
        }

        /// <summary>Moves the files to profiles/removed/ (D24.2), closes both overlays, redraws.</summary>
        private void Remove(string profileId)
        {
            bool removed = _game.RemoveProfile(profileId);
            AudioManager.Play(removed ? SoundId.UiConfirm : SoundId.UiTap);

            SetGardenerCardOpen(false);
            Rebuild();
        }

        // ---------------------------------------------------------------
        // Building the reused pieces
        // ---------------------------------------------------------------

        private Sprite AvatarSprite(string avatarId)
        {
            if (avatarSprites == null || avatarSprites.Length == 0) return null;

            int index = AvatarAssignment.IndexOf(avatarId);
            return avatarSprites[Mathf.Clamp(index, 0, avatarSprites.Length - 1)];
        }

        /// <summary>
        /// 432 x 296 (the grid sets the size): button_cream at ppuM 2, a 192
        /// avatar 24 from the top, the name in the 224..272 band, and the tick.
        /// The whole tile is the Button.
        /// </summary>
        private Tile BuildTile(int index)
        {
            var go = new GameObject($"Tile_{index}", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(grid, false);

            Image background = go.GetComponent<Image>();
            background.sprite = tileSprite;
            background.type = Image.Type.Sliced;
            // At ppuM 1 the face outline runs through the name's descenders.
            background.pixelsPerUnitMultiplier = 2f;

            Image avatar = Child<Image>("Avatar", rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(192, 192));
            avatar.preserveAspect = true;
            avatar.raycastTarget = false;

            TMP_Text name = Child<TextMeshProUGUI>("Name", rect, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(-48, 48));
            name.fontSize = 40;
            name.alignment = TextAlignmentOptions.Center;
            name.raycastTarget = false;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;

            Image tick = Child<Image>("Tick", rect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-16, -16), new Vector2(64, 64));
            tick.sprite = tickSprite;
            tick.preserveAspect = true;
            tick.raycastTarget = false;
            tick.gameObject.SetActive(false);

            var button = go.GetComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            int captured = index;
            button.onClick.AddListener(() => OnTileTapped(captured));

            return new Tile
            {
                Button = button, Rect = rect, Background = background, Avatar = avatar, Name = name,
                Tick = tick.gameObject
            };
        }

        /// <summary>180 x 180 (the grid sets the size), a 144 glyph centred, and a 60 corner badge.</summary>
        private Cell BuildCell(int index)
        {
            var go = new GameObject($"Avatar_{AvatarAssignment.List[index]}", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(avatarGrid, false);

            Image background = go.GetComponent<Image>();
            background.sprite = tileSprite;
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 2f;

            Image glyph = Child<Image>("Glyph", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(144, 144));
            glyph.sprite = AvatarSprite(AvatarAssignment.List[index]);
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;

            Image badge = Child<Image>("Badge", rect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(4, 4), new Vector2(60, 60));
            badge.preserveAspect = true;
            badge.raycastTarget = false;

            var button = go.GetComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            int captured = index;
            button.onClick.AddListener(() => OnCellTapped(captured));

            return new Cell { Rect = rect, Background = background, Glyph = glyph, Badge = badge };
        }

        private static T Child<T>(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return go.AddComponent<T>();
        }

        /// <summary>1.0 to the peak and back over 200 ms. A coroutine, not a tween: DOTween is not in the project.</summary>
        private static IEnumerator Bounce(RectTransform rect, float peak)
        {
            float elapsed = 0f;

            while (elapsed < BounceSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / BounceSeconds);
                float scale = Mathf.Lerp(1f, peak, Mathf.Sin(t * Mathf.PI));

                rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            rect.localScale = Vector3.one;
        }
    }
}
