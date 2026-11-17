using System.Collections.Generic;
using UnityEngine;

namespace FriendExe
{
    /// <summary>One line in the PlayPal chat log.</summary>
    public struct ChatLine
    {
        public string Who;   // "bahb", "pal" or "sys"
        public string Text;
        public ChatLine(string who, string text) { Who = who; Text = text; }
    }

    /// <summary>
    /// All persistent progress for a run: day, tokens, which minigames are done,
    /// the chat log shown on the desktop and story flags. Saved to PlayerPrefs.
    ///
    /// The summer lasts five days. Each day: (re)connect, five games, dinner.
    ///   Day 1  free connection, harmless games. Dinner: PlayPal only hears it from the hall.
    ///   Day 2  same games, a little "off" at the end of rounds. Dinner: PlayPal watches.
    ///   Day 3  darker games (Level 2). Dinner: PlayPal suggests what Bahb says.
    ///   Day 4  twisted games, Biskit gets hurt. Bahb is tired. Dinner: PlayPal talks for him.
    ///   Day 5  Bahb refuses; forcing it costs tokens, and so does every game (he keeps trying
    ///          to disconnect). Worst versions (Level 3). Then: leave him alone, or dinner + the end.
    /// Reconnecting costs tokens from Day 2 on.
    /// </summary>
    public static class GameState
    {
        public const int Days = 5;
        public const int ReconnectCost = 10;
        public const int ForceCost = 20;
        /// <summary>Day 5: keeping the line open when Bahb tries to disconnect from a game.</summary>
        public const int KeepCost = 5;
        public static readonly string[] GameIds = { "memory", "sound", "candy", "dog", "smell" };

        public static int Day = 1;
        public static int Tokens;
        public static int TokensToday;
        /// <summary>Today's connection has been made (paid / forced). False = show the Connect scene first.</summary>
        public static bool Connected;
        /// <summary>
        /// The Connection (narrative): is PlayPal inside Bahb right now, or still only in the computer? Not the same as
        /// <see cref="Connected"/> (today's paid network link). The mechanics are still being designed, so this is a seam:
        /// a story flag wins ("pal_inside" / "pal_outside"); otherwise it follows the dinner script's own beats - Night 1
        /// PlayPal can't come yet, from Night 2 it sees through Bahb's eyes. Dinner uses it to pick its camera.
        /// </summary>
        public static bool PalInsideBahb => Flag("pal_outside") ? false : Flag("pal_inside") ? true : Day >= 2;

        /// <summary>The player forced the connection against Bahb's will (Day 3).</summary>
        public static bool Forced;
        public static bool IntroChatDone;
        public static bool DayDone;
        public static readonly List<string> Completed = new List<string>();
        public static readonly List<ChatLine> ChatLog = new List<ChatLine>();
        public static readonly HashSet<string> Flags = new HashSet<string>();

        // Result of the minigame we just came back from (read once by the desktop).
        public static string LastCompleted;
        public static int LastScore, LastMax;

        public static bool HasSave => PlayerPrefs.HasKey("fe_day");

        /// <summary>
        /// Which version of each minigame plays: 1 (Days 1-2), 2 (Days 3-4), 3 (Day 5 / forced).
        /// Games also check <see cref="Day"/> for the in-between touches (Day 2 "off" moments, Day 4 twists).
        /// </summary>
        public static int Level => Forced || Day >= 5 ? 3 : Day >= 3 ? 2 : 1;

        /// <summary>
        /// Bahb's face for a mood, as he looks today. He looks normal through Day 3,
        /// tired on Day 4, and only on Day 5 does everything show.
        /// </summary>
        public static string Face(string mood)
        {
            if (Day <= 3)
                switch (mood)
                {
                    case "tired": case "still": return "neutral";
                    case "sad": case "scared": case "cry": return "unsure";
                }
            if (Day == 4 && mood == "cry") return "sad";
            if (Day == 4 && mood == "happy") return "tired";
            return mood;
        }

        /// <summary>
        /// Each day has its own music. Day 1: the original theme. Days 2-4: Kevin MacLeod tracks.
        /// Day 5: the Day 1 theme again, worn out and a little distorted (Tools/gen_audio.py).
        /// </summary>
        public static string DayMusic => Day <= 1 ? "music_theme" : "music_day" + Mathf.Min(Day, Days);

        /// <summary>Tempo of <see cref="DayMusic"/> (beat 1 is at t = 0 in every track). Pet Biskit syncs to it.</summary>
        public static float MusicBpm => Day == 2 ? 122f : Day == 4 ? 119f : Day >= 5 ? 96f : 120f;

        /// <summary>True once Night 3 is over and only the final act is left.</summary>
        public static bool FinalAct => Day >= Days && DayDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Domain reload is disabled in this project, so wipe statics on every Play.
            Clear();
            Load();
        }

