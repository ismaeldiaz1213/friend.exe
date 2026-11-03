using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Smell Swipe: swipe right for a good smell, left for a bad one
    /// (arrow keys / A-D, the buttons, or drag the card).
    /// The last card has no wrong answer, but Bahb remembers which way you swiped.
    /// </summary>
    public class SmellSwipeGame : MinigameScene
    {
        protected override string GameId => "smell";
        protected override string Title => "Smell Swipe";
        protected override string IconName => "icon_smell";
        protected override string Instructions => "Does it smell GOOD or BAD?\nSwipe right for good, left for bad.\n(Arrow keys, buttons, or drag the card.)";
        protected override string IntroLine => "sniff sniff lol";

        struct Card
        {
            public string Item, Name;
            public int Good;   // 1 good, 0 bad, -1 either
            public Card(string item, string name, int good) { Item = item; Name = name; Good = good; }
        }

        static readonly Card[] Deck =
        {
            new Card("burger", "Burger", 1),
            new Card("sock", "Old Sock", 0),
            new Card("candle", "Candle", 1),
            new Card("trash", "Trash", 0),
            new Card("cookie", "Cookie", 1),
            new Card("fish", "Old Fish", 0),
            new Card("soap", "Soap", 1),
            new Card("flower", "Flower", 1),
            new Card("biscuit", "Biscuit", -1),
        };

        [Header("Smell Swipe")]
        [SerializeField] Text counter;
        [SerializeField] RectTransform card;
        [SerializeField] Image cardIcon;
        [SerializeField] Text cardName;
        [SerializeField] Button badButton, goodButton;

        int decision;   // -1 left, +1 right, 0 none
        Vector2 cardHome;

        protected override void LayoutGame(RectTransform page)
        {
            Zone(page, "BadZone", 30, new Color32(220, 235, 200, 255), "item_trash", "<< BAD", new Color32(90, 120, 60, 255));
            Zone(page, "GoodZone", 786, new Color32(255, 225, 235, 255), "item_flower", "GOOD >>", new Color32(190, 70, 110, 255));

            badButton = UI.Button(page, "<< Bad", null, 20, FontStyle.Bold, "BadButton");
            badButton.RT().Place(290, 460, 200, 56);
            goodButton = UI.Button(page, "Good >>", null, 20, FontStyle.Bold, "GoodButton");
            goodButton.RT().Place(566, 460, 200, 56);

            counter = UI.Label(page, "Card 1 / 9", 18, UI.Ink, TextAnchor.UpperCenter, null, FontStyle.Bold, "Counter");
            counter.RT().Place(0, 12, 1056, 30);

            var c = UI.Bevel(page, UI.RaisedWhite, "Card");
            c.raycastTarget = true;
            card = c.RT();
            card.Place(378, 50, 300, 380);
            cardIcon = UI.Img(c.transform, Art.Get("item_burger"), null, "Icon");
            cardIcon.RT().Place(40, 30, 220, 220);
            cardName = UI.Label(c.transform, "Burger", 28, UI.Ink, TextAnchor.UpperCenter, Fonts.Kid, FontStyle.Bold, "Name");
            cardName.RT().Place(0, 270, 300, 44);
            UI.Label(c.transform, "sniff sniff...", 15, UI.Gray, TextAnchor.UpperCenter, null, FontStyle.Italic, "Hint").RT().Place(0, 320, 300, 30);
            c.gameObject.AddComponent<CardDrag>();
        }

        void Zone(Transform page, string name, float x, Color bg, string icon, string label, Color labelColor)
        {
            var z = UI.Panel(page, bg, name);
            z.RT().Place(x, 60, 240, 340);
            UI.Img(z.transform, Art.Get(icon), null, "Icon").RT().Place(50, 70, 140, 140);
            UI.Label(z.transform, label, 30, labelColor, TextAnchor.UpperCenter, Fonts.Kid, FontStyle.Bold, "Label").RT().Place(0, 230, 240, 50);
        }

        protected override IEnumerator Play()
        {
            maxScore = Deck.Length;
            cardHome = card.anchoredPosition;
            UI.On(badButton, () => decision = -1);
            UI.On(goodButton, () => decision = 1);
            var drag = card.GetComponent<CardDrag>();
            drag.OnSwipe = d => decision = d;

            for (int i = 0; i < Deck.Length; i++)
            {
                var c = Deck[i];
                counter.text = "Card " + (i + 1) + " / " + Deck.Length;
                cardIcon.sprite = Art.Get("item_" + c.Item);
                cardName.text = c.Name;
                card.anchoredPosition = cardHome;
                card.localRotation = Quaternion.identity;
                card.gameObject.SetActive(true);
                StartCoroutine(UI.Pop(card, 0.2f));
                AudioManager.Play("sniff", 0.7f);
                drag.enabled = true;

                decision = 0;
                while (decision == 0)
                {
                    if (Inp.Left) decision = -1;
                    else if (Inp.Right) decision = 1;
                    yield return null;
                }
                int d = decision;
                drag.enabled = false;

                AudioManager.Play("swipe", 0.8f);
                var from = card.anchoredPosition;
                var to = new Vector2(cardHome.x + d * 700f, cardHome.y - 60f);
                yield return UI.Tween(0.25f, k =>
                {
                    card.anchoredPosition = Vector2.Lerp(from, to, k * k);
                    card.localRotation = Quaternion.Euler(0, 0, -d * 25f * k);
                });
                card.gameObject.SetActive(false);

                bool correct = c.Good < 0 || (c.Good == 1) == (d > 0);
                if (correct) { score++; Award(1); AudioManager.Play("correct", 0.6f); }
                else AudioManager.Play("wrong", 0.6f);

                switch (c.Item)
                {
                    case "sock": Say(d < 0 ? "EWWW" : "no way thats gross", "unsure"); break;
                    case "fish": Say("ewww it has flies", "unsure"); break;
                    case "cookie": Say("cookies!!", "happy"); break;
                    case "biscuit":
                        if (d > 0) Say("biscuit smells like popcorn kinda", "happy");
                        else
                        {
                            Say("hey!! he doesnt smell bad", "unsure");
                            GameState.Flags.Add("biscuit_bad");
                        }
                        break;
                    default: if (i == 0) Say(correct ? "yeah!" : "huh?", correct ? "happy" : "unsure"); break;
                }
                yield return new WaitForSeconds(c.Item == "biscuit" ? 2.2f : 0.5f);
            }
        }
    }
}
