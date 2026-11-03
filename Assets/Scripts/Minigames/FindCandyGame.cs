using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Find the Candy: a Where's-Waldo style search in a pile of toys.
    /// Day 1 rule: keep going until Bahb says stop. There is no choice to refuse.
    /// The toy pile is spawned at runtime under Carpet/Pile.
    /// </summary>
    public class FindCandyGame : MinigameScene
    {
        protected override string GameId => "candy";
        protected override string Title => "Find the Candy";
        protected override string IconName => "icon_candy";
        protected override string Instructions => "There's a candy hiding in Bahb's toys!\nClick it as fast as you can.";
        protected override string IntroLine => "find the candy!!";

        static readonly string[] Clutter =
        {
            "ball", "teddy", "duck", "robot", "block", "car", "crayon", "star", "book",
            "apple", "sock", "cookie", "bell", "drum", "trumpet", "flower", "laugh",
        };

        static readonly string[] RoundLines =
        {
            "ur fast!!",
            "again again",
            "my eyes are getting kinda tired",
            "ok thats enough candy",
        };

        [Header("Find the Candy")]
        [SerializeField] Text foundLabel;
        [SerializeField] RectTransform pile;

        protected override void LayoutGame(RectTransform page)
        {
            foundLabel = UI.Label(page, "Candy found: 0", 18, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "FoundLabel");
            foundLabel.RT().Place(52, 6, 400, 26);
            var carpet = UI.Img(page, Art.Get("bg_carpet"), null, "Carpet", false);
            carpet.RT().Place(48, 34, 960, 470);
            pile = UI.Node(carpet.transform, "Pile (spawned)");
            pile.Fill();
        }

        protected override IEnumerator Play()
        {
            int rounds = RoundLines.Length;
            maxScore = rounds;

            for (int r = 0; r < rounds; r++)
            {
                UI.Clear(pile);
                yield return null;
                foundLabel.text = "Candy found: " + score;
                AudioManager.Play("swipe", 0.5f);

                bool found = false;
                int count = 40 + r * 8;
                int candyIndex = Random.Range(count / 3, count * 3 / 4);
                Image candy = null;
                for (int i = 0; i < count; i++)
                {
                    if (i == candyIndex)
                    {
                        candy = Piece("candy", 62);
                        candy.gameObject.AddComponent<Clickable>().onClick.AddListener(() => found = true);
                    }
                    var p = Piece(Clutter[Random.Range(0, Clutter.Length)], Random.Range(70f, 112f));
                    var prt = p.RT();
                    p.gameObject.AddComponent<Clickable>().onClick.AddListener(() =>
                    {
                        AudioManager.Play("miss", 0.6f);
                        StartCoroutine(UI.Shake(prt, 5f, 0.2f));
                    });
                }

                float start = Time.time;
                bool hinted = false;
                while (!found)
                {
                    if (!hinted && Time.time - start > 12f)
                    {
                        hinted = true;
                        StartCoroutine(Wiggle(candy.RT()));
                        Say("i think i see it... wiggling?", "neutral");
                    }
                    yield return null;
                }

                score++;
                Award(1);
                AudioManager.Play("correct", 0.7f);
                candy.transform.SetAsLastSibling();
                var c = candy;
                StartCoroutine(UI.Tween(0.3f, k => { if (c != null) c.transform.localScale = Vector3.one * (1 + k * 0.8f); }));
                foundLabel.text = "Candy found: " + score;

                Say(RoundLines[r], r >= 2 ? "unsure" : "happy");
                yield return new WaitForSeconds(r == rounds - 1 ? 2.6f : 1.1f);
            }
        }

        Image Piece(string item, float size)
        {
            var img = UI.Img(pile, Art.Get("item_" + item), null, item);
            img.raycastTarget = true;
            float x = Random.Range(20f, 960f - 20f - size);
            float y = Random.Range(20f, 470f - 20f - size);
            img.RT().Place(x, y, size, size);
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
