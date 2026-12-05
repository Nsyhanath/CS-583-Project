using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace StrikeZone
{
    /// <summary>
    /// Plays all music and sound effects. It creates itself when the game starts and survives scene changes,
    /// so there is nothing to place in a scene and music carries on between the title screen and the alley.
    ///
    /// From any script:
    ///   AudioManager.Play(Sfx.Strike);          play a sound effect
    ///   AudioManager.MusicVolume = 0.5f;        0 to 1, remembered between sessions
    ///   AudioManager.SfxVolume = 0.8f;
    /// In game, M mutes and unmutes everything.
    ///
    /// The clips come from the SoundLibrary asset in Assets/StrikeZone/Resources.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const string MusicVolumeKey = "StrikeZone.MusicVolume";
        const string SfxVolumeKey = "StrikeZone.SfxVolume";
        const string AmbienceVolumeKey = "StrikeZone.AmbienceVolume";
        const string MutedKey = "StrikeZone.Muted";
        const string TitleScene = "TitleScreen";
        const string AlleyScene = "BowlingAlley";
        const int Voices = 24; // a strike can set off twenty-odd pin sounds in half a second
        const float CrossfadeSeconds = 1.2f;
        const float AmbienceFadeSeconds = 1.5f;
        const float LongSoundSeconds = 2f;

        public static AudioManager Instance { get; private set; }

        public SoundLibrary Library { get; private set; }

        AudioSource[] voices;
        int nextVoice;
        AudioSource musicA, musicB;
        AudioSource currentMusic;
        MusicTrack currentTrack;
        Coroutine fade;
        // Two ambience sources: one plays while the other fades out, both on a scene change and each time
        // the clip comes round to its start again.
        readonly AudioSource[] ambience = new AudioSource[2];
        readonly float[] ambienceGain = new float[2];
        readonly float[] ambienceLevel = new float[2];
        int ambienceIndex;
        AudioListener ownListener;
        float musicVolume = 0.7f;
        float sfxVolume = 1f;
        float ambienceVolume = 1f;
        float duck = 1f;
        float duckUntil;
        bool muted;
        Scene handledScene;

        // ---------- Static shortcuts ----------

        /// <summary>
        /// Plays a sound effect. Scale is an extra volume multiplier (a harder hit is louder), pan places it
        /// between the left (-1) and right (1) speaker, and pitch above 1 makes it higher (a lighter knock).
        /// </summary>
        public static void Play(Sfx sound, float scale = 1f, float pan = 0f, float pitch = 1f)
        {
            if (Instance != null) Instance.PlaySfx(sound, scale, pan, pitch);
        }

        /// <summary>True when the sound library has a recording for this sound, not just the built-in one.</summary>
        public static bool HasClips(Sfx sound)
        {
            var slot = Instance != null ? Instance.Library.Slot(sound) : null;
            return slot != null && slot.clips != null && slot.clips.Length > 0 && slot.clips[0] != null;
        }

        public static float MusicVolume
        {
            get => Instance != null ? Instance.musicVolume : PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f);
            set
            {
                PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
                if (Instance != null) Instance.musicVolume = Mathf.Clamp01(value);
            }
        }

        public static float SfxVolume
        {
            get => Instance != null ? Instance.sfxVolume : PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
            set
            {
                PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value));
                if (Instance != null) Instance.sfxVolume = Mathf.Clamp01(value);
            }
        }

        /// <summary>The room sound that loops under everything: the title screen hum, the alley crowd.</summary>
        public static float AmbienceVolume
        {
            get => Instance != null ? Instance.ambienceVolume : PlayerPrefs.GetFloat(AmbienceVolumeKey, 1f);
            set
            {
                PlayerPrefs.SetFloat(AmbienceVolumeKey, Mathf.Clamp01(value));
                if (Instance != null) Instance.ambienceVolume = Mathf.Clamp01(value);
            }
        }

        public static bool Muted
        {
            get => Instance != null ? Instance.muted : PlayerPrefs.GetInt(MutedKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                if (Instance != null) Instance.muted = value;
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        /// <summary>Turns the music down for a moment so a stinger can be heard over it.</summary>
        public static void DuckMusic(float seconds)
        {
            if (Instance != null) Instance.duckUntil = Mathf.Max(Instance.duckUntil, Time.unscaledTime + seconds);
        }

        // ---------- Setup ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("Audio Manager");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            Instance = this;
            Library = Resources.Load<SoundLibrary>(SoundLibrary.ResourceName);
            if (Library == null) Library = ScriptableObject.CreateInstance<SoundLibrary>();

            musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f);
            sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
            ambienceVolume = PlayerPrefs.GetFloat(AmbienceVolumeKey, 1f);
            muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
            AudioListener.volume = muted ? 0f : 1f;

            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) voices[i] = NewSource("Voice " + (i + 1), false);
            musicA = NewSource("Music A", true);
            musicB = NewSource("Music B", true);
            currentMusic = musicA;
            ambience[0] = NewSource("Ambience A", false);
            ambience[1] = NewSource("Ambience B", false);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void Start() => EnterScene(SceneManager.GetActiveScene());

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f; // 2D: same volume wherever the camera is
            source.volume = 0f;
            return source;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) EnterScene(scene);
        }

        void EnterScene(Scene scene)
        {
            if (scene == handledScene) return;
            handledScene = scene;

            // Unity needs exactly one AudioListener. Use the scene's if it has one, otherwise our own.
            bool sceneHasListener = false;
            foreach (var listener in FindObjectsByType<AudioListener>())
                if (listener != ownListener) sceneHasListener = true;
            if (ownListener == null && !sceneHasListener) ownListener = gameObject.AddComponent<AudioListener>();
            if (ownListener != null) ownListener.enabled = !sceneHasListener;

            if (scene.name == TitleScene) PlayMusic(Library.titleMusic);
            else if (scene.name == AlleyScene) PlayMusic(Library.alleyMusic);

            if (scene.name == TitleScene) PlayAmbience(Library.titleAmbience);
            else if (scene.name == AlleyScene) PlayAmbience(Library.alleyAmbience);
            else PlayAmbience(null);

            // The scene builder adds LaneAudio. This covers a scene that was saved before it did.
            var lane = FindAnyObjectByType<BowlingLane>();
            if (lane != null && lane.GetComponent<LaneAudio>() == null) lane.gameObject.AddComponent<LaneAudio>();
        }

        // ---------- Sound effects ----------

        void PlaySfx(Sfx sound, float scale, float pan, float pitch)
        {
            var slot = Library.Slot(sound);
            if (slot == null) return;

            AudioClip clip = null;
            if (slot.clips != null && slot.clips.Length > 0) clip = slot.clips[Random.Range(0, slot.clips.Length)];
            if (clip == null) clip = PlaceholderSounds.Get(sound);

            // Take the next voice in turn, but step over one that is in the middle of a long sound
            // (a crowd cheer), so a burst of pin hits doesn't cut it off.
            var voice = voices[nextVoice];
            for (int i = 0; i < voices.Length; i++)
            {
                voice = voices[nextVoice];
                nextVoice = (nextVoice + 1) % voices.Length;
                if (!(voice.isPlaying && voice.clip != null && voice.clip.length > LongSoundSeconds)) break;
            }
            voice.Stop();
            voice.clip = clip;
            voice.pitch = pitch * (1f + Random.Range(-slot.pitchVariation, slot.pitchVariation));
            voice.panStereo = Mathf.Clamp(pan, -1f, 1f);
            voice.volume = Mathf.Clamp01(slot.volume * scale * sfxVolume);
            voice.Play();
        }

        // ---------- Music ----------

        /// <summary>Crossfades to a track. Asking for the track that is already playing does nothing.</summary>
        public void PlayMusic(MusicTrack track)
        {
            var clip = track != null ? track.clip : null;
            if (currentTrack != null && currentMusic.clip == clip && (clip == null || currentMusic.isPlaying)) return;

            var from = currentMusic;
            var to = currentMusic == musicA ? musicB : musicA;
            currentMusic = to;
            currentTrack = track;

            to.clip = clip;
            to.volume = 0f;
            if (clip != null) to.Play();
            BeatClock.Restart(clip != null ? track.bpm : 0f);

            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Crossfade(from, to));
        }

        IEnumerator Crossfade(AudioSource from, AudioSource to)
        {
            float fromStart = from.volume;
            for (float t = 0f; t < CrossfadeSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / CrossfadeSeconds;
                from.volume = Mathf.Lerp(fromStart, 0f, k);
                to.volume = TargetMusicVolume() * k;
                yield return null;
            }
            from.Stop();
            from.volume = 0f;
            fade = null;
        }

        float TargetMusicVolume() => (currentTrack != null ? currentTrack.volume : 0f) * musicVolume * duck;

        // ---------- Ambience ----------

        /// <summary>Crossfades to a room-noise track. Null or an empty track fades to silence.</summary>
        public void PlayAmbience(AmbienceTrack track)
        {
            var clip = track != null ? track.clip : null;
            var current = ambience[ambienceIndex];
            if (current.clip == clip && (clip == null || current.isPlaying)) return;
            StartAmbience(clip, track != null ? track.volume : 0f);
        }

        void StartAmbience(AudioClip clip, float level)
        {
            ambienceIndex = 1 - ambienceIndex;
            var source = ambience[ambienceIndex];
            source.Stop();
            source.clip = clip;
            source.time = 0f;
            ambienceGain[ambienceIndex] = 0f;
            ambienceLevel[ambienceIndex] = level;
            source.volume = 0f;
            if (clip != null) source.Play();
        }

        void UpdateAmbience()
        {
            // Near the end of the clip, start it again on the other source and fade across the join.
            var current = ambience[ambienceIndex];
            if (current.clip != null && current.isPlaying && current.clip.length > AmbienceFadeSeconds * 3f
                && current.time >= current.clip.length - AmbienceFadeSeconds)
                StartAmbience(current.clip, ambienceLevel[ambienceIndex]);

            for (int i = 0; i < ambience.Length; i++)
            {
                float target = i == ambienceIndex && ambience[i].clip != null ? 1f : 0f;
                ambienceGain[i] = Mathf.MoveTowards(ambienceGain[i], target, Time.unscaledDeltaTime / AmbienceFadeSeconds);
                ambience[i].volume = ambienceGain[i] * ambienceLevel[i] * ambienceVolume;
                if (i != ambienceIndex && ambienceGain[i] <= 0f && ambience[i].isPlaying) ambience[i].Stop();
            }
        }

        void Update()
        {
            UpdateAmbience();

            var keyboard = Keyboard.current;
            // Not while a window is open: the player may be typing a name with an M in it.
            if (!MenuPanel.Busy && keyboard != null && keyboard.mKey.wasPressedThisFrame) Muted = !muted;

            // Ease the music down while a stinger plays and back up afterwards.
            float duckTarget = Time.unscaledTime < duckUntil ? 0.3f : 1f;
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 2.5f);
            if (fade == null && currentMusic != null) currentMusic.volume = TargetMusicVolume();
        }
    }
}
