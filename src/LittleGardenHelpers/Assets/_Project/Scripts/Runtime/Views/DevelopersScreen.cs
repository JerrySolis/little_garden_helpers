using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>Who made this: one name, one role, one garden tool.</summary>
    [Serializable]
    public struct Maker
    {
        public string name;
        public string role;
        public Sprite glyph;
    }

    /// <summary>
    /// The credits card: adult-facing content on a screen a seven-year-old
    /// will open by accident and want out of. Everything here follows from
    /// that one sentence.
    ///
    /// A panel and a state, not a scene - the same argument
    /// <see cref="MainMenuScreen"/> makes, and it holds harder here, because
    /// this panel is opened from a screen that is already drawn.
    ///
    /// Modelled on <see cref="AchievementsScreen"/>: same 960 card, same 56
    /// title, same close disc, same 860 x 120 row. A child who has opened
    /// Badges has already learned this card, so a novel per-screen layout
    /// would be a bug rather than a flourish.
    ///
    /// **Both exits go to MainMenu, not Garden** - as on
    /// <see cref="SettingsScreen"/>, the other panel opened from the menu.
    /// Every other panel's close goes to the garden, so pattern-matching
    /// gets this wrong, and the
    /// failure is invisible in code review and obvious to a child: they tap
    /// the credits from the menu and land in the garden having never pressed
    /// Play. See docs/UI.md §6.1 and docs/ARCHITECTURE.md §2.2.
    /// </summary>
    public class DevelopersScreen : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backButton;

        [Header("Makers")]
        [SerializeField] private RectTransform makerGrid;

        [Tooltip("One row each, in the order they are shown. Real names are " +
                 "filled in by SampleGardenBuilder.Makers - see the TODO there.")]
        [SerializeField] private Maker[] makers;

        [Tooltip("button_cream. The badge cabinet's cell fill, so the rows " +
                 "here and the rows there are the same object to a child.")]
        [SerializeField] private Sprite rowSprite;

        /// <summary>How long a tapped row takes to bounce and settle.</summary>
        private const float BounceSeconds = 0.2f;

        /// <summary>How far a tapped row grows at the top of the bounce.</summary>
        private const float BouncePeak = 1.06f;

        // The art pack's ink, #3A3226. Kept in step with SampleGardenBuilder,
        // SeedPicker, AchievementsScreen, ProgressScreen and MainMenuScreen;
        // see docs/UI.md §1.
        private static readonly Color Ink = new Color(0.227f, 0.196f, 0.149f);

        private static readonly Color MutedInk = new Color(0.227f, 0.196f, 0.149f, 0.80f);

        private readonly List<GameObject> _rows = new List<GameObject>();

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            // Nothing hides the panel here. The builder saves it inactive, so
            // Unity defers this Awake to the first Open(), and hiding it here
            // would switch off the SetActive(true) that ran it.
            Wire(closeButton);
            Wire(backButton);
        }

        /// <summary>
        /// Two exits, on purpose, and both do the same thing. The 120 disc is
        /// the learned gesture - it is where "out" lives on Quiz, Badges and
        /// Progress. The 560 x 140 Back button exists because this is the only
        /// panel whose content a child cannot read, so the way out has to be a
        /// word and a picture rather than a disc in a corner.
        /// </summary>
        private static void Wire(Button button)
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
            Rebuild();
        }

        /// <summary>Hides the panel. Driven by the state change, like every other panel.</summary>
        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        /// <summary>
        /// Read-only and static: there is no profile to read and nothing here
        /// is unlocked, counted or earned, so it is rebuilt from scratch on
        /// every open with nothing to keep in step.
        /// </summary>
        private void Rebuild()
        {
            foreach (GameObject row in _rows)
            {
                if (row != null) Destroy(row);
            }
            _rows.Clear();

            if (makerGrid == null || makers == null) return;

            foreach (Maker maker in makers) BuildRow(maker);
        }

        /// <summary>
        /// 860 x 120, which is AchievementsScreen.BuildCell with different
        /// strings: same cell, same 88 glyph, same two-line type pair. There
        /// are two row shapes in this game and there is no reason for a third.
        /// </summary>
        private void BuildRow(Maker maker)
        {
            var rowGo = new GameObject($"Maker_{maker.role}", typeof(RectTransform), typeof(Image));
            RectTransform rect = rowGo.GetComponent<RectTransform>();
            rect.SetParent(makerGrid, false);

            Image background = rowGo.GetComponent<Image>();
            background.sprite = rowSprite;
            background.type = Image.Type.Sliced;
            // Same 64-border clamp as BuildCell: at 1 the outline runs through
            // the Role line. docs/UI.md §6.1 and §6.9.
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
            icon.sprite = maker.glyph;

            TMP_Text name = Label("Name", rect, 2, 54, 40);
            name.text = maker.name;
            name.color = Ink;

            TMP_Text role = Label("Role", rect, -54, -2, 32);
            role.text = maker.role;
            role.color = MutedInk;

            // A seven-year-old will tap a row, and a row that does nothing at
            // all is a false affordance - the same thing §6 rejected once for
            // the menu chips. So the row answers, and answers with the
            // cheapest honest thing there is: it bounces and it clicks. No
            // navigation, no state change, nothing to undo.
            var button = rowGo.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(SoundId.UiTap);
                StartCoroutine(Bounce(rect));
            });

            _rows.Add(rowGo);
        }

        /// <summary>
        /// 1.0 to 1.06 and back over 200 ms, ease-out.
        ///
        /// A coroutine rather than a tween: DOTween is planned but not in the
        /// project (docs/TECH_STACK.md), and one bounce on one row does not
        /// justify adding a package to a 4 GB build machine. The coroutine
        /// runs on this component, which lives on the panel's backdrop, so
        /// closing the panel stops it mid-bounce - hence the reset in Rebuild
        /// by way of building the rows fresh.
        /// </summary>
        private static IEnumerator Bounce(RectTransform rect)
        {
            float elapsed = 0f;

            while (elapsed < BounceSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / BounceSeconds);

                // Up on the first half, back on the second, eased so it
                // decelerates into both ends rather than snapping.
                float shape = Mathf.Sin(t * Mathf.PI);
                float scale = Mathf.Lerp(1f, BouncePeak, shape);

                rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            rect.localScale = Vector3.one;
        }

        /// <summary>
        /// One line of a maker row. The two y offsets are given rather than a
        /// centre and a height because the two lines stack, exactly as
        /// AchievementsScreen.Label does it.
        /// </summary>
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

            // Deliberately no wrap. A wrapped name would collide with the role
            // line below it; past about 36 characters a name clips instead,
            // which is why docs/UI.md §6.1 says to confirm the real names
            // before beta.
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }
    }
}
