using System.Collections.Generic;
using UnityEngine;

namespace LGH.Runtime
{
    /// <summary>
    /// Plays the game's sounds by id, shuffles the background music, and keeps
    /// the garden's outdoor ambience going underneath both.
    ///
    /// Everything here is built to survive having no audio at all. A clip that
    /// is missing plays nothing and says nothing - see Play. That contract has
    /// not changed now that the pack exists: a teammate who has not run
    /// `git lfs pull` gets a silent game, not a console full of warnings.
    ///
    /// Three groups of AudioSource, and they never borrow from each other:
    ///
    ///   music     one source, one track at a time, advanced by the shuffle
    ///   ambience  one source: the looping outdoor bed, plus the occasional
    ///             bird or breeze layered on top of it with PlayOneShot
    ///   effects   a fixed pool of four, so a tap can land while a badge
    ///             fanfare is still ringing
    ///
    /// The ambience one-shots deliberately do NOT go through the effects pool.
    /// A bird is not worth stealing a voice from a child's tap.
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

        [Range(0f, 1f)]
        [SerializeField] private float ambienceVolume = 0.7f;

        [Header("Music")]
        [Tooltip("Start shuffling the music beds as soon as the game runs.")]
        [SerializeField] private bool playMusicOnStart = true;

        [Tooltip("Silence between one track ending and the next beginning. A " +
                 "short breath stops four beds running together into one " +
                 "unbroken half-hour of music.")]
        [SerializeField] private float trackGapSeconds = 2.5f;

        [Header("Ambience")]
        [Tooltip("Shortest and longest wait between one bird or breeze and the " +
                 "next. Randomised inside this range so the garden never ticks.")]
        [SerializeField] private float ambienceGapMinSeconds = 9f;
        [SerializeField] private float ambienceGapMaxSeconds = 26f;

        private AudioSource _music;
        private AudioSource _ambience;
        private AudioSource[] _effects;
        private int _nextVoice;

        // Built once in Start from the entries that actually have clips, so the
        // per-frame work below is a comparison and an index, never a lookup.
        private readonly List<SoundEntry> _musicPool = new List<SoundEntry>();
        private readonly List<SoundEntry> _ambienceOneShots = new List<SoundEntry>();

        private int _lastTrack = -1;
        private double _nextTrackAt = double.MaxValue;
        private double _nextAmbienceAt = double.MaxValue;

        private bool _muted;

        /// <summary>
        /// Where mute is remembered. Same key shape as TipStore and
        /// HelperStore: lgh.&lt;area&gt;.&lt;thing&gt;.
        /// </summary>
        public const string MutedKey = "lgh.audio.muted";

        /// <summary>
        /// What a tablet that has never been muted reads as. PlayerPrefs has
        /// no bool, so mute is stored as 0 or 1 and this is the 0.
        ///
        /// Named rather than written as a bare literal in the GetInt call
        /// because it is the first-run behaviour of every new install: a fresh
        /// tablet starts with sound on.
        /// </summary>
        private const int UnmutedDefault = 0;

        // ---------------------------------------------------------------------
        // Lifecycle
        // ---------------------------------------------------------------------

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

            // Mute is restored here, in Awake, and not a frame later: every
            // AudioSource built below is playOnAwake = false, and the
            // generated scenes carry no source of their own at all
            // (SampleGardenBuilder puts only an AudioListener on each camera),
            // so setting the listener here is ahead of every sound the game
            // can make.
            //
            // AudioListener.volume is a Unity static and survives a domain
            // reload, so the flag and the listener are both written from the
            // stored value rather than either being assumed - a session that
            // ended muted must not start the next one silent with the button
            // drawn as unmuted, or vice versa.
            //
            // PlayerPrefs, not SaveData: mute is a device preference, not a
            // child's progress. Now that v4 ships per-child profiles that is
            // concrete - a muted tablet must stay muted when the next child
            // switches profile, and a child must not carry silence to the
            // tablet beside them. So no schemaVersion bump and no migration.
            // TipStore and HelperStore make the same call. docs/AUDIO.md.
            _muted = PlayerPrefs.GetInt(MutedKey, UnmutedDefault) != 0;
            AudioListener.volume = _muted ? 0f : 1f;

            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            // The playlist advances tracks; the source must not loop one of
            // them forever underneath it.
            _music.loop = false;
            _music.volume = musicVolume;

            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.playOnAwake = false;
            _ambience.volume = ambienceVolume;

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

