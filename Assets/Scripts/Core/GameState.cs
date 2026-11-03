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
    /// and the chat log shown on the desktop. Saved to PlayerPrefs.
    /// </summary>
    public static class GameState
    {
        public const int ReconnectCost = 10;
        public static readonly string[] GameIds = { "memory", "sound", "candy", "dog", "smell" };

        public static int Day = 1;
        public static int Tokens;
        public static int TokensToday;
        public static bool IntroChatDone;
        public static bool DayDone;
        public static readonly List<string> Completed = new List<string>();
        public static readonly List<ChatLine> ChatLog = new List<ChatLine>();
        public static readonly HashSet<string> Flags = new HashSet<string>();

        // Result of the minigame we just came back from (read once by the desktop).
        public static string LastCompleted;
        public static int LastScore, LastMax;

        public static bool HasSave => PlayerPrefs.HasKey("fe_day");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Domain reload is disabled in this project, so wipe statics on every Play.
            Day = 1; Tokens = 0; TokensToday = 0; IntroChatDone = false; DayDone = false;
            Completed.Clear(); ChatLog.Clear(); Flags.Clear(); LastCompleted = null;
            Load();
        }

        public static void NewGame()
        {
            Day = 1; Tokens = 0; TokensToday = 0; IntroChatDone = false; DayDone = false;
            Completed.Clear(); ChatLog.Clear(); Flags.Clear(); LastCompleted = null;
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

        public static void Save()
        {
            PlayerPrefs.SetInt("fe_day", Day);
            PlayerPrefs.SetInt("fe_tokens", Tokens);
            PlayerPrefs.SetInt("fe_tokens_today", TokensToday);
            PlayerPrefs.SetInt("fe_intro", IntroChatDone ? 1 : 0);
            PlayerPrefs.SetInt("fe_daydone", DayDone ? 1 : 0);
            PlayerPrefs.SetString("fe_done", string.Join(",", Completed));
            PlayerPrefs.SetString("fe_flags", string.Join(",", Flags));
            PlayerPrefs.Save();
        }

        public static void Load()
        {
            if (!HasSave) return;
            Day = PlayerPrefs.GetInt("fe_day", 1);
            Tokens = PlayerPrefs.GetInt("fe_tokens", 0);
            TokensToday = PlayerPrefs.GetInt("fe_tokens_today", 0);
            IntroChatDone = PlayerPrefs.GetInt("fe_intro", 0) == 1;
            DayDone = PlayerPrefs.GetInt("fe_daydone", 0) == 1;
            Completed.Clear();
            foreach (var s in PlayerPrefs.GetString("fe_done", "").Split(','))
                if (!string.IsNullOrEmpty(s)) Completed.Add(s);
            Flags.Clear();
            foreach (var s in PlayerPrefs.GetString("fe_flags", "").Split(','))
                if (!string.IsNullOrEmpty(s)) Flags.Add(s);
        }
    }
}
