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
        [SerializeField] Image mascot;
        [SerializeField] Button newGameButton, continueButton, settingsButton, creditsButton, quitButton;
        [SerializeField] GameObject creditsPanel;
        [SerializeField] Button creditsOk, creditsClose;

        protected override void Layout()
        {
            UI.Img(stage, Art.Get("bg_bedroom_night"), null, "Background", false).RT().Fill();
            UI.Panel(stage, new Color(0.02f, 0.02f, 0.08f, 0.35f), "Dim").RT().Fill();

            logo = UI.Img(stage, Art.Get("logo"), null, "Logo").RT();
            logo.Place(190, 18, 900, 260);

            mascot = UI.Img(stage, Art.Get("playpal"), null, "PlayPal");
            mascot.RT().Place(110, 330, 290, 290);

            var win = UI.Window(stage, "PlayPal  v1.0", out var body, Art.Get("icon_playpal"));
            win.name = "Window - Main Menu";
            win.Place(470, 290, 340, 350);
            float y = 14;
            newGameButton = MenuButton(body, "New Game", ref y);
            continueButton = MenuButton(body, "Continue", ref y);
            settingsButton = MenuButton(body, "Settings", ref y);
            creditsButton = MenuButton(body, "Credits", ref y);
            quitButton = MenuButton(body, "Quit", ref y);

            var foot = UI.Label(stage, "Segfault Studios  -  Day 1 prototype", 14, new Color(1, 1, 1, 0.55f), TextAnchor.LowerRight);
            foot.RT().Place(780, 680, 480, 30);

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
                "Prototype art, music & sound\ngenerated for this build (see CREDITS.md)\n\n" +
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

            continueButton.interactable = GameState.HasSave && !GameState.DayDone && GameState.IntroChatDone;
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
            var smile = mascot.sprite;
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(9f, 20f));
                mascot.sprite = Art.Get("playpal_wait");
                yield return new WaitForSeconds(0.12f);
                mascot.sprite = smile;
            }
        }

        void NewGame()
        {
            if (GameState.HasSave && GameState.IntroChatDone && !GameState.DayDone)
            {
                UI.MessageBox(stage, "PlayPal", "Start a new summer?\n\nYour current progress will be erased.",
                    ("Yes", () => { GameState.NewGame(); Scenes.Go(Scenes.Setup); }),
                    ("No", null));
                return;
            }
            GameState.NewGame();
            Scenes.Go(Scenes.Setup);
        }

        void Continue()
        {
            GameState.Load();
            Scenes.Go(GameState.Completed.Count >= GameState.GameIds.Length ? Scenes.Dinner : Scenes.Desktop);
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
