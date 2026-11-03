using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Vision minigame (memory flash): a shelf of toys is shown for 3 seconds,
    /// then the player picks which of four items was on it. 4 rounds.
    /// Day 1: the last shelf always has Bahb's drawing on it.
    /// </summary>
    public class MemoryFlashGame : MinigameScene
    {
        protected override string GameId => "memory";
        protected override string Title => "Memory Flash";
        protected override string IconName => "icon_memory";
        protected override string Instructions => "Look at Bahb's shelf. You have 3 seconds!\nThen pick the toy that was on it.";
        protected override string IntroLine => "i'm really bad at this one. u try";

        static readonly string[] Pool =
            { "ball", "teddy", "duck", "robot", "apple", "book", "block", "car", "crayon", "star", "cookie", "bell", "flower" };

        [Header("Memory Flash")]
        [SerializeField] Text header;
        [SerializeField] RectTransform shelfItems;
        [SerializeField] GameObject cover, timer, question;
        [SerializeField] Image timerFill;
        [SerializeField] Button[] options = new Button[4];

        protected override void LayoutGame(RectTransform page)
        {
            header = UI.Label(page, "Round 1 / 4  -  Remember the shelf!", 22, UI.Ink, TextAnchor.UpperCenter, null, FontStyle.Bold, "Header");
            header.RT().Place(0, 14, 1056, 34);

            UI.Img(page, Art.Get("shelf"), null, "Shelf", false).RT().Place(78, 60, 900, 300);
            shelfItems = UI.Node(page, "ShelfItems (spawned)");
            shelfItems.Place(78, 60, 900, 300);

            var c = UI.Panel(page, new Color32(40, 50, 110, 255), "Cover");
            c.RT().Place(78, 60, 900, 300);
            UI.Label(c.transform, "?", 120, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleCenter, Fonts.Kid, FontStyle.Bold, "QuestionMark").RT().Fill();
            cover = c.gameObject;
            cover.SetActive(false);

            var tb = UI.Bevel(page, UI.Sunken, "Timer");
            tb.RT().Place(278, 384, 500, 26);
            timerFill = UI.Panel(tb.transform, UI.Navy, "Fill");
            timerFill.RT().Place(4, 4, 492, 18);
            timer = tb.gameObject;

            var q = UI.Node(page, "Options");
            q.Fill();
            question = q.gameObject;
            options = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                options[i] = UI.IconButton(q, Art.Get("item_ball"), null, 14, "Option " + (i + 1));
                options[i].RT().Place(198 + i * 172, 380, 150, 150);
            }
            question.SetActive(false);
        }

        protected override IEnumerator Play()
        {
            int[] counts = { 3, 4, 4, 5 };
            maxScore = counts.Length;
            int picked = -1;
            for (int i = 0; i < 4; i++) { int k = i; UI.On(options[i], () => { if (picked < 0) picked = k; }); }

            for (int r = 0; r < counts.Length; r++)
            {
                bool last = r == counts.Length - 1;
                header.text = "Round " + (r + 1) + " / " + counts.Length + "  -  Remember the shelf!";
                cover.SetActive(false);
                question.SetActive(false);
                timer.SetActive(true);
                UI.Clear(shelfItems);

                var pool = new List<string>(Pool);
                Shuffle(pool);
                var shown = pool.GetRange(0, counts[r]);
                if (last) shown[shown.Count - 1] = "drawing";
                Shuffle(shown);

                float slot = 820f / shown.Count;
                for (int i = 0; i < shown.Count; i++)
                {
                    float size = shown[i] == "drawing" ? 150 : 140;
                    var it = UI.Img(shelfItems, Art.Get("item_" + shown[i]), null, shown[i]);
                    it.RT().Place(40 + slot * i + (slot - size) / 2, 248 - size, size, size);
                    StartCoroutine(UI.Pop(it.transform, 0.18f));
                }
                AudioManager.Play("ui_open", 0.5f);

                for (float t = 0; t < 3f; t += Time.deltaTime)
                {
                    timerFill.RT().Place(4, 4, 492 * (1 - t / 3f), 18);
                    if (Mathf.FloorToInt(t) != Mathf.FloorToInt(t - Time.deltaTime)) AudioManager.Play("key", 0.4f, 1.6f); // tick
                    yield return null;
                }

                // hide the shelf, ask
                timer.SetActive(false);
                UI.Clear(shelfItems);
                cover.SetActive(true);
                AudioManager.Play("swipe", 0.5f);
                header.text = "Which one was on the shelf?";

                string answer = last ? "drawing" : shown[Random.Range(0, shown.Count)];
                var opts = new List<string> { answer };
                foreach (var p in pool)
                {
                    if (opts.Count >= 4) break;
                    if (!shown.Contains(p) && p != answer) opts.Add(p);
                }
                Shuffle(opts);
                for (int i = 0; i < 4; i++) SetOption(options[i], opts[i]);
                question.SetActive(true);

                picked = -1;
                while (picked < 0) yield return null;

                bool correct = opts[picked] == answer;
                Tint(options[picked], correct ? RightColor : WrongColor);
                if (correct) { score++; Award(1); AudioManager.Play("correct", 0.7f); }
                else
                {
                    AudioManager.Play("wrong", 0.7f);
                    Tint(options[opts.IndexOf(answer)], RightColor);
                }

                if (last) Say("thats my drawing! i drew it this morning", "happy");
                else if (correct) Say(r == 0 ? "how did u remember that" : "ur so good at this", "happy");
                else Say("i didnt see that one either", "unsure");

                yield return new WaitForSeconds(last ? 2.4f : 1.4f);
            }
        }
    }
}
