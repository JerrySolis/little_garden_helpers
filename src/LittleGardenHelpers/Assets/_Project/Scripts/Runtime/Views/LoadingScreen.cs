using LGH.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The one screen in this game that has to be a scene.
    ///
    /// Every other screen is a panel over Garden.unity, and §6 gives the
    /// reason: a second scene costs a camera, an EventSystem, a canvas and a
    /// scene load to reach a garden that is already built. That argument
    /// inverts here. A loading screen has to be on screen *before* the thing
    /// it is loading exists, and by the time any panel can draw, the garden is
    /// already wired - a "loading" panel would be a picture of loading, drawn
    /// after loading.
    ///
    /// Its scenery is the garden's scenery, at the same positions, because
    /// SampleGardenBuilder.BuildWorld builds both. The hand-off therefore has
    /// no cut: activating Garden is the plots, the HUD and the seed picker
    /// appearing over a backdrop that never moved.
    ///
    /// Silent, deliberately - AudioManager lives in Garden. The first sound in
    /// the game should be the child's own first tap.
    ///
    /// The bar covers two things at once, weighted by LoadProgress:
    ///
    ///   1. the content under Resources/, stepped one Resources.LoadAll a
    ///      frame so a blocking call can still be drawn as progress, and
    ///   2. Garden.unity deserialising, which Unity does on its own thread.
    ///
    /// It reaches full when both are done and not before, and the scene is not
    /// allowed to activate until it does. A bar that fills on the scene alone
    /// hits 100% with the whole content load still queued behind it, and the
    /// freeze that follows is what a child reads as "it broke".
    ///
    /// docs/UI.md §6.2 has the whole spec.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [Header("Tip")]
        [Tooltip("The whole tip card. Hidden when no tip set was authored.")]
        [SerializeField] private GameObject tipCard;
        [SerializeField] private Image tipGlyph;
        [SerializeField] private TMP_Text tipText;

        [Header("Progress")]
        [Tooltip("meter_fill_growth. Image.Type.Filled, horizontal, from the left.")]
        [SerializeField] private Image meterFill;

        [Header("World")]
        [Tooltip("The butterfly over the scenery. ButterflyDrift has no Update " +
                 "of its own - GardenScreen ticks it in the garden, and here " +
                 "there is no GardenScreen, so this screen ticks it. Without " +
                 "that it sits perfectly still on the one screen whose job is " +
                 "to prove the app has not frozen.")]
        [SerializeField] private ButterflyDrift butterfly;

        [Tooltip("The full-bleed backdrop. Carries wallpaper_default from the " +
                 "pack; a release overrides it by dropping a PNG at " +
                 "Resources/Wallpaper/loading_wallpaper.png - docs/UI.md §6.7.")]
        [SerializeField] private Image wallpaper;

        [Header("Helper")]
        [Tooltip("The helper. Deactivate this GameObject in the Inspector to get " +
                 "§6.2's screen back exactly; nothing else moves.")]
        [SerializeField] private Image helper;

        [Tooltip("kid_helper_girl first, then kid_helper_boy - docs/UI.md §6.6. " +
                 "Index 0 is what a fresh install shows on its first launch, so " +
                 "index 0 is the child a defence-panel screenshot will always catch.")]
        [SerializeField] private Sprite[] helperSprites;

        /// <summary>The scene this screen exists to load.</summary>
        private const string GardenScene = "Garden";

        /// <summary>
        /// Where a release drops its own wallpaper. One blessed path, not a
        /// folder the game scans: a LoadAll over a wallpaper folder would pull
        /// every wallpaper ever shipped into memory to show one of them.
        ///
        /// Resources/Wallpaper/ ships empty on purpose, so this is normally
        /// absent and Resources.Load simply returns null.
        /// </summary>
        private const string WallpaperOverridePath = "Wallpaper/loading_wallpaper";

        /// <summary>
        /// How long the bar takes to cross from empty to full at most.
        ///
        /// This is an animation duration, not a wait: the child cannot act
        /// during it either way, and a bar that is already full on frame one
        /// reads as broken. Total dwell is max(real load, 600 ms) and nothing
        /// longer.
        /// </summary>
        private const float FillSeconds = 0.6f;

        /// <summary>
        /// Fill fraction at which the helper starts to leave. 0.62 to 1.0 of a
        /// 600 ms bar is about 230 ms, which is inside §11's 150-300 ms band.
        /// </summary>
        private const float HelperFadeStart = 0.62f;

        private const float BobAmplitude = 8f;           // ~5.6 px on the floor device
        private const float BobRadiansPerSecond = 3.9f;  // a 1.6 s period

        private AsyncOperation _load;
        private RectTransform _helperRect;
        private float _helperHomeY;

        private void Start()
        {
            // Layer 1 of §6.7's three fallbacks, and it runs before anything
            // else here so that even the broken-build path below still gets the
            // release's backdrop rather than the pack default.
            //
            // A direct Resources.Load of one asset at one path, deliberately
            // NOT routed through ResourceSystem. That store loads the game's
            // content in five stepped LoadAll calls, one a frame, so the bar
            // can move between them - a backdrop that arrived on frame five
            // would pop, which is the failure this design exists to prevent.
            // Start runs before the first frame is drawn, so this is on screen
            // from the first pixel. Missing file means null and layer 2 stands.
            if (wallpaper != null)
            {
                Sprite over = Resources.Load<Sprite>(WallpaperOverridePath);
                if (over != null) wallpaper.sprite = over;
            }

            // Order matters. Start the scene load first so it deserialises on
            // Unity's loading thread while this screen steps through the
            // content on the main one - the two phases of the bar run at once,
            // not one after the other.
            _load = SceneManager.LoadSceneAsync(GardenScene, LoadSceneMode.Single);

            // A scene inside the APK cannot fail to load, so this only happens
            // when Garden is missing from the build settings - a broken build,
            // not a broken tablet. Load it the blunt way rather than sitting
            // on a bar that will never move: a stall is recoverable, a dead
            // end is not.
            if (_load == null)
            {
                Debug.LogError(
                    $"[LoadingScreen] '{GardenScene}' is not in the build settings. " +
                    "Run 'Little Garden Helpers > Build Sample Garden Scene'. Loading it the slow way.");
                SceneManager.LoadScene(GardenScene, LoadSceneMode.Single);
                return;
            }

            _load.allowSceneActivation = false;

            if (helper != null)
            {
                _helperRect = helper.rectTransform;

                // Read from the scene rather than kept as a second copy of the
                // number, so -895 lives in one place: SampleGardenBuilder.
                _helperHomeY = _helperRect.anchoredPosition.y;

                // A scene generated before the sprites existed keeps whichever
                // sprite is on the Image rather than blanking it - a clone
                // without git lfs pull gets a helper, not a hole.
                if (helperSprites != null && helperSprites.Length > 0)
                {
                    Sprite chosen = helperSprites[HelperStore.Next(helperSprites.Length)];
                    if (chosen != null) helper.sprite = chosen;
                }
            }

            // The first content step is the tip set, because it is the one
            // piece of content this screen puts on its own face and it wants
            // it on frame one. The other four run in Update, one a frame,
            // under a bar that can move between them.
            ResourceSystem.LoadNextStep();
            ShowTip();

            if (meterFill != null) meterFill.fillAmount = 0f;
        }

        /// <summary>
        /// The tip the child will see again on the menu's tip board, where
        /// they have as long as they like to read it.
        ///
        /// A Grade 2-3 reader takes 5-7 seconds over a 5-7 word sentence and
        /// this screen lasts 0.5-2, so the tip is never finished here. That is
        /// the normal case and no honest design fixes it on this screen - the
        /// only ways to buy reading time are to make a child wait.
        /// </summary>
        private void ShowTip()
        {
            // LoadedTips, not Tips: this screen is driving the content load a
            // step at a time, and Tips would finish the whole of it here.
            TipsAsset tips = ResourceSystem.LoadedTips;
            int index = tips != null ? TipStore.Draw(tips.Count) : TipBag.NoTip;
            Tip tip = index != TipBag.NoTip ? tips.At(index) : null;

            // A clone that has never had the scene generated gets a plain
            // loading screen rather than a console full of errors - the same
            // shape as AudioManager no-oping on a missing clip.
            if (tip == null)
            {
                if (tipCard != null) tipCard.SetActive(false);
                return;
            }

            if (tipGlyph != null) tipGlyph.sprite = tip.glyph;
            if (tipText != null) tipText.text = tip.text;
        }

        /// <summary>
        /// A rate-limited chase, not a tween: one mechanism, not two. A tween
        /// fighting a target that changes every frame is two things doing one
        /// job, which is also why there is no DOTween on this screen.
        /// </summary>
        private void Update()
        {
            // Kept running right up to activation, deliberately: the butterfly
            // is this screen's proof that the app has not frozen, and it is
            // during the activation frames - the ones that actually stutter -
            // that the proof is worth most.
            if (butterfly != null) butterfly.Tick(Time.deltaTime);

            // Also kept running through the activation frames, and for the same
            // reason as the butterfly: the fade is the hand-off, so it has to
            // finish on the frames that stutter rather than freeze half-done.
            //
            // Guarded on the cached rect, not on `helper`, because Start returns
            // early when Garden is missing from the build settings and never
            // caches it. That path is one frame of a broken build - a degraded
            // screen, never a console full of null references.
            if (_helperRect != null)
            {
                Vector2 p = _helperRect.anchoredPosition;
                p.y = _helperHomeY + Mathf.Sin(Time.time * BobRadiansPerSecond) * BobAmplitude;
                _helperRect.anchoredPosition = p;

                Color c = helper.color;
                c.a = 1f - Mathf.InverseLerp(HelperFadeStart, 1f,
                    meterFill != null ? meterFill.fillAmount : 0f);
                helper.color = c;
            }

            if (_load == null || _load.allowSceneActivation) return;

            // No bar means no way to reach the line that lets the scene
            // through, so without this the app sits here forever with a
            // butterfly drifting over it. A stall is recoverable and a dead
            // end is not - the same judgement the missing-scene case makes in
            // Start - so a screen with no meter wired hands straight over.
            if (meterFill == null)
            {
                // Content still gets loaded before the garden arrives - there
                // is just no bar to show it happening, so it goes the blocking
                // way. Handing over with the catalogue empty would be the one
                // failure this screen must not cause.
                ResourceSystem.EnsureLoaded();
                _load.allowSceneActivation = true;
                return;
            }

            // One content step a frame. Resources.LoadAll does not return until
            // it is done, so the only way the bar can move through the content
            // load at all is between calls - this is that between.
            ResourceSystem.LoadNextStep();

            // Clamped to a 30 fps step. The first frame after a scene load can
            // carry a deltaTime as large as Time.maximumDeltaTime (0.333 s by
            // default), which would put the bar a third of the way across
            // before the child has seen it start - "cannot outrun 600 ms from
            // empty" has to be true on frame one as well as frame two.
            //
            // It is also what keeps the two phases from looking like two
            // different speeds: the fill rate is capped at 1/600 ms whichever
            // phase is feeding it, so a phase that finishes instantly makes the
            // bar sweep, never jump.
            float step = Mathf.Min(Time.deltaTime, 1f / 30f) / FillSeconds;

            float target = LoadProgress.Combine(
                ResourceSystem.StepsDone, ResourceSystem.StepCount, _load.progress);
            meterFill.fillAmount = Mathf.MoveTowards(meterFill.fillAmount, target, step);

            // Both conditions, deliberately. The first is "the child has seen a
            // full bar", the second is "there is genuinely nothing left to wait
            // for" - a full bar with content still queued behind it is the bug
            // this screen exists to prevent.
            if (meterFill.fillAmount >= 0.999f &&
                LoadProgress.IsReady(ResourceSystem.StepsDone, ResourceSystem.StepCount, _load.progress))
            {
                _load.allowSceneActivation = true;
            }
        }
    }
}
