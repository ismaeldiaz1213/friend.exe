using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FriendExe.Tests
{
    /// <summary>
    /// The assessment rules (issues #1-#7) at the GameState level: rewards, the afternoon cap, dinner purchase,
    /// connected-evening history, the final-night gate, the extension and save/load.
    /// Run: Window > General > Test Runner > EditMode > Run All. Your save is backed up and restored around each test.
    /// The scene flow itself (dialogue, buttons, STAY window) still needs a Play Mode pass.
    /// </summary>
    public class GameStateTests
    {
        static readonly string[] IntKeys =
        {
            "fe_ver", "fe_day", "fe_tokens", "fe_tokens_today", "fe_connected", "fe_intro", "fe_daydone", "fe_rounds", "fe_beats",
            "fe_called", "fe_extra", "fe_extra_pending", "fe_departed", "fe_access", "fe_paid", "fe_credited", "fe_evenings",
            "fe_ext_offered", "fe_ext_taken", "fe_forced",
        };
        static readonly string[] StringKeys = { "fe_done", "fe_flags", "fe_incidents", "fe_outcome", "fe_ending" };

        readonly Dictionary<string, int> ints = new Dictionary<string, int>();
        readonly Dictionary<string, string> strings = new Dictionary<string, string>();

        [SetUp]
        public void BackUp()
        {
            ints.Clear(); strings.Clear();
            foreach (var k in IntKeys) if (PlayerPrefs.HasKey(k)) ints[k] = PlayerPrefs.GetInt(k);
            foreach (var k in StringKeys) if (PlayerPrefs.HasKey(k)) strings[k] = PlayerPrefs.GetString(k);
            GameState.NewGame();
        }

        [TearDown]
        public void Restore()
        {
            foreach (var k in IntKeys) PlayerPrefs.DeleteKey(k);
            foreach (var k in StringKeys) PlayerPrefs.DeleteKey(k);
            foreach (var kv in ints) PlayerPrefs.SetInt(kv.Key, kv.Value);
            foreach (var kv in strings) PlayerPrefs.SetString(kv.Key, kv.Value);
            PlayerPrefs.Save();
            GameState.Load();
        }

        static void Win(string id = "memory") => GameState.CompleteGame(id, 10, 10);
        static void Lose(string id = "memory") => GameState.CompleteGame(id, 0, 10);

        // ---------------------------------------------------------------- #1 rewards

        [Test]
        public void WinPaysTwo_LossPaysOne_ResultAndRewardAgree()
        {
            Assert.AreEqual(2, GameState.CompleteGame("sound", 4, 5));   // 80%: a win
            Assert.IsTrue(GameState.LastWon);
            Assert.AreEqual(1, GameState.CompleteGame("sound", 3, 5));   // 60%: a loss (the results page's rule)
            Assert.IsFalse(GameState.LastWon);
            Assert.AreEqual(3, GameState.Tokens);
            Assert.AreEqual(2, GameState.RoundsToday);
            Assert.AreEqual(1, GameState.Completed.Count, "replaying a game counts the round, not a new game");
        }

        // ---------------------------------------------------------------- #2 the afternoon cap

        [Test]
        public void DinnerIsCalledAfterThreeRounds_AcrossAnyGames()
        {
            GameState.IntroChatDone = true;   // the day's opening chat unlocks the games
            Win("memory"); Lose("memory");
            Assert.IsFalse(GameState.BoundaryDue);
            Assert.IsTrue(GameState.CanPlay);
            Lose("dog");
            Assert.IsTrue(GameState.BoundaryDue, "three completed rounds, losses included, call dinner");
            GameState.DinnerCalled = true;
            Assert.IsFalse(GameState.CanPlay, "after the call a round needs an explicit insist");
            GameState.ExtraRounds = 1; GameState.ExtraPending = true;
            Assert.IsTrue(GameState.CanPlay);
            Assert.IsFalse(GameState.BoundaryDue);
            Lose("smell");
            Assert.IsFalse(GameState.ExtraPending, "the insisted round is used up, even by a loss");
            Assert.IsTrue(GameState.BoundaryDue);
        }

        [Test]
        public void NextDayKeepsSavingsAndHistory_ResetsTheAfternoon()
        {
            Win(); Win(); Win();
            GameState.DinnerCalled = true; GameState.ExtraRounds = 2; GameState.Departed = true;
            GameState.Incident("late");
            GameState.NextDay();
            Assert.AreEqual(2, GameState.Day);
            Assert.AreEqual(6, GameState.Tokens);
            Assert.AreEqual(0, GameState.RoundsToday);
            Assert.AreEqual(0, GameState.ExtraRounds);
            Assert.IsFalse(GameState.DinnerCalled || GameState.Departed || GameState.DinnerPaid);
            Assert.IsTrue(GameState.Had("late"));
        }

        // ---------------------------------------------------------------- #3 buying dinner

        [Test]
        public void SpecEconomy_SixAfterDayOne_TwelveThenTwoAfterBuyingOnDayTwo()
        {
            Win(); Win(); Win();
            Assert.AreEqual(6, GameState.Tokens);
            GameState.NextDay();
            Win(); Win(); Win();
            Assert.AreEqual(12, GameState.Tokens);
            Assert.IsTrue(GameState.BuyDinner(false));
            Assert.AreEqual(2, GameState.Tokens);
            Assert.IsTrue(GameState.BuyDinner(false), "buying again tonight is a no-op");
            Assert.AreEqual(2, GameState.Tokens, "one payment covers the evening");
        }

        [Test]
        public void NotEnoughTokens_NoSubsidy()
        {
            Lose(); Lose(); Lose();
            Assert.IsFalse(GameState.BuyDinner(false));
            Assert.AreEqual(3, GameState.Tokens);
            Assert.IsFalse(GameState.DinnerPaid);
            Assert.IsFalse(GameState.PalInsideBahb, "without paying PlayPal watches the camera");
        }

        [Test]
        public void ForcedConnectionCostsTheSameAndIsRemembered()
        {
            GameState.Tokens = 10;
            Assert.IsTrue(GameState.BuyDinner(true));
            Assert.AreEqual(0, GameState.Tokens);
            Assert.IsTrue(GameState.HadToday("refused"));
            Assert.IsTrue(GameState.Pressured);
        }

        // ---------------------------------------------------------------- #5 connected evenings

        [Test]
        public void ConnectedEveningCountsOncePerEvening()
        {
            GameState.Tokens = 10;
            GameState.BuyDinner(false);
            GameState.CreditEvening();
            GameState.CreditEvening();   // re-entering the same dinner
            Assert.AreEqual(1, GameState.ConnectedEvenings);
            Assert.AreEqual(1, GameState.Milestone);
            GameState.NextDay();
            GameState.CreditEvening();   // not paid tonight
            Assert.AreEqual(1, GameState.ConnectedEvenings);
        }

        // ---------------------------------------------------------------- #6 the final-night gate

        [Test]
        public void HoldingNeedsThreeEveningsAndTheFinalNight()
        {
            GameState.DevStart(4, atDinner: true, seeded: true);   // nights 2 and 3 connected, tonight paid
            GameState.CreditEvening();
            Assert.AreEqual(3, GameState.ConnectedEvenings);
            Assert.IsFalse(GameState.Entrenched, "a third dinner before the final night can't hold him");

            GameState.DevStart(5, atDinner: true, seeded: true);   // nights 2-4 connected, tonight paid
            GameState.CreditEvening();
            Assert.IsTrue(GameState.FinalNight);
            Assert.AreEqual(4, GameState.ConnectedEvenings);
            Assert.IsTrue(GameState.Entrenched);
        }

        [Test]
        public void ALateFirstOverrideCannotHoldHim()
        {
            GameState.DevStart(5, atDinner: true);
            GameState.Tokens = 10;
            GameState.BuyDinner(true);
            GameState.CreditEvening();
            Assert.AreEqual(1, GameState.ConnectedEvenings);
            Assert.IsFalse(GameState.Entrenched);
            Assert.IsFalse(GameState.ExtensionEligible, "only exactly two connected dinners earn the extension");
        }

        [Test]
        public void OutcomeIsFinalOnceSet()
        {
            GameState.SetOutcome("let_go");
            GameState.SetOutcome("normalized");
            Assert.AreEqual("let_go", GameState.Outcome);
            Assert.AreEqual(Scenes.Ending, GameState.ResumeScene());
        }

        // ---------------------------------------------------------------- #7 the extension

        [Test]
        public void ExtensionOnlyWithExactlyTwo_AndOnlyOnce()
        {
            GameState.DevStart(5);
            GameState.ConnectedEvenings = 2;
            Assert.IsTrue(GameState.ExtensionEligible);
            GameState.SetOutcome("extension_offer");
            Assert.IsTrue(GameState.ExtensionOffered);
            Assert.IsFalse(GameState.ExtensionEligible, "the offer can't be made twice");
            Assert.IsTrue(GameState.TakeExtension());
            Assert.AreEqual(6, GameState.Day);
            Assert.IsTrue(GameState.FinalNight);
            Assert.AreEqual("", GameState.Outcome);
            Assert.AreEqual(2, GameState.ConnectedEvenings, "history carries into Day 6");
            Assert.IsFalse(GameState.TakeExtension(), "no seventh day");
            GameState.NextDay();
            Assert.AreEqual(6, GameState.Day, "Day 6 is the absolute deadline");
        }

        // ---------------------------------------------------------------- save / load

        [Test]
        public void SaveLoadRoundTrip()
        {
            GameState.Day = 3;
            Win(); Lose();
            GameState.DinnerCalled = true; GameState.ExtraRounds = 1; GameState.ExtraPending = true;
            GameState.ConnectedEvenings = 1; GameState.Incident("praise");
            GameState.Save();
            // scribble over the live state, then load it back from the save
            GameState.Day = 1; GameState.Tokens = 0; GameState.RoundsToday = 0; GameState.ExtraRounds = 0;
            GameState.DinnerCalled = GameState.ExtraPending = false; GameState.ConnectedEvenings = 0; GameState.Incidents.Clear();
            GameState.Load();
            Assert.AreEqual(3, GameState.Day);
            Assert.AreEqual(3, GameState.Tokens);
            Assert.AreEqual(2, GameState.RoundsToday);
            Assert.IsTrue(GameState.DinnerCalled && GameState.ExtraPending);
            Assert.AreEqual(1, GameState.ExtraRounds);
            Assert.AreEqual(1, GameState.ConnectedEvenings);
            Assert.IsTrue(GameState.HadOn(3, "praise"));
        }

        [Test]
        public void OldSaveInventsNoHistory()
        {
            PlayerPrefs.DeleteKey("fe_ver");
            PlayerPrefs.SetInt("fe_day", 4);
            PlayerPrefs.SetInt("fe_tokens", 30);
            PlayerPrefs.SetInt("fe_connected", 1);
            PlayerPrefs.SetInt("fe_evenings", 9);              // ignored for an old save
            PlayerPrefs.SetString("fe_done", "memory,sound");
            GameState.Load();
            Assert.AreEqual(4, GameState.Day);
            Assert.AreEqual(30, GameState.Tokens);
            Assert.AreEqual(0, GameState.ConnectedEvenings);
            Assert.AreEqual(0, GameState.Incidents.Count);
            Assert.IsFalse(GameState.Departed);
        }
    }
}
