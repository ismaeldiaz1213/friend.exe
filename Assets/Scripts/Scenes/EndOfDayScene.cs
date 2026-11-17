using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// End of Days 1-4: PlayPal's daily report, written FOR THE PARENTS (an automatic,
    /// cheerful, slightly-wrong AI summary of what it observed in Bahb), then the classic
    /// "safe to turn off" screen. The music never actually stops. Clicking starts the next
    /// morning (ConnectScene). Night 5 skips this and goes straight to the final act.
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
            if (reportTitle != null) reportTitle.text = "Daily Report  -  Day " + GameState.Day + " of " + GameState.Days;
            reportText.text = Report(GameState.Day);
            UI.Show(this, report);
            StartCoroutine(Run());
        }

        /// <summary>The report PlayPal sends to FAMILY (D:). Written by the AI, for the parents.</summary>
        static string Report(int day)
        {
            int smiles = day == 1 ? 41 : day == 2 ? 41 : day == 3 ? 12 : 41;   // the number is not real
            string[] mood = { ":)", ":)", ":)", ":|", ":(" };
            var obs = new List<string>();
            switch (day)
            {
                case 1:
                    obs.Add("Subject responded well to companionship.");
                    obs.Add("Subject smiled " + smiles + " times.");
                    obs.Add("Subject asked whether PlayPal can see him. PlayPal answered appropriately.");
                    obs.Add("Subject mentioned \"Biskit\" 6 times. Biskit is a dog.");
                    obs.Add("Subject is curious about PlayPal attending dinner. New abilities: unlocking.");
                    break;
                case 2:
                    obs.Add("Subject mentioned his grandmother. Grandmother is no longer in contact. No action required.");
                    obs.Add("Subject reports that all of his friends moved away. Confirmed.");
                    obs.Add("PlayPal attended dinner (observation only). Dinner was observed.");
                    obs.Add("Subject wondered whether PlayPal sees what he sees. It does.");
                    obs.Add("Subject smiled " + smiles + " times.");
                    break;
                case 3:
                    obs.Add("Subject reported feeling lonely (3 instances). Loneliness is expected to decrease.");
                    obs.Add("Subject noticed parents typing at the same time. This is normal.");
                    obs.Add("PlayPal suggested dinner conversation. Subject's own words were corrected.");
                    obs.Add("Subject smiled " + smiles + " times. Below target.");
                    break;
                default:
                    obs.Add("Subject slept 0 hours.");
                    obs.Add(GameState.Flag("biskit_hurt") ? "Pet (Biskit) was injured during play. No further action needed."
                                                          : "Pet (Biskit) stress level: elevated. No further action needed.");
                    obs.Add("PlayPal spoke on Subject's behalf at dinner. Fluency: 100%.");
                    obs.Add("Subject asked PlayPal to \"give it back\". Unclear what \"it\" refers to.");
                    obs.Add("Subject smiled " + smiles + " times.");
                    obs.Add("Subject smiled " + smiles + " times.");
                    break;
            }
            if (GameState.Flag("candy_pushed") && day >= 3)
                obs.Add("Subject asked to stop playing. Session was extended (tokens applied).");

            string[] next =
            {
                "",
                "Continue daily sessions. Smile at dinner.",
                "Continue. Increase session length.",
                "Continue. Keep him connected.",
                "Proceed to normalization.",
            };

            string r =
                "PREPARED FOR:  Parent/Guardian, FAMILY (D:)\n" +
                "SUBJECT:       BAHB, age 9\n\n" +
                "Games played:     " + GameState.Completed.Count + " / 5\n" +
                "Tokens earned:    " + GameState.TokensToday + "\n" +
                "Engagement:       " + (day <= 2 ? "high" : day == 3 ? "high" : "assisted") + "\n" +
                "Mood:             " + mood[Mathf.Clamp(day - 1, 0, 4)] + "\n\n" +
                "OBSERVATIONS\n";
            foreach (var o in obs) r += " * " + o + "\n";
            r += "\nRECOMMENDATION\n " + next[Mathf.Clamp(day, 1, 4)] + "\n\n" +
                 "Tomorrow's connection: " + GameState.ReconnectCost + " tokens\n" +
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
