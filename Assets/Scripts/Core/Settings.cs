using UnityEngine;

namespace FriendExe
{
    /// <summary>Player options (volume, text speed, display), stored in PlayerPrefs.</summary>
    public static class Settings
    {
        public static float Master
        {
            get => PlayerPrefs.GetFloat("set_master", 0.8f);
            set { PlayerPrefs.SetFloat("set_master", value); Apply(); }
        }

        public static float Music
        {
            get => PlayerPrefs.GetFloat("set_music", 0.6f);
            set { PlayerPrefs.SetFloat("set_music", value); Apply(); }
        }

        public static float Sfx
        {
            get => PlayerPrefs.GetFloat("set_sfx", 0.8f);
            set { PlayerPrefs.SetFloat("set_sfx", value); Apply(); }
        }

        /// <summary>0 = slow, 1 = normal, 2 = fast.</summary>
        public static int TextSpeed
        {
            get => PlayerPrefs.GetInt("set_textspeed", 1);
            set { PlayerPrefs.SetInt("set_textspeed", value); }
        }

        public static bool Scanlines
        {
            get => PlayerPrefs.GetInt("set_scanlines", 1) == 1;
            set { PlayerPrefs.SetInt("set_scanlines", value ? 1 : 0); Apply(); }
        }

        /// <summary>
        /// Calmer screen effects: no flicker or shaking. The meaning stays (a corrupted label is shown, steadily,
        /// instead of flickering), so nothing the player needs to understand is lost.
        /// </summary>
        public static bool ReducedEffects
        {
            get => PlayerPrefs.GetInt("set_reduced_fx", 0) == 1;
            set { PlayerPrefs.SetInt("set_reduced_fx", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set => Screen.fullScreen = value;
        }

        public static float CharsPerSecond => TextSpeed == 0 ? 22f : TextSpeed == 1 ? 42f : 90f;

        public static void Apply()
        {
            AudioListener.volume = Master;
            if (Overlay.I != null) Overlay.I.ApplyScanlines();
        }
    }
}
