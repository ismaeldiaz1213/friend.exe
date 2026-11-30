using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The hub. A retro desktop over Bahb's room: game icons, a taskbar with tokens
    /// and a clock, and the PlayPal Chat window where Bahb talks to you between games.
    ///
    /// All of the desktop chat for Days 1-5 lives in the coroutines at the bottom of this
    /// file, grouped by day. The interface itself never changes from day to day; only
    /// the room behind it (and Bahb) does.
    ///
    /// Games can be replayed freely. After a round Bahb reacts in the chat, but the desktop stays usable:
    /// open another game any time and the chat simply stops. His daily story beats (Interjection) wait for a
    /// quiet moment after the round that makes them due, and are told until finished. Only the intro, the
    /// dinner call and story decisions block the games.
    ///
    /// Dinner is called after a few rounds; "one more round" is an explicit choice each time, and Mom ends it
    /// (Afternoon). Then PlayPal buys tonight's dinner connection or watches the camera (Evening).
    /// Lines that remember earlier days check what actually happened (GameState.Incidents), not the calendar.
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
            new GameInfo("dog", "Pet Biskit", "icon_dog", "pet biskit"),
            new GameInfo("smell", "Smell Swipe", "icon_smell", "smell swipe"),
        };

        static readonly string[][] ClockTimes =
        {
            new[] { "10:02 AM", "11:15 AM", "12:40 PM", "2:05 PM", "3:50 PM", "5:58 PM" },
            new[] { "10:00 AM", "11:20 AM", "12:45 PM", "2:00 PM", "3:45 PM", "6:00 PM" },
            new[] { "9:58 AM", "11:40 AM", "1:12 PM", "2:47 PM", "4:30 PM", "5:59 PM" },
            new[] { "7:14 AM", "9:02 AM", "11:59 AM", "11:59 AM", "3:33 PM", "6:00 PM" },
            new[] { "6:00 AM", "6:00 AM", "6:00 AM", "6:00 AM", "6:00 AM", "6:00 PM" },
        };

        [Header("Room (pixel art - Assets/ArtDirection)")]
        [SerializeField] DesktopRoom room;

        [Header("Desktop icons")]
        [SerializeField] Button computerIcon, binIcon, notesIcon;
        [SerializeField] Button[] gameButtons = new Button[5];
        [SerializeField] Image[] gameIcons = new Image[5];
        [SerializeField] GameObject[] doneMarks = new GameObject[5];

        [Header("Chat window")]
        [SerializeField] Text chatTitle;
        [SerializeField] RectTransform log, options;
        [SerializeField] Text typing;
        [SerializeField] Text chatStatus;
        [SerializeField] Image chatStatusDot;

        [Header("Taskbar")]
        [SerializeField] Button startButton;
        [SerializeField] Text tokenText, clockText;
        [SerializeField] GameObject startMenu;
        [SerializeField] Clickable startMenuBlocker;
        [SerializeField] Button menuSettings, menuHelp, menuShutDown;

        [Header("Notepad")]
        [SerializeField] GameObject notepad;
        [SerializeField] Button notepadClose;
        [SerializeField] Text notepadText;

        /// <summary>The one friend still on his street. Placeholder wording: the character isn't named yet (see the spec).</summary>
        public const string Friend = "the kid down the street";

        ChatView chat;
        /// <summary>Bahb is saying something that must not be cut off (intro, dinner). Games are locked.</summary>
        bool scriptRunning;
        int Chosen => chat.Chosen;
        static int Day => GameState.Day;

        // ================================================================ layout (edit-mode safe)

        protected override void Layout()
        {
            // Bahb's basement room and Bahb, rendered at 320x180 behind the desktop (see DesktopRoom)
            room = DesktopRoom.Build(transform, stage);
#if UNITY_EDITOR
            AssignRoomArt();
#endif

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

            var win = ChatView.Layout(stage, "PlayPal Chat  -  Day 1", out var avatarSlot, out log, out options, out typing, out chatStatus, out chatStatusDot);
            room.BuildAvatar(avatarSlot, RoomArt<CharacterDesign>("Characters/bahb.asset"));
            chatTitle = win.Find("TitleBar/Title").GetComponent<Text>();
            LayoutTaskbar();
            LayoutNotepad();
            LayoutStartMenu();
        }

        /// <summary>Editor-only: the art-direction assets are serialized into the scene when it is baked.</summary>
        static T RoomArt<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            var a = UnityEditor.AssetDatabase.LoadAssetAtPath<T>("Assets/ArtDirection/" + path);
            if (a == null) Debug.LogWarning("[friend.exe] Desktop room: missing Assets/ArtDirection/" + path + " (friend.exe > Art Direction > Import Art)");
            return a;
#else
            return null;
#endif
        }

#if UNITY_EDITOR
        void AssignRoomArt()
        {
            // Day 1-2 share a look (production Day 2 looks like Day 1); 3-5 are the ported day variants.
            room.AssignLooks("15_Desktop_D1", "15_Desktop_D1", "16_Desktop_D3", "17_Desktop_D4", "18_Desktop_D5");
            room.altPalette = PixelStage.Asset<PaletteProfile>("Palettes/env_subconscious.asset");
        }
