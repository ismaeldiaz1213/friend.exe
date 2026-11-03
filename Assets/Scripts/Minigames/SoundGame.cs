using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Audio minigame: hear a sound, pick what made it. 6 rounds.
    /// Day 1 sounds are harmless (cat, drum, dog, bell, duck... and someone laughing).
    /// </summary>
    public class SoundGame : MinigameScene
    {
        protected override string GameId => "sound";
        protected override string Title => "What's That Sound?";
        protected override string IconName => "icon_sound";
        protected override string Instructions => "Listen closely!\nPick the thing that made the sound.\n(Click the speaker to hear it again.)";
        protected override string IntroLine => "turn ur volume up!!";

        struct Round
        {
            public string Clip, Answer;
            public string[] Options;
            public Round(string clip, string answer, params string[] options) { Clip = clip; Answer = answer; Options = options; }
        }

        static readonly Round[] Rounds =
        {
            new Round("snd_cat", "Cat", "Cat", "Dog", "Duck", "Bell"),
            new Round("snd_drum", "Drum", "Trumpet", "Drum", "Bell", "Cat"),
            new Round("snd_dog", "Dog", "Duck", "Cat", "Dog", "Drum"),
            new Round("snd_bell", "Bell", "Bell", "Trumpet", "Drum", "Dog"),
            new Round("snd_duck", "Duck", "Cat", "Trumpet", "Duck", "Dog"),
            new Round("snd_laugh", "Laughing", "Laughing", "Crying", "Duck", "Bell"),
        };

        [Header("Sound game")]
        [SerializeField] Text header;
        [SerializeField] Button speaker;
        [SerializeField] Button[] options = new Button[4];

        static string ItemFor(string label)
        {
            switch (label)
            {
                case "Dog": return "biscuit";
                case "Laughing": return "laugh";
                case "Crying": return "cry";
                default: return label.ToLowerInvariant();
            }
        }

        protected override void LayoutGame(RectTransform page)
        {
            header = UI.Label(page, "Sound 1 / 6", 22, UI.Ink, TextAnchor.UpperCenter, null, FontStyle.Bold, "Header");
            header.RT().Place(0, 14, 1056, 34);
            speaker = UI.IconButton(page, Art.Get("item_speaker"), "Play again", 18, "SpeakerButton");
            speaker.RT().Place(438, 56, 180, 180);
            options = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                options[i] = UI.IconButton(page, Art.Get("item_cat"), "Cat", 12, "Option " + (i + 1));
                options[i].RT().Place(132 + i * 204, 280, 180, 200);
            }
        }

        protected override IEnumerator Play()
        {
            maxScore = Rounds.Length;
            int picked = -1;
            string clip = null;
            for (int i = 0; i < 4; i++) { int k = i; UI.On(options[i], () => { if (picked < 0) picked = k; }); }
            UI.On(speaker, () => PlayClue(clip));

            for (int r = 0; r < Rounds.Length; r++)
            {
                var round = Rounds[r];
                clip = round.Clip;
                header.text = "Sound " + (r + 1) + " / " + Rounds.Length;
                for (int i = 0; i < 4; i++) SetOption(options[i], ItemFor(round.Options[i]), round.Options[i]);

                yield return new WaitForSeconds(0.5f);
                PlayClue(clip);
                StartCoroutine(Wiggle(speaker.RT(), 1.0f));

                picked = -1;
                while (picked < 0) yield return null;

                bool correct = round.Options[picked] == round.Answer;
                Tint(options[picked], correct ? RightColor : WrongColor);
                if (correct) { score++; Award(1); AudioManager.Play("correct", 0.7f); }
                else
                {
                    AudioManager.Play("wrong", 0.7f);
                    Tint(options[System.Array.IndexOf(round.Options, round.Answer)], RightColor);
                }

                switch (round.Answer)
                {
                    case "Cat": Say("lol it sounds so mad", "happy"); break;
                    case "Dog": Say("that sounds like biscuit!!", "happy"); break;
                    case "Duck": Say("quack quack", "happy"); break;
                    case "Laughing": Say("that kinda sounds like me", "neutral"); break;
                    default: Say(correct ? "yeah!!" : "aw", correct ? "happy" : "unsure"); break;
                }
                yield return new WaitForSeconds(round.Answer == "Laughing" ? 2.6f : 1.5f);
            }
        }

        void PlayClue(string clip)
        {
            if (string.IsNullOrEmpty(clip)) return;
            var c = AudioManager.I.Clip(clip);
            AudioManager.I.Duck(0.25f, c != null ? c.length + 0.4f : 1.5f);
            AudioManager.Play(clip, 1f);
        }

        IEnumerator Wiggle(RectTransform rt, float duration)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 30f) * 4f * (1 - t / duration));
                yield return null;
            }
            rt.localRotation = Quaternion.identity;
        }
    }
}
