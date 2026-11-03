using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Shared frame for every minigame: a "PlayPal Games" window over Bahb's room with
    /// three pages under Window/Body/PlayArea:
    ///   IntroPage   - icon, title, instructions, Play button
    ///   GamePage    - built by each game's LayoutGame()
    ///   ResultsPage - score, tokens, Back to Desktop
    /// Bahb comments from the footer speech bubble via <see cref="Say"/>.
    /// </summary>
    public abstract class MinigameScene : SceneBase
    {
        protected abstract string GameId { get; }
        protected abstract string Title { get; }
        protected abstract string Instructions { get; }
        protected abstract string IconName { get; }
        /// <summary>Bahb's line on the instructions page.</summary>
        protected virtual string IntroLine => "yay!!";

        [Header("Frame")]
        [SerializeField] Button closeButton;
        [SerializeField] protected RectTransform gamePage;
        [SerializeField] GameObject introPage, resultsPage;
        [SerializeField] Button playButton, backButton;
        [SerializeField] Text resultTitle, resultScore, resultTokens;
        [SerializeField] Text tokenText, statusText, bubbleText;
        [SerializeField] Image bubbleFace;

        protected int score, maxScore, earned;
        Coroutine sayRoutine;
        bool pauseable = true;

        public override bool AllowPause => pauseable;
        /// <summary>Rhythm sections turn pausing off so the beat stays in sync.</summary>
        protected void SetPauseable(bool on) => pauseable = on;

        // ================================================================ layout (edit-mode safe)

        protected override void Layout()
        {
            UI.Img(stage, Art.Get("bg_bedroom"), null, "Room", false).RT().Fill();
            UI.Panel(stage, new Color(0, 0.1f, 0.15f, 0.45f), "Dim").RT().Fill();

            var win = UI.Window(stage, Title + "  -  PlayPal Games", out var body, out closeButton, true, Art.Get(IconName));
            win.Place(100, 18, 1080, 684);

            var area = UI.Bevel(body, UI.Sunken, "PlayArea");
            area.RT().Place(0, 0, 1064, 548);
            UI.Panel(area.transform, new Color32(250, 248, 240, 255), "Paper").RT().Fill(4, 4, 4, 4);

            // intro page
            var intro = UI.Node(area.transform, "IntroPage");
            intro.Fill(4, 4, 4, 4);
            introPage = intro.gameObject;
            UI.Img(intro, Art.Get(IconName), null, "BigIcon").RT().Place(448, 40, 160, 160);
            UI.Label(intro, Title, 40, UI.Ink, TextAnchor.UpperCenter, Fonts.Kid, FontStyle.Bold, "Title").RT().Place(0, 210, 1056, 60);
            UI.Label(intro, Instructions, 20, new Color(0.2f, 0.2f, 0.25f), TextAnchor.UpperCenter, null, FontStyle.Normal, "Instructions").RT().Place(178, 280, 700, 140);
            playButton = UI.Button(intro, "Play!", null, 22, FontStyle.Bold, "PlayButton");
            playButton.RT().Place(428, 430, 200, 56);

            // game page (each game fills this)
            gamePage = UI.Node(area.transform, "GamePage");
            gamePage.Fill(4, 4, 4, 4);
            LayoutGame(gamePage);
            gamePage.gameObject.SetActive(false);

            // results page
            var res = UI.Node(area.transform, "ResultsPage");
            res.Fill(4, 4, 4, 4);
            resultsPage = res.gameObject;
            resultTitle = UI.Label(res, "Great job!", 46, UI.Ink, TextAnchor.UpperCenter, Fonts.Kid, FontStyle.Bold, "Title");
            resultTitle.RT().Place(0, 70, 1056, 70);
            resultScore = UI.Label(res, "Score: 0 / 0", 26, UI.Ink, TextAnchor.UpperCenter, null, FontStyle.Normal, "Score");
            resultScore.RT().Place(0, 170, 1056, 40);
            UI.Img(res, Art.Get("icon_token"), null, "TokenIcon").RT().Place(408, 236, 64, 64);
            resultTokens = UI.Label(res, "+0 tokens", 32, new Color32(170, 120, 0, 255), TextAnchor.MiddleLeft, null, FontStyle.Bold, "Tokens");
            resultTokens.RT().Place(486, 236, 300, 64);
            backButton = UI.Button(res, "Back to Desktop", null, 20, FontStyle.Bold, "BackButton");
            backButton.RT().Place(408, 380, 240, 56);
            resultsPage.SetActive(false);

            // footer: Bahb's face + speech bubble, token counter
            var face = UI.Bevel(body, UI.Sunken, "BahbFace");
            face.RT().Place(0, 556, 76, 80);
            UI.Panel(face.transform, new Color32(150, 170, 220, 255), "Background").RT().Fill(4, 4, 4, 4);
            bubbleFace = UI.Img(face.transform, Art.Get("bahb_happy"), null, "Face");
            bubbleFace.RT().Fill(6, 4, 6, 2);

            var bubble = UI.Bevel(body, UI.Sunken, "SpeechBubble");
            bubble.RT().Place(84, 556, 760, 80);
            bubbleText = UI.Label(bubble.transform, IntroLine, 20, UI.Ink, TextAnchor.MiddleLeft, Fonts.Kid, FontStyle.Normal, "BahbSays");
            bubbleText.RT().Fill(14, 6, 14, 6);

            var tray = UI.Bevel(body, UI.Sunken, "TokenCounter");
            tray.RT().Place(852, 556, 212, 80);
            UI.Img(tray.transform, Art.Get("icon_token"), null, "TokenIcon").RT().Place(12, 16, 48, 48);
            tokenText = UI.Label(tray.transform, "x 0", 22, UI.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold, "Tokens");
            tokenText.RT().Place(68, 8, 140, 40);
            statusText = UI.Label(tray.transform, "", 13, UI.Gray, TextAnchor.UpperLeft, null, FontStyle.Normal, "ThisGame");
            statusText.RT().Place(70, 46, 140, 24);
        }

        /// <summary>Build this game's static UI inside the 1056 x 540 game page (top-left origin).</summary>
        protected abstract void LayoutGame(RectTransform page);

        // ================================================================ runtime

        protected override void Begin()
        {
            var am = AudioManager.I;
            am.SetMuffled(false);
            am.StopAmbience();
            am.PlayMusic("music_theme");
            am.SetComputerHum(true, 0.3f);
            UI.On(closeButton, Quit);
            UpdateTokens();
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            // intro
            introPage.SetActive(true);
            gamePage.gameObject.SetActive(false);
            resultsPage.SetActive(false);
            bool go = false;
            UI.On(playButton, () => go = true);
            Say(IntroLine, "happy");
            while (!go) yield return null;

            // game
            introPage.SetActive(false);
            gamePage.gameObject.SetActive(true);
            AudioManager.Play("ui_open", 0.6f);
            yield return null;
            yield return Play();

            // results
            gamePage.gameObject.SetActive(false);
            resultsPage.SetActive(true);
            bool great = maxScore == 0 || score >= maxScore * 0.75f;
            resultTitle.text = great ? "Great job!" : "Nice try!";
            resultScore.text = "Score:  " + score + " / " + maxScore;
            resultTokens.text = "+" + earned + " tokens";
            StartCoroutine(UI.Pop(resultTitle.transform));
            AudioManager.Play("correct", 0.7f);

            bool back = false;
            UI.On(backButton, () => back = true);
            while (!back) yield return null;
            GameState.CompleteGame(GameId, score, maxScore, earned);
            Scenes.Go(Scenes.Desktop);
        }

        /// <summary>The actual game. Update score/maxScore and call Award().</summary>
        protected abstract IEnumerator Play();

        void Quit()
        {
            UI.MessageBox(stage, "PlayPal Games", "Stop playing?\n\nYou won't earn any tokens for this game.",
                ("Stop", () => Scenes.Go(Scenes.Desktop)), ("Keep playing", null));
        }

        // ================================================================ helpers for games

        protected void Award(int n)
        {
            if (n <= 0) return;
            earned += n;
            UpdateTokens();
            AudioManager.Play("token", 0.6f);
        }

        void UpdateTokens()
        {
            tokenText.text = "x " + (GameState.Tokens + earned);
            statusText.text = earned > 0 ? "+" + earned + " this game" : "";
        }

        /// <summary>Bahb says something in the footer bubble.</summary>
        protected void Say(string text, string mood = "neutral")
        {
            bubbleFace.sprite = Art.Get("bahb_" + mood);
            if (sayRoutine != null) StopCoroutine(sayRoutine);
            sayRoutine = StartCoroutine(SayRoutine(text));
        }

        IEnumerator SayRoutine(string text)
        {
            AudioManager.Play("notify", 0.4f);
            bubbleText.text = "";
            for (int i = 1; i <= text.Length; i++)
            {
                bubbleText.text = text.Substring(0, i);
                if (i % 2 == 0 && text[i - 1] != ' ') AudioManager.Play("blip_bahb", 0.35f, Random.Range(0.95f, 1.15f));
                yield return new WaitForSeconds(1f / Settings.CharsPerSecond);
            }
            sayRoutine = null;
        }

        protected static void Shuffle<T>(System.Collections.Generic.IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        /// <summary>Set an option button's icon, caption and reset its tint.</summary>
        protected static void SetOption(Button b, string item, string caption = null)
        {
            var icon = b.transform.Find("Icon");
            if (icon != null) icon.GetComponent<Image>().sprite = Art.Get("item_" + item);
            if (caption != null)
            {
                var c = b.transform.Find("Caption");
                if (c != null) c.GetComponent<Text>().text = caption;
            }
            Tint(b, Color.white);
        }

        /// <summary>Tint a button's background for right/wrong feedback.</summary>
        protected static void Tint(Button b, Color c)
        {
            if (b != null) ((Image)b.targetGraphic).color = c;
        }

        protected static readonly Color RightColor = new Color(0.6f, 1f, 0.6f);
        protected static readonly Color WrongColor = new Color(1f, 0.55f, 0.55f);
    }
}
