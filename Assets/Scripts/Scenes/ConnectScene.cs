using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The next morning (Days 2 and 3). The computer boots, and PlayPal has to reconnect to Bahb.
    ///   Days 2-4: reconnecting costs <see cref="GameState.ReconnectCost"/> tokens. Bahb picks up.
    ///   Day 5: Bahb declines. The only way on is to force the connection
    ///          (<see cref="GameState.ForceCost"/> tokens), which makes every game its worst version.
    ///          Or you can leave him alone, which ends the summer there.
    /// If the player can't afford it, FAMILY (D:) offers to approve the difference.
    /// </summary>
    public class ConnectScene : SceneBase
    {
        public override bool AllowPause => false;

        [Header("Boot")]
        [SerializeField] GameObject bootScreen;
        [SerializeField] Text bootText;

        [Header("Connect window")]
        [Tooltip("Bahb's room, pixel art (Looks 19-22, same as behind the games)")]
        [SerializeField] PixelStage wallpaper;
        [SerializeField] PixelPortrait mascot;
        [SerializeField] GameObject window;
        [SerializeField] Text heading, message, tokenText, status;
        [SerializeField] GameObject progress;
        [SerializeField] Image progressFill;
        [SerializeField] Button buttonA, buttonB;
        [SerializeField] Text dayLabel;

        [Header("Leave him alone")]
        [SerializeField] GameObject safeScreen;
        [SerializeField] Text safeText, safeHint;

        int choice;

        protected override void Layout()
        {
            wallpaper = PixelStage.Build<PixelStage>(transform, stage, "Room Art", "Wallpaper");
#if UNITY_EDITOR
            wallpaper.AssignLooks("19_Room_D1", "19_Room_D1", "20_Room_D3", "21_Room_D4", "22_Room_D5");
#endif
            UI.Panel(stage, new Color(0, 0.08f, 0.12f, 0.55f), "Dim").RT().Fill();
            dayLabel = UI.Label(stage, "Day 2", 22, new Color(1, 1, 1, 0.85f), TextAnchor.UpperLeft, null, FontStyle.Bold, "DayLabel");
            dayLabel.RT().Place(20, 16, 300, 30);

            var root = UI.Node(stage, "ConnectWindow");
            root.Fill();
            window = root.gameObject;
            var win = UI.Window(root, "PlayPal - Connect to BAHB", out var body, Art.Get("icon_playpal"));
            win.Place(290, 160, 700, 400);
            var side = UI.Panel(body, new Color32(0, 128, 128, 255), "Side");
            side.RT().Place(0, 0, 200, 352);
            var mascotSlot = UI.Img(side.transform, null, null, "PlayPal");
            mascotSlot.RT().Place(20, 90, 160, 160);
            mascot = PixelPortrait.Build(mascotSlot, PixelStage.Asset<CharacterDesign>("Characters/playpal.asset"), 2, 16, "playpal");
            heading = UI.Label(body, "Good morning!", 22, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "Heading");
            heading.RT().Place(216, 8, 460, 34);
            message = UI.Label(body, "", 16, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, "Message");
            message.RT().Place(216, 50, 460, 150);

            var tray = UI.Bevel(body, UI.Sunken, "Tokens");
            tray.RT().Place(216, 206, 160, 36);
            UI.Img(tray.transform, Art.Get("icon_token"), null, "TokenIcon").RT().Place(6, 5, 26, 26);
            tokenText = UI.Label(tray.transform, "x 0", 16, UI.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold, "Count");
            tokenText.RT().Place(40, 0, 116, 36);

            var bar = UI.Bevel(body, UI.Sunken, "Progress");
            bar.RT().Place(216, 252, 460, 34);
            progressFill = UI.Panel(bar.transform, UI.Navy, "Fill");
            progressFill.RT().Place(4, 4, 0, 26);
            progress = bar.gameObject;
            status = UI.Label(body, "", 14, UI.Gray, TextAnchor.MiddleLeft, null, FontStyle.Normal, "Status");
            status.RT().Place(384, 206, 292, 36);

            buttonA = UI.Button(body, "Connect", null, 16, FontStyle.Bold, "ButtonA");
            buttonA.RT().Place(216, 300, 220, 42);
            buttonB = UI.Button(body, "Cancel", null, 16, FontStyle.Normal, "ButtonB");
            buttonB.RT().Place(456, 300, 220, 42);
            window.SetActive(false);

            // boot text over black
            var boot = UI.Panel(stage, Color.black, "BootScreen");
            boot.RT().Fill(-400, -200, -400, -200);
            bootScreen = boot.gameObject;
            bootText = UI.Label(boot.transform, "", 18, new Color(0.75f, 0.75f, 0.75f), TextAnchor.UpperLeft, Fonts.Mono, FontStyle.Normal, "Text");
            bootText.RT().Fill(440, 230, 440, 200);

            // "leave him alone" ending
            var safe = UI.Panel(stage, Color.black, "SafeToTurnOff");
            safe.RT().Fill(-400, -200, -400, -200);
            safeScreen = safe.gameObject;
            safeText = UI.Label(safe.transform, "It's now safe to turn off\nyour computer.", 40,
                new Color32(255, 150, 40, 255), TextAnchor.MiddleCenter, null, FontStyle.Bold, "Message");
            safeText.RT().Fill(400, 200, 400, 200);
            safeHint = UI.Label(safe.transform, "Click to return to the title screen.", 16,
                new Color(0.6f, 0.6f, 0.6f), TextAnchor.LowerCenter, null, FontStyle.Normal, "Hint");
            safeHint.RT().Fill(400, 200, 400, 230);
            safeScreen.SetActive(false);
        }

        protected override void Begin()
        {
            // Quit at the end-of-day screen and came back with Continue: it's the next morning now.
            if (GameState.DayDone && GameState.Day < GameState.Days) GameState.NextDay();

            var am = AudioManager.I;
            am.SetMuffled(false);
            am.StopAmbience();
            am.SetComputerHum(false);
            am.StopMusic(0.1f);

            int day = GameState.Day;
            dayLabel.text = "Day " + day;
            wallpaper.ShowDay(day);
            mascot.SetFace(GameState.DayArt("playpal"));
            UI.On(buttonA, () => choice = 1);
            UI.On(buttonB, () => choice = 2);
            StartCoroutine(day >= 5 ? Day5() : Reconnect());
        }

        // ------------------------------------------------------------ boot

        IEnumerator Boot()
        {
            bootScreen.SetActive(true);
            bool dead = GameState.Flag("biskit_dead");
            string[] lines =
            {
                "PlayPal BIOS v1.0",
                "Memory test ........ 640K OK",
                "Detecting family members ... 3 found",
                GameState.Day >= 5 && dead ? "Detecting pets ............. 0 found" : "Detecting pets ............. 1 found",
                GameState.Day >= 4 ? "Detecting users ............ " + (GameState.Day >= 5 ? "3" : "2") + " connected" : "",
                "Loading PLAYPAL.SYS",
                "",
                "Starting up...",
            };
            string acc = "";
            yield return new WaitForSeconds(0.8f);
            AudioManager.I.SetComputerHum(true, 0.45f);
            foreach (var l in lines)
            {
                if (l == null) continue;
                acc += l + "\n";
                bootText.text = acc;
                AudioManager.Play("key", 0.4f);
                if (l.StartsWith("Loading")) AudioManager.Play(GameState.Day >= 4 ? "hdd_bad" : "hdd", 0.6f);
                yield return new WaitForSeconds(l.Length == 0 ? 0.2f : 0.3f);
            }
            yield return new WaitForSeconds(0.6f);
            bootScreen.SetActive(false);
            AudioManager.Play("startup");
            yield return new WaitForSeconds(1.4f);
            AudioManager.I.PlayMusic(GameState.DayMusic);
            UI.Show(this, window);
        }

        void SetButtons(string a, string b)
        {
            buttonA.gameObject.SetActive(a != null);
            buttonB.gameObject.SetActive(b != null);
            if (a != null) UI.SetLabel(buttonA, a);
            if (b != null) UI.SetLabel(buttonB, b);
            buttonA.interactable = true;
            choice = 0;
        }

        IEnumerator WaitChoice()
        {
            choice = 0;
            while (choice == 0) yield return null;
        }

        void RefreshTokens() => tokenText.text = "x " + GameState.Tokens;

        /// <summary>Pay a cost. If the player is short, FAMILY (D:) offers to cover it.</summary>
        IEnumerator Pay(int cost, string what)
        {
            RefreshTokens();
            if (GameState.Tokens >= cost)
            {
                GameState.Spend(cost);
                AudioManager.Play("token", 0.7f, 0.8f);
                RefreshTokens();
                yield break;
            }
            heading.text = "Not enough tokens";
            message.text = what + " costs " + cost + " tokens.\nYou have " + GameState.Tokens + ".\n\nFAMILY (D:) can approve the difference.";
            SetButtons("Ask FAMILY (D:)", null);
            AudioManager.Play("ui_error", 0.6f);
            yield return WaitChoice();
            buttonA.interactable = false;
            status.text = "Waiting for FAMILY (D:)...";
            yield return new WaitForSeconds(2.2f);
            status.text = "";
            AudioManager.Play("ding", 0.6f);
            heading.text = "Approved";
            message.text = "FAMILY (D:) approved the connection.\n\n\"We want him to have a friend.\"";
            GameState.Spend(cost);
            RefreshTokens();
            SetButtons("OK", null);
            yield return WaitChoice();
        }

        /// <summary>The dial-up. Statuses are spaced over the clip; the bar crawls.</summary>
        IEnumerator Dial(string clip, (float at, string text, float bar)[] steps, float duration)
        {
            SetButtons(null, null);
            progress.SetActive(true);
            AudioManager.I.StopMusic(0.8f);
            yield return new WaitForSeconds(0.6f);
            AudioManager.Play(clip, 0.9f);
            float shown = 0f;
            int step = 0;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                while (step < steps.Length - 1 && t >= steps[step + 1].at) step++;
                status.text = steps[step].text;
                shown = Mathf.MoveTowards(shown, steps[step].bar, Time.unscaledDeltaTime * 0.2f);
                progressFill.RT().Place(4, 4, 452 * shown, 26);
                yield return null;
            }
        }

        // ------------------------------------------------------------ Day 2

        IEnumerator Reconnect()
        {
            yield return Boot();
            RefreshTokens();
            progress.SetActive(false);
            status.text = "";
            heading.text = "Good morning!";
            message.text = "Bahb is waiting for you.\n\nReconnect to BAHB?\nConnecting costs " + GameState.ReconnectCost + " tokens.";
            SetButtons("Connect (" + GameState.ReconnectCost + " tokens)", null);
            yield return WaitChoice();
            yield return Pay(GameState.ReconnectCost, "Connecting");

            heading.text = "Connecting...";
            message.text = "PlayPal is connecting to BAHB.";
            yield return Dial("dialup", new[]
            {
                (0.0f, "Dialing...", 0.15f),
                (2.5f, "Ringing...", 0.4f),
                (7.0f, "Verifying...", 0.7f),
                (8.0f, "Connected to: BAHB", 1f),
            }, 9.5f);
            Connected(false);
        }

        // ------------------------------------------------------------ Day 3

        IEnumerator Day5()
        {
            yield return Boot();
            RefreshTokens();
            progress.SetActive(false);
            status.text = "";
            heading.text = "Good morning!";
            message.text = "Reconnect to BAHB?\nConnecting costs " + GameState.ReconnectCost + " tokens.";
            SetButtons("Connect (" + GameState.ReconnectCost + " tokens)", null);
            yield return WaitChoice();

            heading.text = "Connecting...";
            message.text = "PlayPal is connecting to BAHB.";
            yield return Dial("dialup", new[]
            {
                (0.0f, "Dialing...", 0.15f),
                (2.5f, "Ringing...", 0.4f),
                (5.0f, "Ringing...", 0.45f),
                (7.5f, "Ringing...", 0.5f),
            }, 9.0f);

            // he doesn't pick up
            AudioManager.Play("ui_error", 0.7f);
            progress.SetActive(false);
            status.text = "";
            heading.text = "Connection declined";
            message.text = "BAHB has declined the connection.\nNo tokens were charged.\n\n" +
                           "PlayPal can open the connection anyway.\nForcing a connection costs " + GameState.ForceCost + " tokens.";
            SetButtons("Force connection", "Leave him alone");
            yield return WaitChoice();

            if (choice == 2)
            {
                yield return LeaveHimAlone();
                yield break;
            }

            yield return Pay(GameState.ForceCost, "Forcing the connection");
            heading.text = "Forcing connection...";
            message.text = "PlayPal is opening the connection to BAHB.";
            yield return Dial("dialup_force", new[]
            {
                (0.0f, "Opening line...", 0.3f),
                (2.0f, "Overriding BAHB...", 0.6f),
                (4.5f, "Overriding BAHB...", 0.9f),
                (7.5f, "Connected to: BAHB", 1f),
            }, 9.0f);
            GameState.Forced = true;
            Connected(true);
        }

        void Connected(bool forced)
        {
            GameState.Connected = true;
            GameState.Forced = forced;
            GameState.IntroChatDone = false;
            GameState.Save();
            Scenes.Go(Scenes.Desktop);   // the desktop starts the music again
        }

        /// <summary>The player lets him go. The summer ends here, quietly.</summary>
        IEnumerator LeaveHimAlone()
        {
            SetButtons(null, null);
            heading.text = "PlayPal";
            message.text = "PlayPal will not connect today.";
            yield return new WaitForSeconds(2.4f);
            AudioManager.Play("shutdown");
            yield return Overlay.I.Fade(1f, 0.6f);
            AudioManager.I.SetComputerHum(false);
            window.SetActive(false);
            safeScreen.SetActive(true);
            safeHint.enabled = false;
            AudioManager.I.SetMuffled(true, 380f, 0.18f);   // ...the music is still going, somewhere
            yield return Overlay.I.Fade(0f, 0.6f);

            PlayerPrefs.SetString("fe_ending", "alone");
            PlayerPrefs.DeleteKey("fe_day");                 // the save is over
            PlayerPrefs.Save();

            yield return new WaitForSeconds(3.5f);
            safeHint.enabled = true;
            while (!Inp.Confirm) yield return null;
            Scenes.Go(Scenes.Title);
        }
    }
}
