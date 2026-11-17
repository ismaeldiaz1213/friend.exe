using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Smell Swipe: swipe right for a good smell, left for a bad one
    /// (arrow keys / A-D, the buttons, or drag the card).
    /// The last card has no wrong answer, but Bahb remembers which way you swiped.
    ///   Level 1: burgers and candles (and Biskit).
    ///   Level 2: everything has gone off. Biskit smells like medicine.
    ///   Level 3: rot, gas, Mom and Dad (they don't smell like anything), and Biskit.
    /// </summary>
    public class SmellSwipeGame : MinigameScene
    {
        protected override string GameId => "smell";
        protected override string Title => "Smell Swipe";
        protected override string IconName => "icon_smell";
        protected override string Instructions => "Does it smell GOOD or BAD?\nSwipe right for good, left for bad.\n(Arrow keys, buttons, or drag the card.)";
        protected override string IntroLine => Day == 1 ? "sniff sniff lol" : Day == 2 ? "sniff sniff!!" : Day == 3 ? "everything smells weird today" :
                                               Day == 4 ? "why are the words spelled wrong" : "i dont want to";

        struct Card
        {
            public string Item, Name;
            public int Good;   // 1 good, 0 bad, -1 either
            public string Sound;   // extra sound when the card appears (flies, gas...)
            public Card(string item, string name, int good, string sound = null) { Item = item; Name = name; Good = good; Sound = sound; }
        }

        static readonly Card[] Deck1 =
        {
            new Card("burger", "Burger", 1),
            new Card("sock", "Old Sock", 0),
            new Card("candle", "Candle", 1),
            new Card("trash", "Trash", 0),
            new Card("cookie", "Cookie", 1),
            new Card("fish", "Old Fish", 0),
            new Card("soap", "Soap", 1),
            new Card("flower", "Flower", 1),
            new Card("biskit", "Biskit", -1),
        };

        static readonly Card[] Deck2 =
        {
            new Card("burger_moldy", "Burger", 0, "snd_flies"),
            new Card("candle", "Candle", 1),
            new Card("milk", "Milk", 0),
            new Card("soap", "Soap", 1),
            new Card("apple_rotten", "Apple", 0, "snd_flies"),
            new Card("cookie", "Cookie", 1),
            new Card("flower_dead", "Flower", 0),
            new Card("trash", "Trash", 0, "snd_flies"),
            new Card("biskit_hurt", "Biskit", -1),
        };

        static Card[] Deck3 => new[]
        {
            new Card("burger_moldy", "Burgr", 0, "snd_flies"),
            new Card("gas", "Gas", 0, "snd_gas"),
            new Card("mom", "Mom", -1),
            new Card("fish", "Old Fsh", 0, "snd_flies"),
            new Card("dad", "Dad", -1),
            new Card("apple_rotten", "Apple Apple", 0, "snd_flies"),
            new Card("milk", "Mlik", 0),
            new Card("flower_dead", "Flower", 0),
            GameState.Flag("biskit_dead") ? new Card("biskit_dead", "Biskit", -1, "snd_flies") : new Card("biskit_hurt", "Biskit", -1),
        };

        // Day 4: almost right. The names aren't quite spelled right either.
        static readonly Card[] Deck4 =
        {
            new Card("burger_moldy", "Burger", 0, "snd_flies"),
            new Card("candle", "Candel", 1),
            new Card("milk", "Milk", 0),
            new Card("mom", "Mom", -1),
            new Card("apple_rotten", "Aple", 0, "snd_flies"),
            new Card("soap", "Soap", 1),
            new Card("flower_dead", "Flower", 0),
            new Card("trash", "Trash", 0, "snd_flies"),
            new Card("biskit_hurt", "Biskit", -1),
        };

        static Card[] Deck => Day <= 2 ? Deck1 : Day == 3 ? Deck2 : Day == 4 ? Deck4 : Deck3;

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

        /// <summary>Bahb's comment on a card (null = say nothing).</summary>
        static string React(Card c, int d, bool correct, int index)
        {
            switch (c.Item)
            {
                case "sock": return d < 0 ? "EWWW" : "no way thats gross";
                case "fish": return Level == 1 ? "ewww it has flies" : "it has flies";
                case "cookie": return Level == 1 ? "cookies!!" : "i dont really want cookies";
                case "biskit":
                    if (d > 0) return "biskit smells like popcorn kinda";
                    GameState.SetFlag("biskit_bad");
                    return "hey!! he doesnt smell bad";
                case "burger_moldy": return Level == 2 ? "ew its all fuzzy" : null;
                case "milk": return "it smells sour";
                case "gas": return "it makes my head hurt";
                case "mom": return "she doesnt smell like anything";
                case "dad": return "same as mom";
                case "biskit_hurt":
                    if (Level == 2) return d > 0 ? "he smells like medicine" : "hes not bad hes just sick";
                    return "he smells like the vet";
                case "biskit_dead": return "why is biskit in here";
                default: return index == 0 && Level == 1 ? (correct ? "yeah!" : "huh?") : null;
            }
        }

        static string ReactMood(Card c)
        {
            if (Level == 1) return c.Item == "cookie" || c.Item == "biskit" ? "happy" : "unsure";
            if (c.Item == "biskit_dead") return "cry";
            if (c.Item == "mom" || c.Item == "dad") return "scared";
            return Level == 2 ? "unsure" : "sad";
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
            foreach (var zone in new[] { "BadZone/Icon", "GoodZone/Icon" })
            {
                var zi = gamePage.Find(zone);
                if (zi != null) PixelFit(zi.GetComponent<Image>());
            }
            var deck = Deck;
            maxScore = deck.Length;
            cardHome = card.anchoredPosition;
            UI.On(badButton, () => decision = -1);
            UI.On(goodButton, () => decision = 1);
            var drag = card.GetComponent<CardDrag>();
            drag.OnSwipe = d => decision = d;

            for (int i = 0; i < deck.Length; i++)
            {
                var c = deck[i];
                counter.text = "Card " + (i + 1) + " / " + deck.Length;
                cardIcon.sprite = Art.Get("item_" + c.Item);
                PixelFit(cardIcon);
                cardName.text = Mangle(c.Name);
                card.anchoredPosition = cardHome;
                card.localRotation = Quaternion.identity;
                card.gameObject.SetActive(true);
                StartCoroutine(UI.Pop(card, 0.2f));
                AudioManager.Play("sniff", 0.7f);
                if (c.Sound != null) AudioManager.Play(c.Sound, 0.5f);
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

                Off();
                string line = React(c, d, correct, i);
                if (line != null) Say(line, ReactMood(c));
                yield return new WaitForSeconds(c.Good < 0 ? 2.4f : line != null && Level > 1 ? 1.2f : 0.5f);
            }
        }
    }
}
