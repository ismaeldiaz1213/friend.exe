using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>Title screen: logo, PlayPal mascot, main menu, settings and credits.</summary>
    public class TitleScene : SceneBase
    {
        public override bool AllowPause => false;

        [Header("Title")]
        [SerializeField] RectTransform logo;
        [SerializeField] PixelPortrait mascot;
        [Tooltip("The basement at night, pixel art (Looks/23_Title_Night)")]
        [SerializeField] PixelStage background;
        [SerializeField] Button newGameButton, continueButton, settingsButton, creditsButton, quitButton;
        [SerializeField] GameObject creditsPanel;
        [SerializeField] Button creditsOk, creditsClose;

        [Header("Dev (jump to a day)")]
        [SerializeField] Button devButton, devClose;
        [SerializeField] GameObject devPanel;
        [SerializeField] Button[] devDays = new Button[6];

        protected override void Layout()
        {
            background = PixelStage.Build<PixelStage>(transform, stage, "Room Art", "Background");
#if UNITY_EDITOR
            background.AssignLooks("23_Title_Night");
#endif
            UI.Panel(stage, new Color(0.02f, 0.02f, 0.08f, 0.35f), "Dim").RT().Fill();

            logo = UI.Img(stage, Art.Get("logo"), null, "Logo").RT();
            logo.Place(190, 18, 900, 260);

            var mascotSlot = UI.Img(stage, null, null, "PlayPal");
            mascotSlot.RT().Place(110, 330, 290, 290);
            mascot = PixelPortrait.Build(mascotSlot, PixelStage.Asset<CharacterDesign>("Characters/playpal.asset"), 4, 17, "playpal", false);   // pixel-art PlayPal, 4x

            var win = UI.Window(stage, "PlayPal  v1.0", out var body, Art.Get("icon_playpal"));
            win.name = "Window - Main Menu";
            win.Place(470, 290, 340, 350);
            float y = 14;
            newGameButton = MenuButton(body, "New Game", ref y);
            continueButton = MenuButton(body, "Continue", ref y);
            settingsButton = MenuButton(body, "Settings", ref y);
            creditsButton = MenuButton(body, "Credits", ref y);
            quitButton = MenuButton(body, "Quit", ref y);

            var foot = UI.Label(stage, "Segfault Studios", 14, new Color(1, 1, 1, 0.55f), TextAnchor.LowerRight);
            foot.RT().Place(700, 682, 480, 30);

            // dev: jump straight to a day with 99 tokens (bottom right)
            devButton = UI.Button(stage, "dev", null, 13, FontStyle.Normal, "DevButton");
            devButton.RT().Place(1196, 684, 72, 28);
            var dp = UI.Node(stage, "DevPanel");
            dp.Fill();
            devPanel = dp.gameObject;
            UI.Blocker(dp, 0.3f);
            var dw = UI.Window(dp, "Dev - jump to a day", out var db, out devClose, true, Art.Get("icon_computer"));
            dw.Place(880, 300, 380, 370);
            UI.Label(db, "Starts a fresh save on that day with 99 tokens.", 14, UI.Gray, TextAnchor.UpperLeft).RT().Place(10, 6, 350, 24);
            devDays = new Button[6];
            for (int i = 0; i < 6; i++)
            {
                devDays[i] = UI.Button(db, i < 5 ? "Day " + (i + 1) : "Night 5 (last dinner)", null, 16, FontStyle.Normal, "Dev " + (i < 5 ? "Day " + (i + 1) : "Night 5"));
                devDays[i].RT().Place(10 + (i % 2) * 178, 38 + (i / 2) * 62, i < 5 ? 168 : 168, 50);
            }
            devPanel.SetActive(false);

            // credits window (hidden)
            var cp = UI.Node(stage, "CreditsPanel");
            cp.Fill();
            creditsPanel = cp.gameObject;
            UI.Blocker(cp, 0.3f);
            var cw = UI.Window(cp, "About friend.exe", out var cb, out creditsClose, true, Art.Get("icon_notepad"));
            cw.Place(340, 130, 600, 440);
            var t = UI.Label(cb,
                "<size=24>friend.exe</size>\n" +
                "a Segfault Studios game\n\n" +
                "Design\nIsmael Diaz\nSarah Tran\n\n" +
                "Music: Segfault Studios, and \"Fluffing a Duck\", \"Theme for\nHarold (var. 1)\", \"Merry Go Slower\" by Kevin MacLeod\n(incompetech.com), CC BY 4.0\n" +
                "Sounds: Kenney, OpenGameArt & Wikimedia Commons\ncontributors (full list in CREDITS.md)\n\n" +
                "Thank you for being Bahb's friend.",
                16, UI.Ink, TextAnchor.UpperCenter);
            t.RT().Fill(16, 16, 16, 60);
            creditsOk = UI.Button(cb, "OK", null, 16, FontStyle.Normal, "OkButton");
            creditsOk.RT().Place(232, 344, 120, 36);
            creditsPanel.SetActive(false);
        }

        Button MenuButton(Transform body, string label, ref float y)
        {
            var b = UI.Button(body, label, null, 18, FontStyle.Normal, label.Replace(" ", "") + "Button");
            b.RT().Place(30, y, 264, 46);
            y += 58;
            return b;
        }

        protected override void Begin()
        {
            if (background != null) background.ShowLook(0);
            var am = AudioManager.I;
            am.SetMuffled(false);
            am.StopAmbience();
            am.SetComputerHum(false);
            am.PlayMusic("music_title");

            UI.On(newGameButton, NewGame);
            UI.On(continueButton, Continue);
            UI.On(settingsButton, () => Overlay.I.OpenSettings());
            UI.On(creditsButton, () => UI.Show(this, creditsPanel));
            UI.On(creditsOk, () => UI.Hide(creditsPanel));
            UI.On(creditsClose, () => UI.Hide(creditsPanel));
            UI.On(quitButton, Quit);
            if (devButton != null)
            {
                UI.On(devButton, () => UI.Show(this, devPanel));
                UI.On(devClose, () => UI.Hide(devPanel));
                for (int i = 0; i < devDays.Length; i++)
                {
                    int d = i + 1;
                    // Click: fresh day, no tokens, no history. Shift+click: a legitimate connected history (one connected
                    // dinner each night from Night 2) and 10 tokens. Ctrl+click Day 5: the Day 6 extension.
                    UI.On(devDays[i], () =>
                    {
                        var kb = UnityEngine.InputSystem.Keyboard.current;
                        bool seeded = kb != null && kb.shiftKey.isPressed;
                        bool extension = kb != null && kb.ctrlKey.isPressed;
                        if (d <= 5) { GameState.DevStart(extension && d == 5 ? GameState.ExtensionDay : d, seeded: seeded); Scenes.Go(Scenes.Desktop); }
                        else { GameState.DevStart(5, atDinner: true, seeded: seeded); Scenes.Go(Scenes.Dinner); }
                    });
                }
            }

            continueButton.interactable = InProgress;
            var label = continueButton.GetComponentInChildren<Text>();
            if (!continueButton.interactable && label != null) label.color = new Color(0.55f, 0.55f, 0.55f);

            StartCoroutine(Bob());
            StartCoroutine(MascotBlink());
        }

        IEnumerator Bob()
        {
            var p = logo.anchoredPosition;
            while (true)
            {
                logo.anchoredPosition = p + new Vector2(0, Mathf.Sin(Time.time * 1.6f) * 5f);
                yield return null;
            }
        }

        IEnumerator MascotBlink()
        {
            // every so often the smile isn't there for a moment
            // after an ending, PlayPal isn't quite the same
            if (PlayerPrefs.GetString("fe_ending", "") == "normalized") mascot.SetFace("playpal_d4");
            var smile = mascot.Face;
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(9f, 20f));
                mascot.SetFace("playpal_wait");
                yield return new WaitForSeconds(0.12f);
                mascot.SetFace(smile);
            }
        }

        void NewGame()
        {
            if (InProgress)
            {
                UI.MessageBox(stage, "PlayPal", "Start a new summer?\n\nYour current progress will be erased.",
                    ("Yes", () => { GameState.NewGame(); Scenes.Go(Scenes.Setup); }),
                    ("No", null));
                return;
            }
            GameState.NewGame();
            Scenes.Go(Scenes.Setup);
        }

        /// <summary>A summer is saved and past the setup wizard.</summary>
        static bool InProgress => GameState.HasSave && (GameState.IntroChatDone || GameState.Day > 1 || GameState.DayDone);

        void Continue()
        {
            GameState.Load();
            Scenes.Go(GameState.ResumeScene());
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
