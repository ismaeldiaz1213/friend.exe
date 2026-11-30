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
    /// All persistent progress for a run. Saved to PlayerPrefs. (Design: docs/specs/companion-assessment.md, issues #1-#8.)
    ///
    /// The summer is PlayPal's five-day assessment; failing it means deletion. Each day:
    ///   Morning    the computer boots (ConnectScene). Free: it only opens the network session for desktop play.
    ///   Afternoon  PlayPal plays any games, replays included. A win pays 2 tokens, a finished loss 1, quitting 0.
    ///              After <see cref="DinnerCall"/> rounds Bahb has to go to dinner. Each further round needs an explicit
    ///              "one more round" (<see cref="ExtraAllowed"/> at most); then Mom comes and takes him.
    ///   Evening    PlayPal can pay <see cref="ConnectionCost"/> tokens to come to dinner inside Bahb (his eyes, and
    ///              growing influence over his words), or watch through the house's security camera. The first connected
    ///              dinner is welcome; after that Bahb refuses and connecting is "Connect anyway" (same price).
    ///   Report     what the parents heard (EndOfDayScene). The final night (Day 5, or the one extension Day 6) has none:
    ///              its dinner decides the ending.
    /// History that matters later is kept as <see cref="Incidents"/> and <see cref="ConnectedEvenings"/> (hidden from the player).
    /// </summary>
    public static class GameState
    {
        /// <summary>The trial as promised. One extension (<see cref="ExtensionDay"/>) may be granted after a failed final night.</summary>
        public const int Days = 5;
        public const int ExtensionDay = 6;
        /// <summary>One connected dinner, willing or forced.</summary>
        public const int ConnectionCost = 10;
        /// <summary>Tokens for a completed round: a win pays <see cref="WinReward"/>, a finished loss <see cref="LossReward"/>, quitting nothing.</summary>
        public const int WinReward = 2, LossReward = 1;
        /// <summary>Connected dinners (tonight included) needed before PlayPal can hold him on the final night. Never shown.</summary>
        public const int EntrenchedEvenings = 3;

        // ---- tuning per day (index = day; 0 unused). Separate so each day can be tuned on its own.
        static readonly int[] DinnerCallRounds = { 3, 3, 3, 3, 3, 3, 3 };
        static readonly int[] ExtraRoundsAllowed = { 2, 2, 2, 2, 2, 2, 2 };
        /// <summary>Completed rounds (any games, replays count) before Bahb is called to dinner.</summary>
        public static int DinnerCall => DinnerCallRounds[Mathf.Clamp(Day, 0, DinnerCallRounds.Length - 1)];
        /// <summary>How many times PlayPal can keep him for one more round before Mom comes.</summary>
        public static int ExtraAllowed => ExtraRoundsAllowed[Mathf.Clamp(Day, 0, ExtraRoundsAllowed.Length - 1)];
        /// <summary>Rounds after which Bahb's daily story beats (desktop interjections) become due, in order.</summary>
        public static readonly int[] BeatRounds = { 1, 2 };

        public static readonly string[] GameIds = { "memory", "sound", "candy", "dog", "smell" };

        const int SaveVersion = 2;

        // ================================================================ state

        public static int Day = 1;
        public static int Tokens;
        public static int TokensToday;

        // ---- morning
        /// <summary>Today's network session is open (the morning boot). Not dinner access, not being inside Bahb.</summary>
        public static bool Connected;
        public static bool IntroChatDone;
        /// <summary>Today's report was shown; Continue goes to the next morning.</summary>
        public static bool DayDone;

        // ---- afternoon
        /// <summary>Games played at least once today (for the desktop check marks). Replays don't add to it.</summary>
        public static readonly List<string> Completed = new List<string>();
        /// <summary>Completed rounds today, replays included. Quitting doesn't count.</summary>
        public static int RoundsToday;
        /// <summary>How many of today's <see cref="BeatRounds"/> story beats Bahb has finished telling.</summary>
        public static int BeatsHeard;
        /// <summary>Mom has called him to dinner (said once; never replayed).</summary>
        public static bool DinnerCalled;
        /// <summary>Times PlayPal kept him for one more round after the call, today.</summary>
        public static int ExtraRounds;
        /// <summary>An extra round has been insisted on and not finished yet (quitting it keeps it open).</summary>
        public static bool ExtraPending;
        /// <summary>He has gone down to dinner. No more games today.</summary>
        public static bool Departed;

        // ---- evening
        /// <summary>Tonight's choice between joining dinner and the camera is made (and paid for, if joining).</summary>
        public static bool AccessDecided;
        /// <summary>PlayPal paid to come to dinner inside Bahb tonight.</summary>
        public static bool DinnerPaid;
        /// <summary>Tonight's connected dinner has been counted in <see cref="ConnectedEvenings"/> (once per evening).</summary>
        public static bool EveningCredited;

        // ---- whole run
        /// <summary>Connected dinners so far, tonight's included once it started. Hidden from the player.</summary>
        public static int ConnectedEvenings;
        /// <summary>What happened, as "day:kind" (see <see cref="Incident"/>). Reports, dinners and endings read it.</summary>
        public static readonly List<string> Incidents = new List<string>();
        public static bool ExtensionOffered, ExtensionTaken;
        /// <summary>The run's ending once decided: alone, let_go, fractured, normalized, or extension_offer (pending).</summary>
        public static string Outcome = "";

        public static readonly List<ChatLine> ChatLog = new List<ChatLine>();
        public static readonly HashSet<string> Flags = new HashSet<string>();

        // Result of the minigame we just came back from (read once by the desktop).
        public static string LastCompleted;
        public static int LastScore, LastMax;
        public static bool LastWon;

        public static bool HasSave => PlayerPrefs.HasKey("fe_day");

        // ================================================================ derived

        /// <summary>The last day of the trial: Day 5, or Day 6 once the extension was granted.</summary>
        public static int FinalDay => ExtensionTaken ? ExtensionDay : Days;
        /// <summary>Tonight's dinner is the final assessment.</summary>
        public static bool FinalNight => Day >= FinalDay;
        /// <summary>Days left after today before the trial ends (for the parents' "give it a few more days").</summary>
        public static int DaysLeft => Mathf.Max(0, FinalDay - Day);

        /// <summary>
        /// Is PlayPal inside Bahb tonight, or only watching from the house? A story flag wins ("pal_inside" / "pal_outside",
        /// for designers); otherwise it is whether tonight's dinner connection was bought. Dinner uses it to pick its camera.
        /// </summary>
        public static bool PalInsideBahb => Flag("pal_outside") ? false : Flag("pal_inside") ? true : DinnerPaid;

        /// <summary>Tonight's connected dinner is the Nth (1 = first). 0 when not connected.</summary>
        public static int Milestone => PalInsideBahb ? Mathf.Max(1, ConnectedEvenings) : 0;

        /// <summary>Enough connected evenings and the final night: PlayPal can keep him from leaving.</summary>
        public static bool Entrenched => FinalNight && DinnerPaid && ConnectedEvenings >= EntrenchedEvenings;

        /// <summary>The final night failed with exactly two connected dinners: one more day can be requested (once).</summary>
        public static bool ExtensionEligible => Day == Days && !ExtensionOffered && !ExtensionTaken && ConnectedEvenings == 2;

        /// <summary>
        /// Which version of each minigame plays: 1 (Days 1-2), 2 (Days 3-4), 3 (Day 5 and the extension).
        /// Games also check <see cref="Day"/> for the in-between touches (Day 2 "off" moments, Day 4 twists).
        /// </summary>
        public static int Level => Day >= 5 ? 3 : Day >= 3 ? 2 : 1;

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
        /// Day 5 (and the Day 6 extension): the Day 1 theme again, worn out and a little distorted (Tools/gen_audio.py).
        /// </summary>
        public static string DayMusic => Day <= 1 ? "music_theme" : "music_day" + Mathf.Min(Day, Days);

        /// <summary>Tempo of <see cref="DayMusic"/> (beat 1 is at t = 0 in every track). Pet Biskit syncs to it.</summary>
        public static float MusicBpm => Day == 2 ? 122f : Day == 4 ? 119f : Day >= 5 ? 96f : 120f;

        // ================================================================ incidents (relationship history)
        //
        //   late             kept playing after dinner was called        mom          Mom had to come and get him
        //   connected        PlayPal came to dinner inside him           refused      connected although he said no
        //   overreach        his mouth repeated PlayPal's words exactly  complaint    parents heard him complain about PlayPal
        //   praise           PlayPal put praise for itself in his mouth  friend       parents heard him ask to see a friend
        //   friend_blocked   PlayPal replaced that with staying home     ask_stay     PlayPal asked him to stay connected
        //   left             he disconnected anyway                      held         PlayPal kept him connected (final)

        /// <summary>Record that something happened today (once per day per kind).</summary>
        public static void Incident(string kind)
        {
            string key = Day + ":" + kind;
            if (!Incidents.Contains(key)) Incidents.Add(key);
        }

        public static bool Had(string kind)
        {
            foreach (var i in Incidents) if (i.EndsWith(":" + kind)) return true;
            return false;
        }

        public static bool HadOn(int day, string kind) => Incidents.Contains(day + ":" + kind);

        /// <summary>Happened on an earlier day than today.</summary>
        public static bool HadBefore(string kind)
        {
            for (int d = 1; d < Day; d++) if (HadOn(d, kind)) return true;
            return false;
        }

        /// <summary>
        /// Pressure before tonight's dinner decision: forcing tonight's connection doesn't count here, so his answer
        /// can still be fond after one late betrayal (he is still hurt by it, see the dinner thoughts).
        /// </summary>
        public static bool PressuredBeforeTonight => Had("late") || SpokeForHim || HadBefore("refused") || HadBefore("ask_stay");
        public static bool HadToday(string kind) => HadOn(Day, kind);

        public static int Count(string kind)
        {
            int n = 0;
            foreach (var i in Incidents) if (i.EndsWith(":" + kind)) n++;
            return n;
        }

        /// <summary>PlayPal changed what Bahb said to his parents.</summary>
        public static bool SpokeForHim => Had("praise") || Had("friend_blocked");
        /// <summary>PlayPal has ever pushed against what Bahb wanted.</summary>
        public static bool Pressured => Had("late") || Had("refused") || Had("ask_stay") || SpokeForHim;

        // ================================================================ lifecycle

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Domain reload is disabled in this project, so wipe statics on every Play.
            Clear();
            Load();
        }

        static void Clear()
        {
            Day = 1; Tokens = 0; TokensToday = 0;
            Connected = false; IntroChatDone = false; DayDone = false;
            ConnectedEvenings = 0; Incidents.Clear();
            ExtensionOffered = false; ExtensionTaken = false; Outcome = "";
            ClearDaily();
            ChatLog.Clear(); Flags.Clear();
        }

        static void ClearDaily()
        {
            TokensToday = 0;
            Completed.Clear(); RoundsToday = 0; BeatsHeard = 0;
            DinnerCalled = false; ExtraRounds = 0; ExtraPending = false; Departed = false;
            AccessDecided = false; DinnerPaid = false; EveningCredited = false;
            LastCompleted = null;
        }

        public static void NewGame()
        {
            Clear();
            Connected = true;   // the very first network session is opened by the setup wizard
            PlayerPrefs.DeleteKey("fe_ending");
            Save();
        }

        /// <summary>
        /// Dev shortcut (title screen): a fresh save that starts on <paramref name="day"/> with no tokens.
        /// <paramref name="seeded"/> fakes a legitimate history instead of granting control: one connected dinner on
        /// each night from Night 2 (so Day 5 starts with 2, and connecting on Night 5 makes 3) and 10 tokens.
        /// Day 6 always arrives as a granted extension with exactly two connected dinners.
        /// <paramref name="atDinner"/> skips the afternoon (camera dinner, or a paid one if seeded).
        /// </summary>
        public static void DevStart(int day, bool atDinner = false, bool seeded = false)
        {
            NewGame();
            Day = Mathf.Clamp(day, 1, ExtensionDay);
            Connected = true;
            if (Day == ExtensionDay)
            {
                ExtensionOffered = ExtensionTaken = true;
                for (int d = 4; d <= 5; d++) Incidents.Add(d + ":connected");
                Incidents.Add("5:ask_stay"); Incidents.Add("5:left");
                ConnectedEvenings = 2;
            }
            else if (seeded)
            {
                for (int d = 2; d < Day; d++) Incidents.Add(d + ":connected");
                ConnectedEvenings = Mathf.Max(0, Day - 2);
            }
            Tokens = seeded ? ConnectionCost : 0;
            if (atDinner)
            {
                IntroChatDone = true;
                RoundsToday = DinnerCall;
                BeatsHeard = BeatRounds.Length;
                foreach (var id in GameIds) if (Completed.Count < RoundsToday) Completed.Add(id);
                DinnerCalled = Departed = AccessDecided = true;
                if (seeded) { Tokens -= ConnectionCost; DinnerPaid = true; }
            }
            Save();
        }

        /// <summary>Move on to the next morning. Savings and history carry over; the day's counters reset.</summary>
        public static void NextDay()
        {
            Day = Mathf.Min(Day + 1, FinalDay);
            Connected = false;
            IntroChatDone = false;
            DayDone = false;
            ClearDaily();
            Save();
        }

        /// <summary>Grant the one extra assessment day (only when eligible). Starts Day 6.</summary>
        public static bool TakeExtension()
        {
            if (ExtensionTaken || Day != Days) return false;
            ExtensionOffered = ExtensionTaken = true;
            Outcome = "";
            NextDay();
            return true;
        }

        /// <summary>Settle the ending. Once settled it can't change (the pending extension offer is the only exception).</summary>
        public static void SetOutcome(string outcome)
        {
            if (!string.IsNullOrEmpty(Outcome) && Outcome != "extension_offer") return;
            if (outcome == "extension_offer") ExtensionOffered = true;
            Outcome = outcome;
            DayDone = true;
            Save();
        }

        // ================================================================ afternoon

        public static bool IsDone(string id) => Completed.Contains(id);

        /// <summary>
        /// The one outcome rule, shared by the results page, the reward and Bahb's reaction.
        /// (Same threshold the results page always used; the desktop's old 60% check is gone.)
        /// </summary>
        public static bool IsWin(int score, int max) => max <= 0 || score >= max * 0.75f;

        public static int RewardFor(int score, int max) => IsWin(score, max) ? WinReward : LossReward;

        /// <summary>
        /// A round was played to the end: pay its reward, count it, remember it for the desktop, save.
        /// Call once per actual completion (MinigameScene guards this). Returns the tokens awarded.
        /// </summary>
        public static int CompleteGame(string id, int score, int max)
        {
            int reward = RewardFor(score, max);
            if (!Completed.Contains(id)) Completed.Add(id);
            RoundsToday++;
            ExtraPending = false;   // an insisted round is used up once it's finished
            Tokens += reward;
            TokensToday += reward;
            LastCompleted = id;
            LastScore = score;
            LastMax = max;
            LastWon = IsWin(score, max);
            Save();
            return reward;
        }

        /// <summary>A game can be started right now (the desktop checks this before opening one).</summary>
        public static bool CanPlay => IntroChatDone && !Departed && (!DinnerCalled || ExtraPending);

        /// <summary>The dinner call or a "one more round?" decision is due.</summary>
        public static bool BoundaryDue => !Departed && (DinnerCalled ? !ExtraPending : RoundsToday >= DinnerCall);

        // ================================================================ evening

        /// <summary>Pay for tonight's dinner connection. Safe to call twice: one payment covers the evening.</summary>
        public static bool BuyDinner(bool againstHisWishes)
        {
            if (DinnerPaid) return true;
            if (Tokens < ConnectionCost) return false;
            Tokens -= ConnectionCost;
            DinnerPaid = true;
            if (againstHisWishes) Incident("refused");
            AccessDecided = true;
            Save();
            return true;
        }

        /// <summary>Dinner started connected: count this evening once.</summary>
        public static void CreditEvening()
        {
            if (!DinnerPaid || EveningCredited) return;
            EveningCredited = true;
            ConnectedEvenings++;
            Incident("connected");
            Save();
        }

        // ================================================================ chat log / flags

        public static void Log(string who, string text)
        {
            ChatLog.Add(new ChatLine(who, text));
            if (ChatLog.Count > 40) ChatLog.RemoveAt(0);
        }

        public static bool Flag(string f) => Flags.Contains(f);
        public static void SetFlag(string f) { Flags.Add(f); }

        // ================================================================ save

        public static void Save()
        {
            PlayerPrefs.SetInt("fe_ver", SaveVersion);
            PlayerPrefs.SetInt("fe_day", Day);
            PlayerPrefs.SetInt("fe_tokens", Tokens);
            PlayerPrefs.SetInt("fe_tokens_today", TokensToday);
            PlayerPrefs.SetInt("fe_connected", Connected ? 1 : 0);
            PlayerPrefs.SetInt("fe_intro", IntroChatDone ? 1 : 0);
            PlayerPrefs.SetInt("fe_daydone", DayDone ? 1 : 0);
            PlayerPrefs.SetString("fe_done", string.Join(",", Completed));
            PlayerPrefs.SetInt("fe_rounds", RoundsToday);
            PlayerPrefs.SetInt("fe_beats", BeatsHeard);
            PlayerPrefs.SetInt("fe_called", DinnerCalled ? 1 : 0);
            PlayerPrefs.SetInt("fe_extra", ExtraRounds);
            PlayerPrefs.SetInt("fe_extra_pending", ExtraPending ? 1 : 0);
            PlayerPrefs.SetInt("fe_departed", Departed ? 1 : 0);
            PlayerPrefs.SetInt("fe_access", AccessDecided ? 1 : 0);
            PlayerPrefs.SetInt("fe_paid", DinnerPaid ? 1 : 0);
            PlayerPrefs.SetInt("fe_credited", EveningCredited ? 1 : 0);
            PlayerPrefs.SetInt("fe_evenings", ConnectedEvenings);
            PlayerPrefs.SetString("fe_incidents", string.Join(",", Incidents));
            PlayerPrefs.SetInt("fe_ext_offered", ExtensionOffered ? 1 : 0);
            PlayerPrefs.SetInt("fe_ext_taken", ExtensionTaken ? 1 : 0);
            PlayerPrefs.SetString("fe_outcome", Outcome);
            PlayerPrefs.SetString("fe_flags", string.Join(",", Flags));
            PlayerPrefs.Save();
        }

        public static void Load()
        {
            if (!HasSave) return;
            int ver = PlayerPrefs.GetInt("fe_ver", 1);
            ExtensionTaken = ver >= 2 && PlayerPrefs.GetInt("fe_ext_taken", 0) == 1;
            ExtensionOffered = ver >= 2 && PlayerPrefs.GetInt("fe_ext_offered", 0) == 1;
            Day = Mathf.Clamp(PlayerPrefs.GetInt("fe_day", 1), 1, FinalDay);
            Tokens = PlayerPrefs.GetInt("fe_tokens", 0);
            TokensToday = PlayerPrefs.GetInt("fe_tokens_today", 0);
            Connected = PlayerPrefs.GetInt("fe_connected", 1) == 1;
            IntroChatDone = PlayerPrefs.GetInt("fe_intro", 0) == 1;
            DayDone = PlayerPrefs.GetInt("fe_daydone", 0) == 1;
            Completed.Clear();
            foreach (var s in PlayerPrefs.GetString("fe_done", "").Split(','))
                if (!string.IsNullOrEmpty(s)) Completed.Add(s);
            Flags.Clear();
            foreach (var s in PlayerPrefs.GetString("fe_flags", "").Split(','))
                if (!string.IsNullOrEmpty(s)) Flags.Add(s);
            Incidents.Clear();

            if (ver >= 2)
            {
                RoundsToday = PlayerPrefs.GetInt("fe_rounds", Completed.Count);
                BeatsHeard = PlayerPrefs.GetInt("fe_beats", 0);
                DinnerCalled = PlayerPrefs.GetInt("fe_called", 0) == 1;
                ExtraRounds = PlayerPrefs.GetInt("fe_extra", 0);
                ExtraPending = PlayerPrefs.GetInt("fe_extra_pending", 0) == 1;
                Departed = PlayerPrefs.GetInt("fe_departed", 0) == 1;
                AccessDecided = PlayerPrefs.GetInt("fe_access", 0) == 1;
                DinnerPaid = PlayerPrefs.GetInt("fe_paid", 0) == 1;
                EveningCredited = PlayerPrefs.GetInt("fe_credited", 0) == 1;
                ConnectedEvenings = PlayerPrefs.GetInt("fe_evenings", 0);
                foreach (var s in PlayerPrefs.GetString("fe_incidents", "").Split(','))
                    if (!string.IsNullOrEmpty(s)) Incidents.Add(s);
                Outcome = PlayerPrefs.GetString("fe_outcome", "");
            }
            else
            {
                // A save from before the assessment rewrite. Keep day, tokens and flags; invent nothing:
                // no connected dinners (old paid mornings were not dinners), no incidents, no control.
                RoundsToday = PlayerPrefs.GetInt("fe_rounds", Completed.Count);
                int due = 0;
                foreach (int r in BeatRounds) if (RoundsToday >= r) due++;
                BeatsHeard = PlayerPrefs.GetInt("fe_beats", due);
                // The old afternoon ended after five games: treat that as already gone down (camera dinner).
                Departed = AccessDecided = DinnerCalled = Completed.Count >= GameIds.Length;
                ExtraRounds = 0; ExtraPending = false; DinnerPaid = false; EveningCredited = false;
                ConnectedEvenings = 0; Outcome = "";
                if (Day > Days) Day = Days;
            }
        }

        /// <summary>Where "Continue" should take you for the current save.</summary>
        public static string ResumeScene()
        {
            if (!string.IsNullOrEmpty(Outcome)) return Scenes.Ending;   // the ending (or the extension offer) is settled
            if (DayDone) return Scenes.Connect;          // EndOfDay was seen; the next morning starts with the boot
            if (!Connected) return Scenes.Connect;
            if (Departed && AccessDecided) return Scenes.Dinner;
            return Scenes.Desktop;                       // afternoon, dinner call, or tonight's access decision
        }

        /// <summary>
        /// Per-day art: returns "name_d2"/"name_d3" when that variant exists, otherwise "name".
        /// Variants are generated by Tools/gen_art.py (day_art()). Day 6 falls back to Day 5's.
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
