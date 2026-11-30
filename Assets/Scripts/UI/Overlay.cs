using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Persistent top-most canvas (lives in Resources/Prefabs/Persistent.prefab):
    /// scene fades, CRT scanlines, the Esc pause menu, the Settings window, and the
    /// "physical computer" sounds - every mouse click and key press clicks.
    /// </summary>
    public class Overlay : MonoBehaviour
    {
        public static Overlay I { get; private set; }

        [Header("Baked layout (friend.exe > Rebuild Persistent Prefab)")]
        [SerializeField] Canvas canvas;
        [SerializeField] RawImage scanlines;
        [SerializeField] RectTransform menuStage;
        [SerializeField] Image fader;

        [Header("Pause")]
        [SerializeField] GameObject pausePanel;
        [SerializeField] Button pauseResume, pauseSettings, pauseQuit, pauseClose;

        [Header("Settings")]
        [SerializeField] GameObject settingsPanel;
        [SerializeField] Slider masterSlider, musicSlider, sfxSlider;
        [SerializeField] Button[] speedButtons = new Button[3];
        [SerializeField] Toggle fullscreenToggle, scanlineToggle;
        [Tooltip("Created at runtime if the prefab was baked before it existed")]
        [SerializeField] Toggle reducedToggle;
        [SerializeField] Button settingsOk, settingsClose;

        bool busy;
        public bool Busy => busy;
        public bool Paused => pausePanel != null && pausePanel.activeSelf;
        public bool SettingsOpen => settingsPanel != null && settingsPanel.activeSelf;

        void Awake()
        {
            I = this;
            if (canvas == null || fader == null) RebuildLayout();
            Bind();
            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            fader.color = Color.black;
            StartCoroutine(Fade(0f, 0.5f));
            ApplyScanlines();
        }

        // ============================================================ layout (edit-mode safe)

        public void RebuildLayout()
        {
            if (canvas != null) UI.Kill(canvas.gameObject);
            canvas = UI.MakeCanvas("OverlayCanvas", 500);
            canvas.transform.SetParent(transform, false);

            scanlines = new GameObject("Scanlines", typeof(RectTransform)).AddComponent<RawImage>();
            scanlines.transform.SetParent(canvas.transform, false);
            scanlines.texture = UI.ScanTexture;
            scanlines.raycastTarget = false;
            scanlines.RT().Fill();

            menuStage = UI.Stage(canvas.transform, "MenuStage");

            // ---- pause
            var p = UI.Node(menuStage, "PausePanel");
            p.Fill();
            pausePanel = p.gameObject;
            UI.Blocker(p, 0.45f);
            var win = UI.Window(p, "Paused", out var body, out pauseClose, true, Art.Get("icon_playpal"));
            win.Place(480, 200, 320, 280);
            pauseResume = UI.Button(body, "Resume", null, 16, FontStyle.Normal, "ResumeButton");
            pauseResume.RT().Place(40, 20, 224, 40);
            pauseSettings = UI.Button(body, "Settings...", null, 16, FontStyle.Normal, "SettingsButton");
            pauseSettings.RT().Place(40, 76, 224, 40);
            pauseQuit = UI.Button(body, "Quit to Title", null, 16, FontStyle.Normal, "QuitButton");
            pauseQuit.RT().Place(40, 132, 224, 40);
            var hint = UI.Label(body, "Progress is saved after each game.", 13, UI.Gray, TextAnchor.MiddleCenter);
            hint.RT().Place(0, 190, 304, 30);

            // ---- settings
            var s = UI.Node(menuStage, "SettingsPanel");
            s.Fill();
            settingsPanel = s.gameObject;
            UI.Blocker(s, 0.3f);
            var sw = UI.Window(s, "PlayPal Settings", out var sb, out settingsClose, true, Art.Get("icon_computer"));
            sw.Place(390, 110, 500, 470);
            float y = 8;
            masterSlider = Row(sb, "Master volume", ref y);
            musicSlider = Row(sb, "Music volume", ref y);
            sfxSlider = Row(sb, "Sound effects", ref y);
            var ts = UI.Label(sb, "Text speed", 16, UI.Ink, TextAnchor.MiddleLeft);
            ts.RT().Place(16, y, 150, 34);
            string[] names = { "Slow", "Normal", "Fast" };
            speedButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                speedButtons[i] = UI.Button(sb, names[i], null, 16, FontStyle.Normal, "Speed" + names[i]);
                speedButtons[i].RT().Place(170 + i * 100, y, 92, 34);
            }
            y += 54;
            fullscreenToggle = UI.Checkbox(sb, "Fullscreen", false);
            fullscreenToggle.RT().Place(16, y, 300, 30);
            y += 40;
            scanlineToggle = UI.Checkbox(sb, "CRT scanlines", true);
            scanlineToggle.RT().Place(16, y, 300, 30);
            y += 40;
            reducedToggle = ReducedToggle(sb, y);
            settingsOk = UI.Button(sb, "OK", null, 16, FontStyle.Normal, "OkButton");
            settingsOk.RT().Place(360, 376, 110, 36);

            fader = UI.Panel(canvas.transform, new Color(0, 0, 0, 0f), "Fader");
            fader.RT().Fill(-10, -10, -10, -10);
            fader.raycastTarget = false;

            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
        }

        static Toggle ReducedToggle(Transform body, float y)
        {
            var t = UI.Checkbox(body, "Reduced effects (no flicker or shake)", false);
            t.RT().Place(16, y, 420, 30);
            return t;
        }

        Slider Row(Transform body, string label, ref float y)
        {
            var t = UI.Label(body, label, 16, UI.Ink, TextAnchor.MiddleLeft);
            t.RT().Place(16, y, 150, 34);
            var s = UI.Slider(body, 0.8f, label.Replace(" ", "") + "Slider");
            s.RT().Place(170, y, 290, 34);
            y += 50;
            return s;
        }

        // ============================================================ runtime

        void Bind()
        {
            UI.On(pauseResume, ClosePause);
            UI.On(pauseClose, ClosePause);
            UI.On(pauseSettings, OpenSettings);
            UI.On(pauseQuit, () => { GameState.Save(); Go(Scenes.Title); });

            masterSlider.onValueChanged.AddListener(v => Settings.Master = v);
            musicSlider.onValueChanged.AddListener(v => Settings.Music = v);
            sfxSlider.onValueChanged.AddListener(v => Settings.Sfx = v);
            for (int i = 0; i < speedButtons.Length; i++)
            {
                int k = i;
                UI.On(speedButtons[i], () => { Settings.TextSpeed = k; RefreshSpeed(); });
            }
            fullscreenToggle.onValueChanged.AddListener(v => Settings.Fullscreen = v);
            scanlineToggle.onValueChanged.AddListener(v => Settings.Scanlines = v);
            // The Persistent prefab may predate this option: add it under the scanline checkbox (runtime-only object).
            if (reducedToggle == null) reducedToggle = ReducedToggle(scanlineToggle.transform.parent, 292);
            reducedToggle.onValueChanged.AddListener(v => Settings.ReducedEffects = v);
            UI.On(settingsOk, CloseSettings);
            UI.On(settingsClose, CloseSettings);
        }

        public void ApplyScanlines()
        {
            if (scanlines != null) scanlines.enabled = Settings.Scanlines;
        }

        void Update()
        {
            if (scanlines != null && scanlines.enabled)
                scanlines.uvRect = new Rect(0, 0, Screen.width / 4f, Screen.height / 3f);

            // the physical computer: mouse buttons and keys click
            var m = Mouse.current;
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame) AudioManager.Play("mouse_down", 0.7f, Random.Range(0.96f, 1.04f));
                if (m.leftButton.wasReleasedThisFrame || m.rightButton.wasReleasedThisFrame) AudioManager.Play("mouse_up", 0.6f, Random.Range(0.96f, 1.04f));
            }
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) AudioManager.Play("key", 0.45f, Random.Range(0.9f, 1.1f));

            if (Inp.Pause && !busy)
            {
                if (SettingsOpen) CloseSettings();
                else if (Paused) ClosePause();
                else if (SceneBase.Current != null && SceneBase.Current.AllowPause) OpenPause();
            }
        }

        // ------------------------------------------------------------ scene flow

        public void Go(string scene)
        {
            if (busy) return;
            StartCoroutine(GoRoutine(scene));
        }

        IEnumerator GoRoutine(string scene)
        {
            busy = true;
            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            AudioManager.Play("hdd", 0.7f);
            yield return Fade(1f, 0.35f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForSecondsRealtime(0.25f);   // let the drive finish grinding
            yield return Fade(0f, 0.35f);
            busy = false;
        }

        public IEnumerator Fade(float to, float duration)
        {
            float from = fader.color.a;
            fader.raycastTarget = true;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                fader.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / duration));
                yield return null;
            }
            fader.color = new Color(0, 0, 0, to);
            fader.raycastTarget = to > 0.01f;
        }

        // ------------------------------------------------------------ pause / settings

        void OpenPause()
        {
            Time.timeScale = 0f;
            UI.Show(this, pausePanel);
        }

        public void ClosePause()
        {
            if (!Paused) return;
            UI.Hide(pausePanel);
            settingsPanel.SetActive(false);
            Time.timeScale = 1f;
        }

        public void OpenSettings()
        {
            masterSlider.SetValueWithoutNotify(Settings.Master);
            musicSlider.SetValueWithoutNotify(Settings.Music);
            sfxSlider.SetValueWithoutNotify(Settings.Sfx);
            fullscreenToggle.SetIsOnWithoutNotify(Settings.Fullscreen);
            scanlineToggle.SetIsOnWithoutNotify(Settings.Scanlines);
            if (reducedToggle != null) reducedToggle.SetIsOnWithoutNotify(Settings.ReducedEffects);
            RefreshSpeed();
            UI.Show(this, settingsPanel);
        }

        void CloseSettings()
        {
            PlayerPrefs.Save();
            UI.Hide(settingsPanel);
        }

        void RefreshSpeed()
        {
            for (int i = 0; i < speedButtons.Length; i++)
            {
                var img = (Image)speedButtons[i].targetGraphic;
                img.sprite = i == Settings.TextSpeed ? UI.SunkenGray : UI.Raised;
            }
        }
    }
}
