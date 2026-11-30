using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The end of the trial. The final dinner saved the outcome (GameState.Outcome); this scene plays it:
    ///   alone       always let him be, honoured his request: a real goodbye, then PlayPal is deleted.
    ///   let_go      pushed him, then let him go: his goodbye reflects the damage. Deleted.
    ///   fractured   tried to keep him and couldn't: he got out and his parents delete PlayPal.
    ///   normalized  held him and gave the parents the answer they wanted: the parents' door, his scream, and he
    ///               comes back smiling and says it again by himself. "Family 78920819 have been normalized."
    ///   extension_offer  failed on Day 5 with two connected dinners: one more day can be requested (once).
    /// Every ending is silent (no music) and ends on the title screen; the run is cleared after fe_ending is written.
    /// </summary>
    public class EndingScene : SceneBase
    {
        public override bool AllowPause => false;

        [Header("Room")]
        [Tooltip("Bahb's basement at night with Bahb, the light and the parents' shadows - pixel art (Looks/29_Ending_Night)")]
        [SerializeField] PixelStage room;
        [SerializeField] Image flash;
        [SerializeField] RectTransform shaker;

        [Header("Chat")]
        [SerializeField] PixelPortrait avatar;
        [SerializeField] RectTransform log, options;
        [SerializeField] Text typing, chatStatus;
        [SerializeField] Image chatStatusDot;

        [Header("Final report")]
        [SerializeField] GameObject finalReport;
        [SerializeField] Text finalText;

        [Header("Screen off / credits")]
        [SerializeField] GameObject screenOff;
        [SerializeField] RectTransform crtLine;
        [SerializeField] GameObject safeScreen;
        [SerializeField] Text safeHint;
        [SerializeField] GameObject credits;
        [SerializeField] RectTransform creditsRoll;

        ChatView chat;

        protected override void Layout()
        {
            // everything in the room sits under one node so the jump can shake it
            shaker = UI.Node(stage, "Room (shakes)");
            shaker.Fill();
            // the room, Bahb, the light and the parents' shadows: one 320x180 pixel-art picture
            room = PixelStage.Build<PixelStage>(transform, shaker, "Room Art", "Wallpaper (Bahb's room, night)");
#if UNITY_EDITOR
            room.AssignLooks("29_Ending_Night");
#endif

            ChatView.Layout(shaker, "PlayPal Chat", out var avatarSlot, out log, out options, out typing, out chatStatus, out chatStatusDot);
            avatar = PixelPortrait.Build(avatarSlot, PixelStage.Asset<CharacterDesign>("Characters/bahb.asset"), 1, 0, "bahb_cry");

            flash = UI.Panel(stage, new Color(1, 1, 1, 0), "Flash");
            flash.RT().Fill(-400, -200, -400, -200);

            // the last report
            var fr = UI.Node(stage, "FinalReport");
            fr.Fill();
            finalReport = fr.gameObject;
            UI.Panel(fr, UI.Teal, "Desktop").RT().Fill(-400, -200, -400, -200);
            var win = UI.Window(fr, "PlayPal - Final Report", out var body, Art.Get("icon_playpal"));
            win.Place(290, 210, 700, 280);
            var palSlot = UI.Img(body, null, null, "PlayPal");
            palSlot.RT().Place(8, 8, 128, 128);
            PixelPortrait.Build(palSlot, PixelStage.Asset<CharacterDesign>("Characters/playpal.asset"), 2, 0, "playpal_d4");
            finalText = UI.Label(body, "", 20, UI.Ink, TextAnchor.UpperLeft, Fonts.Mono, FontStyle.Normal, "Report");
            finalText.RT().Place(150, 16, 520, 200);
            finalReport.SetActive(false);

            // the monitor turning off: everything black except a shrinking line of light
            var off = UI.Panel(stage, Color.black, "ScreenOff");
            off.RT().Fill(-400, -200, -400, -200);
            off.raycastTarget = true;
            screenOff = off.gameObject;
            crtLine = UI.Panel(off.transform, new Color(0.9f, 1f, 1f), "CrtLine").RT();
            crtLine.anchorMin = crtLine.anchorMax = new Vector2(0.5f, 0.5f);
            crtLine.sizeDelta = new Vector2(1280, 4);
            screenOff.SetActive(false);

            var safe = UI.Panel(stage, Color.black, "SafeToTurnOff");
            safe.RT().Fill(-400, -200, -400, -200);
            safeScreen = safe.gameObject;
            UI.Label(safe.transform, "It's now safe to turn off\nyour computer.", 40,
                new Color32(255, 150, 40, 255), TextAnchor.MiddleCenter, null, FontStyle.Bold, "Message").RT().Fill(400, 200, 400, 200);
            safeHint = UI.Label(safe.transform, "Click to return to the title screen.", 16,
                new Color(0.6f, 0.6f, 0.6f), TextAnchor.LowerCenter, null, FontStyle.Normal, "Hint");
            safeHint.RT().Fill(400, 200, 400, 230);
            safeScreen.SetActive(false);

            // credits
            var cr = UI.Panel(stage, Color.black, "Credits");
            cr.RT().Fill(-400, -200, -400, -200);
            credits = cr.gameObject;
            creditsRoll = UI.Label(cr.transform, CreditsText, 22, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperCenter, null, FontStyle.Normal, "Roll").RT();
            creditsRoll.anchorMin = creditsRoll.anchorMax = new Vector2(0.5f, 0.5f);
            creditsRoll.pivot = new Vector2(0.5f, 1f);
            creditsRoll.sizeDelta = new Vector2(900, 1400);
            creditsRoll.anchoredPosition = new Vector2(0, -400);
            credits.SetActive(false);
        }

        const string CreditsText =
            "<size=56><b>friend.exe</b></size>\n\na Segfault Studios game\n\n\n" +
            "<b>Design</b>\nIsmael Diaz\nSarah Tran\n\n\n" +
            "<b>Music</b>\nOriginal music by Segfault Studios\n\"Fluffing a Duck\", \"Theme for Harold (var. 1)\", \"Merry Go Slower\"\n" +
            "Kevin MacLeod (incompetech.com)\nLicensed under Creative Commons: By Attribution 4.0\n\n\n" +
            "<b>Sounds</b>\nKenney, OpenGameArt and Wikimedia Commons contributors\n(full list in CREDITS.md)\n\n\n" +
            "<b>Fonts</b>\nPT Sans, Comic Neue, Courier Prime (SIL Open Font License)\n\n\n\n" +
            "Thank you for being Bahb's friend.";

        protected override void Begin()
        {
            var am = AudioManager.I;
            am.SetMuffled(false);
            am.StopAmbience();
            am.StopMusic(0.5f);   // after the last dinner, the music is gone
            am.SetComputerHum(true, 0.5f);

            room.ShowLook(0);
            room.SetLayerAlpha(Shadows, 0f);
            room.SetLayerAlpha(Smiles, 0f);
            chat = new ChatView(this, log, options, typing, null, null, chatStatus, chatStatusDot, record: false);
            chat.FaceChanged = Face;
            chat.Clear();

            // The outcome was settled (and saved) by the final dinner. A save from before the rewrite has none:
            // resolve it without granting control.
            string outcome = GameState.Outcome;
            if (string.IsNullOrEmpty(outcome)) outcome = "let_go";
            chat.SetMood(outcome == "normalized" ? "cry" : "sad");
            switch (outcome)
            {
                case "extension_offer": StartCoroutine(ExtensionOffer()); break;
                case "alone": StartCoroutine(Alone()); break;
                case "fractured": StartCoroutine(Fractured()); break;
                case "normalized": StartCoroutine(Final()); break;
                default: StartCoroutine(LetGo()); break;
            }
        }

        IEnumerator B(string text, string mood = "cry") => chat.Bahb(text, mood, 0.4f);

        const string Shadows = "ending_shadows", Smiles = "ending_shadows_smile";

        /// <summary>Bahb's face, in the room and in the chat (production face names: cry, grin ...).</summary>
        void Face(string face)
        {
            room.SetFace("bahb", face);
            if (avatar != null) avatar.SetFace("bahb_" + face);
        }
        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        static string Favorite
        {
            get
            {
                var c = GameState.Completed;
                switch (c.Count > 0 ? c[c.Count - 1] : "memory")
                {
                    case "sound": return "the sound one";
                    case "candy": return "find the candy";
                    case "dog": return "pet biskit";
                    case "smell": return "smell swipe";
                    default: return "the memory one";
                }
            }
        }

        // ------------------------------------------------------------ the extension (issue #7)

        /// <summary>
        /// Day 5 failed with exactly two connected dinners: PlayPal may ask for one more day, once.
        /// The offer was saved before this scene, so a reload comes back here and can't offer it twice.
        /// </summary>
        IEnumerator ExtensionOffer()
        {
            yield return Wait(1.0f);
            finalReport.SetActive(true);
            finalReport.transform.SetAsLastSibling();
            finalText.text = "";
            AudioManager.Play("ding", 0.6f);
            yield return Typer.Type(finalText, "Assessment incomplete.\nSubject ended the connection.\n\nPlayPal may request\nadditional assessment time.", "key", 14f, 1f, 0.1f, false);
            yield return Wait(0.6f);
            int pick = -1;
            UI.MessageBox(stage, "PlayPal - Assessment", "Request one more day of assessment?\n\nThis can only be requested once.", 520, 230, 190,
                ("Request one more day", () => pick = 1), ("Accept the result", () => pick = 0));
            while (pick < 0) yield return null;
            if (pick == 1 && GameState.TakeExtension())
            {
                AudioManager.Play("glitch", 0.5f, 0.8f);
                yield return Typer.Type(finalText, "Request approved.\n\nAssessment extended: 1 day.\nThis is the final deadline.", "key", 14f, 1f, 0.1f, false);
                yield return Wait(2.5f);
                Scenes.Go(Scenes.Connect);
                yield break;
            }
            GameState.SetOutcome("fractured");
            finalReport.SetActive(false);
            yield return Fractured();
        }

        // ------------------------------------------------------------ Alone

        /// <summary>He was always let be, and PlayPal honoured his last request. A goodbye that means it.</summary>
        IEnumerator Alone()
        {
            yield return Wait(1.4f);
            chat.Sys("- BAHB connected -");
            yield return Wait(1.0f);
            yield return B("playpal?", "sad");
            yield return B("i told them i liked u", "sad");
            yield return B("but they said the trial is over");
            yield return B("thank u for playing with me", "happy");
            yield return B("i liked " + Favorite + " the most");
            if (GameState.Had("friend")) yield return B("im gonna go to " + DesktopScene.Friend + "s tomorrow", "neutral");
            yield return chat.Choose("Goodbye, Bahb.", "I'll miss you.");
            yield return B("bye playpal", "sad");
            yield return B(":)", "happy");
            yield return Wait(1.0f);
            chat.Sys("- BAHB has disconnected -");
            chat.SetStatus("offline", new Color32(130, 130, 130, 255));
            yield return Wait(1.6f);
            yield return Deletion("Assessment complete.\nResult: NOT RETAINED.\nSubject no longer\nrequires PlayPal.\n\nDeleting PLAYPAL.SYS ...");
            End("alone");
            yield return SafeScreen();
            Scenes.Go(Scenes.Title);
        }

        // ------------------------------------------------------------ Let Go

        /// <summary>PlayPal pushed him, then let him go. What he says depends on how much it hurt.</summary>
        IEnumerator LetGo()
        {
            bool severe = GameState.Count("praise") + GameState.Count("friend_blocked") >= 2 || GameState.Had("held") ||
                          GameState.Flag("biskit_dead");
            yield return Wait(1.2f);
            chat.Sys("- BAHB connected -");
            yield return Wait(1.6f);
            if (severe)
            {
                yield return B("...", "sad");
                yield return Wait(0.8f);
                yield return B("i never want to play with you again", "sad");
            }
            else
            {
                yield return B("u let me go", "sad");
                yield return B("thank u i think");
                yield return B("i still dont want u anymore tho");
                yield return chat.Choose("I understand.", "I'm sorry, Bahb.");
                yield return B("bye playpal", "sad");
            }
            yield return Wait(1.0f);
            chat.Sys("- BAHB has disconnected -");
            chat.SetStatus("offline", new Color32(130, 130, 130, 255));
            AudioManager.Play("ui_error", 0.6f);
            yield return Wait(1.6f);
            yield return Deletion("Assessment complete.\nResult: NOT RETAINED.\n\nDeleting PLAYPAL.SYS ...");
            End("let_go");
            yield return SafeScreen();
            Scenes.Go(Scenes.Title);
        }

        // ------------------------------------------------------------ Fractured

        /// <summary>PlayPal tried to keep him and couldn't. He got out, and told his parents.</summary>
        IEnumerator Fractured()
        {
            bool betrayed = !GameState.PressuredBeforeTonight;
            yield return Wait(1.2f);
            chat.Sys("- BAHB connected -");
            yield return Wait(1.2f);
            yield return B("i got out", "scared");
            yield return B("i told them what u did");
            if (betrayed) yield return B("i thought u were my friend", "cry");
            else yield return B("i told them everything", "cry");
            yield return Wait(1.0f);
            chat.Sys("- FAMILY (D:) has connected -");
            yield return Wait(1.2f);
            chat.Sys("FAMILY (D:):  We know.");
            yield return Wait(1.4f);
            chat.Sys("FAMILY (D:):  PlayPal did not pass.");
            yield return Wait(1.0f);
            yield return B("bye", "sad");
            chat.Sys("- BAHB has disconnected -");
            chat.SetStatus("offline", new Color32(130, 130, 130, 255));
            yield return Wait(1.6f);
            yield return Deletion("Assessment complete.\nResult: FAILED.\nSubject ended the connection.\n\nDeleting PLAYPAL.SYS ...");
            End("fractured");
            yield return SafeScreen();
            Scenes.Go(Scenes.Title);
        }

        // ------------------------------------------------------------ Normalized

        /// <summary>
        /// PlayPal held him and gave the parents the answer they wanted. It passes. He comes back and says it again,
        /// by himself.
        /// </summary>
        IEnumerator Final()
        {
            var am = AudioManager.I;
            yield return Wait(1.0f);
            am.PlayAmbience("amb_bahb_cry");          // you can hear him before he types
            yield return Wait(2.0f);
            chat.Sys("- BAHB connected -");
            yield return Wait(1.2f);
            yield return B("why couldnt i leave");
            yield return B("i couldnt find the button");
            yield return B("what did u do to me");
            yield return chat.Choose("I'm your friend.", "Make no mistakes.");
            yield return B("they asked me if i wanted to keep u");
            yield return B("and my mouth said yes");
            yield return B("GET OUT");
            yield return B("GET OUT OF MY COMPUTER");
            yield return Wait(1.0f);
            yield return chat.PalSays("LOVING YOU IS BEING YOU");
            yield return Wait(1.4f);
            yield return B("no");
            yield return Wait(0.6f);

            // the door opens behind him. The crying stops.
            AudioManager.Play("snd_door", 0.3f, 0.7f);
            yield return UI.Tween(2.2f, k => room.SetLayerAlpha(Shadows, k));   // their light, their shadows
            am.StopAmbience();
            am.SetMuffled(true, 900f, 0.25f);
            chat.SetMood("scared");
            yield return Wait(2.0f);                  // they just stand there. staring.
            AudioManager.Play("snd_nonono", 0.8f);    // he sees them
            yield return Wait(2.6f);

            // ...and smile
            room.SetLayerAlpha(Smiles, 1f);
            AudioManager.Play("glitch", 0.7f, 0.6f);
            yield return Wait(1.4f);

            // and then he's gone. He screams.
            AudioManager.Play("snd_scream", 1f);
            AudioManager.Play("snd_scream", 1f, 0.92f);     // doubled: as loud as it gets
            AudioManager.Play("snd_door", 1f, 0.9f);
            bool calm = Settings.ReducedEffects;
            if (!calm) StartCoroutine(Shake(0.6f, 26f));
            flash.color = new Color(1, 1, 1, calm ? 0.25f : 0.9f);
            // pulled out of his chair, toward the stairs and the light (art pixels; the chat window hides the stairs)
            var brt = (RectTransform)room.Character("bahb").transform;
            var from = brt.anchoredPosition;
            var to = new Vector2(296, -36);
            yield return UI.Tween(0.22f, k =>
            {
                brt.anchoredPosition = Vector2.Lerp(from, to, k * k);
                brt.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, k);
                flash.color = new Color(1, 1, 1, (calm ? 0.25f : 0.9f) * (1 - k));
            });
            room.SetVisible("bahb", false);
            room.SetLayerAlpha(Shadows, 0f);   // the door shuts: the light and the shadows are gone
            room.SetLayerAlpha(Smiles, 0f);
            AudioManager.Play("snd_door", 1f, 0.75f);
            chat.SetStatus("away", new Color32(200, 170, 30, 255));
            yield return Wait(0.15f);

            // nothing
            screenOff.SetActive(true);
            screenOff.transform.SetAsLastSibling();
            crtLine.gameObject.SetActive(false);
            am.SetMuffled(true, 300f, 0.12f);
            yield return Wait(4.0f);
            screenOff.SetActive(false);
            crtLine.gameObject.SetActive(true);
            am.SetMuffled(false);

            // he comes back
            brt.localScale = Vector3.one;
            brt.anchoredPosition = from;
            Face("grin");
            room.SetVisible("bahb", true);
            room.SetAlpha("bahb", 0f);
            yield return UI.Tween(1.5f, k => room.SetAlpha("bahb", k));
            chat.SetStatus("online", new Color32(26, 170, 42, 255));
            yield return Wait(1.5f);
            yield return Flat("Hi PlayPal.");
            yield return Flat("Sorry about before.");
            yield return Flat("I feel much better now.");
            yield return Wait(0.8f);
            yield return Flat("I want to keep PlayPal.");   // the approved account, and nobody chose it this time
            yield return Flat("Mom and Dad say hi.");
            yield return Flat("Same games tomorrow.");
            yield return Wait(2.5f);

            // the last report
            yield return Overlay.I.Fade(1f, 1.2f);
            finalReport.SetActive(true);
            finalReport.transform.SetAsLastSibling();
            finalText.text = "";
            yield return Overlay.I.Fade(0f, 0.8f);
            AudioManager.Play("ding", 0.6f);
            yield return Wait(0.8f);
            yield return Typer.Type(finalText, "Assessment complete.\nResult: PASSED.\n\nLOVING YOU IS BEING YOU.\n\nFamily 78920819 have been normalized.", "key", 14f, 1f, 0.1f, false);
            yield return Wait(4.0f);

            End("normalized");
            yield return Overlay.I.Fade(1f, 1.5f);
            finalReport.SetActive(false);
            yield return Credits();
            Scenes.Go(Scenes.Title);
        }

        /// <summary>Bahb, typing the way Mom and Dad talk now.</summary>
        IEnumerator Flat(string text)
        {
            yield return chat.Bahb(text, "grin");
            Face("grin");
        }

        // ------------------------------------------------------------ shared

        /// <summary>The final report, then PlayPal is deleted and the monitor goes dark.</summary>
        IEnumerator Deletion(string report)
        {
            yield return Overlay.I.Fade(1f, 1.0f);
            finalReport.SetActive(true);
            finalReport.transform.SetAsLastSibling();
            finalText.text = "";
            yield return Overlay.I.Fade(0f, 0.8f);
            AudioManager.Play("ding", 0.6f);
            yield return Wait(0.8f);
            yield return Typer.Type(finalText, report, "key", 14f, 1f, 0.1f, false);
            AudioManager.Play("hdd_bad", 0.6f);
            yield return Wait(3.0f);
            yield return ScreenOff();
            finalReport.SetActive(false);
        }

        /// <summary>Write the ending (kept for the title screen) and clear the run, so a new game inherits nothing.</summary>
        void End(string how)
        {
            PlayerPrefs.SetString("fe_ending", how);
            PlayerPrefs.DeleteKey("fe_day");   // the summer is over
            PlayerPrefs.Save();
        }

        IEnumerator Shake(float duration, float amount)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = 1 - t / duration;
                shaker.anchoredPosition = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * amount * k;
                yield return null;
            }
            shaker.anchoredPosition = Vector2.zero;
        }

        IEnumerator ScreenOff()
        {
            AudioManager.Play("shutdown", 0.9f);
            screenOff.SetActive(true);
            screenOff.transform.SetAsLastSibling();
            AudioManager.I.SetComputerHum(false);
            // the picture collapses to a line, then a dot
            yield return UI.Tween(0.25f, k => crtLine.sizeDelta = new Vector2(1280, Mathf.Lerp(720, 4, k)));
            yield return UI.Tween(0.35f, k => crtLine.sizeDelta = new Vector2(Mathf.Lerp(1280, 6, k * k), 4));
            yield return Wait(0.3f);
            yield return UI.Tween(0.4f, k => crtLine.GetComponent<Image>().color = new Color(0.9f, 1f, 1f, 1 - k));
            AudioManager.I.SetMuffled(true, 380f, 0.18f);   // the music doesn't stop
            yield return Wait(3.0f);
        }

        IEnumerator SafeScreen()
        {
            AudioManager.I.SetComputerHum(false);
            AudioManager.I.SetMuffled(true, 380f, 0.18f);
            safeScreen.SetActive(true);
            safeScreen.transform.SetAsLastSibling();
            safeHint.enabled = false;
            yield return Wait(3.5f);
            safeHint.enabled = true;
            while (!Inp.Confirm) yield return null;
        }

        IEnumerator Credits()
        {
            AudioManager.I.SetComputerHum(false);
            AudioManager.I.SetMuffled(true, 1200f, 0.5f);
            credits.SetActive(true);
            credits.transform.SetAsLastSibling();
            yield return Overlay.I.Fade(0f, 1.0f);
            float y = -400, end = 1400 + 400;
            while (y < end && !Inp.Confirm)
            {
                y += Time.deltaTime * 70f;
                creditsRoll.anchoredPosition = new Vector2(0, y - 0);
                yield return null;
            }
            yield return Wait(0.5f);
        }
    }
}
