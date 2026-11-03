using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FriendExe
{
    /// <summary>
    /// Persistent audio: one looping music track (with an optional low-pass "muffle"
    /// used at dinner), one ambience loop, and a small pool of one-shot SFX sources.
    /// Clips are loaded from Resources/Audio by file name.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }

        [SerializeField] AudioSource music, ambience, hum;
        [SerializeField] AudioLowPassFilter lowpass;
        [SerializeField] List<AudioSource> sfx = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        int nextSfx;

        float fade = 1f;          // used for crossfades
        float muffle = 1f;        // volume multiplier while muffled
        float duck = 1f, duckTarget = 1f;
        float duckUntil;
        Coroutine swap;

        public AudioSource Music => music;

        void Awake()
        {
            I = this;
            if (music == null || sfx.Count == 0) BuildSources();
        }

        /// <summary>Creates the child AudioSources (also used when baking the Persistent prefab).</summary>
        public void BuildSources()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i);
                if (c.GetComponent<AudioSource>() != null) UI.Kill(c.gameObject);
            }
            sfx.Clear();
            music = MakeSource("Music", true);
            lowpass = music.gameObject.AddComponent<AudioLowPassFilter>();
            lowpass.cutoffFrequency = 22000;
            lowpass.enabled = false;
            ambience = MakeSource("Ambience", true);
            hum = MakeSource("ComputerHum", true);
            for (int i = 0; i < 8; i++) sfx.Add(MakeSource("Sfx" + i, false));
        }

        AudioSource MakeSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        void Update()
        {
            if (Time.unscaledTime > duckUntil) duckTarget = 1f;
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 3f);
            music.volume = Settings.Music * fade * muffle * duck;
            ambience.volume = Settings.Sfx * 0.6f;
            hum.volume = Settings.Sfx * humLevel;
        }

        float humLevel = 0.5f;

        /// <summary>The computer's fan + hard drive ambience. Plays under the desktop and the games.</summary>
        public void SetComputerHum(bool on, float level = 0.5f)
        {
            humLevel = level;
            if (!on) { hum.Stop(); return; }
            var c = Clip("amb_computer");
            if (c == null || (hum.clip == c && hum.isPlaying)) return;
            hum.clip = c;
            hum.Play();
        }

        public AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!cache.TryGetValue(name, out var c) || c == null)
            {
                c = Resources.Load<AudioClip>("Audio/" + name);
                if (c == null) Debug.LogWarning("[friend.exe] missing audio clip: " + name);
                cache[name] = c;
            }
            return c;
        }

        /// <summary>Play a looping music track. Does nothing if it is already playing.</summary>
        public void PlayMusic(string name, bool restart = false)
        {
            var c = Clip(name);
            if (c == null) return;
            if (music.clip == c && music.isPlaying && !restart) return;
            if (swap != null) StopCoroutine(swap);
            swap = StartCoroutine(SwapMusic(c));
        }

        IEnumerator SwapMusic(AudioClip c)
        {
            if (music.isPlaying)
            {
                for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime) { fade = 1 - t / 0.4f; yield return null; }
            }
            music.Stop();
            music.clip = c;
            music.time = 0;
            music.Play();
            for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime) { fade = t / 0.4f; yield return null; }
            fade = 1f;
            swap = null;
        }

        /// <summary>Fade the music out and stop it. The next PlayMusic() starts it again from the top.</summary>
        public void StopMusic(float fadeTime = 0.8f)
        {
            if (swap != null) StopCoroutine(swap);
            swap = StartCoroutine(FadeOutMusic(fadeTime));
        }

        IEnumerator FadeOutMusic(float d)
        {
            float from = fade;
            for (float t = 0; t < d; t += Time.unscaledDeltaTime) { fade = Mathf.Lerp(from, 0f, t / d); yield return null; }
            fade = 0f;
            music.Stop();
            music.clip = null;
            fade = 1f;
            swap = null;
        }

        /// <summary>
        /// Restart a track exactly at a scheduled DSP time. Returns that DSP time
        /// (used by the rhythm game to stay locked to the beat).
        /// </summary>
        public double ScheduleMusicFromStart(string name, double delay)
        {
            if (swap != null) { StopCoroutine(swap); swap = null; }
            fade = 1f;
            music.Stop();
            music.clip = Clip(name);
            double at = AudioSettings.dspTime + delay;
            music.PlayScheduled(at);
            return at;
        }

        /// <summary>Muffle the music like it is coming from another room.</summary>
        public void SetMuffled(bool on, float cutoff = 700f, float volume = 0.35f)
        {
            lowpass.enabled = on;
            lowpass.cutoffFrequency = on ? cutoff : 22000f;
            muffle = on ? volume : 1f;
        }

        /// <summary>Temporarily lower the music (e.g. so a sound clue is audible).</summary>
        public void Duck(float level, float seconds)
        {
            duckTarget = level;
            duckUntil = Time.unscaledTime + seconds;
        }

        public void PlayAmbience(string name)
        {
            var c = Clip(name);
            if (c == null || (ambience.clip == c && ambience.isPlaying)) return;
            ambience.clip = c;
            ambience.Play();
        }

        public void StopAmbience() => ambience.Stop();

        public void Sfx(string name, float volume = 1f, float pitch = 1f)
        {
            var c = Clip(name);
            if (c == null) return;
            AudioSource src = null;
            for (int i = 0; i < sfx.Count; i++)
                if (!sfx[i].isPlaying) { src = sfx[i]; break; }
            if (src == null) { src = sfx[nextSfx]; nextSfx = (nextSfx + 1) % sfx.Count; }
            src.clip = c;
            src.pitch = pitch;
            src.volume = volume * Settings.Sfx;
            src.Play();
        }

        /// <summary>Shortcut usable from anywhere, safe if the manager doesn't exist yet.</summary>
        public static void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (I != null) I.Sfx(name, volume, pitch);
        }
    }
}
