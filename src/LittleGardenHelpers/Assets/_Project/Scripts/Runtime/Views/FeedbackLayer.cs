using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The little things that fly off a plot when a tap works: water drops on
    /// a watering, a coin and a star on a harvest.
    ///
    /// Everything is pooled. The images are made once in Awake and then only
    /// ever moved, faded and re-aimed, so a hundred harvests allocate no memory
    /// and never ask the garbage collector for anything. That matters on the
    /// 4 GB tablet: a collection mid-tap is a visible stutter.
    ///
    /// Like GardenPlotView it has no Update - GardenScreen ticks it, so all the
    /// garden's animation runs from one place.
    ///
    /// It lives on its own nested Canvas. A nested Canvas is a separate
    /// rebuild scope: these images move every frame, and without the split
    /// every moving drop would force the whole HUD, seed picker and plot grid
    /// to be re-batched with it.
    /// </summary>
    public class FeedbackLayer : MonoBehaviour
    {
        [Header("Sprites")]
        [SerializeField] private Sprite dropSprite;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite starSprite;

        [Tooltip("The weed that rises off a plot when the glove pulls it.")]
        [SerializeField] private Sprite weedSprite;

        [Header("Targets")]
        [Tooltip("The coin counter in the HUD. Harvested coins fly to it.")]
        [SerializeField] private RectTransform coinTarget;

        [Tooltip("The points counter in the HUD. Harvested stars fly to it.")]
        [SerializeField] private RectTransform pointsTarget;

        [Header("Pool")]
        [Tooltip("How many particles can be in the air at once. A can T3 tap is " +
                 "twelve drops (three per plot, four plots) and a harvest in the " +
                 "same second adds two; past that the oldest particle is reused.")]
        [SerializeField] private int poolSize = 16;
        [SerializeField] private Vector2 particleSize = new Vector2(96, 96);

        [Header("Timing")]
        [SerializeField] private float dropSeconds = 0.7f;
        [SerializeField] private float dropRise = 190f;
        [SerializeField] private float dropSpread = 70f;
        [SerializeField] private float rewardSeconds = 0.75f;
        [SerializeField] private float weedSeconds = 0.45f;
        [SerializeField] private float weedRise = 150f;
        [SerializeField] private float weedStartHeight = 40f;
        [SerializeField] private float weedSpread = 48f;

        /// <summary>
        /// One flying thing. A struct in a preallocated array: no object is
        /// created when a drop spawns, so nothing has to be collected later.
        /// </summary>
        private struct Particle
        {
            public bool Active;
            public float Age;
            public float Life;
            public Vector2 From;
            public Vector2 To;
            public float EndScale;
            public bool Arcs;
        }

        private Particle[] _particles;
        private RectTransform[] _rects;
        private Image[] _images;
        private CanvasRenderer[] _renderers;
        private RectTransform _rect;
        private int _next;

        private void Awake()
        {
            _rect = (RectTransform)transform;

            int size = Mathf.Max(1, poolSize);
            _particles = new Particle[size];
            _rects = new RectTransform[size];
            _images = new Image[size];
            _renderers = new CanvasRenderer[size];

            for (int i = 0; i < size; i++)
            {
                var go = new GameObject("Particle", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(_rect, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = particleSize;

                var image = go.GetComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = true;
                image.enabled = false;

                _rects[i] = rect;
                _images[i] = image;
                _renderers[i] = go.GetComponent<CanvasRenderer>();
            }
        }

        /// <summary>
        /// Converts anything in the scene - a plot, a HUD label - into this
        /// layer's own coordinates, so a particle can be told to start at a
        /// plot and end at the coin counter.
        /// </summary>
        public Vector2 ToLocal(Transform source) => _rect.InverseTransformPoint(source.position);

        /// <summary>Three drops rising off a freshly watered plot.</summary>
        public void PlayDrops(Vector2 from)
        {
            if (dropSprite == null) return;

            for (int i = 0; i < 3; i++)
            {
                // -1, 0, +1 across the plot, so the three drops fan out rather
                // than stacking on one another.
                float offset = (i - 1) * dropSpread;
                Vector2 to = from + new Vector2(offset * 0.5f, dropRise);
                Spawn(dropSprite, from + new Vector2(offset, 0f), to, dropSeconds, 0.6f, arcs: false);
            }
        }

        /// <summary>
        /// The pulled weeds leaving the plot: one straight up from above its
        /// centre, or two side by side. docs/TOOLS.md §5.1.
        /// </summary>
        public void PlayWeedPull(Vector2 from, int count)
        {
            if (weedSprite == null || _particles == null || count <= 0) return;

            if (count == 1)
            {
                SpawnWeed(from + new Vector2(0f, weedStartHeight));
                return;
            }

            SpawnWeed(from + new Vector2(-weedSpread, weedStartHeight));
            SpawnWeed(from + new Vector2(weedSpread, weedStartHeight));
        }

        /// <summary>
        /// A scene built before the layer had a weed sprite gets the plot's own
        /// until the next rebuild wires one in.
        /// </summary>
        public void UseWeedSpriteIfMissing(Sprite fallback)
        {
            if (weedSprite == null) weedSprite = fallback;
        }

        private void SpawnWeed(Vector2 start) =>
            Spawn(weedSprite, start, start + new Vector2(0f, weedRise), weedSeconds, 0.6f, arcs: false);

        /// <summary>
        /// A coin to the coin counter and a star to the points counter, so the
        /// child sees where a harvest went rather than a number changing.
        /// </summary>
        public void PlayHarvest(Vector2 from)
        {
            if (coinSprite != null && coinTarget != null)
            {
                Spawn(coinSprite, from, ToLocal(coinTarget), rewardSeconds, 0.45f, arcs: true);
            }

            if (starSprite != null && pointsTarget != null)
            {
                Spawn(starSprite, from, ToLocal(pointsTarget), rewardSeconds, 0.45f, arcs: true);
            }
        }

        /// <summary>
        /// One coin between two points in this layer's coordinates - the
        /// harvest's coin with both ends given. The Market uses it for a sale
        /// (pill to wallet) and a purchase (wallet to pill). docs/UI.md §6.10.
        /// </summary>
        public void PlayCoin(Vector2 from, Vector2 to)
        {
            if (coinSprite == null || _particles == null) return;

            Spawn(coinSprite, from, to, rewardSeconds, 0.45f, arcs: true);
        }

        private void Spawn(Sprite sprite, Vector2 from, Vector2 to, float life, float endScale, bool arcs)
        {
            int index = ClaimSlot();

            _particles[index] = new Particle
            {
                Active = true,
                Age = 0f,
                Life = life,
                From = from,
                To = to,
                EndScale = endScale,
                Arcs = arcs
            };

            Image image = _images[index];
            if (image.sprite != sprite) image.sprite = sprite;
            image.enabled = true;

            _rects[index].anchoredPosition = from;
            _rects[index].localScale = Vector3.one;
            _renderers[index].SetAlpha(1f);
        }

        /// <summary>
        /// The next free slot, or the oldest one if every slot is busy. A child
        /// tapping faster than the animations finish should lose the oldest
        /// drop, not lose the tap.
        /// </summary>
        private int ClaimSlot()
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i].Active) continue;

                _next = i;
                return i;
            }

            // Everything is busy, so take over the slot after the last one
            // claimed. That walks steadily around the pool instead of stealing
            // the same particle back every time.
            _next = (_next + 1) % _particles.Length;
            return _next;
        }

        public void Tick(float deltaTime)
        {
            // A layer inside a panel that has never been opened has not run
            // Awake yet, and GardenScreen ticks every layer from the first frame.
            if (_particles == null) return;

            for (int i = 0; i < _particles.Length; i++)
            {
                if (!_particles[i].Active) continue;

                _particles[i].Age += deltaTime;
                float progress = _particles[i].Age / _particles[i].Life;

                if (progress >= 1f)
                {
                    _particles[i].Active = false;
                    _images[i].enabled = false;
                    continue;
                }

                Advance(i, progress);
            }
        }

        private void Advance(int i, float progress)
        {
            Vector2 from = _particles[i].From;
            Vector2 to = _particles[i].To;

            // Ease out: quick off the plot, slowing as it lands. One multiply
            // rather than an animation curve asset nobody can find later.
            float eased = 1f - (1f - progress) * (1f - progress);
            Vector2 position = Vector2.LerpUnclamped(from, to, eased);

            // A reward lifts before it flies, so it reads as thrown to the
            // counter rather than dragged along the screen.
            if (_particles[i].Arcs) position.y += Mathf.Sin(progress * Mathf.PI) * 120f;

            _rects[i].anchoredPosition = position;

            float scale = Mathf.LerpUnclamped(1f, _particles[i].EndScale, eased);
            _rects[i].localScale = new Vector3(scale, scale, 1f);

            // Hold full opacity for the first half, then fade. Fading through
            // the CanvasRenderer costs no mesh rebuild; setting Image.color
            // would rebuild the quad every frame.
            float alpha = progress < 0.5f ? 1f : 1f - (progress - 0.5f) * 2f;
            _renderers[i].SetAlpha(alpha);
        }
    }
}
