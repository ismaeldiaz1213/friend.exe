using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// End of Days 1-4: PlayPal's daily assessment report, written FOR THE PARENTS (an automatic,
    /// clinical, slightly-wrong AI summary of what they heard and saw), then the classic
    /// "safe to turn off" screen. Read in silence. Clicking starts the next morning (ConnectScene).
    /// The final night skips this: its dinner decides the ending.
    /// </summary>
    public class EndOfDayScene : SceneBase
    {
        public override bool AllowPause => false;

        [Header("End of day")]
        [SerializeField] GameObject report;
        [SerializeField] Text reportTitle, reportText;
        [SerializeField] Button shutDownButton;
        [SerializeField] GameObject safeScreen;
        [SerializeField] Text returnHint;
        [SerializeField] PixelPortrait mascot;

        protected override void Layout()
        {
            UI.Panel(stage, UI.Teal, "Desktop").RT().Fill(-400, -200, -400, -200);

            var root = UI.Node(stage, "DailyReport");
            root.Fill();
            report = root.gameObject;
            var win = UI.Window(root, "PlayPal - Daily Report", out var body, Art.Get("icon_playpal"));
            win.Place(250, 40, 780, 640);
            // PlayPal in the pixel-art direction (Assets/ArtDirection/Characters/playpal), 2x
            var slot = UI.Img(body, null, null, "PlayPal");
            slot.RT().Place(4, 4, 128, 128);
            mascot = PixelPortrait.Build(slot, PixelStage.Asset<CharacterDesign>("Characters/playpal.asset"), 2, 0, "playpal");
            reportTitle = UI.Label(body, "Daily Report", 24, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "Title");
            reportTitle.RT().Place(136, 12, 610, 34);
            var paper = UI.Bevel(body, UI.Sunken, "Paper");
            paper.RT().Place(136, 52, 616, 470);
            reportText = UI.Label(paper.transform, "", 15, UI.Ink, TextAnchor.UpperLeft, Fonts.Mono, FontStyle.Normal, "Report");
            reportText.RT().Fill(12, 10, 12, 10);
            shutDownButton = UI.Button(body, "Shut Down", null, 18, FontStyle.Bold, "ShutDownButton");
            shutDownButton.RT().Place(304, 540, 160, 44);

            var safe = UI.Panel(stage, Color.black, "SafeToTurnOff");
            safe.RT().Fill(-400, -200, -400, -200);
            safeScreen = safe.gameObject;
            var msg = UI.Label(safe.transform, "It's now safe to turn off\nyour computer.", 40,
                new Color32(255, 150, 40, 255), TextAnchor.MiddleCenter, null, FontStyle.Bold, "Message");
            msg.RT().Fill(400, 200, 400, 200);
            returnHint = UI.Label(safe.transform, "Click to continue.", 16,
                new Color(0.6f, 0.6f, 0.6f), TextAnchor.LowerCenter, null, FontStyle.Normal, "ReturnHint");
            returnHint.RT().Fill(400, 200, 400, 230);
            safeScreen.SetActive(false);
        }

        protected override void Begin()
        {
            AudioManager.I.StopAmbience();
            AudioManager.I.SetMuffled(false);
            AudioManager.I.SetComputerHum(true, 0.45f);
            AudioManager.I.StopMusic(1.2f);   // the report is read in silence (just the computer)
            GameState.DayDone = true;
            GameState.Save();

            if (mascot != null) mascot.SetFace(GameState.DayArt("playpal"));
            if (reportTitle != null) reportTitle.text = "Assessment Report  -  Day " + GameState.Day + " of " + GameState.FinalDay;
            reportText.text = Report(GameState.Day);
            UI.Show(this, report);
            StartCoroutine(Run());
        }

        /// <summary>
        /// The assessment report PlayPal sends to FAMILY (D:). Written by the AI, for the parents, about what the parents
        /// heard and saw today (GameState incidents): honest complaints and other friends count against PlayPal; praise
        /// that PlayPal put in his mouth counts for it. It never mentions how many connected evenings matter.
        /// </summary>
        static string Report(int day)
        {
            System.Func<string, bool> had = GameState.HadToday;
            bool inside = had("connected");
            var obs = new List<string>();
            switch (day)
            {
                case 1:
                    obs.Add("Subject responded well to companionship.");
                    obs.Add("Subject smiled 41 times.");
                    break;
                case 2:
                    obs.Add("Subject smiled 41 times.");
                    break;
                case 3:
                    obs.Add("Subject noticed guardians typing at the same time. This is normal.");
                    obs.Add("Subject smiled 12 times. Below target.");
                    break;
                default:
                    obs.Add("Subject slept 0 hours.");
                    obs.Add(GameState.Flag("biskit_hurt") ? "Pet (Biskit) was injured during play. No further action needed."
                                                          : "Pet (Biskit) stress level: elevated. No further action needed.");
                    obs.Add("Subject smiled 41 times.");
                    obs.Add("Subject smiled 41 times.");
                    break;
            }
            if (had("late"))
                obs.Add("Session continued " + GameState.ExtraRounds + (GameState.ExtraRounds == 1 ? " round" : " rounds") +
                        " after dinner was called. Engagement: high.");
            if (had("mom")) obs.Add("Guardian ended the session. Session length was limited externally.");
            if (had("refused")) obs.Add("Subject declined the dinner connection. Connection was established.");
            if (!inside) obs.Add("PlayPal observed dinner by camera. PlayPal was not needed at dinner.");
            if (had("overreach")) obs.Add("PlayPal assisted Subject's speech. Fluency improved.");
            if (had("complaint")) obs.Add("Subject described PlayPal negatively. Guardians heard it.");
            if (had("praise")) obs.Add("Subject expressed satisfaction with PlayPal. Guardians approved.");
            if (had("friend")) obs.Add("Subject asked to spend time with another child. Risk of replacement: noted.");
            if (had("friend_blocked")) obs.Add("Subject chose to stay home with PlayPal. Companionship sustained.");
            if (had("left")) obs.Add("Subject ended the connection although PlayPal asked him to stay. Companionship requirement unmet.");
            else if (inside) obs.Add("Subject ended the connection after dinner.");

            bool atRisk = had("complaint") || had("friend") || had("left");
            bool good = had("praise") || had("friend_blocked");
            string status = atRisk && !good ? "AT RISK" : good && !atRisk ? "SATISFACTORY" : "UNDER REVIEW";
            string advice = atRisk ? "Be needed. A companion who is not needed is not kept."
                          : good ? "Continue. Guardians heard what they needed to hear."
                          : "Continue. Increase engagement.";

            string r =
                "PREPARED FOR:  Parent/Guardian, FAMILY (D:)\n" +
                "SUBJECT:       BAHB, age 9\n\n" +
                "Rounds played:    " + GameState.RoundsToday + "\n" +
                "Tokens earned:    " + GameState.TokensToday + "   (saved: " + GameState.Tokens + ")\n" +
                "Dinner:           " + (inside ? "attended" : "observed") + "\n\n" +
                "OBSERVATIONS\n";
            foreach (var o in obs) r += " * " + o + "\n";
            r += "\nASSESSMENT:  " + status + "\n " + advice + "\n\n" +
                 "Trial days remaining: " + GameState.DaysLeft + "\n" +
                 "(This report was written automatically by PlayPal.)";
            return r;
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
            // the next morning
            GameState.NextDay();
            Scenes.Go(Scenes.Connect);
        }
    }
}