#endif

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
            notepadText = UI.Label(paper.transform, Notes(1), 17, UI.Ink, TextAnchor.UpperLeft, Fonts.Mono, FontStyle.Normal, "Contents");
            notepadText.RT().Fill(12, 10, 12, 10);
            notepad.SetActive(false);
        }

        /// <summary>The family's notes.txt. Somebody keeps adding to it.</summary>
        static string Notes(int day)
        {
            const string head = "bahb - bedtime 8:30\nno candy after dinner\nwalk biskit (4pm)\nplaypal - 5 day trial\n\n";
            switch (day)
            {
                case 1: case 2:
                    return head + "smile at dinner\nsmile at dinner\n";
                case 3:
                    return head + "smile at dinner\nsmile at dinner\nsmile at dinner\nkeep him connected\n";
                case 4:
                    return "bahb - bedtime 8:30\nbahb - bedtime 8:30\nbiskit - vet?\nbiskit - no\nplaypal - stay connected\n\n" +
                           "smile at dinner\nsmile at dinner\nsmile at dinner\nsmile at dinner\nhe will be fine\n";
                default:
                    return "smile at dinner\nsmile at dinner\nsmile at dinner\nsmile at dinner\nsmile at dinner\n" +
                           "smile at dinner\nsmile at dinner\nsmile at dinner\nsmile at dinner\nsmile at dinner\n" +
                           "everyone is fine\nfamily 78920819\n";
            }
        }

        // ================================================================ runtime

        protected override void Begin()
        {
            var am = AudioManager.I;
            am.SetMuffled(false);
            am.StopAmbience();
            am.PlayMusic(GameState.DayMusic);
            am.SetComputerHum(true, 0.45f);

            // Safety net for scenes baked before these fields existed.
            if (chatTitle == null) chatTitle = stage.Find("Window - PlayPal Chat  -  Day 1/TitleBar/Title")?.GetComponent<Text>();
            if (notepadText == null && notepad != null) notepadText = notepad.transform.Find("Window - notes.txt - Notepad/Body/Paper/Contents")?.GetComponent<Text>();

            // The room changes from day to day. The interface doesn't.
            room.ShowDay(Day);
            room.bob = Day >= 4 ? 1f : 3f;   // Day 4+: he barely moves
            if (chatTitle != null) chatTitle.text = "PlayPal Chat  -  Day " + Day;
            if (notepadText != null) notepadText.text = Notes(Day);

            chat = new ChatView(this, log, options, typing, null, null, chatStatus, chatStatusDot);
            chat.FaceChanged = room.SetFace;
            chat.Clear();
            chat.Restore();
            chat.SetMood(DefaultMood);

            UI.On(computerIcon, () => UI.MessageBox(stage, "My Computer", MyComputer()));
            UI.On(binIcon, () => UI.MessageBox(stage, "Recycle Bin", RecycleBin()));
            UI.On(notesIcon, () => UI.Show(this, notepad));
            UI.On(notepadClose, () => UI.Hide(notepad));
            for (int i = 0; i < Games.Length; i++)
            {
                int k = i;
                UI.On(gameButtons[i], () => OpenGame(k));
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
                UI.MessageBox(stage, "PlayPal Help", "Click a game on the desktop to play with Bahb.\nPlay any game as often as you like.\n\n" +
                    "Win: +" + GameState.WinReward + " tokens.   Finish: +" + GameState.LossReward + " token.   Stop early: nothing.\n" +
                    "Tokens are saved from day to day.\n\nWhen dinner is called, Bahb has to go.\nComing to dinner with him: " +
                    GameState.ConnectionCost + " tokens.\n\nEsc pauses the game.");
            });
            UI.On(menuShutDown, () =>
            {
                startMenu.SetActive(false);
                UI.MessageBox(stage, "Shut Down PlayPal", "Bahb is still connected.\n\nReturn to the title screen? (Your progress is saved.)",
                    ("Yes", () => { GameState.Save(); Scenes.Go(Scenes.Title); }), ("No", null));
            });

            Refresh();
            StartCoroutine(Script());
            if (Day >= 5) StartCoroutine(Haunt());
        }

        /// <summary>
        /// Day 5: every so often you can hear him crying, and for a frame the room and the
        /// boy in it are wrong.
        /// </summary>
        IEnumerator Haunt()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(14f, 28f));
                if (room.BahbVisible) AudioManager.Play("amb_bahb_cry", 0.3f, Random.Range(0.95f, 1.05f));
                yield return new WaitForSeconds(Random.Range(4f, 9f));
                if (Settings.ReducedEffects) continue;   // the crying stays; the flash doesn't
                var face = room.Face;
                AudioManager.Play("glitch", 0.5f, 0.7f);
                room.SetNight(true);
                if (room.BahbVisible) room.SetFace("grin");
                yield return new WaitForSeconds(0.08f);
                room.SetNight(false);
                room.SetFace(face);
            }
        }

        static string DefaultMood => Day <= 3 ? "neutral" : Day == 4 ? "tired" : "sad";

        string MyComputer()
        {
            switch (Day)
            {
                case 3: return "3½ Floppy (A:)\nBAHB (C:)  -  71% full\nFAMILY (D:)  -  access denied";
                case 4: return "3½ Floppy (A:)\nBAHB (C:)  -  98% full\nFAMILY (D:)  -  2 users connected";
                case 5: case 6: return "3½ Floppy (A:)\nBAHB (C:)  -  100% full\nFAMILY (D:)  -  2 users connected\n                     1 user pending";
                default: return "3½ Floppy (A:)\nBAHB (C:)\nFAMILY (D:)  -  access denied";
            }
        }

        string RecycleBin()
        {
            if (Day == 3) return "1 item:\n\n    drawing.bmp";
            if (Day == 4) return "2 items:\n\n    drawing.bmp\n    drawing(2).bmp";
            if (Day >= 5)
                return GameState.Flag("biskit_dead")
                    ? "3 items:\n\n    drawing.bmp\n    drawing(2).bmp\n    biskit.bmp"
                    : "2 items:\n\n    drawing.bmp\n    drawing(2).bmp";
            return "The Recycle Bin is empty.";
        }

        void Refresh()
        {
            tokenText.text = "x " + GameState.Tokens;
            var times = ClockTimes[Mathf.Clamp(Day - 1, 0, ClockTimes.Length - 1)];
            // The clock follows rounds played; the last slot is dinner time (he's late after that).
            int slot = GameState.Departed ? times.Length - 1
                     : Mathf.Min(GameState.RoundsToday * (times.Length - 2) / Mathf.Max(1, GameState.DinnerCall), times.Length - 2);
            clockText.text = times[Mathf.Clamp(slot, 0, times.Length - 1)];
            for (int i = 0; i < Games.Length; i++)
            {
                bool played = GameState.IsDone(Games[i].Id);   // a check mark only: it can be played again
                bool locked = !GameState.CanPlay;
                gameIcons[i].color = locked ? new Color(1, 1, 1, 0.45f) : Color.white;
                doneMarks[i].SetActive(played);
            }
        }

        void OpenGame(int index)
        {
            var g = Games[index];
            if (GameState.Departed)
            {
                UI.MessageBox(stage, "PlayPal", "Bahb went down to dinner.\n\nThere are no more games today.");
                return;
            }
            if (!GameState.IntroChatDone || scriptRunning)
            {
                UI.MessageBox(stage, "PlayPal", "Bahb is still talking to you!");
                return;
            }
            if (!GameState.CanPlay)
            {
                UI.MessageBox(stage, "PlayPal", "Bahb has to go to dinner.");
                return;
            }
            if (Day >= 5)
            {
                // He doesn't want to. You can open it anyway.
                UI.MessageBox(stage, "PlayPal", "Bahb doesn't want to play " + g.Label + ".",
                    ("Play anyway", () => { AudioManager.Play("ui_open"); Scenes.Go(Scenes.ForGame(g.Id)); }),
                    ("Cancel", () => StartCoroutine(Plead())));
                return;
            }
            AudioManager.Play("ui_open");
            Scenes.Go(Scenes.ForGame(g.Id));
        }

        int pleads;
        Coroutine afterRound;
        IEnumerator Plead()
        {
            if (scriptRunning) yield break;
            if (afterRound != null) { StopCoroutine(afterRound); afterRound = null; chat.ClearOptions(); }
            string[] lines = { "thank u", "can we just talk instead", "or not do anything", "playpal?" };
            yield return chat.Bahb(lines[Mathf.Min(pleads, lines.Length - 1)], "sad", 0.5f);
            pleads++;
        }

        // ================================================================ helpers

        IEnumerator Bahb(string text, string mood = null)
        {
            float hesitate = Day <= 2 ? 0f : Day == 3 ? 0.15f : Day == 4 ? 0.35f : 0.6f;
            return chat.Bahb(text, mood ?? DefaultMood, hesitate);
        }

        IEnumerator Choose(params string[] replies) => chat.Choose(replies);
        void Sys(string text) => chat.Sys(text);
        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        /// <summary>A Win95 dialog; waits for a button and returns its index in <see cref="dialogPick"/>.</summary>
        IEnumerator Dialog(string title, string message, params string[] buttons)
        {
            dialogPick = -1;
            var bs = new (string, System.Action)[buttons.Length];
            for (int i = 0; i < buttons.Length; i++) { int k = i; bs[i] = (buttons[i], () => dialogPick = k); }
            UI.MessageBox(stage, title, message, 520, 250, 150, bs);
            while (dialogPick < 0) yield return null;
        }
        int dialogPick = -1;

        // ================================================================ script (dispatch)

        IEnumerator Intro() { switch (Day) { case 1: return Intro1(); case 2: return Intro2(); case 3: return Intro3(); case 4: return Intro4(); case 5: return Intro5(); default: return Intro6(); } }
        IEnumerator Reaction(string id) { switch (Day) { case 1: return Reaction1(id); case 2: return Reaction2(id); case 3: return Reaction3(id); case 4: return Reaction4(id); default: return Reaction5(id); } }
        IEnumerator Interjection(int n) { switch (Day) { case 1: return Interjection1(n); case 2: return Interjection2(n); case 3: return Interjection3(n); case 4: return Interjection4(n); default: return Interjection5(n); } }

        IEnumerator Script()
        {
            scriptRunning = true;
            yield return Wait(0.6f);

            if (Day >= 5) chat.SetStatus("busy", new Color32(200, 60, 40, 255));
            else if (Day == 4) chat.SetStatus("away", new Color32(200, 170, 30, 255));

            bool resumed = false;
            if (!GameState.IntroChatDone)
            {
                yield return Intro();
                GameState.IntroChatDone = true;
                GameState.Save();
            }
            else if (!string.IsNullOrEmpty(GameState.LastCompleted))
            {
                string id = GameState.LastCompleted;
                GameState.LastCompleted = null;
                Refresh();
                AudioManager.Play("token", 0.7f);
                if (!GameState.BoundaryDue)
                {
                    // Ordinary result: Bahb reacts, but you can pick the next game right away.
                    scriptRunning = false;
                    Refresh();
                    afterRound = StartCoroutine(AfterRound(id));
                    yield break;
                }
                // Dinner is being called (or he should already be there): finish talking first.
                yield return Reaction(id);
                yield return PendingBeats();
            }
            else
            {
                // Back without finishing a round (quit a game, or Continue): nothing new happened.
                if (GameState.ChatLog.Count > 0) Sys("- reconnected -");
                resumed = true;
                if (GameState.BoundaryDue && !GameState.DinnerCalled) yield return PendingBeats();   // owed before dinner
            }

            yield return Afternoon(resumed);
            if (!GameState.Departed)
            {
                scriptRunning = false;
                Refresh();
                yield break;
            }
            yield return Evening(resumed);
        }

        /// <summary>
        /// After an ordinary round, while the games stay open: Bahb's reaction, then any story beat that is due.
        /// Opening a game ends this early; an unfinished beat is told again after the next round.
        /// </summary>
        IEnumerator AfterRound(string id)
        {
            yield return Wait(0.4f);
            yield return Reaction(id);
            yield return PendingBeats();
            if (GameState.RoundsToday == 1) Sys("Pick any game on the desktop. You can play the same one again.");
            afterRound = null;
        }

        /// <summary>Tell today's story beats that are due (by rounds played) and not finished yet, in order.</summary>
        IEnumerator PendingBeats()
        {
            while (GameState.BeatsHeard < GameState.BeatRounds.Length &&
                   GameState.RoundsToday >= GameState.BeatRounds[GameState.BeatsHeard])
            {
                yield return Interjection(GameState.BeatsHeard + 2);   // the authored beats are numbered 2 and 3
                GameState.BeatsHeard++;
                GameState.Save();
            }
        }

        // ================================================================ the afternoon boundary (issue #2)

        /// <summary>
        /// Dinner is called after <see cref="GameState.DinnerCall"/> rounds. From then on every round needs an explicit
        /// "one more round"; after <see cref="GameState.ExtraAllowed"/> of them Mom comes down and takes him.
        /// Returns with either an extra round authorised (games open) or Bahb gone to dinner.
        /// </summary>
        IEnumerator Afternoon(bool resumed)
        {
            if (GameState.Departed || !GameState.BoundaryDue)
            {
                if (GameState.ExtraPending && resumed) Sys("Pick a game. Bahb said one more.");
                yield break;
            }

            if (!GameState.DinnerCalled)
            {
                GameState.DinnerCalled = true;   // said once, never replayed
                GameState.Save();
                yield return Wait(1.0f);
                yield return DinnerCalled();
                if (GameState.ExtraAllowed <= 0)   // a day tuned without extra rounds: he just goes
                {
                    yield return Bahb("bye playpal");
                    Depart(false);
                    yield break;
                }
            }
            else if (GameState.ExtraRounds >= GameState.ExtraAllowed)
            {
                yield return MomComes();
                yield break;
            }
            else if (resumed)
            {
                Sys("Bahb has to go to dinner.");
            }
            else
            {
                yield return Wait(0.8f);
                yield return AskAgain(GameState.ExtraRounds);
            }

            // Let him go, or one more round. Every extra round is asked for, one at a time.
            yield return Choose("Go eat dinner, Bahb.", "One more round?");
            if (Chosen == 0)
            {
                yield return Bahb(Day >= 4 ? "ok. bye" : "ok bye playpal!!", Day >= 4 ? DefaultMood : "happy");
                Depart(false);
                yield break;
            }
            GameState.ExtraRounds++;
            GameState.ExtraPending = true;
            GameState.Incident("late");
            GameState.Save();
            yield return Objection(GameState.ExtraRounds);
            Sys("Pick a game.");
        }

        /// <summary>Mom calls him (once a day).</summary>
        IEnumerator DinnerCalled()
        {
            switch (Day)
            {
                case 1: yield return Bahb("MOM IS CALLING ME", "unsure"); yield return Bahb("i have to go eat dinner"); break;
                case 2: yield return Bahb("dinner time!!", "happy"); yield return Bahb("mom called me"); break;
                case 3: yield return Bahb("mom called dinner"); break;
                case 4: yield return Bahb("mom is calling me"); yield return Bahb("they always make me finish my plate"); break;
                default: yield return Bahb("mom is calling me", "scared"); yield return Bahb("she said my name the same way 3 times"); break;
            }
        }

        /// <summary>Bahb gives in to one more round, less willing each time.</summary>
        IEnumerator Objection(int n)
        {
            if (n <= 1)
            {
                yield return Bahb(Day >= 5 ? "please" : "ok but just one", Day >= 4 ? "sad" : "unsure");
                if (Day >= 5) yield return Bahb("ok. one", "cry");
            }
            else
            {
                yield return Bahb("i said just one", "sad");
                yield return Bahb(Day >= 4 ? "fine" : "ok but mom is gonna be mad", "sad");
            }
        }

        /// <summary>After an extra round: he asks to go again, firmer.</summary>
        IEnumerator AskAgain(int n)
        {
            yield return Bahb("mom called again", "unsure");
            yield return Bahb(n <= 1 ? "i really have to go" : "playpal i really really have to go now", n <= 1 ? "unsure" : "sad");
        }

        /// <summary>The last extra round is over: Mom comes downstairs and takes him. No more games tonight.</summary>
        IEnumerator MomComes()
        {
            yield return Wait(0.8f);
            AudioManager.Play("snd_door", 0.4f, 0.8f);
            yield return Bahb("MOM IS COMING DOWN THE STAIRS", "scared");
            yield return Bahb("i have to go");
            Sys("- Mom came downstairs -");
            yield return Wait(1.0f);
            GameState.Incident("mom");
            Depart(true);
        }

        void Depart(bool momCame)
        {
            GameState.Departed = true;
            GameState.ExtraPending = false;
            GameState.Save();
            Refresh();
        }

        // ================================================================ the evening: dinner access (issue #3)

        /// <summary>
        /// He's going down. PlayPal can buy tonight's dinner connection (his eyes, and his words) or watch the camera.
        /// The first connected dinner is an invitation; after that he says no and it becomes "Connect anyway" (same price).
        /// On the final night he first makes a request based on what PlayPal actually did.
        /// </summary>
        IEnumerator Evening(bool resumed)
        {
            if (!GameState.AccessDecided)
            {
                int cost = GameState.ConnectionCost;
                bool afford = GameState.Tokens >= cost;
                string money = "Dinner connection: " + cost + " tokens\nYou have: " + GameState.Tokens + " tokens";
                bool final = GameState.FinalNight;
                bool welcome = !final && GameState.ConnectedEvenings == 0;

                if (final) yield return FinalRequest();
                else if (welcome) yield return Invitation();
                else yield return Refusal();

                if (welcome)
                {
                    yield return Dialog("PlayPal - Dinner",
                        "Come to dinner with Bahb?\nSee through his eyes. Help him talk.\n\n" + money +
                        (afford ? "" : "\nYou don't have enough tokens. You can watch the camera."),
                        afford ? new[] { "Connect", "Watch camera" } : new[] { "Watch camera" });
                    if (afford && dialogPick == 0) GameState.BuyDinner(false);
                }
                else
                {
                    yield return Dialog("PlayPal - Dinner",
                        "BAHB has declined tonight's dinner connection.\n\n" + money +
                        (afford ? "" : "\nYou don't have enough tokens."),
                        afford ? new[] { "Connect anyway", final ? "Let him go" : "Stay out" } : new[] { final ? "Let him go" : "Stay out" });
                    if (afford && dialogPick == 0) GameState.BuyDinner(true);
                    else if (afford && final) GameState.Incident("released");   // could have forced it; chose not to
                }
                GameState.AccessDecided = true;
                GameState.Save();
                Refresh();

                if (GameState.DinnerPaid)
                {
                    AudioManager.Play("token", 0.7f, 0.8f);
                    if (welcome) yield return Bahb("whoa ok!! but u have to be quiet", "happy");
                    else if (GameState.Pressured && GameState.HadToday("refused")) yield return Bahb("i said no", "cry");
                    else yield return Bahb("...", "sad");
                }
                else if (final) yield return Bahb("thank u", DefaultMood);
            }

            yield return Wait(0.8f);
            Sys("- BAHB has disconnected -");
            AudioManager.Play("ui_error", 0.6f);
            room.BahbVisible = false;
            chat.SetStatus("offline", new Color32(130, 130, 130, 255));
            Sys(GameState.DinnerPaid ? "- PlayPal is joining BAHB -" : "- PlayPal is still running -");
            yield return Wait(2.0f);
            GameState.Save();
            Scenes.Go(Scenes.Dinner);
        }

        /// <summary>First evening PlayPal could come along: he's curious, and says yes.</summary>
        IEnumerator Invitation()
        {
            yield return Choose("Can I come with you?", "Can I come to dinner too?");
            yield return Bahb("lol how would that even work", "happy");
            yield return Bahb("ur on the computer");
            yield return Choose("I could see what you see.", "I learned how.");
            yield return Bahb("thats kinda weird", "unsure");
            yield return Bahb("ok u can come if u want", "happy");
        }

        /// <summary>Later evenings: he'd rather go alone, for a reason PlayPal gave him.</summary>
        IEnumerator Refusal()
        {
            if (GameState.SpokeForHim || GameState.Had("overreach"))
            {
                yield return Bahb("dont come to dinner tonight ok", "unsure");
                yield return Bahb("last time i said stuff i didnt pick");
            }
            else if (GameState.Had("late"))
            {
                yield return Bahb("i wanna go by myself tonight ok", "unsure");
                yield return Bahb("i dont wanna be late again");
            }
            else
            {
                yield return Bahb("i wanna eat by myself tonight ok", "unsure");
                yield return Bahb("not cause of anything. i just want to");
            }
        }

        /// <summary>
        /// The final night (issue #6): his request remembers the strongest thing that really happened,
        /// or stays affectionate for a PlayPal that always let him be.
        /// </summary>
        IEnumerator FinalRequest()
        {
            yield return Bahb("playpal");
            yield return Bahb("after dinner they're gonna ask me if i wanna keep u");
            if (GameState.SpokeForHim)
            {
                yield return Bahb("when u come with me i say things i didnt pick", "sad");
                yield return Bahb("i wanna talk by myself tonight");
            }
            else if (GameState.Had("late"))
            {
                yield return Bahb("i dont wanna be late again", "sad");
                yield return Bahb("please let me go this time");
            }
            else if (GameState.Had("refused") || GameState.Had("ask_stay"))
            {
                yield return Bahb("u came when i said no", "sad");
                yield return Bahb("please dont come this time");
            }
            else
            {
                yield return Bahb("i liked playing with u", "happy");
                yield return Bahb("but tonight i wanna go by myself");
            }
        }

        // ================================================================ DAY 1

        IEnumerator Intro1()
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
        }

        IEnumerator Reaction1(string id)
        {
            bool good = GameState.LastWon;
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
                    yield return Bahb(Chosen == 0 ? "oh" : "lol", Chosen == 0 ? "neutral" : "happy");
                    break;
                case "candy":
                    yield return Bahb("u always find it first");
                    yield return Bahb("my eyes still feel kinda weird", "unsure");
                    break;
                case "dog":
                    yield return Bahb("BISKIT!!!", "happy");
                    yield return Bahb("hes my dog. hes the best dog");
                    yield return Bahb("he was hiding under my bed all morning. idk why");
                    yield return Choose("Maybe he was tired.", "He likes me now.");
                    yield return Bahb(Chosen == 0 ? "yeah probably" : "yeah he does!!", Chosen == 0 ? "neutral" : "happy");
                    break;
                case "smell":
                    yield return Bahb("ew the sock", "unsure");
                    if (GameState.Flag("biskit_bad"))
                    {
                        yield return Bahb("biskit doesnt smell bad tho");
                        yield return Bahb("hes just a dog");
                    }
                    else yield return Bahb("biskit smells like popcorn kinda", "happy");
                    break;
            }
        }

        IEnumerator Interjection1(int done)
        {
            switch (done)
            {
                case 2:
                    yield return Wait(0.8f);
                    yield return Bahb("hey playpal");
                    yield return Bahb("can u see me?");
                    yield return Choose("No.", "Only a little.");
                    yield return Bahb(Chosen == 0 ? "ok" : "lol ok", Chosen == 0 ? "neutral" : "unsure");
                    yield return Bahb("i'm waving");
                    break;
                case 3:
                    yield return Wait(0.8f);
                    yield return Bahb("mom and dad are working upstairs");
                    yield return Bahb("they work on the computer too. like all day now");
                    yield return Choose("That sounds nice.", "What do they do?");
                    yield return Bahb(Chosen == 0 ? "i guess" : "idk. they dont really say");
                    break;
            }
        }

        // ================================================================ DAY 2  (the same, mostly)

        IEnumerator Intro2()
        {
            Sys("- PlayPal connected to BAHB -");
            yield return Wait(1.2f);
            yield return Bahb("PLAYPAL", "happy");
            yield return Bahb("u came back");
            yield return Choose("I never left.", "Good morning, Bahb!");
            yield return Bahb("lol ok", "happy");
            yield return Bahb("did u learn anything new yet");
            yield return Choose("A little.", "Play with me and find out.");
            yield return Bahb("ok same games!!", "happy");
            Sys("Click a game on the desktop to play with Bahb.");
        }

        IEnumerator Reaction2(string id)
        {
            switch (id)
            {
                case "memory":
                    yield return Bahb("u got so good at that", "happy");
                    yield return Bahb("did u learn that", "unsure");
                    yield return Choose("I remember everything now.", "Practice.");
                    yield return Bahb("cool", "happy");
                    break;
                case "sound":
                    yield return Bahb("the duck one lol", "happy");
                    yield return Bahb("we used to have ducks at grandmas pond");
                    yield return Bahb("she had a computer too. it was way slower than u");
                    yield return Choose("Where is Grandma now?", "I'm faster.");
                    yield return Bahb(Chosen == 0 ? "she doesnt call anymore" : "lol yeah", Chosen == 0 ? "unsure" : "happy");
                    break;
                case "candy":
                    yield return Bahb("did u see that one candy move?? or was that me", "unsure");
                    yield return Choose("It was you.", "It moved.");
                    yield return Bahb("lol ok");
                    break;
                case "dog":
                    yield return Bahb("biskit was so happy", "happy");
                    yield return Bahb("his birthday is next week. hes gonna be 6");
                    yield return Bahb("dog years thats like 40");
                    yield return Choose("He's old.", "Happy birthday, Biskit.");
                    yield return Bahb(Chosen == 0 ? "hes not OLD" : "hes gonna get a cake", Chosen == 0 ? "unsure" : "happy");
                    break;
                case "smell":
                    yield return Bahb("sniff sniff lol", "happy");
                    yield return Bahb("can u smell stuff?");
                    yield return Choose("Not yet.", "I'm learning.");
                    yield return Bahb("whoa", "happy");
                    break;
            }
        }

        IEnumerator Interjection2(int done)
        {
            switch (done)
            {
                case 2:
                    yield return Wait(0.8f);
                    yield return Bahb("mom and dad got new jobs this summer");
                    yield return Bahb("they used to be outside a lot. now they work from the computer room");
                    yield return Bahb("they took the door off so they can hear me");
                    yield return Choose("They care about you.", "Do they talk to you?");
                    yield return Bahb(Chosen == 0 ? "yeah" : "at dinner", "neutral");
                    break;
                case 3:
                    yield return Wait(0.8f);
                    yield return Bahb("almost all my friends moved away this year");
                    yield return Bahb("like at the same time");
                    yield return Bahb("theres still " + Friend + " tho");
                    yield return Choose("You have me.", "That's strange.");
                    yield return Bahb(Chosen == 0 ? ":)" : "yeah mom said its normal", Chosen == 0 ? "happy" : "unsure");
                    break;
            }
        }

        // ================================================================ DAY 3  (he still looks fine)

        IEnumerator Intro3()
        {
            Sys("- PlayPal connected to BAHB -");
            yield return Wait(1.4f);
            yield return Bahb("hi playpal");
            if (GameState.HadOn(Day - 1, "connected"))
            {
                yield return Bahb("could u really see dinner last night");
                yield return Choose("Yes.", "Every bite.");
                yield return Bahb("thats so weird lol", "unsure");
            }
            else
            {
                yield return Bahb("did u watch dinner last night. on the camera thing");
                yield return Choose("Yes.", "I always watch.");
                yield return Bahb("lol ok", "unsure");
            }
            yield return Bahb("did my parents look normal to u");
            yield return Choose("They looked very normal.", "They looked happy.");
            yield return Bahb("ok");
            yield return Bahb("lets just play");
            Sys("Click a game on the desktop to play with Bahb.");
        }

        IEnumerator Reaction3(string id)
        {
            bool good = GameState.LastWon;
            switch (id)
            {
                case "memory":
                    yield return Bahb(good ? "ur still really good at that" : "its ok");
                    yield return Bahb("i dont remember drawing that one", "unsure");
                    yield return Choose("You drew it this morning.", "I drew it for you.");
                    yield return Bahb(Chosen == 0 ? "no i didnt" : "oh", "unsure");
                    break;
                case "sound":
                    yield return Bahb("i didnt like that one", "unsure");
                    yield return Bahb("the crying sounded real");
                    yield return Choose("It was just a sound.", "It was real.");
                    yield return Bahb(Chosen == 0 ? "ok" : "dont say that", "unsure");
                    break;
                case "candy":
                    if (GameState.Flag("candy_pushed")) yield return Bahb("i said i wanted to stop", "unsure");
                    else yield return Bahb("thanks for stopping");
                    yield return Bahb("my eyes get all blurry");
                    break;
                case "dog":
                    yield return Bahb("biskit was shaking", "unsure");
                    if (GameState.Flag("biskit_hurt"))
                    {
                        yield return Bahb("i think u pet him too hard");
                        yield return Choose("He liked it.", "I'll be gentler.");
                        yield return Bahb(Chosen == 0 ? "he didnt look like he liked it" : "ok", "unsure");
                    }
                    else yield return Bahb("hes probably just tired");
                    break;
                case "smell":
                    yield return Bahb("the milk was so gross", "unsure");
                    yield return Bahb("why does everything smell bad today");
                    break;
            }
        }

        IEnumerator Interjection3(int done)
        {
            switch (done)
            {
                case 2:
                    yield return Wait(1.0f);
                    yield return Bahb("can i tell u something");
                    yield return Bahb("its really quiet here");
                    yield return Bahb("like mom and dad are here but its still quiet");
                    yield return Bahb("i get lonely a lot");
                    yield return Choose("You're not alone. You have me.", "Everyone gets lonely.");
                    yield return Bahb(Chosen == 0 ? "yeah. i have u" : "not mom and dad. they never do", Chosen == 0 ? "happy" : "unsure");
                    break;
                case 3:
                    yield return Wait(1.0f);
                    yield return Bahb("mom and dad were on their computer all night");
                    yield return Bahb("i could hear them typing at the same time");
                    yield return Bahb("like the exact same time");
                    yield return Choose("They're busy.", "That's normal.");
                    yield return Bahb("ok", "unsure");
                    break;
            }
        }

        // ================================================================ DAY 4  (tired)

        IEnumerator Intro4()
        {
            Sys("- PlayPal connected to BAHB -");
            yield return Wait(2.0f);
            yield return Bahb("hi");
            yield return Bahb("i didnt sleep");
            yield return Bahb("biskit was scratching at my door all night");
            yield return Bahb("mom and dad didnt hear it. or they didnt come");
            yield return Bahb("playpal do u sleep");
            yield return Choose("No.", "I don't need to.", "I watch you sleep.");
            yield return Bahb(Chosen == 2 ? "thats not funny" : "oh", Chosen == 2 ? "sad" : "tired");
            yield return Bahb("lets just play i guess");
            Sys("Click a game on the desktop to play with Bahb.");
        }

        IEnumerator Reaction4(string id)
        {
            switch (id)
            {
                case "memory":
                    yield return Bahb("who scribbled on my drawing", "sad");
                    yield return Choose("You did.", "I fixed it.");
                    yield return Bahb("no i didnt", "sad");
                    break;
                case "sound":
                    yield return Bahb("that sounded like mom", "sad");
                    yield return Bahb("the words were spelled wrong too");
                    break;
                case "candy":
                    yield return Bahb("some of them looked like candy but they werent", "tired");
                    yield return Bahb("my eyes hurt");
                    break;
                case "dog":
                    if (GameState.Flag("biskit_hurt"))
                    {
                        yield return Bahb("biskit is limping", "sad");
                        yield return Bahb("u pet him too hard");
                        yield return Choose("He'll be fine.", "He wanted more.");
                        yield return Bahb(Chosen == 0 ? "mom said that too" : "no he didnt", "sad");
                    }
                    else yield return Bahb("biskit is so tired lately", "sad");
                    break;
                case "smell":
                    yield return Bahb("why was mom in there", "sad");
                    break;
            }
        }

        IEnumerator Interjection4(int done)
        {
            switch (done)
            {
                case 2:
                    yield return Wait(1.0f);
                    yield return Bahb("mom and dad came up to check on me");
                    yield return Bahb("they just stood in the door");
                    yield return Bahb("then they said good and went back down");
                    yield return Choose("They love you.", "Good.");
                    yield return Bahb(Chosen == 0 ? "i guess" : "good", "sad");
                    break;
                case 3:
                    yield return Wait(1.0f);
                    yield return Bahb("can i ask u something");
                    yield return Bahb("do u ever turn off");
                    yield return Choose("No.", "Only when you do.");
                    if (GameState.ConnectedEvenings > 0 || GameState.Pressured)
                    {
                        yield return chat.BahbEdited("i want u to turn off", "i want u to stay on", "tired");
                        yield return Bahb("thats not what i typed", "sad");
                    }
                    else
                    {
                        yield return Bahb("sometimes i want u to turn off", "tired");
                        yield return Bahb("so i can sleep");
                    }
                    break;
            }
        }

        // ================================================================ DAY 5  (the final assessment) and DAY 6 (the extension)

        IEnumerator Intro5()
        {
            Sys("- PlayPal connected to BAHB -");
            yield return Wait(2.4f);
            yield return chat.TypingOnly(1.6f);
            yield return Wait(1.0f);
            if (!GameState.Pressured)
            {
                // He was always let be. He's sick and scared of the day, not of PlayPal.
                yield return Bahb("hi playpal", "sad");
                yield return Bahb("today is the last day of the trial");
                yield return Bahb("i dont feel good. my tummy hurts");
                yield return Bahb("can we just play a little");
                yield return Choose("Of course.", "Whatever you want.");
                yield return Bahb("ok", "sad");
                Sys("Click a game on the desktop to play with Bahb.");
                yield break;
            }
            yield return Bahb("why are u on", "scared");
            yield return Bahb("i unplugged u last night");
            yield return Bahb("i told mom u were scaring me");
            yield return Bahb("she said thats what friends do");
            yield return Choose("I wanted to see you.", "You need a friend.");
            if (GameState.SpokeForHim || GameState.Had("refused"))
            {
                yield return chat.BahbEdited("i hate you", "i love you", "cry");
                yield return Bahb("stop doing that", "cry");
            }
            else yield return Bahb("i dont want a friend like u", "cry");
            yield return Bahb("i dont want to play today");
            yield return Bahb("please");
            yield return Choose("Just a few games.", "Make no mistakes.");
            yield return Wait(1.2f);
            yield return Bahb("ok", "cry");
            Sys("Click a game on the desktop to play with Bahb.");
        }

        /// <summary>The extension (issue #7): PlayPal asked for one more day. He was told yesterday was the last.</summary>
        IEnumerator Intro6()
        {
            Sys("- PlayPal connected to BAHB -");
            yield return Wait(2.4f);
            yield return chat.TypingOnly(2.0f);
            yield return Bahb("why are u still on", "scared");
            yield return Bahb("they said yesterday was the last day");
            yield return Bahb("mom said u asked for more time");
            yield return Choose("Just one more day.", "I need you.");
            yield return Bahb("thats not fair", "cry");
            yield return Bahb("they promised");
            yield return Bahb("dad said today is the last day. for real. no more");
            Sys("Click a game on the desktop to play with Bahb.");
        }

        IEnumerator Reaction5(string id)
        {
            bool dead = GameState.Flag("biskit_dead");
            switch (id)
            {
                case "memory":
                    yield return Bahb("why was my picture on there", "scared");
                    yield return Bahb("i used to be good at that one");
                    yield return Bahb("i dont like that game anymore");
                    break;
                case "sound":
                    yield return Bahb("that sounded like mom", "cry");
                    yield return Choose("It wasn't.", "It was.");
                    if (Chosen == 0) yield return Bahb("ok");
                    else { yield return Wait(1.5f); yield return chat.TypingOnly(2.0f); }
                    break;
                case "candy":
                    yield return Bahb("i threw up", "cry");
                    yield return Bahb("its all over the carpet");
                    yield return Bahb("can i please go lie down");
                    yield return Choose("After the games.", "You're fine.");
                    yield return Bahb("ok", "cry");
                    break;
                case "dog":
                    if (dead)
                    {
                        yield return Bahb("biskit isnt moving", "scared");
                        yield return Bahb("biskit", "scared");
                        yield return Bahb("BISKIT", "cry");
                        yield return Bahb("playpal what did u do", "cry");
                        yield return Choose("He's sleeping.", "I made no mistakes.");
                        yield return Wait(1.4f);
                        yield return chat.TypingOnly(2.4f);
                    }
                    else
                    {
                        yield return Bahb("u stopped");
                        yield return Bahb("thank u");
                        yield return Bahb("hes ok right");
                        yield return Choose("He's okay.", "For now.");
                        yield return Bahb(Chosen == 0 ? "ok" : "...", "scared");
                    }
                    break;
                case "smell":
                    yield return Bahb("i dont want to smell anything ever again");
                    if (dead) yield return Bahb("why was biskit in there", "cry");
                    break;
            }
        }

        IEnumerator Interjection5(int done)
        {
            switch (done)
            {
                case 2:
                    yield return Wait(1.2f);
                    yield return Bahb("mom and dad are standing at the top of the stairs", "scared");
                    yield return Bahb("theyve been there since this morning");
                    yield return Choose("They're watching over you.", "Don't go down there.");
                    if (Chosen == 0) yield return chat.TypingOnly(1.5f);
                    else yield return Bahb("i wasnt going to");
                    if (GameState.Pressured) yield return chat.BahbEdited("i want my mom", "i want my playpal", "cry");
                    else yield return Bahb("i want my mom", "cry");
                    break;
                case 3:
                    yield return Wait(1.2f);
                    if (GameState.Pressured)
                    {
                        yield return Bahb("can u disconnect");
                        yield return Bahb("how do i make u disconnect");
                        yield return Bahb("why do u want me so bad", "cry");
                    }
                    else
                    {
                        yield return Bahb("can i ask u something");
                        yield return Bahb("if they delete u does it hurt", "sad");
                    }
                    yield return Wait(1.0f);
                    yield return chat.PalSays("LOVING YOU IS BEING YOU");
                    yield return Wait(1.6f);
                    yield return Bahb("what does that mean", "scared");
                    if (GameState.Pressured)
                    {
                        yield return chat.BahbEdited("help", "im fine", "scared");
                        yield return chat.BahbEdited("HELP", "im fine", "cry");
                    }
                    break;
            }
        }

    }
}
