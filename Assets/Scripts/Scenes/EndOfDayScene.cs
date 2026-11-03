using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// End of Day 1: a PlayPal daily report, then the classic "safe to turn off"
    /// screen. The music never actually stops.
    /// </summary>
    public class EndOfDayScene : SceneBase
    {
        public override bool AllowPause => false;

        [Header("End of day")]
        [SerializeField] GameObject report;
        [SerializeField] Text reportText;
        [SerializeField] Button shutDownButton;
        [SerializeField] GameObject safeScreen;
        [SerializeField] Text returnHint;

        protected override void Layout()
        {
            UI.Panel(stage, UI.Teal, "Desktop").RT().Fill(-400, -200, -400, -200);

            var root = UI.Node(stage, "DailyReport");
            root.Fill();
            report = root.gameObject;
            var win = UI.Window(root, "PlayPal - Daily Report", out var body, Art.Get("icon_playpal"));
            win.Place(330, 120, 620, 470);
            UI.Img(body, Art.Get("playpal"), null, "PlayPal").RT().Place(16, 16, 150, 150);
            reportText = UI.Label(body, "Day 1 complete!", 17, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, "Report");
            reportText.RT().Place(184, 16, 410, 240);
            UI.Label(body, "Thank you for being Bahb's friend.\nRemember your instructions.", 16, new Color(0.25f, 0.25f, 0.3f),
                TextAnchor.UpperCenter, null, FontStyle.Italic, "Note").RT().Place(0, 280, 604, 50);
            shutDownButton = UI.Button(body, "Shut Down", null, 18, FontStyle.Bold, "ShutDownButton");
            shutDownButton.RT().Place(222, 350, 160, 44);

            var safe = UI.Panel(stage, Color.black, "SafeToTurnOff");
            safe.RT().Fill(-400, -200, -400, -200);
            safeScreen = safe.gameObject;
            var msg = UI.Label(safe.transform, "It's now safe to turn off\nyour computer.", 40,
                new Color32(255, 150, 40, 255), TextAnchor.MiddleCenter, null, FontStyle.Bold, "Message");
            msg.RT().Fill(400, 200, 400, 200);
            returnHint = UI.Label(safe.transform, "End of the Day 1 prototype.  Click to return to the title screen.", 16,
                new Color(0.6f, 0.6f, 0.6f), TextAnchor.LowerCenter, null, FontStyle.Normal, "ReturnHint");
            returnHint.RT().Fill(400, 200, 400, 230);
            safeScreen.SetActive(false);
        }

        protected override void Begin()
        {
            AudioManager.I.StopAmbience();
            AudioManager.I.SetMuffled(false);
            AudioManager.I.SetComputerHum(true, 0.45f);
            AudioManager.I.PlayMusic("music_theme");
            GameState.DayDone = true;
            GameState.Save();

            string mood = GameState.Flags.Contains("biscuit_bad") ? ":|" : ":)";
            reportText.text =
                "<size=24>Day 1 complete!</size>\n\n" +
                "Games played:        " + GameState.Completed.Count + " / 5\n" +
                "Tokens earned:       " + GameState.TokensToday + "\n" +
                "Total tokens:          " + GameState.Tokens + "\n" +
                "Bahb's mood:          " + mood + "\n\n" +
                "Tomorrow's connection:  " + GameState.ReconnectCost + " tokens";
            UI.Show(this, report);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            bool shutDown = false;
            UI.On(shutDownButton, () => shutDown = true);
            while (!shutDown) yield return null;

            AudioManager.Play("shutdown");
            yield return Overlay.I.Fade(1f, 0.6f);
            AudioManager.I.SetComputerHum(false);
            report.SetActive(false);
            safeScreen.SetActive(true);
            returnHint.enabled = false;
            // ...but the music is still going, somewhere
            AudioManager.I.SetMuffled(true, 380f, 0.18f);
            yield return Overlay.I.Fade(0f, 0.6f);

            yield return new WaitForSeconds(3.5f);
            returnHint.enabled = true;
            while (!Inp.Confirm) yield return null;
            Scenes.Go(Scenes.Title);
        }
    }
}