        static void Clear()
        {
            Day = 1; Tokens = 0; TokensToday = 0; Connected = false; Forced = false;
            IntroChatDone = false; DayDone = false;
            Completed.Clear(); ChatLog.Clear(); Flags.Clear(); LastCompleted = null;
        }

        public static void NewGame()
        {
            Clear();
            Connected = true;   // the very first connection happens in the setup wizard
            PlayerPrefs.DeleteKey("fe_ending");
            Save();
        }

        /// <summary>Dev shortcut (title screen): a fresh save that starts on <paramref name="day"/> with 99 tokens.</summary>
        public static void DevStart(int day, bool allGamesDone = false)
        {
            NewGame();
            Day = Mathf.Clamp(day, 1, Days);
            Tokens = 99;
            Connected = true;
            Forced = Day >= Days;
            if (allGamesDone)
            {
                IntroChatDone = true;
                foreach (var id in GameIds) Completed.Add(id);
            }
            Save();
        }

        /// <summary>Move on to the next morning. The connection still has to be paid for.</summary>
        public static void NextDay()
        {
            Day = Mathf.Min(Day + 1, Days);
            TokensToday = 0;
            Connected = false;
            Forced = false;
            IntroChatDone = false;
            DayDone = false;
            Completed.Clear();
            LastCompleted = null;
            Save();
        }

        /// <summary>Spend tokens. Never goes below zero (FAMILY covers the rest, see ConnectScene).</summary>
        public static void Spend(int n)
        {
            Tokens = Mathf.Max(0, Tokens - n);
            Save();
        }

        public static bool IsDone(string id) => Completed.Contains(id);

        public static void CompleteGame(string id, int score, int max, int tokens)
        {
            if (!Completed.Contains(id)) Completed.Add(id);
            Tokens += tokens;
            TokensToday += tokens;
            LastCompleted = id;
            LastScore = score;
            LastMax = max;
            Save();
        }

        public static void Log(string who, string text)
        {
            ChatLog.Add(new ChatLine(who, text));
            if (ChatLog.Count > 40) ChatLog.RemoveAt(0);
        }

        public static bool Flag(string f) => Flags.Contains(f);
        public static void SetFlag(string f) { Flags.Add(f); }

        public static void Save()
        {
            PlayerPrefs.SetInt("fe_day", Day);
            PlayerPrefs.SetInt("fe_tokens", Tokens);
            PlayerPrefs.SetInt("fe_tokens_today", TokensToday);
            PlayerPrefs.SetInt("fe_connected", Connected ? 1 : 0);
            PlayerPrefs.SetInt("fe_forced", Forced ? 1 : 0);
            PlayerPrefs.SetInt("fe_intro", IntroChatDone ? 1 : 0);
            PlayerPrefs.SetInt("fe_daydone", DayDone ? 1 : 0);
            PlayerPrefs.SetString("fe_done", string.Join(",", Completed));
            PlayerPrefs.SetString("fe_flags", string.Join(",", Flags));
            PlayerPrefs.Save();
        }

        public static void Load()
        {
            if (!HasSave) return;
            Day = Mathf.Clamp(PlayerPrefs.GetInt("fe_day", 1), 1, Days);
            Tokens = PlayerPrefs.GetInt("fe_tokens", 0);
            TokensToday = PlayerPrefs.GetInt("fe_tokens_today", 0);
            Connected = PlayerPrefs.GetInt("fe_connected", 1) == 1;
            Forced = PlayerPrefs.GetInt("fe_forced", 0) == 1;
            IntroChatDone = PlayerPrefs.GetInt("fe_intro", 0) == 1;
            DayDone = PlayerPrefs.GetInt("fe_daydone", 0) == 1;
            Completed.Clear();
            foreach (var s in PlayerPrefs.GetString("fe_done", "").Split(','))
                if (!string.IsNullOrEmpty(s)) Completed.Add(s);
            Flags.Clear();
            foreach (var s in PlayerPrefs.GetString("fe_flags", "").Split(','))
                if (!string.IsNullOrEmpty(s)) Flags.Add(s);
        }

        /// <summary>Where "Continue" should take you for the current save.</summary>
        public static string ResumeScene()
        {
            if (FinalAct) return Scenes.Ending;
            if (DayDone) return Scenes.Connect;          // EndOfDay was seen; the next morning starts with reconnecting
            if (!Connected) return Scenes.Connect;
            if (Completed.Count >= GameIds.Length) return Scenes.Dinner;
            return Scenes.Desktop;
        }

        /// <summary>
        /// Per-day art: returns "name_d2"/"name_d3" when that variant exists, otherwise "name".
        /// Variants are generated by Tools/gen_art.py (day_art()).
        /// </summary>
        public static string DayArt(string name, int day = -1)
        {
            if (day < 0) day = Day;
            for (int d = day; d >= 2; d--)
            {
                string v = name + "_d" + d;
                if (Resources.Load<Sprite>("Art/" + v) != null) return v;
            }
            return name;
        }
    }
}
