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
    ///
    /// Every game has three versions (<see cref="Level"/> 1-3, see GameState.Level) plus
    /// per-day touches (<see cref="Day"/>). The games get more "AI-made" every day
    /// (<see cref="Artifact"/>, <see cref="Mangle"/>): ghost doubles, mirrored or stretched things,
    /// confident typos. On Day 5 the screen itself glitches (<see cref="Off"/>) and Bahb tries to
    /// disconnect at the start of every game.
    /// The window, buttons and results page never change; only the content gets worse.
    /// </summary>
    public abstract class MinigameScene : SceneBase
    {
        protected abstract string GameId { get; }
        protected abstract string Title { get; }
        protected abstract string Instructions { get; }
        protected abstract string IconName { get; }
        /// <summary>Bahb's line on the instructions page.</summary>
        protected virtual string IntroLine => "yay!!";

        /// <summary>1 = Days 1-2 (harmless), 2 = Days 3-4 (darker), 3 = Day 5 (most disturbing).</summary>
        protected static int Level => GameState.Level;
        protected static int Day => GameState.Day;
        /// <summary>Bahb's usual face today (GameState.Face keeps him looking normal until Day 4).</summary>
        protected static string Mood => Day <= 2 ? "happy" : Day == 3 ? "neutral" : Day == 4 ? "tired" : "scared";

        [Header("Frame")]
        [SerializeField] Button closeButton;
        [SerializeField] protected RectTransform gamePage;
        [SerializeField] GameObject introPage, resultsPage;
        [SerializeField] Button playButton, backButton;
        [SerializeField] Text resultTitle, resultScore, resultTokens;
        [SerializeField] Text tokenText, statusText, bubbleText;
        [SerializeField] PixelPortrait bubbleFace;
        [Tooltip("Bahb's room behind the window, pixel art (Assets/ArtDirection Looks 19-22)")]
        [SerializeField] PixelStage room;
        [SerializeField] Text introTitle, introText;

        [Header("Day 5: Bahb tries to disconnect")]
        [SerializeField] GameObject holdPrompt;
        [SerializeField] Text holdText;
        [SerializeField] Image holdFill;
        [SerializeField] Button holdButton, letGoButton;

        protected int score, maxScore, earned;
        Coroutine sayRoutine;
        bool pauseable = true;

        public override bool AllowPause => pauseable;
        /// <summary>Rhythm sections turn pausing off so the beat stays in sync.</summary>
        protected void SetPauseable(bool on) => pauseable = on;

        // ================================================================ layout (edit-mode safe)

        protected override void Layout()
        {
            // Bahb's basement room behind the window (empty: Bahb is the face in the footer), 320x180 pixel art
            room = PixelStage.Build<PixelStage>(transform, stage, "Room Art", "Room");
#if UNITY_EDITOR
            room.AssignLooks("19_Room_D1", "19_Room_D1", "20_Room_D3", "21_Room_D4", "22_Room_D5");
#endif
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
            introTitle = UI.Label(intro, Title, 40, UI.Ink, TextAnchor.UpperCenter, Fonts.Kid, FontStyle.Bold, "Title");
            introTitle.RT().Place(0, 210, 1056, 60);
            introText = UI.Label(intro, Instructions, 20, new Color(0.2f, 0.2f, 0.25f), TextAnchor.UpperCenter, null, FontStyle.Normal, "Instructions");
            introText.RT().Place(178, 280, 700, 140);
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
            var faceSlot = UI.Img(face.transform, null, null, "Face");
            faceSlot.RT().Fill(6, 4, 6, 2);
            bubbleFace = PixelPortrait.Build(faceSlot, PixelStage.Asset<CharacterDesign>("Characters/bahb.asset"), 1, 2, "bahb_happy");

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

            // Day 5: "BAHB is disconnecting..."
            var hp = UI.Node(stage, "DisconnectPrompt");
            hp.Fill();
            holdPrompt = hp.gameObject;
            UI.Blocker(hp, 0.35f);
            var hw = UI.Window(hp, "PlayPal", out var hb, Art.Get("icon_playpal"));
            hw.Place(380, 230, 520, 250);
            holdText = UI.Label(hb, "BAHB is disconnecting...", 17, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, "Message");
            holdText.RT().Place(14, 10, 476, 96);
            var bar = UI.Bevel(hb, UI.Sunken, "Progress");
            bar.RT().Place(14, 108, 476, 26);
            holdFill = UI.Panel(bar.transform, UI.Navy, "Fill");
            holdFill.RT().Place(4, 4, 0, 18);
            holdButton = UI.Button(hb, "Keep connection open", null, 15, FontStyle.Bold, "KeepButton");
            holdButton.RT().Place(14, 148, 230, 40);
            letGoButton = UI.Button(hb, "Let him go", null, 15, FontStyle.Normal, "LetGoButton");
            letGoButton.RT().Place(260, 148, 230, 40);
            holdPrompt.SetActive(false);
        }

        /// <summary>Build this game's static UI inside the 1056 x 540 game page (top-left origin).</summary>
        protected abstract void LayoutGame(RectTransform page);

        // ================================================================ runtime

        protected override void Begin()
        {
            var am = AudioManager.I;
            am.SetMuffled(false);
            am.StopAmbience();
            am.PlayMusic(GameState.DayMusic);
            am.SetComputerHum(true, 0.3f);

            // Older bakes didn't store these; find them by name.
            if (introText == null) introText = introPage.transform.Find("Instructions")?.GetComponent<Text>();
            if (room != null) room.ShowDay(Day);
            if (introText != null) introText.text = Instructions;   // per-level text (the bake has Level 1's)
            bubbleText.text = "";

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
            Say(IntroLine, Mood);
            while (!go) yield return null;

            // Day 5: he tries to leave every time
            if (Day >= 5 && holdPrompt != null)
            {
                bool keep = false;
                yield return HoldOn(k => keep = k);
                if (!keep)
                {
                    GameState.SetFlag("let_go");
                    GameState.Save();
                    Scenes.Go(Scenes.Ending);
                    yield break;
                }
            }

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
            if (Day == 4) resultTitle.text = great ? "Great job! Great job!" : "Nice try! Great job!";
            if (Day >= 5) { resultTitle.text = "Great job, Bahb."; resultScore.text = "Score:  " + score + " / " + maxScore + " / " + maxScore; }
            resultTokens.text = (earned >= 0 ? "+" : "") + earned + " tokens";
            StartCoroutine(UI.Pop(resultTitle.transform));
            AudioManager.Play("correct", 0.7f);

            bool back = false;
            UI.On(backButton, () => back = true);
            while (!back) yield return null;
            GameState.CompleteGame(GameId, score, maxScore, earned);
            Scenes.Go(Scenes.Desktop);
        }

        /// <summary>Bahb tries to disconnect. Keeping him here costs tokens (no one covers it today).</summary>
        IEnumerator HoldOn(System.Action<bool> done)
        {
            holdPrompt.SetActive(true);
            holdPrompt.transform.SetAsLastSibling();
            holdButton.gameObject.SetActive(false);
            letGoButton.gameObject.SetActive(false);
            holdText.text = "BAHB is disconnecting...";
            AudioManager.Play("ui_error", 0.7f);
            Say("im leaving", "cry");
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                holdFill.RT().Place(4, 4, 468 * Mathf.Min(1, t / 2.6f), 18);
                yield return null;
            }
            bool afford = Wallet >= GameState.KeepCost;
            holdText.text = "BAHB is trying to end the connection.\n\nKeep the connection open?  " + GameState.KeepCost + " tokens." +
                            (afford ? "" : "\nYou don't have enough tokens.");
            holdButton.gameObject.SetActive(true);
            letGoButton.gameObject.SetActive(true);
            holdButton.interactable = afford;
            int pick = 0;
            holdButton.onClick.RemoveAllListeners();
            letGoButton.onClick.RemoveAllListeners();
            UI.On(holdButton, () => pick = 1);
            UI.On(letGoButton, () => pick = 2);
            AudioManager.Play("ding", 0.6f);
            while (pick == 0) yield return null;
            holdPrompt.SetActive(false);
            if (pick == 1)
            {
                Charge(GameState.KeepCost);
                AudioManager.Play("glitch", 0.6f);
                Say("no", "cry");
            }
            done(pick == 1);
        }

        /// <summary>
        /// Day 5 only: for a moment the screen breaks. Bahb's face is the wrong face, the room
        /// jumps, the window shakes. Then everything pretends to be normal again.
        /// </summary>
        protected void Off()
        {
            if (Day < 5) return;
            StartCoroutine(OffRoutine());
        }

        IEnumerator OffRoutine()
        {
            var faceWas = bubbleFace.Face;
            var page = gamePage;
            var home = page.anchoredPosition;
            yield return new WaitForSeconds(Random.Range(0.1f, 0.5f));
            int flickers = Random.Range(2, 5);
            for (int i = 0; i < flickers; i++)
            {
                AudioManager.Play("glitch", 0.45f, Random.Range(0.6f, 1.3f));
                bubbleFace.SetFace("bahb_grin");
                page.anchoredPosition = home + new Vector2(Random.Range(-14f, 14f), Random.Range(-6f, 6f));
                if (room != null) room.SetTint(new Color(1f, 0.6f, 0.6f));
                yield return new WaitForSeconds(Random.Range(0.03f, 0.09f));
                bubbleFace.SetFace(faceWas);
                page.anchoredPosition = home;
                if (room != null) room.SetTint(Color.white);
                yield return new WaitForSeconds(Random.Range(0.04f, 0.15f));
            }
        }

        // ---------------------------------------------------------------- AI weirdness

        /// <summary>How often things come out "AI-made" today (0 on Day 1).</summary>
        protected static float Weirdness => Day <= 1 ? 0f : Day == 2 ? 0.06f : Day == 3 ? 0.16f : Day == 4 ? 0.34f : 0.6f;

        /// <summary>
        /// Maybe give a spawned picture an AI-image defect: a faint ghost double, mirrored,
        /// stretched, an uncanny tint, or a copy of itself lined up beside it. Day 2 is rare
        /// and subtle; by Day 5 most things are a little wrong.
        /// </summary>
        protected static void Artifact(Image img, float chance = -1f)
        {
            if (img == null) return;
            if (chance < 0) chance = Weirdness;
            if (Random.value >= chance) return;
            var rt = img.RT();
            int kind = Random.Range(0, Day <= 2 ? 2 : Day == 3 ? 4 : 5);
            switch (kind)
            {
                case 0:   // ghost double, slightly offset, like a bad blend
                    var ghost = UI.Img(rt, img.sprite, new Color(1, 1, 1, 0.35f), "ghost");
                    ghost.RT().Fill();
                    ghost.RT().anchoredPosition = new Vector2(Random.Range(6f, 16f) * (Random.value < 0.5f ? -1 : 1), Random.Range(-8f, 8f));
                    ghost.raycastTarget = false;
                    break;
                case 1:   // mirrored
                    rt.localScale = new Vector3(-rt.localScale.x, rt.localScale.y, 1);
                    break;
                case 2:   // stretched wrong
                    rt.localScale = new Vector3(rt.localScale.x * Random.Range(1.15f, 1.35f), rt.localScale.y * Random.Range(0.7f, 0.85f), 1);
                    break;
                case 3:   // uncanny colour
                    img.color = Random.value < 0.5f ? new Color(0.75f, 1f, 0.85f) : new Color(1f, 0.8f, 0.95f);
                    break;
                default:  // copies of itself in a neat row
                    for (int i = 1; i <= Random.Range(2, 4); i++)
                    {
                        var c = UI.Img(rt, img.sprite, img.color, "copy");
                        c.RT().Fill();
                        c.RT().anchoredPosition = new Vector2(i * rt.sizeDelta.x * 0.42f, 0);
                        c.raycastTarget = false;
                    }
                    break;
            }
        }

        /// <summary>A label, the way a model that's nearly sure would write it.</summary>
        protected static string Mangle(string label, float chance = -1f)
        {
            if (string.IsNullOrEmpty(label)) return label;
            if (chance < 0) chance = Weirdness * 0.8f;
            if (Day <= 2 || Random.value >= chance) return label;
            int k = Random.Range(0, Day >= 5 ? 4 : 3);
            if (k == 0 && label.Length > 3)
            {
                int i = Random.Range(1, label.Length - 2);                       // two letters swap
                var a = label.ToCharArray(); var t = a[i]; a[i] = a[i + 1]; a[i + 1] = t;
                return new string(a);
            }
            if (k == 1) return label + " " + label.ToLowerInvariant();          // said twice
            if (k == 2 && label.Length > 3) return label.Remove(Random.Range(1, label.Length - 1), 1);   // a letter gone
            return "Bahb";                                                       // Day 5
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

        /// <summary>Tokens the player has right now (saved + earned this game).</summary>
        protected int Wallet => GameState.Tokens + earned;

        /// <summary>Spend tokens during a game (e.g. to keep playing past Bahb's limit).</summary>
        protected void Charge(int n)
        {
            earned -= n;
            UpdateTokens();
            AudioManager.Play("ui_close", 0.6f, 0.8f);
        }

        void UpdateTokens()
        {
            tokenText.text = "x " + (GameState.Tokens + earned);
            statusText.text = earned != 0 ? (earned > 0 ? "+" : "") + earned + " this game" : "";
        }

        /// <summary>Bahb says something in the footer bubble.</summary>
        protected void Say(string text, string mood = null)
        {
            if (bubbleFace != null) bubbleFace.SetFace("bahb_" + GameState.Face(mood ?? Mood));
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

        /// <summary>
        /// Pixel-art items (Resources/Art/Pixel, 40 px) are shown at the largest whole multiple of their size that fits
        /// the image's current box, centred in it, so every art pixel is the same size. Call after placing it and
        /// before <see cref="Artifact"/>. Old smooth sprites are left alone.
        /// </summary>
        protected static void PixelFit(Image img)
        {
            if (img == null || img.sprite == null || img.sprite.texture.filterMode != FilterMode.Point) return;
            var rt = img.rectTransform;
            var parent = rt.parent as RectTransform;
            var r = rt.rect;
            if (parent == null || r.width <= 0 || r.height <= 0) return;
            float sw = img.sprite.rect.width, sh = img.sprite.rect.height;
            int k = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(r.width / sw, r.height / sh)));
            Vector2 c = parent.InverseTransformPoint(rt.TransformPoint(r.center));
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(sw * k, sh * k);
            rt.anchoredPosition = c - parent.rect.center;
        }

        /// <summary>Set an option button's icon, caption and reset its tint.</summary>
        protected static void SetOption(Button b, string item, string caption = null)
        {
            var icon = b.transform.Find("Icon");
            if (icon != null)
            {
                var img = icon.GetComponent<Image>();
                img.sprite = Art.Get("item_" + item);
                PixelFit(img);
            }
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
