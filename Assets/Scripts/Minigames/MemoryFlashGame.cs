using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Vision minigame (memory flash): a shelf of toys is shown for a few seconds,
    /// then the player picks which of four items was on it. 4 rounds.
    ///   Days 1-2: toys. The last shelf always has Bahb's drawing on it.
    ///   Day 3:    broken toys and odd things creep in. The drawing has changed.
    ///   Day 4:    toys that are almost right (two heads, too many eyes), the same toy twice.
    ///   Day 5:    Biskit's things. The last shelf holds only Bahb's photo, and every answer is Bahb.
    /// </summary>
    public class MemoryFlashGame : MinigameScene
    {
        protected override string GameId => "memory";
        protected override string Title => "Memory Flash";
        protected override string IconName => "icon_memory";
        protected override string Instructions => Day <= 2
            ? "Look at Bahb's shelf. You have 3 seconds!\nThen pick the toy that was on it."
            : "Look at Bahb's shelf. You have " + (Day == 3 ? "2½" : "2") + " seconds!\nThen pick the toy that was on it.";
        protected override string IntroLine => Day == 1 ? "i'm really bad at this one. u try"
                                             : Day == 2 ? "this one again!! ok u try"
                                             : Day == 3 ? "some of my toys look different on here"
                                             : Day == 4 ? "i dont really like this one anymore" : "i dont want to look";

        static readonly string[] Pool1 =
            { "ball", "teddy", "duck", "robot", "apple", "book", "block", "car", "crayon", "star", "cookie", "bell", "flower" };
        static readonly string[] Pool2 =
            { "ball", "teddy_torn", "duck", "robot", "apple_rotten", "book", "block", "car", "crayon", "note", "photo", "bell", "flower_dead" };
        static readonly string[] Pool4 =
            { "ball", "teddy_eyes", "duck2", "robot", "apple_rotten", "teddy_torn", "block", "car", "note", "photo", "collar", "flower_dead" };
        static readonly string[] Pool3 =
            { "teddy_torn", "collar", "bowl", "photo", "note", "apple_rotten", "flower_dead", "block", "robot", "crayon", "bandage", "ball" };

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
            int[] counts = Day <= 2 ? new[] { 3, 4, 4, 5 } : Day <= 4 ? new[] { 4, 4, 5, 5 } : new[] { 4, 5, 5, 1 };
            float look = Day <= 2 ? 3f : Day == 3 ? 2.5f : 2f;
            var source = Day <= 2 ? Pool1 : Day == 3 ? Pool2 : Day == 4 ? Pool4 : Pool3;
            string special = Day <= 2 ? "drawing" : Day == 3 ? "drawing2" : Day == 4 ? "drawing3" : "bahb_photo";
            maxScore = counts.Length;
            int picked = -1;
            for (int i = 0; i < 4; i++) { int k = i; UI.On(options[i], () => { if (picked < 0) picked = k; }); }

            var shelf = gamePage.Find("Shelf")?.GetComponent<Image>();
            if (shelf != null) shelf.sprite = Art.Get(GameState.DayArt("shelf"));
            if (Level >= 3) cover.GetComponent<Image>().color = new Color32(20, 18, 34, 255);

            for (int r = 0; r < counts.Length; r++)
            {
                bool last = r == counts.Length - 1;
                header.text = "Round " + (r + 1) + " / " + counts.Length + "  -  " + (Day >= 4 ? "Remember the shelf! Remember." : "Remember the shelf!");
                cover.SetActive(false);
                question.SetActive(false);
                timer.SetActive(true);
                UI.Clear(shelfItems);

                var pool = new List<string>(source);
                Shuffle(pool);
                var shown = pool.GetRange(0, counts[r]);
                // Day 4+: the same thing, again, like it was copied
                if (Day >= 4 && !last && shown.Count >= 3) shown[1] = shown[0];
                if (last) shown[shown.Count - 1] = special;
                Shuffle(shown);

                float slot = 820f / shown.Count;
                for (int i = 0; i < shown.Count; i++)
                {
                    float size = shown[i] == special ? 150 : 140;
                    var it = UI.Img(shelfItems, Art.Get("item_" + shown[i]), null, shown[i]);
                    it.RT().Place(40 + slot * i + (slot - size) / 2, 248 - size, size, size);
                    PixelFit(it);
                    if (Level >= 2 && shown[i] != special)
                        it.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-12f, 12f) * (Level - 1));
                    StartCoroutine(UI.Pop(it.transform, 0.18f));
                    if (shown[i] != special) Artifact(it);
                }
                AudioManager.Play("ui_open", 0.5f);

                for (float t = 0; t < look; t += Time.deltaTime)
                {
                    timerFill.RT().Place(4, 4, 492 * (1 - t / look), 18);
                    if (Mathf.FloorToInt(t) != Mathf.FloorToInt(t - Time.deltaTime)) AudioManager.Play("key", 0.4f, 1.6f); // tick
                    yield return null;
                }

                // hide the shelf, ask
                timer.SetActive(false);
                UI.Clear(shelfItems);
                cover.SetActive(true);
                AudioManager.Play("swipe", 0.5f);
                header.text = Day <= 3 ? "Which one was on the shelf?" :
                              Day == 4 ? "Which one was on the shelf? Which one." :
                              last ? "Which one was you?" : "Which one was on the shelf? (all of them were)";

                string answer = last ? special : shown[Random.Range(0, shown.Count)];
                var opts = new List<string> { answer };
                if (last && Level >= 3)
                {
                    // there is only one answer
                    while (opts.Count < 4) opts.Add(special);
                }
                else
                {
                    foreach (var p in pool)
                    {
                        if (opts.Count >= 4) break;
                        if (!shown.Contains(p) && p != answer) opts.Add(p);
                    }
                    foreach (var p in source)   // tiny pools (Level 3) can run out of distractors
                    {
                        if (opts.Count >= 4) break;
                        if (!opts.Contains(p) && !shown.Contains(p)) opts.Add(p);
                    }
                    Shuffle(opts);
                }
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

                if (last)
                {
                    if (Day == 1) Say("thats my drawing! i drew it this morning", "happy");
                    else if (Day == 2) Say("my drawing!! wait was it always that color", "happy");
                    else if (Day == 3) Say("i dont remember drawing that", "unsure");
                    else if (Day == 4) Say("who scribbled on it", "sad");
                    else Say("why is my picture on there", "scared");
                }
                else if (Level == 1)
                {
                    if (correct) Say(r == 0 ? "how did u remember that" : "ur so good at this", "happy");
                    else Say("i didnt see that one either", "unsure");
                }
                else if (Level == 2) Say(correct ? (r == 0 ? "ok" : "ur good at this") : "its ok", correct ? "tired" : "sad");
                else Say(correct ? "ok" : "i dont care", "sad");

                Off();
                yield return new WaitForSeconds(last ? 2.6f : 1.4f);
            }
        }
    }
}
