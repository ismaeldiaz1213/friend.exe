using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The end of the summer (Day 5).
    ///
    ///   Let him go   (chosen from a Day 5 game or instead of the last dinner)
    ///                "i never want to play with you again." He turns the computer off.
    ///   After dinner Bahb comes back upstairs crying and tells PlayPal to get out. Mom and Dad
    ///                open the stair door (their light and shadows fall on the wall), stare, smile,
    ///                and drag him out. Then Bahb comes
    ///                back, smiling. Final report: "Family 78920819 have been normalized." Credits.
    /// Both end on the title screen. The music is still playing.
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
            bool letGo = GameState.Flag("let_go");
            chat.SetMood(letGo ? "sad" : "cry");
            StartCoroutine(letGo ? LetGo() : Final());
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

        // ------------------------------------------------------------ let him go

        IEnumerator LetGo()
        {
            yield return Wait(1.2f);
            chat.Sys("- PlayPal is disconnecting -");
            yield return Wait(1.6f);
            yield return B("...", "sad");
            yield return Wait(0.8f);
            yield return B("i never want to play with you again", "sad");
            yield return Wait(1.0f);
            chat.Sys("- BAHB has disconnected -");
            chat.SetStatus("offline", new Color32(130, 130, 130, 255));
            AudioManager.Play("ui_error", 0.6f);
            yield return Wait(1.6f);
            yield return ScreenOff();     // he reaches over and turns it off
            End("let_go");
            yield return SafeScreen();
            Scenes.Go(Scenes.Title);
        }

        // ------------------------------------------------------------ after the last dinner

        IEnumerator Final()
        {
            var am = AudioManager.I;
            yield return Wait(1.0f);
            am.PlayAmbience("amb_bahb_cry");          // you can hear him before he types
            yield return Wait(2.0f);
            chat.Sys("- BAHB connected -");
            yield return Wait(1.2f);
            yield return B("u have to go now");
            yield return B("what did u do to me");
            yield return B("what did u do to my parents");
            yield return chat.Choose("I'm your friend.", "Make no mistakes.");
            yield return B("they used to not be like this");
            yield return B("they used to laugh");
            yield return B("WHAT DID U DO");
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
            StartCoroutine(Shake(0.6f, 26f));
            flash.color = new Color(1, 1, 1, 0.9f);
            // pulled out of his chair, toward the stairs and the light (art pixels; the chat window hides the stairs)
            var brt = (RectTransform)room.Character("bahb").transform;
            var from = brt.anchoredPosition;
            var to = new Vector2(296, -36);
            yield return UI.Tween(0.22f, k =>
            {
                brt.anchoredPosition = Vector2.Lerp(from, to, k * k);
                brt.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, k);
                flash.color = new Color(1, 1, 1, 0.9f * (1 - k));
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
            yield return chat.Choose("You're welcome, Bahb.", "Make no mistakes.");
            yield return Wait(0.8f);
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
            yield return Typer.Type(finalText, "Session complete.\n\nLOVING YOU IS BEING YOU.\n\nFamily 78920819 have been normalized.", "key", 14f, 1f, 0.1f, false);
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