        /// <summary>
        /// Fills the music and ambience pools and starts them.
        ///
        /// Start rather than Awake so the ResourceSystem has definitely loaded,
        /// and so a scene without a sound library still gets this far.
        /// </summary>
        private void Start()
        {
            SoundLibrary library = ResourceSystem.Sounds;

            if (library != null)
            {
                foreach (string id in SoundId.MusicPool)
                {
                    SoundEntry entry = library.Find(id);
                    if (entry != null && entry.clip != null) _musicPool.Add(entry);
                }

                foreach (string id in SoundId.AmbienceOneShots)
                {
                    SoundEntry entry = library.Find(id);
                    if (entry != null && entry.clip != null) _ambienceOneShots.Add(entry);
                }
            }

            StartAmbienceBed(library);
            if (playMusicOnStart && _musicPool.Count > 0) AdvanceMusic();
            if (_ambienceOneShots.Count > 0) ScheduleAmbience();

            // With no music and no ambience one-shots there is nothing for
            // Update to do, so it is switched off entirely rather than left to
            // run two comparisons a frame forever. This is also what happens on
            // a clone with no LFS objects fetched.
            enabled = _musicPool.Count > 0 || _ambienceOneShots.Count > 0;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// The only per-frame work the audio does: two comparisons against the
        /// audio clock. No allocation, no lookup, no isPlaying poll.
        ///
        /// AudioSettings.dspTime rather than Time.time on purpose. It is the
        /// clock the mixer itself runs on, so it stays in step with playback,
        /// and it stops while Android has the app suspended - a track cannot
        /// "finish" during a lesson break with the tablet face down.
        /// </summary>
        private void Update()
        {
            double now = AudioSettings.dspTime;
            if (now >= _nextTrackAt) AdvanceMusic();
            if (now >= _nextAmbienceAt) PlayAmbienceOneShot();
        }

        // ---------------------------------------------------------------------
        // Effects
        // ---------------------------------------------------------------------

        /// <summary>
        /// Plays a sound by id. Does nothing, quietly, if there is no manager
        /// in the scene, no sound library, no entry for the id, or no clip on
        /// the entry.
        ///
        /// It stays silent rather than warning on purpose. A missing clip would
        /// otherwise fire a warning on every single tap, and a console full of
        /// noise is how a real warning gets missed.
        /// </summary>
        public static void Play(string id)
        {
            if (Instance != null) Instance.PlaySound(id);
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

        // ---------------------------------------------------------------------
        // Music
        // ---------------------------------------------------------------------

        /// <summary>
        /// Starts the shuffle, or jumps to a new track if it is already
        /// running. Does nothing when there is no music to play.
        /// </summary>
        public static void PlayMusic()
        {
            if (Instance == null || Instance._musicPool.Count == 0) return;
            Instance.enabled = true;
            Instance.AdvanceMusic();
        }

        /// <summary>Stops the music and disarms the playlist until PlayMusic.</summary>
        public static void StopMusic()
        {
            if (Instance == null) return;
            Instance._nextTrackAt = double.MaxValue;
            if (Instance._music != null) Instance._music.Stop();
        }

        /// <summary>
        /// Starts the next track and books the time the one after it is due.
        ///
        /// The deadline is the clip's own length plus a short gap, taken on the
        /// audio clock. Nothing polls isPlaying, and nothing runs a coroutine
        /// per track.
        /// </summary>
        private void AdvanceMusic()
        {
            SoundEntry entry = _musicPool[NextTrackIndex()];

            _music.clip = entry.clip;
            _music.volume = entry.volume * musicVolume;
            _music.Play();

            _nextTrackAt = AudioSettings.dspTime + entry.clip.length + trackGapSeconds;
        }

        /// <summary>
        /// A random track that is never the one just played.
        ///
        /// Drawing from one fewer than the pool and stepping over the last
        /// index is the whole trick: every other track stays equally likely,
        /// and no re-rolling loop can spin. With a single track there is
        /// nothing to shuffle and it simply repeats.
        /// </summary>
        private int NextTrackIndex()
        {
            if (_musicPool.Count == 1) return _lastTrack = 0;

            int index = _lastTrack < 0
                ? Random.Range(0, _musicPool.Count)
                : Random.Range(0, _musicPool.Count - 1);

            if (_lastTrack >= 0 && index >= _lastTrack) index++;
            return _lastTrack = index;
        }

        // ---------------------------------------------------------------------
        // Ambience
        // ---------------------------------------------------------------------

        private void StartAmbienceBed(SoundLibrary library)
        {
            SoundEntry bed = library != null ? library.Find(SoundId.AmbienceGarden) : null;
            if (bed == null || bed.clip == null) return;

            _ambience.clip = bed.clip;
            _ambience.loop = bed.loop;
            _ambience.volume = bed.volume * ambienceVolume;
            _ambience.Play();
        }

        /// <summary>
        /// A bird or a breeze, layered on top of the bed on the same source.
        ///
        /// PlayOneShot mixes over whatever that source is already looping, so
        /// this costs no extra voice and cannot interrupt the bed. The source's
        /// pitch is deliberately left alone - it belongs to the bed, and
        /// jittering it would bend the whole garden. Variety comes from there
        /// being two different bird clips instead.
        /// </summary>
        private void PlayAmbienceOneShot()
        {
            SoundEntry entry = _ambienceOneShots[Random.Range(0, _ambienceOneShots.Count)];

            // No ambienceVolume here: PlayOneShot's scale multiplies the
            // source's own volume, and this source is already carrying it for
            // the bed. Applying it twice would put the birds 6 dB under.
            _ambience.PlayOneShot(entry.clip, entry.volume);
            ScheduleAmbience();
        }

        private void ScheduleAmbience()
        {
            _nextAmbienceAt = AudioSettings.dspTime +
                              Random.Range(ambienceGapMinSeconds, ambienceGapMaxSeconds);
        }

        // ---------------------------------------------------------------------
        // Mute - remembered on the device
        // ---------------------------------------------------------------------

        /// <summary>
        /// Whether the game is muted right now.
        ///
        /// Remembered between sessions, in PlayerPrefs under
        /// <see cref="MutedKey"/>, so a teacher mutes a tablet once and not
        /// again every morning. It is stored beside the device and NOT in
        /// SaveData: mute belongs to the tablet, not to the child, so
        /// switching profile must not change it. That is also why there is no
        /// schemaVersion bump here. See docs/AUDIO.md.
        /// </summary>
        public static bool IsMuted => Instance != null && Instance._muted;

        /// <summary>
        /// Raised with the new state whenever mute changes, so every control
        /// that draws it - the HUD disc and the Settings row - stays in step
        /// with whichever one was tapped.
        /// </summary>
        public event System.Action<bool> MuteChanged;

        /// <summary>
        /// The one place mute changes. Writes the flag, the listener and the
        /// stored preference together, then tells whoever draws it.
        ///
        /// The Save is explicit, as in TipStore and HelperStore: PlayerPrefs
        /// otherwise only flushes on a clean quit, and a tablet that a child
        /// closes by holding the power button never has one. Once per tap is
        /// nowhere near a frame budget.
        /// </summary>
        public static void SetMuted(bool muted)
        {
            if (Instance == null) return;
            Instance._muted = muted;
            AudioListener.volume = muted ? 0f : 1f;

            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
            PlayerPrefs.Save();

            Instance.MuteChanged?.Invoke(muted);
        }

        /// <summary>Flips mute and returns the new state, for a toggle button.</summary>
        public static bool ToggleMute()
        {
            SetMuted(!IsMuted);
            return IsMuted;
        }

        /// <summary>
        /// Overall loudness, 0 to 1, for this session only - the volume itself
        /// is not stored, because nothing sets it yet. There is no volume
        /// slider in the game; this is the hook one would use.
        ///
        /// Setting any volume counts as unmuting, and that goes through
        /// SetMuted rather than clearing the flag here, so the listener, the
        /// stored preference and the speaker icon cannot drift apart. Before
        /// mute was stored this quietly skipped MuteChanged, which would have
        /// left the HUD disc drawn as muted over a game that was making sound.
        ///
        /// A slider and the mute button would still need reconciling as a
        /// design question before both ship - full volume on unmute is a
        /// decision, not a law.
        /// </summary>
        public static float MasterVolume
        {
            get => AudioListener.volume;
            set
            {
                if (IsMuted) SetMuted(false);
                AudioListener.volume = Mathf.Clamp01(value);
            }
        }

        // ---------------------------------------------------------------------

        private static SoundEntry EntryFor(string id)
        {
            SoundLibrary library = ResourceSystem.Sounds;
            return library != null ? library.Find(id) : null;
        }
    }
}
