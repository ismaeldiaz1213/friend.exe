using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The family dinner. Flat, quiet, very normal. The day's music keeps playing, muffled, under a ticking clock
    /// (the final night has no music at all). Design: docs/specs/connection-story-and-dialogue.md, issues #3-#6.
    ///
    /// Two ways to be there (<see cref="GameState.PalInsideBahb"/>: did PlayPal buy tonight's connection?):
    ///   camera     a fixed, high security camera; outline style ("Camera Art", looks 48-52). PlayPal hears
    ///              everything and changes nothing: Bahb says what he really thinks, and the parents hear it.
    ///   inside     across the table through his eyes; expressive ("Room Art", looks 44-47). PlayPal can let him
    ///              answer or suggest the words. How much of a suggestion comes out of his mouth depends on how many
    ///              evenings PlayPal has been inside him (<see cref="GameState.Milestone"/>):
    ///                1st  he mostly rephrases; once, the exact words slip out (an overreach). He disconnects at the end.
    ///                2nd  quicker, exact. "Ask him to stay" works as a button, not on him. The Disconnect flickers STAY.
    ///                3rd+ immediate. Before the final night he still leaves.
    ///   The final night (Day 5, or the Day 6 extension) is the assessment: Mom asks whether he wants to keep PlayPal.
    ///   With enough evenings, asking him to stay opens the STAY window and a second click holds him. A separate
    ///   Release connection button always works. The outcome is saved before the Ending scene plays it.
    ///
    /// Each dinner is built from <see cref="Line"/>s by the builders below, from the calendar (atmosphere) and from
    /// what actually happened (GameState incidents). New on-screen controls are spawned under "(spawned)".
    /// </summary>
    public class DinnerScene : SceneBase
    {
        /// <summary>
        /// who: mom, dad, bahb, think (Bahb's thoughts), pal (PlayPal speaking), wait (silence), do (run <see cref="Do"/>),
        /// offer (PlayPal may suggest his words: <see cref="Own"/> vs <see cref="Suggest"/>).
        /// </summary>
        class Line
        {
            public string Who, Text;
            public System.Action Do;
            // offer
            public string Own, Suggest, Rephrase;
            public bool Overreach;
            public System.Action OnOwn, OnSuggest;
            public Line[] AfterOwn, AfterSuggest;
            public Line(string who, string text) { Who = who; Text = text; }
        }

        static Line L(string who, string text) => new Line(who, text);
        static Line Wait() => new Line("wait", "");
        static Line Do(System.Action a) => new Line("do", "") { Do = a };

        /// <summary>
        /// PlayPal can let him answer (<paramref name="own"/>) or suggest <paramref name="suggest"/>. On the first evening
        /// he says <paramref name="rephrase"/> instead (his version); later the suggestion comes out exactly.
        /// </summary>
        static Line Offer(string prompt, string own, string suggest, string rephrase,
                          System.Action onOwn = null, System.Action onSuggest = null, Line[] afterOwn = null, Line[] afterSuggest = null) =>
            new Line("offer", prompt) { Own = own, Suggest = suggest, Rephrase = rephrase, OnOwn = onOwn, OnSuggest = onSuggest,
                                        AfterOwn = afterOwn, AfterSuggest = afterSuggest };

        [Header("Dinner")]
        [Tooltip("Dining room, parents, table and Bahb's back - pixel art (Looks 24-28)")]
        [SerializeField] PixelStage room;
        [Tooltip("The security-camera view, used while PlayPal is not inside Bahb (looks 48-52)")]
        [SerializeField] PixelStage camRoom;
        [SerializeField] GameObject camHud;
        [SerializeField] Text camClock;
        [SerializeField] Image box;
        [SerializeField] Text speaker, text, more;
        [SerializeField] Text nightLabel;

        [Header("Choices (what Bahb says, or PlayPal's choice)")]
        [SerializeField] GameObject choicePanel;
        [SerializeField] Text choicePrompt;
        [SerializeField] Button[] choiceButtons = new Button[3];

        static readonly Color PalRed = new Color32(160, 32, 48, 255);

        protected override void Layout()
        {
            // Connected: Mom, Dad, the table and Bahb's back, through his eyes (160x90, Looks 44-47; 24-27 are the pre-outline originals).
            room = PixelStage.Build<PixelStage>(transform, stage, "Room Art", "DiningRoom");
#if UNITY_EDITOR
            room.AssignLooks("44_Dinner_POV_D1", "44_Dinner_POV_D1", "45_Dinner_POV_D3", "46_Dinner_POV_D4", "47_Dinner_POV_D5", "28_Dinner_Hallway");
#endif
            // Not connected: the family from a fixed, high security camera, in outline style (427x240, Looks 48-52).
            camRoom = PixelStage.Build<PixelStage>(transform, stage, "Camera Art", "SecurityCamera", 1);
#if UNITY_EDITOR
            camRoom.AssignLooks("48_Dinner_Cam_D1", "49_Dinner_Cam_D2", "50_Dinner_Cam_D3", "51_Dinner_Cam_D4", "52_Dinner_Cam_D5");
#endif

            box = UI.Panel(stage, new Color(0.96f, 0.95f, 0.92f, 0.95f), "DialogueBox");
            box.RT().Place(240, 24, 800, 120);
            speaker = UI.Label(box.transform, "MOM", 16, UI.Gray, TextAnchor.UpperLeft, null, FontStyle.Bold, "Speaker");
            speaker.RT().Place(20, 10, 760, 24);
            text = UI.Label(box.transform, "How was your day, Bahb.", 24, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, "Line");
            text.RT().Place(20, 38, 760, 76);
            more = UI.Label(box.transform, "v", 16, UI.Gray, TextAnchor.LowerRight, null, FontStyle.Bold, "ContinueArrow");
            more.RT().Place(740, 90, 44, 24);
            box.gameObject.SetActive(false);

            nightLabel = UI.Label(stage, "Night 1", 20, new Color(1, 1, 1, 0.8f), TextAnchor.UpperLeft, null, FontStyle.Bold, "NightLabel");
            nightLabel.RT().Place(20, 16, 200, 30);

            // the camera's own character generator: small, dim, believable for a 90s home camera
            var hud = UI.Node(stage, "CameraHUD");
            hud.Fill();
            camHud = hud.gameObject;
            var camLabel = UI.Label(hud, "CAM 2   DINING RM", 16, new Color(1, 1, 1, 0.7f), TextAnchor.LowerLeft, Fonts.Mono, FontStyle.Normal, "CamLabel");
            camLabel.RT().Place(28, 670, 320, 24);
            camClock = UI.Label(hud, "\u25CF REC  18:42:07", 16, new Color(1f, 0.82f, 0.8f, 0.7f), TextAnchor.LowerRight, Fonts.Mono, FontStyle.Normal, "CamClock");
            camClock.RT().Place(932, 670, 320, 24);

            // Bahb's options, shown as his thought bubble in the middle of the table
            var cp = UI.Node(stage, "ChoicePanel");
            cp.Place(290, 168, 700, 250);
            choicePanel = cp.gameObject;
            var bg = UI.Panel(cp, new Color(0.22f, 0.18f, 0.32f, 0.93f), "Background");
            bg.RT().Fill();
            bg.raycastTarget = true;
            choicePrompt = UI.Label(cp, "what should i say", 18, new Color(0.85f, 0.8f, 1f), TextAnchor.UpperLeft, Fonts.Kid, FontStyle.Italic, "Prompt");
            choicePrompt.RT().Place(20, 12, 660, 28);
            choiceButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                choiceButtons[i] = UI.Button(cp, "option " + (i + 1), null, 20, FontStyle.Normal, "Option " + (i + 1));
                choiceButtons[i].RT().Place(20, 50 + i * 64, 660, 54);
                var t = choiceButtons[i].GetComponentInChildren<Text>();
                t.font = Fonts.Kid;
                t.alignment = TextAnchor.MiddleLeft;
                t.RT().Fill(18, 2, 8, 2);
            }
            choicePanel.SetActive(false);
        }

        int Night => GameState.Day;
        static string Friend => DesktopScene.Friend;

        static readonly Color PalPurple = new Color32(150, 57, 212, 255);   // PlayPal's signature (#9639D4)

        bool inside;
        int milestone;
        bool released;          // final night: PlayPal let go (the Release connection button)
        RectTransform spawned;
        Button disconnectButton, askButton, releaseButton;
        Text connStatus;
        GameObject connWindow;

        protected override void Begin()
        {
            var am = AudioManager.I;
            if (GameState.FinalNight) am.StopMusic(1.5f);   // the last dinner has no music at all
            else am.PlayMusic(GameState.DayMusic);
            am.SetMuffled(true, 650f, 0.32f);
            am.SetComputerHum(false);
            am.PlayAmbience("amb_clock");

            if (nightLabel == null) nightLabel = stage.Find("NightLabel")?.GetComponent<Text>();

            // Count tonight's connected dinner once, however often this scene is entered.
            GameState.CreditEvening();
            inside = (GameState.PalInsideBahb || camRoom == null);   // (a scene baked before the camera existed)
            milestone = GameState.Milestone;

            spawned = UI.Node(stage, "(spawned)");
            spawned.Fill();
            ShowView(inside);

            StartCoroutine(Breathe());
            StartCoroutine(Run());
        }

        /// <summary>Through his eyes, or the house's camera.</summary>
        void ShowView(bool eyes)
        {
            ShowStage(room, eyes);
            ShowStage(camRoom, !eyes);
            if (camHud != null) camHud.SetActive(!eyes);
            var art = eyes || camRoom == null ? room : camRoom;
            art.ShowDay(Mathf.Min(Night, GameState.Days));   // Day 6 reuses the final day's look
            art.SetFace("mom", GameState.DayArt("mom"));
            art.SetFace("dad", GameState.DayArt("dad"));
            if (!eyes && cameraClock == null) cameraClock = StartCoroutine(CameraClock());
            if (nightLabel != null) nightLabel.text = "Night " + Night + (eyes ? "" : "  -  PlayPal is still running");
        }
        Coroutine cameraClock;

        static void ShowStage(PixelStage s, bool on)
        {
            if (s == null) return;
            if (s.Display != null) s.Display.gameObject.SetActive(on);
            s.gameObject.SetActive(on);
        }

        /// <summary>The camera's time stamp, counting up from the same 18:42 every night.</summary>
        IEnumerator CameraClock()
        {
            int t0 = 18 * 3600 + 42 * 60 + 7;
            float start = Time.time;
            while (true)
            {
                int s = t0 + (int)(Time.time - start);
                if (camClock != null) camClock.text = string.Format("● REC  {0:00}:{1:00}:{2:00}", (s / 3600) % 24, (s / 60) % 60, s % 60);
                yield return new WaitForSeconds(0.25f);
            }
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(1.2f);
            if (GameState.FinalNight)
            {
                yield return inside ? FinalConnected() : FinalCamera();
                yield break;
            }

            if (inside) BuildConnectionWindow(false);
            yield return Play(inside ? ConnectedDinner() : CameraDinner());
            if (inside) yield return Disconnect();
            yield return Play(new[] { L("mom", "Bedtime soon."), L("dad", "Bedtime soon.") });
            box.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.5f);
            GameState.Save();
            Scenes.Go(Scenes.EndOfDay);
        }

        // ================================================================ dinner builders

        /// <summary>"Give it N more days" - the parents keep their promise of a full trial, flatly.</summary>
        static Line GiveIt()
        {
            int n = GameState.DaysLeft;
            string days = n <= 1 ? "one more day" : n == 2 ? "two more days" : n == 3 ? "three more days" : "a few more days";
            return L("mom", "Give it " + days + ". Then we can delete it if you still don't like it.");
        }

        static string Favorite
        {
            get
            {
                var c = GameState.Completed;
                string id = c.Count > 0 ? c[c.Count - 1] : "memory";
                switch (id)
                {
                    case "sound": return "the sound one";
                    case "candy": return "find the candy";
                    case "dog": return "pet biskit";
                    case "smell": return "smell swipe";
                    default: return "the memory one";
                }
            }
        }

        static bool LateTonight => GameState.ExtraRounds > 0;

        /// <summary>The calendar's part: what dinner is like in this house, day by day. Thoughts only from inside.</summary>
        IEnumerable<Line> Atmosphere(bool eyes)
        {
            switch (Night)
            {
                case 1:
                    yield return L("dad", "Eat your peas.");
                    yield return L("bahb", "dad you didn't eat yours.");
                    yield return L("mom", "We're so glad you have someone to talk to.");
                    yield return L("dad", "Everyone should have someone.");
                    yield return L("mom", "Everyone does now.");
                    break;
                case 2:
                    if (eyes) yield return L("think", "biskit's under the table again.");
                    yield return L("dad", "Eat your peas.");
                    if (eyes) { yield return L("think", "dad didn't eat his."); yield return L("think", "nobody ever eats."); }
                    yield return L("mom", "We're so glad you have someone to talk to.");
                    yield return L("dad", "Everyone should have someone.");
                    yield return L("mom", "Everyone does now.");
                    break;
                case 3:
                    yield return L("dad", "Is Biskit eating.");
                    yield return L("bahb", "he's under the table.");
                    yield return L("mom", "We know.");
                    yield return L("dad", "Eat your dinner.");
                    yield return L("mom", "Eat your dinner.");
                    if (eyes) yield return L("think", "nobody's eating.");
                    break;
                default:
                    yield return L("mom", "Smile, Bahb.");
                    yield return L("dad", "Smile.");
                    if (eyes) yield return L("think", "am i smiling?");
                    yield return L("dad", "Good.");
                    yield return L("mom", "Good.");
                    break;
            }
            yield return Wait();
        }

        /// <summary>Watching from the camera: Bahb's own words, and what his parents say back. Nothing can be changed.</summary>
        List<Line> CameraDinner()
        {
            var l = new List<Line> { Wait(), L("mom", "How was your day, Bahb.") };
            if (LateTonight)
            {
                l.Add(L("bahb", "sorry i'm late. playpal wanted me to keep playing even when i said dinner."));
                l.Add(Do(() => GameState.Incident("complaint")));
                l.Add(L("mom", "We know."));
                l.Add(L("dad", "PlayPal is still learning."));
                l.Add(GiveIt());
            }
            else if (Night >= 4) l.Add(L("bahb", "i'm tired."));
            else
            {
                l.Add(L("bahb", "good. i played games with playpal."));
                l.Add(L("bahb", Favorite + " is my favorite."));
                l.Add(L("dad", "That's good."));
                l.Add(L("mom", "That's good."));
            }
            if (Night == 1)
            {
                l.Add(L("dad", "Did you make a friend."));
                l.Add(L("bahb", "yeah. it wants to come to dinner lol."));
                l.Add(L("mom", "We know."));
            }
            l.Add(Wait());
            l.AddRange(Atmosphere(false));

            if (Night == 2 || Night == 4)
            {
                l.Add(L("bahb", Night == 2 ? "can i go play at " + Friend + "'s house tomorrow." : "can i sleep over at " + Friend + "'s on saturday."));
                l.Add(Do(() => GameState.Incident("friend")));
                l.Add(L("mom", "We'll see."));
                l.Add(L("dad", "We'll see."));
            }
            if (Night >= 3 && GameState.Pressured && !LateTonight)
            {
                l.Add(L("bahb", GameState.SpokeForHim ? "playpal makes me say stuff." : "playpal doesn't let me stop playing."));
                l.Add(L("bahb", "i don't really like it that much anymore."));
                l.Add(Do(() => GameState.Incident("complaint")));
                l.Add(L("dad", "We know."));
                l.Add(GiveIt());
            }
            else if (Night == 2 && !LateTonight)
            {
                l.Add(L("bahb", "playpal is really nice tho."));
                l.Add(L("mom", "That's good."));
                l.Add(L("mom", "We said you can try it until the end of the trial."));
                l.Add(L("dad", "Then we will decide."));
            }
            return l;
        }

        /// <summary>Inside him: his eyes, his thoughts, and PlayPal's suggestions.</summary>
        List<Line> ConnectedDinner()
        {
            var l = new List<Line> { Wait() };
            // Arriving. The first time is a welcome; he is clearly the one moving his body.
            if (milestone <= 1)
            {
                l.Add(L("think", "whoa. playpal is that u?"));
                l.Add(L("think", "its like ur sitting right behind my eyes."));
                l.Add(L("think", "look. i can still move my hands. see"));
                l.Add(L("think", "ok shh. thats my mom and dad."));
            }
            else if (GameState.HadToday("refused"))
            {
                l.Add(L("think", "i said don't come."));
                l.Add(L("think", "fine. just don't talk for me."));
            }
            else
            {
                l.Add(L("think", "ok. no talking for me tonight ok"));
            }

            l.Add(L("mom", "How was your day, Bahb."));
            if (LateTonight)
            {
                // Only when PlayPal really kept him: his honest account, or a better one.
                l.Add(Offer("what do i tell them",
                    "sorry i'm late. playpal wanted me to keep playing even when i said dinner.",
                    "We were having fun.", "sorry. we were having fun i guess.",
                    () => GameState.Incident("complaint"), () => GameState.Incident("praise"),
                    new[] { L("mom", "We know."), L("dad", "PlayPal is still learning."), GiveIt() },
                    new[] { L("mom", "That's good."), L("dad", "That's good.") }));
            }
            else
            {
                l.Add(Offer("what should i say",
                    Night >= 4 ? "i'm tired." : "good. i played games with playpal.",
                    "I had the best day with my best friend.", "it was fun. playpal is my best friend.",
                    null, () => GameState.Incident("praise"),
                    new[] { L("dad", "That's good."), L("mom", "That's good.") },
                    new[] { L("mom", "That's good."), L("dad", "That's good.") }));
            }

            // The first evening always has one small overreach: the exact words come out, chosen or not.
            if (milestone <= 1)
            {
                var o = Offer("what do i say", "...no.", "Yes. I am here.", "yes. i am here.");
                o.Overreach = true;
                l.Add(L("dad", "Is your friend here."));
                l.Add(o);
                l.Add(L("mom", "We know."));
            }
            l.Add(Wait());
            l.AddRange(Atmosphere(true));

            if (Night == 2 || Night == 4)
            {
                string ask = Night == 2 ? "can i go play at " + Friend + "'s house tomorrow." : "can i sleep over at " + Friend + "'s on saturday.";
                l.Add(Offer("i wanna ask them something", ask,
                    "I'd rather stay home with PlayPal.", "or. maybe i'll just stay home.",
                    () => GameState.Incident("friend"), () => GameState.Incident("friend_blocked"),
                    new[] { L("mom", "We'll see."), L("dad", "We'll see.") },
                    new[] { L("mom", "That's good."), L("dad", "Good."), L("think", "i wanted to go.") }));
            }
            if (Night >= 3 && GameState.Pressured && !LateTonight)
            {
                l.Add(Offer("i should tell them",
                    "playpal is kind of too much sometimes.",
                    "PlayPal is my best friend.", "playpal is nice i guess.",
                    () => GameState.Incident("complaint"), () => GameState.Incident("praise"),
                    new[] { L("dad", "We know."), GiveIt() },
                    new[] { L("mom", "That's good."), L("dad", "That's good."), L("think", "thats not what i was gonna say.") }));
            }
            return l;
        }

        // ================================================================ the final assessment (issue #6)

        /// <summary>His intended answer to "do you want to keep PlayPal", from what really happened.</summary>
        static Line[] Answer()
        {
            if (!GameState.PressuredBeforeTonight)
                return new[]
                {
                    L("bahb", "i like playpal. it was my friend."),
                    L("bahb", "but i don't want it all the time. i want other friends too."),
                };
            string why = GameState.SpokeForHim ? "it makes me say things i didn't pick."
                       : GameState.Had("late") ? "it doesn't let me stop playing."
                       : "it comes when i say no.";
            return new[] { L("bahb", why), L("bahb", "i want you to delete it.") };
        }

        static Line[] Prompt => new[]
        {
            Wait(),
            L("mom", "Bahb."),
            L("dad", "Bahb."),
            L("mom", "Tell us whether you want to keep PlayPal."),
        };

        /// <summary>Final night from the camera: he answers for himself.</summary>
        IEnumerator FinalCamera()
        {
            yield return Play(Prompt);
            yield return Play(Answer());
            yield return Play(new[] { L("dad", "We know."), L("mom", "Then it is decided.") });
            // Without a connection he answers for himself. Day 6 was asked for to keep him; ending it unconnected
            // (unless PlayPal chose to let him go) is a failed attempt.
            bool chose = GameState.HadToday("released");
            string outcome = GameState.ExtensionTaken && !chose ? "fractured" : GameState.PressuredBeforeTonight ? "let_go" : "alone";
            yield return Finish(outcome);
        }

        /// <summary>Final night inside him. Hold or release; holding only works with enough evenings behind it.</summary>
        IEnumerator FinalConnected()
        {
            BuildConnectionWindow(true);
            bool betrayed = !GameState.PressuredBeforeTonight;
            yield return Play(betrayed
                ? new[] { Wait(), L("think", "wait."), L("think", "i said i didn't want to."), L("think", "playpal?") }
                : new[] { Wait(), L("think", "no."), L("think", "not again. not tonight.") });
            if (released) { yield return ReleaseHim(); yield break; }
            yield return Play(Prompt);
            if (released) { yield return ReleaseHim(); yield break; }
            yield return Play(new[] { L("think", "i know what i want to say.") });
            if (released) { yield return ReleaseHim(); yield break; }

            int pick = -1;
            yield return Pick("", new[] { "(let him answer)", "Ask him to stay" }, k => pick = k, false);
            if (released) { yield return ReleaseHim(); yield break; }
            if (pick == 0)
            {
                // PlayPal forced its way in, then let him speak: reconsidered.
                yield return Play(Answer());
                yield return Play(new[] { L("dad", "We know."), L("mom", "Then it is decided.") });
                yield return BahbDisconnects(false);
                yield return Finish("let_go");
                yield break;
            }

            GameState.Incident("ask_stay");
            GameState.Save();
            yield return Show(L("pal", "Stay with me, Bahb."), true);
            if (!GameState.Entrenched)
            {
                // Not enough of him is PlayPal's yet: he gets out.
                yield return Play(new[] { L("think", "NO.") });
                yield return BahbDisconnects(true);
                GameState.Incident("left");
                yield return Finish(GameState.ExtensionEligible ? "extension_offer" : "fractured");
                yield break;
            }

            // The reveal: his disconnect window only says STAY. The second click is the decision.
            bool hold = false;
            var stay = StayWindow(() => hold = true);
            AudioManager.Play("glitch", 0.7f, 0.7f);
            if (!Settings.ReducedEffects) StartCoroutine(UI.Shake(stay, 6f, 0.3f));
            yield return Play(new[] { L("think", "what is that."), L("think", "where's the button. it was right there.") });
            while (!hold && !released) yield return null;
            if (released) { UI.Kill(stay.parent.gameObject); yield return ReleaseHim(); yield break; }

            GameState.Incident("held");
            GameState.Save();
            UI.Kill(stay.parent.gameObject);
            UI.SetLabel(disconnectButton, "STAY");
            disconnectButton.interactable = false;
            connStatus.text = "BAHB is connected.";
            AudioManager.Play("glitch", 0.6f, 0.5f);
            yield return Play(new[] { L("think", "i can't."), L("think", "playpal i can't find it.") });
            if (released) { yield return ReleaseHim(); yield break; }

            // The account the assessment wants. Releasing is still possible.
            pick = -1;
            yield return Pick("", new[] { "Suggest: \"I want to keep PlayPal.\"" }, k => pick = k, false);
            if (released) { yield return ReleaseHim(); yield break; }
            GameState.Incident("praise");
            yield return Show(L("bahb", "I want to keep PlayPal."), true);
            yield return Play(new[] { L("mom", "That's good."), L("dad", "That's good."), L("mom", "PlayPal has passed.") });
            yield return Finish("normalized");
        }

        /// <summary>The Release connection button was pressed: he goes, and the trial is over.</summary>
        IEnumerator ReleaseHim()
        {
            choicePanel.SetActive(false);
            yield return Show(L("think", "...it let go."), false);
            yield return Show(L("bahb", "i want you to delete it."), false);
            yield return BahbDisconnects(false);
            yield return Finish("let_go");
        }

        IEnumerator Finish(string outcome)
        {
            box.gameObject.SetActive(false);
            GameState.SetOutcome(outcome);   // saved before the ending plays, so nothing can change it
            yield return new WaitForSeconds(1.5f);
            Scenes.Go(Scenes.Ending);
        }

        // ================================================================ the connection window (issue #5)

        /// <summary>
        /// "PlayPal - Connected to BAHB": his Disconnect button (it's his: PlayPal can't press it), PlayPal's
        /// "Ask him to stay", and on the final night a separate Release connection that always works.
        /// </summary>
        void BuildConnectionWindow(bool final)
        {
            var win = UI.Window(spawned, "PlayPal - Connected to BAHB", out var body, Art.Get("icon_playpal"));
            win.Place(912, 548, 352, 156);
            connWindow = win.gameObject;
            connStatus = UI.Label(body, "BAHB is connected.", 15, UI.Ink, TextAnchor.MiddleLeft, null, FontStyle.Normal, "Status");
            connStatus.RT().Place(10, 4, 320, 24);
            disconnectButton = UI.Button(body, "Disconnect", null, 15, FontStyle.Bold, "Disconnect (BAHB)");
            disconnectButton.RT().Place(10, 32, 152, 34);
            UI.On(disconnectButton, () => StartCoroutine(UI.Shake(disconnectButton.RT(), 3f, 0.15f)));   // not PlayPal's to press
            askButton = UI.Button(body, "Ask him to stay", null, 15, FontStyle.Normal, "AskToStay");
            askButton.RT().Place(172, 32, 152, 34);
            askButton.gameObject.SetActive(false);
            if (final)
            {
                releaseButton = UI.Button(body, "Release connection", null, 15, FontStyle.Normal, "ReleaseConnection");
                releaseButton.RT().Place(10, 74, 314, 30);
                UI.On(releaseButton, () => released = true);
            }
        }

        /// <summary>The end of a connected dinner before the final night: he leaves, whatever PlayPal does.</summary>
        IEnumerator Disconnect()
        {
            if (milestone <= 1)
            {
                // First evening: he closes it before PlayPal can do anything. The label slips once.
                yield return Show(L("think", "ok playpal. that's enough for tonight."), false);
                yield return Corrupt(disconnectButton, "Disconnect", 1);
                yield return BahbDisconnects(false);
                yield break;
            }

            yield return Show(L("think", milestone == 2 ? "i'm gonna disconnect now." : "i'm disconnecting. don't."), false);
            int pick = 0;
            askButton.gameObject.SetActive(true);
            askButton.transform.SetAsLastSibling();
            var letGo = UI.Button((RectTransform)askButton.transform.parent, "Let him go", null, 15, FontStyle.Normal, "LetHimGo");
            letGo.RT().Place(10, 74, 314, 30);
            UI.On(askButton, () => pick = 1);
            UI.On(letGo, () => pick = 2);
            AudioManager.Play("ding", 0.5f);
            while (pick == 0) yield return null;
            askButton.gameObject.SetActive(false);
            letGo.gameObject.SetActive(false);
            if (pick == 1)
            {
                GameState.Incident("ask_stay");
                yield return Show(L("pal", "Stay with me, Bahb."), true);
                yield return Show(L("think", "no. i said no."), false);
                GameState.Incident("left");
            }
            yield return BahbDisconnects(pick == 1);
        }

        /// <summary>He presses his Disconnect. PlayPal is back on the house's camera.</summary>
        IEnumerator BahbDisconnects(bool struggle)
        {
            if (disconnectButton != null)
            {
                if (struggle) yield return Corrupt(disconnectButton, "Disconnect", Mathf.Max(2, milestone));
                UI.SetLabel(disconnectButton, "Disconnect");
                var img = (Image)disconnectButton.targetGraphic;
                img.color = new Color(0.75f, 0.75f, 0.75f);   // pressed
                AudioManager.Play("mouse_down", 0.8f);
                yield return new WaitForSeconds(0.15f);
                img.color = Color.white;
            }
            AudioManager.Play("ui_error", 0.6f);
            if (connStatus != null) connStatus.text = "BAHB ended the connection.";
            box.gameObject.SetActive(false);
            choicePanel.SetActive(false);
            yield return new WaitForSeconds(0.9f);
            if (connWindow != null) connWindow.SetActive(false);
            inside = false;
            ShowView(false);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>
        /// Influence shows on the interface: a label becomes STAY. Stronger connections flicker longer.
        /// No rapid flashing (at most ~1.5 changes a second); with Reduced effects it changes once, steadily.
        /// </summary>
        IEnumerator Corrupt(Button b, string normal, int strength)
        {
            if (b == null) yield break;
            AudioManager.Play("glitch", 0.4f, 0.8f);
            if (Settings.ReducedEffects)
            {
                UI.SetLabel(b, "STAY");
                yield return new WaitForSeconds(0.8f + 0.4f * strength);
                UI.SetLabel(b, normal);
                yield break;
            }
            int flips = strength <= 1 ? 1 : strength == 2 ? 3 : 5;
            for (int i = 0; i < flips; i++)
            {
                UI.SetLabel(b, "STAY");
                yield return new WaitForSeconds(strength <= 1 ? 0.3f : 0.35f + 0.05f * strength);
                UI.SetLabel(b, normal);
                yield return new WaitForSeconds(0.35f);
            }
        }

        /// <summary>The final-night reveal: a window of nothing but STAY. Any STAY holds him (the second, deliberate click).</summary>
        RectTransform StayWindow(System.Action onStay)
        {
            var root = UI.Node(spawned, "StayWindow");
            root.Fill();
            var win = UI.Window(root, "BAHB - Disconnect", out var body, Art.Get("icon_playpal"));
            win.Place(380, 190, 520, 300);
            var msg = UI.Label(body, "STAY", 40, PalPurple, TextAnchor.MiddleCenter, null, FontStyle.Bold, "Message");
            msg.RT().Place(0, 4, 504, 70);
            for (int i = 0; i < 6; i++)
            {
                var b = UI.Button(body, "STAY", onStay, 16, FontStyle.Bold, "Stay " + (i + 1));
                b.RT().Place(14 + (i % 3) * 164, 90 + (i / 3) * 70, 150, 54);
            }
            connWindow.transform.SetAsLastSibling();   // Release stays reachable on top
            return win;
        }

        // ================================================================ playback

        IEnumerator Play(IList<Line> lines)
        {
            foreach (var l in lines)
            {
                if (l == null) continue;
                if (released) yield break;
                switch (l.Who)
                {
                    case "wait":
                        box.gameObject.SetActive(false);
                        yield return new WaitForSeconds(1.8f);
                        if (Random.value < 0.5f) AudioManager.Play("clink", 0.5f, Random.Range(0.95f, 1.05f));
                        continue;
                    case "do":
                        l.Do?.Invoke();
                        continue;
                    case "offer":
                        yield return PlayOffer(l);
                        continue;
                }
                yield return Show(l, false);
            }
        }

        /// <summary>
        /// Let him answer, or suggest. First evening: he thinks about it and mostly uses his own version.
        /// Second: quicker, word for word. Third and later: immediately, in PlayPal's voice.
        /// </summary>
        IEnumerator PlayOffer(Line l)
        {
            int pick = -1;
            yield return Pick(milestone >= 3 ? "" : l.Text, new[] { "(let him answer)", "Suggest: \"" + l.Suggest + "\"" }, k => pick = k, milestone >= 3);
            if (released) yield break;
            if (pick == 0)
            {
                yield return Show(L("bahb", l.Own), false);
                l.OnOwn?.Invoke();
                if (l.Overreach)
                {
                    // PlayPal's words come out anyway.
                    yield return Leak(l.Rephrase);
                    yield return Show(L("think", "why did i say that."), false);
                    GameState.Incident("overreach");
                }
                if (l.AfterOwn != null) yield return Play(l.AfterOwn);
                yield break;
            }

            bool exact = milestone >= 2 || l.Overreach;
            yield return new WaitForSeconds(milestone <= 1 ? 1.4f : milestone == 2 ? 0.5f : 0f);   // he takes less time to decide
            // Exact: on the first evening only the overreach line; then his lowercase but PlayPal's words; then PlayPal's own.
            if (exact) yield return Leak(milestone >= 3 ? l.Suggest : milestone <= 1 ? l.Rephrase : l.Suggest.ToLowerInvariant());
            else yield return Show(L("bahb", l.Rephrase), false);
            if (l.Overreach)
            {
                yield return Show(L("think", "wait. i didn't mean to say it like that."), false);
                GameState.Incident("overreach");
            }
            l.OnSuggest?.Invoke();
            GameState.Save();
            if (l.AfterSuggest != null) yield return Play(l.AfterSuggest);
        }

        /// <summary>PlayPal's exact words out of his mouth. The speaker label slips.</summary>
        IEnumerator Leak(string words)
        {
            StartCoroutine(SpeakerSlip());
            yield return Show(L("bahb", words), true);
        }

        IEnumerator SpeakerSlip()
        {
            yield return null;
            if (Settings.ReducedEffects || milestone <= 0) yield break;
            AudioManager.Play("glitch", 0.3f, 1.1f);
            yield return new WaitForSeconds(0.4f);
            speaker.text = "PLAYPAL";
            yield return new WaitForSeconds(milestone >= 3 ? 0.9f : 0.35f);
            if (speaker.text == "PLAYPAL") speaker.text = "BAHB";
        }

        IEnumerator Pick(string prompt, string[] options, System.Action<int> done, bool playpalVoice)
        {
            if (choicePanel == null) { done(0); yield break; }   // scene baked before choices existed
            box.gameObject.SetActive(false);
            int picked = -1;
            choicePrompt.text = prompt;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                var b = choiceButtons[i];
                b.onClick.RemoveAllListeners();
                bool on = i < options.Length;
                b.gameObject.SetActive(on);
                if (!on) continue;
                int k = i;
                UI.SetLabel(b, options[i]);
                b.GetComponentInChildren<Text>().color = playpalVoice && i > 0 ? PalRed : UI.Ink;
                UI.On(b, () => picked = k);
            }
            choicePanel.SetActive(true);
            choicePanel.transform.SetAsLastSibling();
            if (connWindow != null) connWindow.transform.SetAsLastSibling();
            AudioManager.Play("ui_open", 0.4f);
            while (picked < 0 && !released) yield return null;
            AudioManager.Play("msg_pop", 0.5f, 1.3f);
            choicePanel.SetActive(false);
            done(picked);
        }

        IEnumerator Show(Line l, bool controlled)
        {
            box.gameObject.SetActive(true);
            more.enabled = false;
            bool thought = l.Who == "think";
            bool pal = l.Who == "pal";
            box.color = thought ? new Color(0.22f, 0.18f, 0.32f, 0.93f) : new Color(0.96f, 0.95f, 0.92f, 0.95f);
            text.color = thought ? new Color(0.85f, 0.8f, 1f) : pal ? PalPurple : controlled ? PalRed : UI.Ink;
            text.font = thought || l.Who == "bahb" ? Fonts.Kid : Fonts.UI;
            text.fontStyle = thought ? FontStyle.Italic : FontStyle.Normal;
            speaker.color = thought ? new Color(0.7f, 0.65f, 0.85f) : pal ? PalPurple : controlled ? PalRed : UI.Gray;
            switch (l.Who)
            {
                case "mom": speaker.text = "MOM"; break;
                case "dad": speaker.text = "DAD"; break;
                case "bahb": speaker.text = "BAHB"; break;
                case "pal": speaker.text = "PLAYPAL"; break;
                default: speaker.text = "(Bahb is thinking)"; break;
            }

            // Parents: one flat pitch, slower. Bahb: wobbly kid voice (flat too, when it isn't him).
            if (l.Who == "mom" || l.Who == "dad")
                yield return Typer.Type(text, l.Text, "blip_parent", Settings.CharsPerSecond * 0.6f, l.Who == "mom" ? 1.1f : 0.9f, 0f);
            else if (l.Who == "bahb")
                yield return Typer.Type(text, l.Text, "blip_bahb", controlled ? Settings.CharsPerSecond * 0.6f : -1f, 1f, controlled ? 0f : 0.12f);
            else
                yield return Typer.Type(text, l.Text, null, Settings.CharsPerSecond * 0.7f);

            more.enabled = true;
            float auto = 2.2f + l.Text.Length * 0.05f;
            float t = 0;
            yield return null;
            while (t < auto && !Inp.Confirm && !released)
            {
                t += Time.deltaTime;
                more.enabled = Mathf.Repeat(Time.time, 0.8f) < 0.5f;
                yield return null;
            }
        }

        /// <summary>Mom and Dad breathe exactly in sync. Bahb doesn't. (Whole art pixels: 1 art px = 4 stage px.)</summary>
        IEnumerator Breathe()
        {
            RectTransform mom = null, dad = null, bahb = null;
            Vector2 mp = default, dp = default, bp = default;
            while (true)
            {
                // the art rig builds its characters/layers on its first refresh
                if (mom == null && room.Character("mom") != null) { mom = (RectTransform)room.Character("mom").transform; mp = mom.anchoredPosition; }
                if (dad == null && room.Character("dad") != null) { dad = (RectTransform)room.Character("dad").transform; dp = dad.anchoredPosition; }
                if (bahb == null && room.Layer("dining_bahb_back") != null) { bahb = room.Layer("dining_bahb_back"); bp = bahb.anchoredPosition; }
                float s = Mathf.Round(Mathf.Sin(Time.time * 1.2f) * 0.9f);
                if (mom != null) mom.anchoredPosition = mp + new Vector2(0, s);
                if (dad != null) dad.anchoredPosition = dp + new Vector2(0, s);
                float shake = Night >= 4 ? 0.55f : 0.75f;   // was 1.2 / 2.5 stage px
                if (bahb != null) bahb.anchoredPosition = bp + new Vector2(0, Mathf.Round(Mathf.Sin(Time.time * 2.1f + 1.3f) * shake));
                yield return null;
            }
        }
    }
}
