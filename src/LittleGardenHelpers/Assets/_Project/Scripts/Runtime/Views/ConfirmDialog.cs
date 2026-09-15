using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The game's one confirmation card, with two callers: Settings ("Start a
    /// new garden") and the Market (buying a tool). docs/UI.md §6.9 and §6.10.
    ///
    /// A GameObject has one parent, so a dialog both panels share cannot be a
    /// child of either. It is a full-screen canvas child with its own inert
    /// backdrop, built after both panels and before the toast.
    ///
    /// One shape, learned once: the safe answer is first, larger and a type
    /// step bigger, and it always means "leave everything as it is". The
    /// dialog owns that answer - it plays UiBack and closes. The act answer
    /// closes the dialog and hands over to the caller, who plays the sound for
    /// what actually happened.
    ///
    /// Not a GameState: it is an overlay over whichever panel called it.
    /// </summary>
    public class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private Button safeButton;
        [SerializeField] private TMP_Text safeLabel;
        [SerializeField] private Button actButton;
        [SerializeField] private TMP_Text actLabel;
        [SerializeField] private Image actGlyph;

        private Action _onAct;

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            // Nothing hides the panel here: the builder saves it inactive, so
            // this Awake runs inside the first Show's SetActive(true).
            if (safeButton != null)
            {
                safeButton.onClick.RemoveAllListeners();
                safeButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiBack);
                    Hide();
                });
            }

            if (actButton != null)
            {
                actButton.onClick.RemoveAllListeners();
                actButton.onClick.AddListener(Act);
            }
        }

        /// <summary>
        /// Opens the card. Empty body lines are left out rather than drawn as a
        /// blank line, so a profile with no name still reads as two lines.
        /// </summary>
        public void Show(string title, string line1, string line2, string line3,
            string safe, string act, Sprite glyph, Action onAct)
        {
            _onAct = onAct;

            if (titleLabel != null) titleLabel.text = title;
            if (bodyLabel != null) bodyLabel.text = JoinLines(line1, line2, line3);
            if (safeLabel != null) safeLabel.text = safe;
            if (actLabel != null) actLabel.text = act;
            if (actGlyph != null) actGlyph.sprite = glyph;

            if (panel != null) panel.SetActive(true);
        }

        public void Hide()
        {
            _onAct = null;
            if (panel != null) panel.SetActive(false);
        }

        private void Act()
        {
            Action onAct = _onAct;
            Hide();
            onAct?.Invoke();
        }

        private static string JoinLines(string a, string b, string c)
        {
            string text = string.IsNullOrEmpty(a) ? "" : a;
            if (!string.IsNullOrEmpty(b)) text = text.Length == 0 ? b : text + "\n" + b;
            if (!string.IsNullOrEmpty(c)) text = text.Length == 0 ? c : text + "\n" + c;
            return text;
        }
    }
}
