using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Drifts the butterfly across the sky on a lazy figure-of-eight.
    ///
    /// Nothing in the garden depends on it - it exists so the screen is never
    /// completely still, which is what makes a scene feel like a game rather
    /// than a form. Like every other animation here it is ticked by
    /// GardenScreen and has no Update of its own.
    ///
    /// It sits on its own nested Canvas inside the world canvas. The world art
    /// behind it never changes, and a nested Canvas is a separate rebuild
    /// scope, so this one moving sprite cannot drag the sky, hills, ground and
    /// set dressing into a re-batch every frame.
    /// </summary>
    public class ButterflyDrift : MonoBehaviour
    {
        private const float Tau = 6.2831853f;

        [SerializeField] private RectTransform butterfly;

        [Tooltip("How far it wanders from where the scene builder put it.")]
        [SerializeField] private Vector2 travel = new Vector2(330f, 36f);

        [Tooltip("Laps per second. Slow on purpose: it should be noticed, not " +
                 "followed.")]
        [SerializeField] private float lapsPerSecond = 0.05f;

        [Tooltip("How far it tips as it turns, in degrees.")]
        [SerializeField] private float tiltDegrees = 10f;

        private Vector2 _home;
        private float _laps;

        private void Awake()
        {
            if (butterfly != null) _home = butterfly.anchoredPosition;
        }

        public void Tick(float deltaTime)
        {
            if (butterfly == null) return;

            _laps += deltaTime * lapsPerSecond;
            if (_laps > 1f) _laps -= 1f;

            float angle = _laps * Tau;

            // Across on one sine, up and down on a second at twice the rate:
            // the classic figure-of-eight, and it costs two sines a frame.
            float across = Mathf.Sin(angle);
            butterfly.anchoredPosition = _home + new Vector2(across * travel.x, Mathf.Sin(angle * 2f) * travel.y);

            // Tip into the turn, so the drift reads as flying rather than
            // sliding.
            butterfly.localRotation = Quaternion.Euler(0f, 0f, -across * tiltDegrees);
        }
    }
}
