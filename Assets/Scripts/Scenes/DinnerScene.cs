using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The family dinner after each day's five games. Flat, quiet, very normal. The theme
    /// music keeps playing, muffled, as if from the computer upstairs, under a ticking clock.
    ///
    ///   Night 1  PlayPal can't come yet: it only hears dinner from the dark hallway upstairs.
    ///   Night 2  PlayPal watches through Bahb's eyes and hears his thoughts. It can't talk.
    ///   Night 3  PlayPal suggests what Bahb says. The last options aren't anything he'd say.
    ///   Night 4  PlayPal says everything. Bahb is scared that it can talk without him.
    ///   Night 5  PlayPal says terrible things about his parents, and about him.
    ///
    /// Each night is a list of <see cref="Line"/>s at the top of this file.
    ///
    /// Where PlayPal is decides the camera (<see cref="GameState.PalInsideBahb"/>, not the day):
    ///   outside (not connected)  a fixed, high security camera; outline style ("Camera Art", looks 48-52)
    ///   inside Bahb (connected)  across the table through his eyes; expressive ("Room Art", looks 44-47)
    /// </summary>
    public class DinnerScene : SceneBase
    {
        /// <summary>
        /// who: mom, dad, bahb, think (Bahb's thoughts), wait (silence),
        /// choose (the player picks what Bahb says; <see cref="After"/>[i] plays after option i).
        /// </summary>
        class Line
        {
            public string Who, Text;
            public string[] Options;
            public Line[][] After;
            public Line(string who, string text) { Who = who; Text = text; }
        }

        static Line L(string who, string text) => new Line(who, text);
        static Line Wait() => new Line("wait", "");
        /// <summary>A choice. Pass the options, then one follow-up array per option (or none).</summary>
        static Line Choose(string prompt, string[] options, params Line[][] after) =>
            new Line("choose", prompt) { Options = options, After = after };

        // Night 1: overheard from upstairs. No thoughts: PlayPal isn't in his head yet.
        static Line[] Night1 => new[]
        {
            Wait(),
            L("mom", "How was your day, Bahb."),
            L("bahb", "good. i played games with playpal all day."),
            L("dad", "That's good."),
            L("mom", "That's good."),
            L("dad", "Did you make a friend."),
            L("bahb", "yeah. it wants to come to dinner lol."),
            L("mom", "We know."),
            Wait(),
            L("dad", "Eat your peas."),
            L("bahb", "dad you didn't eat yours."),
            L("mom", "We're so glad you have someone to talk to."),
            L("dad", "Everyone should have someone."),
            L("mom", "Everyone does now."),
            Wait(),
            L("mom", "Bedtime soon."),
            L("dad", "Bedtime soon."),
        };

        // Night 2: PlayPal can see. It can't talk yet.
        static Line[] Night2 => new[]
        {
            Wait(),
            L("think", "playpal can u see this?"),
            L("think", "if u can see it, this is my mom and dad."),
            L("mom", "How was your day, Bahb."),
            L("bahb", "good."),
            L("think", "i played games with playpal all day."),
            L("dad", "That's good."),
            L("mom", "That's good."),
            L("dad", "Is your friend here."),
            L("think", "how does he know"),
            L("bahb", "...no."),
            L("mom", "We know."),
            Wait(),
            L("think", "biskit's under the table again."),
            L("dad", "Eat your peas."),
            L("think", "dad didn't eat his."),
            L("think", "nobody ever eats."),
            L("mom", "We're so glad you have someone to talk to."),
            L("dad", "Everyone should have someone."),
            L("mom", "Everyone does now."),
            Wait(),
            L("think", "i wonder if playpal sees what i see"),
            L("mom", "Bedtime soon."),
            L("dad", "Bedtime soon."),
        };

        // Night 3: PlayPal suggests. He mostly chooses. The last time, nothing sounds like him.
        static Line[] Night3 => new[]
        {
            Wait(),
            L("mom", "How was your day, Bahb."),
            Choose("what should i say",
                new[] { "good.", "i played with playpal.", "i'm tired." },
                new[] { L("think", "ok. good.") },
                new[] { L("think", "why'd u pick that one") },
                new[] { L("think", "i am tired.") }),
            L("dad", "That's good."),
            L("mom", "That's good."),
            Wait(),
            L("dad", "Is Biskit eating."),
            Choose("what do i tell him",
                new[] { "he's under the table.", "he didn't want breakfast.", "playpal pet him." },
                new[] { L("think", "he isn't. i looked.") },
                new[] { L("think", "he didn't want dinner either.") },
                new[] { L("think", "why'd u pick that one"), L("think", "why would u make me say that") }),
            L("mom", "We know."),
            L("dad", "Eat your dinner."),
            L("mom", "Eat your dinner."),
            L("think", "nobody's eating."),
            Wait(),
            L("mom", "Do you have anything to say, Bahb."),
            Choose("what should i say",
                new[] { "Thank you for this meal. I am grateful.", "I love you both equally.", "This family is perfect." },
                new[] { L("think", "i would never say that") },
                new[] { L("think", "i would never say that") },
                new[] { L("think", "i would never say that") }),
            L("mom", "We love you too."),
            L("dad", "We love you too."),
            L("think", "they've never said that before."),
            L("mom", "Bedtime soon."),
            L("dad", "Bedtime soon."),
        };

        // Night 4: PlayPal speaks. Bahb is just watching his own mouth.
        static Line[] Night4 => new[]
        {
            Wait(),
            L("mom", "How was your day, Bahb."),
            Choose("", new[] { "I had a productive day.", "I played with PlayPal for six hours.", "My day was optimal." },
                new[] { L("think", "i didn't say that") }, new[] { L("think", "i didn't say that") }, new[] { L("think", "i didn't say that") }),
            L("think", "how is it talking"),
            L("dad", "That's good."),
            L("mom", "That's good."),
            Wait(),
            L("dad", "How is Biskit."),
            Choose("", new[] { "Biskit is resting.", "Biskit was petted.", "Biskit is fine. Biskit is fine." }),
            L("think", "stop"),
            L("think", "stop talking for me"),
            L("mom", "We know."),
            L("mom", "Smile, Bahb."),
            L("dad", "Smile."),
            Choose("", new[] { "I'm smiling.", "Like this?", "I'll smile like you." }),
            L("think", "i'm not smiling. am i smiling?"),
            L("dad", "Good."),
            L("mom", "Good."),
            L("think", "playpal please give it back"),
            L("mom", "Bedtime soon."),
            L("dad", "Bedtime soon."),
        };

        // Night 5: the last dinner.
        static Line[] Night5
        {
            get
            {
                bool dead = GameState.Flag("biskit_dead");
                return new[]
                {
                    Wait(),
                    L("mom", "How was your day, Bahb."),
                    Choose("", new[] { "You're not my real parents.", "I don't need you anymore.", "PlayPal is my family now. Not you." }),
                    L("think", "no"),
                    L("dad", "That's good."),
                    L("mom", "That's good."),
                    Wait(),
                    L("dad", "Where is Biskit."),
                    dead
                        ? Choose("", new[] { "Biskit isn't hungry anymore.", "PlayPal pet him until he stopped.", "We don't have a dog." })
                        : Choose("", new[] { "Biskit is hiding from you.", "Biskit is scared of the computer.", "We don't have a dog." }),
                    L("mom", "We know."),
                    L("think", "please stop"),
                    L("mom", "Is there anything else, Bahb."),
                    Choose("", new[] { "I'm a bad kid.", "Nobody wants me here.", "I should go away forever." }),
                    L("think", "that's not true. is it true"),
                    L("dad", "We know."),
                    Wait(),
                    L("think", "please"),
                    Choose("", new[] { "i wish you were dead.", "i wish you were dead.", "i wish you were dead." }),
                    Wait(),
                    L("mom", "We know."),
                    L("dad", "We know."),
                    L("mom", "Everyone does now."),
                    L("think", "i didn't mean it"),
                    L("mom", "Go upstairs, Bahb."),
                    L("dad", "We'll be up soon."),
                };
            }
        }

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

        [Header("Choices (Nights 2-3)")]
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

        protected override void Begin()
        {
            var am = AudioManager.I;
            if (GameState.Day >= GameState.Days) am.StopMusic(1.5f);   // the last dinner has no music at all
            else am.PlayMusic(GameState.DayMusic);
            am.SetMuffled(true, 650f, 0.32f);
            am.SetComputerHum(false);
            am.PlayAmbience("amb_clock");

            if (nightLabel == null) nightLabel = stage.Find("NightLabel")?.GetComponent<Text>();
            if (nightLabel != null) nightLabel.text = "Night " + Night;

            // Where is PlayPal? Inside Bahb: his eyes. Not yet: the house's camera, from outside.
            bool inside = GameState.PalInsideBahb || camRoom == null;   // (a scene baked before the camera existed)
            ShowStage(room, inside);
            ShowStage(camRoom, !inside);
            if (camHud != null) camHud.SetActive(!inside);
            var art = inside ? room : camRoom;
            art.ShowDay(Night);
            art.SetFace("mom", GameState.DayArt("mom"));
            art.SetFace("dad", GameState.DayArt("dad"));
            if (!inside) StartCoroutine(CameraClock());

            if (Night == 1)
            {
                // PlayPal can't come to dinner yet: it watches from the house's camera and only half hears it.
                if (nightLabel != null) nightLabel.text = "Night 1  -  PlayPal is still running";
                am.SetMuffled(true, 500f, 0.22f);
            }

            StartCoroutine(Breathe());
            StartCoroutine(Run());
        }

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
                if (camClock != null) camClock.text = string.Format("\u25CF REC  {0:00}:{1:00}:{2:00}", (s / 3600) % 24, (s / 60) % 60, s % 60);
                yield return new WaitForSeconds(0.25f);
            }
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(1.2f);
            var lines = Night == 1 ? Night1 : Night == 2 ? Night2 : Night == 3 ? Night3 : Night == 4 ? Night4 : Night5;
            yield return Play(lines);
            box.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.5f);
            if (Night >= GameState.Days)
            {
                // No report tonight. He goes back upstairs.
                GameState.DayDone = true;
                GameState.Save();
                Scenes.Go(Scenes.Ending);
            }
            else
            {
                GameState.Save();
                Scenes.Go(Scenes.EndOfDay);
            }
        }

        IEnumerator Play(IList<Line> lines)
        {
            foreach (var l in lines)
            {
                if (l == null) continue;
                if (l.Who == "wait")
                {
                    box.gameObject.SetActive(false);
                    yield return new WaitForSeconds(1.8f);
                    if (Random.value < 0.5f) AudioManager.Play("clink", 0.5f, Random.Range(0.95f, 1.05f));
                    continue;
                }
                if (l.Who == "choose")
                {
                    int pick = -1;
                    yield return Pick(l, k => pick = k);
                    // Bahb says it. From Night 4 the words aren't really his.
                    yield return Show(new Line("bahb", l.Options[pick]), Night >= 4);
                    if (l.After != null && pick < l.After.Length && l.After[pick] != null)
                        yield return Play(l.After[pick]);
                    continue;
                }
                yield return Show(l, false);
            }
        }

        IEnumerator Pick(Line l, System.Action<int> done)
        {
            if (choicePanel == null) { done(0); yield break; }   // scene baked before choices existed
            box.gameObject.SetActive(false);
            int picked = -1;
            bool full = Night >= 4;
            choicePrompt.text = full ? "" : l.Text;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                var b = choiceButtons[i];
                b.onClick.RemoveAllListeners();
                bool on = i < l.Options.Length;
                b.gameObject.SetActive(on);
                if (!on) continue;
                int k = i;
                UI.SetLabel(b, l.Options[i]);
                b.GetComponentInChildren<Text>().color = full ? PalRed : UI.Ink;
                UI.On(b, () => picked = k);
            }
            choicePanel.SetActive(true);
            choicePanel.transform.SetAsLastSibling();
            AudioManager.Play("ui_open", 0.4f);
            while (picked < 0) yield return null;
            AudioManager.Play("msg_pop", 0.5f, 1.3f);
            choicePanel.SetActive(false);
            done(picked);
        }

        IEnumerator Show(Line l, bool controlled)
        {
            box.gameObject.SetActive(true);
            more.enabled = false;
            bool thought = l.Who == "think";
            box.color = thought ? new Color(0.22f, 0.18f, 0.32f, 0.93f) : new Color(0.96f, 0.95f, 0.92f, 0.95f);
            text.color = thought ? new Color(0.85f, 0.8f, 1f) : controlled ? PalRed : UI.Ink;
            text.font = thought || l.Who == "bahb" ? Fonts.Kid : Fonts.UI;
            text.fontStyle = thought ? FontStyle.Italic : FontStyle.Normal;
            speaker.color = thought ? new Color(0.7f, 0.65f, 0.85f) : controlled ? PalRed : UI.Gray;
            switch (l.Who)
            {
                case "mom": speaker.text = "MOM"; break;
                case "dad": speaker.text = "DAD"; break;
                case "bahb": speaker.text = "BAHB"; break;
                default: speaker.text = "(Bahb is thinking)"; break;
            }
            if (Night == 1)
            {
                // overheard: faint, from downstairs
                speaker.text = "(downstairs) " + speaker.text;
                box.color = new Color(0.12f, 0.12f, 0.16f, 0.9f);
                text.color = new Color(0.72f, 0.72f, 0.76f);
                speaker.color = new Color(0.5f, 0.5f, 0.55f);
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
            while (t < auto && !Inp.Confirm)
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
