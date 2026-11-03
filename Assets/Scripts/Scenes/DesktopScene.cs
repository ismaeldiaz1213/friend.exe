using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The hub. A retro desktop over Bahb's room: game icons, a taskbar with tokens
    /// and a clock, and the PlayPal Chat window where Bahb talks to you between games.
    /// All of Day 1's chat script lives in the coroutines at the bottom of this file.
    /// </summary>
    public class DesktopScene : SceneBase
    {
        struct GameInfo
        {
            public string Id, Label, Icon, Nickname;
            public GameInfo(string id, string label, string icon, string nickname) { Id = id; Label = label; Icon = icon; Nickname = nickname; }
        }

        static readonly GameInfo[] Games =
        {
            new GameInfo("memory", "Memory Flash", "icon_memory", "the memory one"),
            new GameInfo("sound", "What's That Sound?", "icon_sound", "the sound one"),
            new GameInfo("candy", "Find the Candy", "icon_candy", "find the candy"),
            new GameInfo("dog", "Pet Biscuit", "icon_dog", "pet biscuit"),
            new GameInfo("smell", "Smell Swipe", "icon_smell", "smell swipe"),
        };

        static readonly string[] ClockTimes = { "10:02 AM", "11:15 AM", "12:40 PM", "2:05 PM", "3:50 PM", "5:58 PM" };

        [Header("Room")]
        [SerializeField] Image bahb;

        [Header("Desktop icons")]
        [SerializeField] Button computerIcon, binIcon, notesIcon;
        [SerializeField] Button[] gameButtons = new Button[5];
        [SerializeField] Image[] gameIcons = new Image[5];
        [SerializeField] GameObject[] doneMarks = new GameObject[5];

        [Header("Chat window")]
        [SerializeField] Image avatar;
        [SerializeField] RectTransform log, options;
        [SerializeField] Text typing;

        [Header("Taskbar")]
        [SerializeField] Button startButton;
        [SerializeField] Text tokenText, clockText;
        [SerializeField] GameObject startMenu;
        [SerializeField] Clickable startMenuBlocker;
        [SerializeField] Button menuSettings, menuHelp, menuShutDown;

        [Header("Notepad")]
        [SerializeField] GameObject notepad;
        [SerializeField] Button notepadClose;

        bool scriptRunning;
        int chosen = -1;

        // ================================================================ layout (edit-mode safe)

        protected override void Layout()
        {
            UI.Img(stage, Art.Get("bg_bedroom"), null, "Wallpaper (Bahb's room)", false).RT().Fill();
            bahb = UI.Img(stage, Art.Get("bahb_neutral"), null, "Bahb");
            bahb.RT().Place(390, 214, 390, 468);

            var icons = UI.Node(stage, "DesktopIcons");
            icons.Fill();
            computerIcon = DesktopIcon(icons, "My Computer", "icon_computer", 14, 10, out _);
            binIcon = DesktopIcon(icons, "Recycle Bin", "icon_bin", 14, 112, out _);
            notesIcon = DesktopIcon(icons, "notes.txt", "icon_notepad", 14, 214, out _);
            gameButtons = new Button[5];
            gameIcons = new Image[5];
            doneMarks = new GameObject[5];
            for (int i = 0; i < Games.Length; i++)
            {
                gameButtons[i] = DesktopIcon(icons, Games[i].Label, Games[i].Icon, 118, 10 + i * 102, out gameIcons[i]);
                var m = UI.Img(gameButtons[i].transform.parent, Art.Get("icon_token"), null, "DoneMark");
                m.RT().Place(64, 0, 28, 28);
                var ck = UI.Img(m.transform, UI.Check, new Color(0.1f, 0.5f, 0.1f), "Check");
                ck.RT().Fill(7, 7, 7, 7);
                doneMarks[i] = m.gameObject;
                m.gameObject.SetActive(false);
            }

            LayoutChat();
            LayoutTaskbar();
            LayoutNotepad();
            LayoutStartMenu();
        }

        Button DesktopIcon(Transform parent, string label, string icon, float x, float y, out Image img)
        {
            var root = UI.Node(parent, "Icon - " + label);
            root.Place(x, y, 96, 96);
            var hit = UI.Panel(root, new Color(1, 1, 1, 1), "Highlight");
            hit.RT().Fill();
            hit.raycastTarget = true;
            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.ColorTint;
            b.targetGraphic = hit;
            var cb = b.colors;
            cb.normalColor = new Color(1, 1, 1, 0);
            cb.highlightedColor = new Color(0, 0, 0.5f, 0.25f);
            cb.pressedColor = new Color(0, 0, 0.5f, 0.45f);
            cb.selectedColor = new Color(1, 1, 1, 0);
            cb.disabledColor = new Color(1, 1, 1, 0);
            b.colors = cb;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;

            img = UI.Img(root, Art.Get(icon), null, "Icon");
            img.RT().Place(22, 2, 52, 52);
            UI.Label(root, label, 13, new Color(0, 0, 0, 0.7f), TextAnchor.UpperCenter, null, FontStyle.Bold, "Shadow").RT().Place(1, 59, 96, 40);
            UI.Label(root, label, 13, Color.white, TextAnchor.UpperCenter, null, FontStyle.Bold, "Label").RT().Place(0, 58, 96, 40);
            return b;
        }

        void LayoutChat()
        {
            var win = UI.Window(stage, "PlayPal Chat  -  Day 1", out var body, Art.Get("icon_playpal"));
            win.Place(838, 12, 430, 662);

            var head = UI.Bevel(body, UI.Sunken, "Header");
            head.RT().Place(0, 0, 414, 70);
            avatar = UI.Img(head.transform, Art.Get("bahb_neutral"), null, "Avatar");
            avatar.RT().Place(6, 4, 52, 62);
            UI.Label(head.transform, "Bahb", 20, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "Name").RT().Place(66, 8, 300, 28);
            UI.Panel(head.transform, new Color32(26, 170, 42, 255), "OnlineDot").RT().Place(68, 44, 10, 10);
            UI.Label(head.transform, "online", 14, UI.Gray, TextAnchor.UpperLeft, null, FontStyle.Normal, "Status").RT().Place(84, 38, 300, 22);

            // message log: newest at the bottom, oldest clipped off the top
            var box = UI.Bevel(body, UI.Sunken, "Log");
            box.RT().Place(0, 78, 414, 396);
            var mask = UI.Node(box.transform, "Mask");
            mask.Fill(8, 8, 8, 8);
            mask.gameObject.AddComponent<RectMask2D>();
            log = UI.Node(mask, "Lines");
            log.anchorMin = new Vector2(0, 0); log.anchorMax = new Vector2(1, 0); log.pivot = new Vector2(0.5f, 0);
            log.anchoredPosition = Vector2.zero; log.sizeDelta = Vector2.zero;
            var vl = log.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childControlHeight = true; vl.childControlWidth = true;
            vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
            vl.spacing = 8;
            vl.childAlignment = TextAnchor.LowerLeft;
            log.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            typing = UI.Label(body, "", 14, UI.Gray, TextAnchor.MiddleLeft, null, FontStyle.Italic, "TypingIndicator");
            typing.RT().Place(4, 478, 410, 22);

            options = UI.Node(body, "ReplyOptions");
            options.Place(0, 504, 414, 110);
        }

        void LayoutTaskbar()
        {
            var bar = UI.Bevel(stage, UI.Raised, "Taskbar");
            bar.RT().Place(-4, 682, 1288, 42);
            bar.raycastTarget = true;

            startButton = UI.Button(bar.transform, null, null, 16, FontStyle.Normal, "StartButton");
            startButton.RT().Place(8, 5, 100, 32);
            UI.Img(startButton.transform, Art.Get("icon_playpal"), null, "Icon").RT().Place(6, 4, 24, 24);
            UI.Label(startButton.transform, "Start", 17, UI.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold, "Label").RT().Place(36, 0, 60, 32);

            var task = UI.Bevel(bar.transform, UI.SunkenGray, "TaskButton");
            task.RT().Place(116, 5, 220, 32);
            UI.Img(task.transform, Art.Get("icon_playpal"), null, "Icon").RT().Place(6, 4, 24, 24);
            UI.Label(task.transform, "PlayPal Chat - Bahb", 14, UI.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold, "Label").RT().Place(36, 0, 180, 32);

            var tray = UI.Bevel(bar.transform, UI.Sunken, "Tray");
            tray.RT().Place(1056, 5, 220, 32);
            UI.Img(tray.transform, Art.Get("icon_token"), null, "TokenIcon").RT().Place(8, 4, 24, 24);
            tokenText = UI.Label(tray.transform, "x 0", 15, UI.Ink, TextAnchor.MiddleLeft, null, FontStyle.Bold, "Tokens");
            tokenText.RT().Place(36, 0, 80, 32);
            clockText = UI.Label(tray.transform, "10:02 AM", 15, UI.Ink, TextAnchor.MiddleRight, null, FontStyle.Normal, "Clock");
            clockText.RT().Place(100, 0, 110, 32);
        }

        void LayoutStartMenu()
        {
            var root = UI.Node(stage, "StartMenu");
            root.Fill();
            startMenu = root.gameObject;
            var blk = UI.Blocker(root, 0f);
            startMenuBlocker = blk.gameObject.AddComponent<Clickable>();

            var menu = UI.Bevel(root, UI.Raised, "Menu");
            menu.raycastTarget = true;
            menu.RT().Place(4, 470, 240, 214);
            var side = UI.Img(menu.transform, UI.TitleGradient, null, "SideBanner", false);
            side.RT().Place(6, 6, 34, 202);
            var sideText = UI.Label(side.transform, "P\nl\na\ny\nP\na\nl", 15, Color.white, TextAnchor.LowerCenter, null, FontStyle.Bold, "Label");
            sideText.lineSpacing = 0.85f;
            sideText.RT().Fill(0, 4, 0, 6);

            menuSettings = MenuItem(menu.transform, "Settings...", 10);
            menuHelp = MenuItem(menu.transform, "Help", 60);
            menuShutDown = MenuItem(menu.transform, "Shut Down...", 150);
            startMenu.SetActive(false);
        }

        Button MenuItem(Transform menu, string label, float y)
        {
            var b = UI.Button(menu, label, null, 16, FontStyle.Normal, "Item " + label);
            b.RT().Place(46, y, 186, 44);
            var img = (Image)b.targetGraphic;
            img.sprite = UI.White;
            img.type = Image.Type.Simple;
            img.color = UI.Face;
            b.transition = Selectable.Transition.ColorTint;
            var cb = b.colors;
            cb.highlightedColor = new Color(0.55f, 0.6f, 1f);
            cb.pressedColor = new Color(0.4f, 0.45f, 0.9f);
            b.colors = cb;
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            t.RT().Fill(12, 2, 4, 2);
            return b;
        }

        void LayoutNotepad()
        {
            var root = UI.Node(stage, "NotepadPanel");
            root.Fill();
            notepad = root.gameObject;
            var win = UI.Window(root, "notes.txt - Notepad", out var body, out notepadClose, true, Art.Get("icon_notepad"));
            win.Place(250, 110, 470, 380);
            var paper = UI.Bevel(body, UI.Sunken, "Paper");
            paper.RT().Fill();
            UI.Label(paper.transform,
                "bahb - bedtime 8:30\n" +
                "no candy after dinner\n" +
                "walk biscuit (4pm)\n" +
                "playpal - 10 tokens/day\n" +
                "\n" +
                "smile at dinner\n" +
                "smile at dinner\n",
                17, UI.Ink, TextAnchor.UpperLeft, Fonts.Mono, FontStyle.Normal, "Contents").RT().Fill(12, 10, 12, 10);
            notepad.SetActive(false);
        }

        // ================================================================ runtime

        protected override void Begin()
        {
            var am = AudioManager.I;
            am.SetMuffled(false);
            am.StopAmbience();
            am.PlayMusic("music_theme");
            am.SetComputerHum(true, 0.45f);

            UI.Clear(log);
            foreach (var l in GameState.ChatLog) AddLine(l.Who, l.Text, false);

            UI.On(computerIcon, () => UI.MessageBox(stage, "My Computer", "3½ Floppy (A:)\nBAHB (C:)\nFAMILY (D:)  -  access denied"));
            UI.On(binIcon, () => UI.MessageBox(stage, "Recycle Bin", "The Recycle Bin is empty."));
            UI.On(notesIcon, () => UI.Show(this, notepad));
            UI.On(notepadClose, () => UI.Hide(notepad));
            for (int i = 0; i < Games.Length; i++)
            {
                string id = Games[i].Id;
                UI.On(gameButtons[i], () => OpenGame(id));
            }

            UI.On(startButton, () => { startMenu.SetActive(!startMenu.activeSelf); startMenu.transform.SetAsLastSibling(); });
            if (startMenuBlocker == null)   // safety net if the scene was edited/baked without it
            {
                var blk = startMenu.transform.Find("Blocker");
                if (blk != null) startMenuBlocker = blk.gameObject.AddComponent<Clickable>();
            }
            if (startMenuBlocker != null) startMenuBlocker.onClick.AddListener(() => startMenu.SetActive(false));
            UI.On(menuSettings, () => { startMenu.SetActive(false); Overlay.I.OpenSettings(); });
            UI.On(menuHelp, () =>
            {
                startMenu.SetActive(false);
                UI.MessageBox(stage, "PlayPal Help", "Click a game on the desktop to play with Bahb.\nWinning earns tokens.\n\nEsc pauses the game.");
            });
            UI.On(menuShutDown, () =>
            {
                startMenu.SetActive(false);
                UI.MessageBox(stage, "Shut Down PlayPal", "Bahb is still connected.\n\nReturn to the title screen? (Your progress is saved.)",
                    ("Yes", () => { GameState.Save(); Scenes.Go(Scenes.Title); }), ("No", null));
            });

            Refresh();
            StartCoroutine(Idle(bahb.RT()));
            StartCoroutine(Script());
        }

        void Refresh()
        {
            tokenText.text = "x " + GameState.Tokens;
            clockText.text = ClockTimes[Mathf.Clamp(GameState.Completed.Count, 0, ClockTimes.Length - 1)];
            for (int i = 0; i < Games.Length; i++)
            {
                bool done = GameState.IsDone(Games[i].Id);
                bool locked = !GameState.IntroChatDone;
                gameIcons[i].color = locked ? new Color(1, 1, 1, 0.45f) : done ? new Color(0.75f, 0.75f, 0.75f, 1) : Color.white;
                doneMarks[i].SetActive(done);
            }
        }

        void OpenGame(string id)
        {
            if (!GameState.IntroChatDone || scriptRunning)
            {
                UI.MessageBox(stage, "PlayPal", "Bahb is still talking to you!");
                return;
            }
            if (GameState.IsDone(id))
            {
                UI.MessageBox(stage, "PlayPal", "You already played this one with Bahb today.");
                return;
            }
            AudioManager.Play("ui_open");
            Scenes.Go(Scenes.ForGame(id));
        }

        // ================================================================ chat helpers

        void AddLine(string who, string text, bool record = true)
        {
            if (record) GameState.Log(who, text);
            if (who == "bahb")
                UI.Label(log, "<b><color=#2050c0>Bahb:</color></b> " + text, 19, UI.Ink, TextAnchor.UpperLeft, Fonts.Kid, FontStyle.Normal, "Line");
            else if (who == "pal")
                UI.Label(log, "<color=#a02030>PlayPal:</color> " + text, 16, UI.Ink, TextAnchor.UpperLeft, Fonts.UIBold, FontStyle.Normal, "Line");
            else
                UI.Label(log, text, 14, new Color(0.45f, 0.45f, 0.45f), TextAnchor.UpperCenter, null, FontStyle.Italic, "Line");
            while (log.childCount > 24) DestroyImmediate(log.GetChild(0).gameObject);
        }

        IEnumerator Bahb(string text, string mood = "neutral")
        {
            typing.text = "Bahb is typing...";
            float wait = Mathf.Clamp(0.45f + text.Length * 0.035f, 0.6f, 2.0f);
            // you can hear him typing
            for (float t = 0; t < wait; t += 0.11f)
            {
                if (Random.value < 0.75f) AudioManager.Play("key", 0.18f, Random.Range(1.1f, 1.3f));
                yield return new WaitForSeconds(0.11f);
            }
            typing.text = "";
            SetMood(mood);
            AddLine("bahb", text);
            AudioManager.Play("notify", 0.6f);
            yield return new WaitForSeconds(0.35f);
        }

        void Sys(string text) => AddLine("sys", text);

        void SetMood(string mood)
        {
            var s = Art.Get("bahb_" + mood);
            bahb.sprite = s;
            avatar.sprite = s;
        }

        /// <summary>Show reply buttons; sets <see cref="chosen"/> and echoes the reply as PlayPal.</summary>
        IEnumerator Choose(params string[] replies)
        {
            chosen = -1;
            UI.Clear(options);
            for (int i = 0; i < replies.Length; i++)
            {
                int k = i;
                var b = UI.Button(options, replies[i], () => chosen = k, 16, FontStyle.Normal, "Reply " + (i + 1));
                b.RT().Place(0, i * 46, 414, 40);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.MiddleLeft;
                t.RT().Fill(14, 2, 8, 2);
            }
            AudioManager.Play("ui_open", 0.4f);
            while (chosen < 0) yield return null;
            UI.Clear(options);
            AddLine("pal", replies[chosen]);
            AudioManager.Play("msg_pop", 0.5f, 1.3f);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        IEnumerator Idle(RectTransform rt)
        {
            var p = rt.anchoredPosition;
            while (true)
            {
                rt.anchoredPosition = p + new Vector2(0, Mathf.Sin(Time.time * 1.8f) * 3f);
                yield return null;
            }
        }

        // ================================================================ Day 1 script

        IEnumerator Script()
        {
            scriptRunning = true;
            yield return Wait(0.6f);

            if (!GameState.IntroChatDone)
            {
                yield return Intro();
            }
            else if (!string.IsNullOrEmpty(GameState.LastCompleted))
            {
                string id = GameState.LastCompleted;
                GameState.LastCompleted = null;
                Refresh();
                AudioManager.Play("token", 0.7f);
                yield return Reaction(id);
                yield return Interjection(GameState.Completed.Count);
                if (GameState.Completed.Count < GameState.GameIds.Length)
                    yield return PlaySomethingElse();
            }
            else if (GameState.ChatLog.Count > 0)
            {
                Sys("- reconnected -");
            }

            if (GameState.Completed.Count >= GameState.GameIds.Length)
            {
                yield return DinnerTime();
                yield break;
            }

            scriptRunning = false;
            Refresh();
        }

        IEnumerator Intro()
        {
            Sys("- PlayPal connected to BAHB -");
            yield return Wait(1.2f);
            yield return Bahb("hi??");
            yield return Bahb("is this working");
            yield return Choose("Hi Bahb! I'm PlayPal.", "Hello, Bahb.");
            yield return Bahb("whoa", "happy");
            yield return Bahb("mom said ur gonna be my friend for the summer", "happy");
            yield return Choose("I am!", "That's right.");
            yield return Bahb("cool");
            yield return Bahb("i have games on here. we can play all of them");
            yield return Bahb("u pick", "happy");
            Sys("Click a game on the desktop to play with Bahb.");
            GameState.IntroChatDone = true;
            GameState.Save();
        }

        IEnumerator Reaction(string id)
        {
            bool good = GameState.LastMax == 0 || GameState.LastScore >= GameState.LastMax * 0.6f;
            switch (id)
            {
                case "memory":
                    if (good)
                    {
                        yield return Bahb("ur really good at remembering stuff", "happy");
                        yield return Bahb("i forget stuff all the time. dad says i would forget my head");
                    }
                    else yield return Bahb("its ok i forget stuff too");
                    yield return Bahb("did u see my drawing");
                    yield return Choose("I did. I liked it.", "I'll remember it.");
                    yield return Bahb(":)", "happy");
                    break;
                case "sound":
                    yield return Bahb("the cat one was so funny", "happy");
                    yield return Bahb("was the laughing one u?");
                    yield return Choose("No.", "Maybe.");
                    yield return Bahb(chosen == 0 ? "oh" : "lol", chosen == 0 ? "neutral" : "happy");
                    break;
                case "candy":
                    yield return Bahb("u always find it first");
                    yield return Bahb("my eyes still feel kinda weird", "unsure");
                    break;
                case "dog":
                    yield return Bahb("BISCUIT!!!", "happy");
                    yield return Bahb("hes my dog. hes the best dog");
                    yield return Bahb("he was hiding under my bed all morning. idk why");
                    yield return Choose("Maybe he was tired.", "He likes me now.");
                    yield return Bahb(chosen == 0 ? "yeah probably" : "yeah he does!!", chosen == 0 ? "neutral" : "happy");
                    break;
                case "smell":
                    yield return Bahb("ew the sock", "unsure");
                    if (GameState.Flags.Contains("biscuit_bad"))
                    {
                        yield return Bahb("biscuit doesnt smell bad tho");
                        yield return Bahb("hes just a dog");
                    }
                    else yield return Bahb("biscuit smells like popcorn kinda", "happy");
                    break;
            }
        }

        IEnumerator Interjection(int done)
        {
            switch (done)
            {
                case 2:
                    yield return Wait(0.8f);
                    yield return Bahb("hey playpal");
                    yield return Bahb("can u see me?");
                    yield return Choose("No.", "Only a little.");
                    yield return Bahb(chosen == 0 ? "ok" : "lol ok", chosen == 0 ? "neutral" : "unsure");
                    yield return Bahb("i'm waving");
                    break;
                case 3:
                    yield return Wait(0.8f);
                    yield return Bahb("mom and dad are working downstairs");
                    yield return Bahb("they work on the computer too. like all day now");
                    yield return Choose("That sounds nice.", "What do they do?");
                    yield return Bahb(chosen == 0 ? "i guess" : "idk. they dont really say");
                    break;
            }
        }

        /// <summary>Bahb asks to play another game, usually naming one you haven't played.</summary>
        IEnumerator PlaySomethingElse()
        {
            var left = new List<GameInfo>();
            foreach (var g in Games) if (!GameState.IsDone(g.Id)) left.Add(g);
            var pick = left[Random.Range(0, left.Count)];

            switch (GameState.Completed.Count)
            {
                case 1:
                    yield return Bahb("ok what do u wanna play next");
                    yield return Bahb("ooh do " + pick.Nickname + "!!", "happy");
                    break;
                case 2:
                    yield return Bahb("lets play another one", "happy");
                    break;
                case 3:
                    yield return Bahb("can we do " + pick.Nickname + " next?");
                    break;
                default:
                    yield return Bahb("ok one more game then dinner");
                    yield return Bahb("we have to do " + pick.Nickname + "!! its the last one", "happy");
                    break;
            }
            Sys("Pick another game on the desktop.");
        }

        IEnumerator DinnerTime()
        {
            yield return Wait(1.2f);
            yield return Bahb("MOM IS CALLING ME", "unsure");
            yield return Bahb("i have to go eat dinner");
            yield return Bahb("do u eat dinner?");
            yield return Choose("No. But I'll be here.", "I'll be right here.");
            yield return Bahb("ok :)", "happy");
            yield return Bahb("bye playpal");
            yield return Wait(0.8f);
            Sys("- BAHB has disconnected -");
            AudioManager.Play("ui_error", 0.6f);
            bahb.enabled = false;
            yield return Wait(2.0f);
            GameState.Save();
            Scenes.Go(Scenes.Dinner);
        }
    }
}
