using System.Collections.Generic;
using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The learning panel: read a short lesson, answer questions, see a score.
    ///
    /// It sits over the garden in the same scene rather than being its own
    /// scene, so opening it never unloads the garden or the profile. Like
    /// GardenPlotView, it decides nothing - QuizSession in LGH.Core tracks the
    /// run and GardenService applies the reward, and both are unit-tested.
    /// </summary>
    public class QuizScreen : MonoBehaviour
    {
        private enum Step { Pick, Lesson, Question, Feedback, Results }

        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button closeButton;

        /// <summary>
        /// The cream card. Its height is the one thing that differs between the
        /// short steps and the tall ones - see docs/UI.md §6.8.
        /// </summary>
        [SerializeField] private RectTransform cardRect;

        [Header("Header")]
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text progressLabel;

        [Header("Body")]
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private Button[] choiceButtons;
        [SerializeField] private TMP_Text[] choiceLabels;

        /// <summary>"A" / "B" / "C" on a question, "1" / "2" / "3" on the picker.</summary>
        [SerializeField] private TMP_Text[] choiceKeyLabels;

        /// <summary>Shown on a lesson the child has already finished the quiz for.</summary>
        [SerializeField] private Image[] choiceTicks;

        [Header("Feedback")]
        [SerializeField] private Image feedbackMark;
        [SerializeField] private Sprite correctSprite;
        [SerializeField] private Sprite wrongSprite;
        [SerializeField] private TMP_Text explanationLabel;

        [Header("Results")]
        [SerializeField] private Image[] stars;
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;

        [Header("Navigation")]
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextLabel;

        private static readonly Color CorrectTint = new Color(0.72f, 0.90f, 0.66f);
        private static readonly Color WrongTint = new Color(0.96f, 0.74f, 0.72f);

        // docs/UI.md §6.8. Picking and reading a score need far less room than
        // a lesson page or a question with three answers, and the 1540 card
        // under a results screen is 660 units of bare cream.
        private static readonly Vector2 ShortCard = new Vector2(940, 900);
        private static readonly Vector2 TallCard = new Vector2(940, 1540);

        private static readonly string[] AnswerKeys = { "A", "B", "C" };
        private static readonly string[] LessonKeys = { "1", "2", "3" };

        private GameManager _game;
        private QuizAsset _asset;
        private QuizSession _session;
        private Step _step;
        private int _lessonPage;

        /// <summary>
        /// The lessons on offer, already trimmed to what the picker can show.
        /// Empty when the panel was opened straight onto a single lesson.
        /// </summary>
        private readonly List<QuizAsset> _lessons = new List<QuizAsset>();

        public bool IsOpen => panel != null && panel.activeSelf;

        private void Awake()
        {
            // Nothing hides the panel here. The builder saves it inactive, so
            // Unity defers this Awake to the first Open(), and hiding it here
            // would switch off the SetActive(true) that ran it.
            //
            // The sounds sit on the button rather than inside Close and OnNext,
            // so a state change that closes the panel some other way does not
            // fire a "you pressed back" noise nobody pressed.
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(() =>
                {
                    AudioManager.Play(SoundId.UiBack);
                    Close();
                });
            }

            if (nextButton != null)
            {
                nextButton.onClick.RemoveAllListeners();
                nextButton.onClick.AddListener(() =>
                {
                    // On the results page Next is really "done", so it gets the
                    // closing sound instead of the going-forward one.
                    AudioManager.Play(_step == Step.Results ? SoundId.UiBack : SoundId.UiConfirm);
                    OnNext();
                });
            }

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int choiceIndex = i; // captured per button, not shared
                if (choiceButtons[i] == null) continue;

                choiceButtons[i].onClick.RemoveAllListeners();
                choiceButtons[i].onClick.AddListener(() => OnChoice(choiceIndex));
            }
        }

        /// <summary>
        /// Opens the panel on the lesson picker, or straight into the one
        /// lesson there is. A single lesson must never see a picker: choosing
        /// between one thing is a tap that teaches the child nothing.
        ///
        /// The picker is the three answer rows wearing a different hat, so
        /// three lessons is a hard ceiling - see <see cref="RenderPick"/>.
        /// </summary>
        public void Open(IReadOnlyList<QuizAsset> lessons)
        {
            _lessons.Clear();

            if (lessons == null || lessons.Count == 0)
            {
                Debug.LogError("[QuizScreen] Opened with no lessons at all.");
                return;
            }

            if (lessons.Count == 1)
            {
                Open(lessons[0]);
                return;
            }

            if (lessons.Count > choiceButtons.Length)
            {
                Debug.LogError(
                    $"[QuizScreen] {lessons.Count} lessons exist but the picker is the " +
                    $"{choiceButtons.Length} answer rows, so only the first {choiceButtons.Length} " +
                    "by displayOrder can be reached. A fourth lesson needs a ScrollRect first - " +
                    "docs/LESSONS.md §1, docs/UI.md §6.8.");
            }

            int shown = Mathf.Min(lessons.Count, choiceButtons.Length);
            for (int i = 0; i < shown; i++) _lessons.Add(lessons[i]);

            _game = GameManager.Instance;
            _asset = null;
            _session = null;
            _lessonPage = 0;

            if (panel != null) panel.SetActive(true);
            if (titleLabel != null) titleLabel.text = "Learn and Play";

            _step = Step.Pick;
            Render();
        }

        /// <summary>Opens the panel on one lesson, or straight into its questions.</summary>
        public void Open(QuizAsset asset)
        {
            if (asset == null)
            {
                Debug.LogError("[QuizScreen] Opened with no quiz asset.");
                return;
            }

            _game = GameManager.Instance;
            _asset = asset;
            _session = asset.NewSession();
            _lessonPage = 0;

            if (panel != null) panel.SetActive(true);
            if (titleLabel != null) titleLabel.text = asset.title;

            bool hasLesson = asset.lessonPages != null && asset.lessonPages.Length > 0;
            _step = hasLesson ? Step.Lesson : Step.Question;
            Render();
        }

        /// <summary>
        /// The close button. It asks the game to go back to the garden rather
        /// than hiding itself, so CurrentState never disagrees with what is on
        /// screen. GameManager answers by calling Hide.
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

        // ---------------------------------------------------------------------
        // Input
        // ---------------------------------------------------------------------

        private void OnChoice(int choiceIndex)
        {
            if (_step == Step.Pick)
            {
                if (choiceIndex < 0 || choiceIndex >= _lessons.Count) return;

                AudioManager.Play(SoundId.UiConfirm);
                Open(_lessons[choiceIndex]);
                return;
            }

            if (_step != Step.Question) return;

            QuizAnswerResult result = _session.Answer(choiceIndex);
            if (result == null) return; // already answered; ignore the extra tap

            AudioManager.Play(result.IsCorrect ? SoundId.AnswerCorrect : SoundId.AnswerWrong);
            ShowAnswerFeedback(choiceIndex, result);
            _step = Step.Feedback;
            Render();
        }

        private void OnNext()
        {
            switch (_step)
            {
                case Step.Lesson:
                    _lessonPage++;
                    if (_lessonPage >= _asset.lessonPages.Length)
                    {
                        if (_game != null) GardenService.CompleteLesson(_game.Profile, _asset.id);
                        _step = Step.Question;
                    }
                    break;

                case Step.Feedback:
                    if (_session.Next()) _step = Step.Question;
                    else
                    {
                        AwardResults();
                        _step = Step.Results;
                    }
                    break;

                case Step.Results:
                    Close();
                    return;
            }

            Render();
        }

        private void AwardResults()
        {
            if (_game == null) return;

            GardenService.CompleteQuiz(
                _game.Profile, _asset.id, _session.CorrectCount, _session.QuestionCount,
                System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(), EconomySettings.EconomyEnabled);

            // Announced here, on the "see score" tap, rather than on close - a
            // badge earned by the quiz should be seen while the child is still
            // looking at the quiz.
            _game.CheckAchievements();

            // Finishing a quiz is worth persisting straight away, for the same
            // reason a tap in the garden is.
            _game.SaveNow();
        }

        // ---------------------------------------------------------------------
        // Rendering
        // ---------------------------------------------------------------------

        private void Render()
        {
            SetCardTall(_step != Step.Pick && _step != Step.Results);

            switch (_step)
            {
                case Step.Pick: RenderPick(); break;
                case Step.Lesson: RenderLesson(); break;
                case Step.Question: RenderQuestion(); break;
                case Step.Feedback: RenderFeedback(); break;
                case Step.Results: RenderResults(); break;
            }
        }

        /// <summary>
        /// The three lessons on the three answer rows: numbered instead of
        /// lettered, titled instead of prompted, and ticked once the child has
        /// finished that quiz. No new rect, no new panel - docs/UI.md §6.8.
        ///
        /// "Finished" is HasCompletedQuiz, not CompletedLessonIds. A child who
        /// read the pages and closed the panel on question one is in the second
        /// list and not the first, and the tick has to mean "you did this".
        /// </summary>
        private void RenderPick()
        {
            SetStarsVisible(false);
            if (feedbackMark != null) feedbackMark.gameObject.SetActive(false);
            if (explanationLabel != null) explanationLabel.gameObject.SetActive(false);

            if (bodyLabel != null) bodyLabel.text = "Choose a lesson.";

            SetChoicesVisible(true);
            int done = 0;

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] == null) continue;

                bool used = i < _lessons.Count;
                choiceButtons[i].gameObject.SetActive(used);

                // Feedback switches these off and Results never switches them
                // back on, so the picker has to claim them rather than assume.
                choiceButtons[i].interactable = used;

                if (!used) continue;

                QuizAsset lesson = _lessons[i];
                bool finished = _game != null && GardenService.HasCompletedQuiz(_game.Profile, lesson.id);
                if (finished) done++;

                if (choiceLabels[i] != null) choiceLabels[i].text = lesson.title;
                SetKey(i, LessonKeys);
                SetTick(i, finished);
                Tint(i, finished ? CorrectTint : Color.white);
            }

            if (progressLabel != null) progressLabel.text = PickProgress(done, _lessons.Count);

            // The row is the action. There is nothing to advance to.
            SetNext(false, "Next");
        }

        private static string PickProgress(int done, int total)
        {
            if (done <= 0) return "Pick one to start.";
            return done >= total ? $"You finished all {total}!" : $"You finished {done} of {total}.";
        }

        private void RenderLesson()
        {
            SetChoicesVisible(false);
            SetStarsVisible(false);
            if (feedbackMark != null) feedbackMark.gameObject.SetActive(false);
            if (explanationLabel != null) explanationLabel.gameObject.SetActive(false);

            if (bodyLabel != null) bodyLabel.text = _asset.lessonPages[_lessonPage];
            if (progressLabel != null)
                progressLabel.text = $"Lesson {_lessonPage + 1} of {_asset.lessonPages.Length}";

            SetNext(true, _lessonPage == _asset.lessonPages.Length - 1 ? "Start quiz" : "Next");
        }

        private void RenderQuestion()
        {
            SetStarsVisible(false);
            if (feedbackMark != null) feedbackMark.gameObject.SetActive(false);
            if (explanationLabel != null) explanationLabel.gameObject.SetActive(false);

            QuizQuestion question = _session.Current;
            if (bodyLabel != null) bodyLabel.text = question.Prompt;
            if (progressLabel != null) progressLabel.text = _session.ProgressLabel();

            SetChoicesVisible(true);
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] == null) continue;

                bool used = i < question.Choices.Count;
                choiceButtons[i].gameObject.SetActive(used);
                choiceButtons[i].interactable = used;

                // Undo whatever the picker left behind: a lesson's number, its
                // tick and its "already finished" tint have no meaning here.
                SetKey(i, AnswerKeys);
                SetTick(i, false);

                if (used)
                {
                    if (choiceLabels[i] != null) choiceLabels[i].text = question.Choices[i];
                    if (choiceButtons[i].targetGraphic != null)
                        choiceButtons[i].targetGraphic.color = Color.white;
                }
            }

            // Nothing to advance to until the child has chosen.
            SetNext(false, "Next");
        }

        private void ShowAnswerFeedback(int chosenIndex, QuizAnswerResult result)
        {
            // Colour the choice they picked, and the right one if they missed it,
            // so the correction is visible rather than only described.
            Tint(chosenIndex, result.IsCorrect ? CorrectTint : WrongTint);
            if (!result.IsCorrect) Tint(result.CorrectChoiceIndex, CorrectTint);

            if (feedbackMark != null)
            {
                feedbackMark.gameObject.SetActive(true);
                feedbackMark.sprite = result.IsCorrect ? correctSprite : wrongSprite;
            }

            if (explanationLabel != null)
            {
                explanationLabel.gameObject.SetActive(true);
                explanationLabel.text = result.Explanation;
            }
        }

        private void RenderFeedback()
        {
            // Choices stay on screen, tinted, but can no longer be pressed.
            foreach (Button button in choiceButtons)
            {
                if (button != null) button.interactable = false;
            }

            SetNext(true, _session.IsComplete ? "See score" : "Next question");
        }

        private void RenderResults()
        {
            SetChoicesVisible(false);
            if (feedbackMark != null) feedbackMark.gameObject.SetActive(false);
            if (explanationLabel != null) explanationLabel.gameObject.SetActive(false);

            int correct = _session.CorrectCount;
            int total = _session.QuestionCount;

            if (progressLabel != null) progressLabel.text = "All done!";
            if (bodyLabel != null)
                bodyLabel.text = $"You got {correct} out of {total} right!\n\n{Encouragement(correct, total)}";

            SetStarsVisible(true);
            int earned = StarsFor(correct, total);
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] != null) stars[i].sprite = i < earned ? starFilledSprite : starEmptySprite;
            }

            SetNext(true, "Back to garden");
        }

        /// <summary>
        /// Warm at every score. A child who got one right should still want to
        /// come back, so nothing here reads as failure.
        /// </summary>
        private static string Encouragement(int correct, int total)
        {
            if (total <= 0) return "";
            if (correct == total) return "Perfect! You really know your garden.";
            if (correct * 2 >= total) return "Well done! Try again to get them all.";
            return "Good try! Read the lesson again and have another go.";
        }

        private static int StarsFor(int correct, int total)
        {
            if (total <= 0) return 0;
            if (correct == total) return 3;
            if (correct * 3 >= total * 2) return 2;
            if (correct > 0) return 1;
            return 0;
        }

        // ---------------------------------------------------------------------
        // Small view helpers
        // ---------------------------------------------------------------------

        private void Tint(int choiceIndex, Color color)
        {
            if (choiceIndex < 0 || choiceIndex >= choiceButtons.Length) return;
            if (choiceButtons[choiceIndex] == null) return;

            Graphic graphic = choiceButtons[choiceIndex].targetGraphic;
            if (graphic != null) graphic.color = color;
        }

        private void SetKey(int choiceIndex, string[] keys)
        {
            if (choiceKeyLabels == null || choiceIndex >= choiceKeyLabels.Length) return;
            if (choiceKeyLabels[choiceIndex] == null || choiceIndex >= keys.Length) return;

            choiceKeyLabels[choiceIndex].text = keys[choiceIndex];
        }

        private void SetTick(int choiceIndex, bool visible)
        {
            if (choiceTicks == null || choiceIndex >= choiceTicks.Length) return;
            if (choiceTicks[choiceIndex] == null) return;

            choiceTicks[choiceIndex].gameObject.SetActive(visible);
        }

        private void SetCardTall(bool tall)
        {
            if (cardRect == null) return;

            Vector2 wanted = tall ? TallCard : ShortCard;
            if (cardRect.sizeDelta != wanted) cardRect.sizeDelta = wanted;
        }

        private void SetChoicesVisible(bool visible)
        {
            foreach (Button button in choiceButtons)
            {
                if (button != null) button.gameObject.SetActive(visible);
            }
        }

        private void SetStarsVisible(bool visible)
        {
            foreach (Image star in stars)
            {
                if (star != null) star.gameObject.SetActive(visible);
            }
        }

        private void SetNext(bool visible, string text)
        {
            if (nextButton != null) nextButton.gameObject.SetActive(visible);
            if (nextLabel != null) nextLabel.text = text;
        }
    }
}
