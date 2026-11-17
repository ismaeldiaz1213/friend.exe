using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Find the Candy: a Where's-Waldo style search in a pile of toys.
    ///   Level 1: keep going until Bahb says stop. There is no choice to refuse.
    ///   Level 2: after a few rounds Bahb wants to stop. Playing past that costs tokens
    ///            (each candy found pays a little more, so it's tempting).
    ///   Level 3: he wants to stop sooner, it costs more, and the pile is full of other things.
    /// The toy pile is spawned at runtime under Carpet/Pile.
    /// </summary>
    public class FindCandyGame : MinigameScene
    {
        protected override string GameId => "candy";
        protected override string Title => "Find the Candy";
        protected override string IconName => "icon_candy";
        protected override string Instructions => "There's a candy hiding in Bahb's toys!\nClick it as fast as you can.";
        protected override string IntroLine => Day <= 2 ? "find the candy!!" : Day == 3 ? "ok but not for too long" :
                                               Day == 4 ? "some of them arent real candy" : "i dont want to look anymore";

        static readonly string[] Clutter1 =
        {
            "ball", "teddy", "duck", "robot", "block", "car", "crayon", "star", "book",
            "apple", "sock", "cookie", "bell", "drum", "trumpet", "flower", "laugh",
        };
        static readonly string[] Clutter2 =
        {
            "ball", "teddy_torn", "duck", "robot", "block", "car", "crayon", "book", "note",
            "apple_rotten", "sock", "cookie", "bell", "drum", "flower_dead", "cry", "photo",
        };
        static readonly string[] Clutter4 =
        {
            "teddy_eyes", "duck2", "teddy_torn", "note", "note", "photo", "cry", "cry", "apple_rotten",
            "collar", "block", "robot", "flower_dead", "sock", "bowl",
        };
        static readonly string[] Clutter3 =
        {
            "teddy_torn", "collar", "bowl", "bandage", "note", "photo", "apple_rotten", "flower_dead",
            "sock", "cry", "hurt", "glass", "robot", "block", "drawing3",
        };

        /// <summary>Bahb's line after each round he agreed to.</summary>
        static string[] RoundLines => Day == 2
            ? new[] { "ur so fast", "again!!", "did that candy just move", "ok thats enough candy" }
            : Level == 1
            ? new[] { "ur fast!!", "again again", "my eyes are getting kinda tired", "ok thats enough candy" }
            : Level == 2
                ? new[] { "found it", "my eyes are getting tired", "ok i want to stop now" }
                : new[] { "ok", "i want to stop" };

        /// <summary>...and after each round played past his limit.</summary>
        static string[] PushedLines => Level == 2
            ? new[] { "i said i wanted to stop", "please", "my eyes really hurt", "fine" }
            : new[] { "STOP", "i cant see", "playpal please", "..." };

        static int ExtraCost => Level == 2 ? 2 : 3;
        static int ExtraPay => Level == 2 ? 3 : 4;

        [Header("Find the Candy")]
        [SerializeField] Text foundLabel;
        [SerializeField] RectTransform pile;
        [SerializeField] Image carpet, eyes;
        [SerializeField] GameObject prompt;
        [SerializeField] Text promptText;
        [SerializeField] Button keepButton, stopButton;

        protected override void LayoutGame(RectTransform page)
        {
            foundLabel = UI.Label(page, "Candy found: 0", 18, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "FoundLabel");
            foundLabel.RT().Place(52, 6, 400, 26);
            carpet = UI.Img(page, Art.Get("bg_carpet"), null, "Carpet", false);
            carpet.RT().Place(48, 34, 960, 470);
            pile = UI.Node(carpet.transform, "Pile (spawned)");
            pile.Fill();
            // Bahb's tired eyes: darkens the pile a little more each round he's pushed
            eyes = UI.Panel(carpet.transform, new Color(0, 0, 0, 0), "TiredEyes");
            eyes.RT().Fill();

            // "Bahb wants to stop" prompt (Levels 2-3)
            var root = UI.Node(page, "KeepPlayingPrompt");
            root.Fill();
            prompt = root.gameObject;
            var blk = UI.Panel(root, new Color(0, 0, 0, 0.35f), "Dim");
            blk.RT().Fill();
            blk.raycastTarget = true;
            var win = UI.Window(root, "PlayPal Games", out var body, Art.Get("icon_candy"));
            win.Place(298, 150, 460, 230);
            promptText = UI.Label(body, "Bahb wants to stop.", 17, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, "Message");
            promptText.RT().Place(14, 12, 416, 110);
            keepButton = UI.Button(body, "Keep playing", null, 16, FontStyle.Bold, "KeepButton");
            keepButton.RT().Place(60, 130, 150, 40);
            stopButton = UI.Button(body, "Stop", null, 16, FontStyle.Normal, "StopButton");
            stopButton.RT().Place(234, 130, 150, 40);
            prompt.SetActive(false);
        }

        protected override IEnumerator Play()
        {
            var lines = RoundLines;
            var clutter = Day <= 2 ? Clutter1 : Day == 3 ? Clutter2 : Day == 4 ? Clutter4 : Clutter3;
            // Day 4+: candies that are almost the candy. Clicking one is a miss.
            int fakes = Day <= 3 ? 0 : Day == 4 ? 3 : 7;
            if (carpet != null) carpet.sprite = Art.Get(GameState.DayArt("bg_carpet"));
            maxScore = lines.Length;
            int extras = 0;
            int choice = 0;   // 1 keep, -1 stop
            if (keepButton != null) UI.On(keepButton, () => choice = 1);
            if (stopButton != null) UI.On(stopButton, () => choice = -1);

            for (int r = 0; ; r++)
            {
                bool pushed = r >= lines.Length;
                if (pushed)
                {
                    // Level 1 just ends. Later he asks to stop, and you decide.
                    if (Level == 1 || extras >= PushedLines.Length || prompt == null) break;
                    promptText.text = "Bahb wants to stop.\n\nKeep playing?  It costs " + ExtraCost + " tokens.\nEach candy you find pays " + ExtraPay + ".";
                    keepButton.interactable = Wallet >= ExtraCost;
                    if (!keepButton.interactable) promptText.text += "\n(You don't have enough tokens.)";
                    choice = 0;
                    prompt.SetActive(true);
                    prompt.transform.SetAsLastSibling();
                    AudioManager.Play("ding", 0.6f);
                    while (choice == 0) yield return null;
                    prompt.SetActive(false);
                    if (choice < 0)
                    {
                        Say(Level == 2 ? "thank u" : "...", "sad");
                        yield return new WaitForSeconds(1.6f);
                        break;
                    }
                    Charge(ExtraCost);
                    GameState.SetFlag("candy_pushed");
                    extras++;
                    maxScore++;
                    eyes.color = new Color(0, 0, 0, Mathf.Min(0.55f, 0.12f * extras * (Level - 1)));
                }

                UI.Clear(pile);
                yield return null;
                foundLabel.text = CandyLabel;
                AudioManager.Play("swipe", 0.5f);

                bool found = false;
                int count = 40 + r * 8 + (Level - 1) * 10;
                for (int i = 0; i < count + fakes; i++)
                {
                    string item = i < count ? clutter[Random.Range(0, clutter.Length)] : (i % 2 == 0 ? "candy_fake1" : "candy_fake2");
                    var p = Piece(item, i < count ? Random.Range(70f, 112f) : 58f);
                    if (i < count) Artifact(p);
                    var prt = p.RT();
                    p.gameObject.AddComponent<Clickable>().onClick.AddListener(() =>
                    {
                        AudioManager.Play("miss", 0.6f);
                        StartCoroutine(UI.Shake(prt, 5f, 0.2f));
                    });
                }
                // The real candy goes in LAST so it's drawn on top of the pile and always gets the click.
                var candy = Piece("candy", Level == 3 ? 56 : 64);
                candy.transform.SetAsLastSibling();
                candy.gameObject.AddComponent<Clickable>().onClick.AddListener(() => found = true);

                float start = Time.time;
                bool hinted = false;
                while (!found)
                {
                    if (!hinted && Time.time - start > (Level == 1 ? 12f : 16f))
                    {
                        hinted = true;
                        StartCoroutine(Wiggle(candy.RT()));
                        Say(Level == 1 ? "i think i see it... wiggling?" : "its there", Level == 1 ? "neutral" : "sad");
                    }
                    yield return null;
                }

                score++;
                Off();
                if (pushed) Award(ExtraPay); else Award(1);
                AudioManager.Play("correct", 0.7f);
                candy.transform.SetAsLastSibling();
                var c = candy;
                StartCoroutine(UI.Tween(0.3f, k => { if (c != null) c.transform.localScale = Vector3.one * (1 + k * 0.8f); }));
                foundLabel.text = CandyLabel;

                if (pushed) Say(PushedLines[Mathf.Min(extras - 1, PushedLines.Length - 1)], Level == 2 ? "sad" : "cry");
                else Say(lines[r], Level == 1 ? (r >= 2 ? "unsure" : "happy") : r == lines.Length - 1 ? "sad" : Mood);
                bool lastAgreed = !pushed && r == lines.Length - 1;
                yield return new WaitForSeconds(lastAgreed || pushed ? 2.4f : 1.1f);
            }
            if (Day >= 5) yield return Sick();
        }

        string CandyLabel => Day <= 3 ? "Candy found: " + score
                             : Day == 4 ? "Candy found: " + score + "  (Candy eaten: " + score + ")"
                             : "Candy eaten: " + score;

        /// <summary>
        /// Day 5: all that candy. When the game ends, Bahb is sick. The music drops away
        /// so you hear all of it.
        /// </summary>
        IEnumerator Sick()
        {
            UI.Clear(pile);
            AudioManager.I.Duck(0.03f, 9f);
            Say("i dont feel good", "sad");
            yield return new WaitForSeconds(2.2f);
            AudioManager.Play("snd_vomit", 1f);
            StartCoroutine(UI.Shake(gamePage, 10f, 0.6f));
            yield return new WaitForSeconds(4.0f);
            Say("i threw up", "cry");
            yield return new WaitForSeconds(2.4f);
            Say("mom is going to be mad", "cry");
            yield return new WaitForSeconds(2.4f);
        }

        Image Piece(string item, float size)
        {
            var img = UI.Img(pile, Art.Get("item_" + item), null, item);
            img.raycastTarget = true;
            float x = Random.Range(20f, 960f - 20f - size);
            float y = Random.Range(20f, 470f - 20f - size);
            img.RT().Place(x, y, size, size);
            PixelFit(img);
            img.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-35f, 35f));
            return img;
        }

        IEnumerator Wiggle(RectTransform rt)
        {
            var baseRot = rt.localRotation;
            while (rt != null)
            {
                rt.localRotation = baseRot * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 18f) * 10f);
                yield return null;
            }
        }
    }
}
