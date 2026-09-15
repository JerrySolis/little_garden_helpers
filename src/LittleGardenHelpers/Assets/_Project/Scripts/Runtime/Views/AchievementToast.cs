using System.Collections;
using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The little banner that drops in when a badge is earned.
    ///
    /// Unlocks are queued rather than shown on top of each other: harvesting the
    /// tenth crop can earn two badges at once, and a child should get to see
    /// both.
    /// </summary>
    public class AchievementToast : MonoBehaviour
    {
        [SerializeField] private RectTransform banner;
        [SerializeField] private Image badgeIcon;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text descriptionLabel;

        [Tooltip("Indexed by AchievementDefinition.BadgeStyle: star, badge, heart, coin, level.")]
        [SerializeField] private Sprite[] badgeSprites;

        [Tooltip("Child of the badge icon. Shown only on a level-up, drawing the level on level_badge.")]
        [SerializeField] private TMP_Text levelNumberLabel;

        [Header("Motion")]
        [SerializeField] private float hiddenY = 260f;
        [SerializeField] private float shownY = -170f;
        [SerializeField] private float slideSeconds = 0.35f;
        [SerializeField] private float holdSeconds = 2.5f;

        private readonly Queue<AchievementDefinition> _pending = new Queue<AchievementDefinition>();
        private Coroutine _running;

        private void Awake() => Hide();

        private void Hide()
        {
            if (banner == null) return;

            Vector2 position = banner.anchoredPosition;
            banner.anchoredPosition = new Vector2(position.x, hiddenY);
            banner.gameObject.SetActive(false);
        }

        /// <summary>
        /// Drops every queued badge and hides the banner. Called when the
        /// gardener changes, so a badge earned by one child is never announced
        /// to the next (docs/UI.md §6.11, Wiring).
        /// </summary>
        public void Clear()
        {
            _pending.Clear();
            if (_running != null) StopCoroutine(_running);
            _running = null;
            Hide();
        }

        /// <summary>Queues a badge to be announced.</summary>
        public void Show(AchievementDefinition definition)
        {
            if (definition == null || banner == null) return;

            _pending.Enqueue(definition);
            if (_running == null) _running = StartCoroutine(RunQueue());
        }

        private IEnumerator RunQueue()
        {
            while (_pending.Count > 0)
            {
                yield return Announce(_pending.Dequeue());
            }

            _running = null;
        }

        private IEnumerator Announce(AchievementDefinition definition)
        {
            if (titleLabel != null) titleLabel.text = definition.Title;
            if (descriptionLabel != null) descriptionLabel.text = definition.Description;

            if (badgeIcon != null && badgeSprites != null && badgeSprites.Length > 0)
            {
                int style = Mathf.Clamp(definition.BadgeStyle, 0, badgeSprites.Length - 1);
                badgeIcon.sprite = badgeSprites[style];
            }

            if (levelNumberLabel != null)
            {
                bool levelUp = definition.BadgeStyle == LevelToast.LevelBadgeStyle;
                levelNumberLabel.gameObject.SetActive(levelUp);
                if (levelUp) levelNumberLabel.text = definition.Threshold.ToString();
            }

            banner.gameObject.SetActive(true);
            // Played here rather than in Show, so two badges earned by the same
            // harvest are heard one at a time with their own banner.
            AudioManager.Play(SoundId.BadgeUnlocked);

            yield return Slide(hiddenY, shownY);
            yield return new WaitForSecondsRealtime(holdSeconds);
            yield return Slide(shownY, hiddenY);

            banner.gameObject.SetActive(false);
        }

        private IEnumerator Slide(float from, float to)
        {
            float elapsed = 0f;

            while (elapsed < slideSeconds)
            {
                elapsed += Time.unscaledDeltaTime;

                // Ease out, so it arrives gently rather than snapping into place.
                float t = Mathf.Clamp01(elapsed / slideSeconds);
                t = 1f - (1f - t) * (1f - t);

                Vector2 position = banner.anchoredPosition;
                banner.anchoredPosition = new Vector2(position.x, Mathf.Lerp(from, to, t));
                yield return null;
            }

            Vector2 final = banner.anchoredPosition;
            banner.anchoredPosition = new Vector2(final.x, to);
        }
    }
}
