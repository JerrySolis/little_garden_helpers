using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// "Hold to open": a finger kept down on this graphic for the whole
    /// duration completes the gate; lifting it or sliding off early does
    /// nothing, silently. docs/UI.md §6.9, "The gate: hold 2000 ms".
    ///
    /// Child-proof, not locked. The fill runs linearly - an adult holding a
    /// button wants a truthful clock - and the meter replaces the row's detail
    /// line while it runs, so the gate costs no card height.
    ///
    /// A coroutine that exists only while a finger is down, so there is no
    /// per-frame cost the rest of the time. (Not an enabled-toggled Update:
    /// a disabled component receives no pointer events.)
    /// </summary>
    public class HoldGate : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float DefaultSeconds = 2f;

        private float _seconds = DefaultSeconds;
        private Image _fill;
        private GameObject _meter;
        private GameObject _restingLine;
        private Action _completed;
        private Coroutine _hold;

        /// <summary>Hands the gate its meter, the line the meter hides, and what a full hold does.</summary>
        public void Initialise(GameObject meter, Image fill, GameObject restingLine, float seconds, Action completed)
        {
            _meter = meter;
            _fill = fill;
            _restingLine = restingLine;
            _seconds = Mathf.Max(0.01f, seconds);
            _completed = completed;
            Cancel();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            Cancel();
            _hold = StartCoroutine(Hold());
        }

        public void OnPointerUp(PointerEventData eventData) => Cancel();

        public void OnPointerExit(PointerEventData eventData) => Cancel();

        /// <summary>
        /// Stops a hold and puts the resting line back. The owning panel calls
        /// this on open, because deactivating a GameObject kills the coroutine
        /// without resetting the meter.
        /// </summary>
        public void Cancel()
        {
            if (_hold != null) StopCoroutine(_hold);
            _hold = null;
            Show(holding: false);
        }

        private IEnumerator Hold()
        {
            Show(holding: true);

            float elapsed = 0f;
            while (elapsed < _seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                if (_fill != null) _fill.fillAmount = Mathf.Clamp01(elapsed / _seconds);
                yield return null;
            }

            _hold = null;
            Show(holding: false);
            _completed?.Invoke();
        }

        private void Show(bool holding)
        {
            if (_fill != null) _fill.fillAmount = 0f;
            if (_meter != null) _meter.SetActive(holding);
            if (_restingLine != null) _restingLine.SetActive(!holding);
        }
    }
}
