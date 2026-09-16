using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The speaker button in the HUD. One tap silences the game, another
    /// brings it back.
    ///
    /// It owns nothing but its own icon: the mute state lives in AudioManager,
    /// and this asks for it rather than keeping a copy. That is why GardenScreen
    /// does not know this button exists.
    ///
    /// The mute sticks: it is stored on the device and the next launch opens
    /// silent, with this disc already drawn as muted. See the note on
    /// AudioManager.IsMuted for why the device and not the save file.
    /// </summary>
    public class MuteToggle : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (icon == null) icon = GetComponent<Image>();

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(Toggle);
            }
        }

        // Awake order between this and AudioManager is not fixed, so the first
        // draw waits for Start, by which time the manager exists.
        //
        // The subscription is what keeps the disc honest when mute is changed
        // somewhere else - the Settings row - while the garden is not on screen.
        private void Start()
        {
            Redraw();
            if (AudioManager.Instance != null) AudioManager.Instance.MuteChanged += OnMuteChanged;
        }

        private void OnDestroy()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.MuteChanged -= OnMuteChanged;
        }

        private void OnMuteChanged(bool muted) => Redraw();

        private void Toggle()
        {
            AudioManager.ToggleMute();

            // Played after the state change, so unmuting is confirmed by a
            // sound and muting is confirmed by silence.
            AudioManager.Play(SoundId.UiTap);
        }

        private void Redraw()
        {
            if (icon == null) return;
            icon.sprite = AudioManager.IsMuted ? soundOffSprite : soundOnSprite;
        }
    }
}
