using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Plays the game's sounds by id.
    ///
    /// Everything here is built to survive having no audio at all. The project
    /// ships with an empty Audio/ folder, so the normal state today is that
    /// every clip is missing and every call does nothing. That is deliberate:
    /// the calls are wired into the game now, so adding sound later is dropping
    /// clips into the sound library asset - no code change, no scene edit.
    ///
    /// One AudioSource carries music; a small fixed pool carries effects, so
    /// two sounds can overlap without either cutting the other off. The pool is
    /// built once in Awake, never grown, and PlayOneShot allocates nothing per
    /// call - a child tapping a plot repeatedly must not create garbage.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Tooltip("How many effects can overlap. Four covers a tap landing while " +
                 "a badge fanfare is still playing.")]
        [SerializeField] private int effectVoices = 4;

        [Range(0f, 1f)]
        [SerializeField] private float musicVolume = 0.6f;

        [Range(0f, 1f)]
        [SerializeField] private float effectsVolume = 1f;

        private AudioSource _music;
        private AudioSource[] _effects;
        private int _nextVoice;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // Same reason as GameManager: DontDestroyOnLoad is a silent no-op
            // on a non-root object, and the generated scene parents this under
            // "--- SYSTEMS ---".
            transform.SetParent(null, false);
            DontDestroyOnLoad(gameObject);

            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = musicVolume;

            int voices = Mathf.Max(1, effectVoices);
            _effects = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                _effects[i] = source;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Plays a sound by id. Does nothing, quietly, if there is no manager
        /// in the scene, no sound library, no entry for the id, or no clip on
        /// the entry.
        ///
        /// It stays silent rather than warning on purpose. With an empty Audio/
        /// folder a warning would fire on every single tap, and a console full
        /// of noise is how a real warning gets missed.
        /// </summary>
        public static void Play(string id)
        {
            if (Instance != null) Instance.PlaySound(id);
        }

        /// <summary>Starts looping music by id, or stops it if the id is unknown.</summary>
        public static void PlayMusic(string id)
        {
            if (Instance != null) Instance.PlayMusicInternal(id);
        }

        public static void StopMusic()
        {
            if (Instance != null && Instance._music != null) Instance._music.Stop();
        }

        private void PlaySound(string id)
        {
            SoundEntry entry = EntryFor(id);
            if (entry == null || entry.clip == null) return;

            AudioSource source = _effects[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _effects.Length;

            source.pitch = entry.pitchJitter > 0f
                ? 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter)
                : 1f;

            source.PlayOneShot(entry.clip, entry.volume * effectsVolume);
        }

        private void PlayMusicInternal(string id)
        {
            SoundEntry entry = EntryFor(id);
            if (entry == null || entry.clip == null)
            {
                _music.Stop();
                return;
            }

            if (_music.clip == entry.clip && _music.isPlaying) return;

            _music.clip = entry.clip;
            _music.volume = entry.volume * musicVolume;
            _music.Play();
        }

        private static SoundEntry EntryFor(string id)
        {
            SoundLibrary library = ResourceSystem.Sounds;
            return library != null ? library.Find(id) : null;
        }
    }
}
