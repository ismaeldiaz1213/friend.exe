using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Audio minigame: hear a sound, pick what made it. 6 rounds.
    ///   Level 1: harmless (cat, drum, dog, bell, duck... and someone laughing).
    ///   Level 2: a whimpering dog, a slammed door, breaking glass, a child crying.
    ///   Level 3: a car crash, crying, yelling, someone hurting, and a heartbeat.
    /// </summary>
    public class SoundGame : MinigameScene
    {
        protected override string GameId => "sound";
        protected override string Title => "What's That Sound?";
        protected override string IconName => "icon_sound";
        protected override string Instructions => "Listen closely!\nPick the thing that made the sound.\n(Click the speaker to hear it again.)";
        protected override string IntroLine => Level == 1 ? "turn ur volume up!!" : Level == 2 ? "can we turn it down a little" : "please turn it off";

        struct Round
        {
            public string Clip, Answer, Line, LineMood;
            public float Pitch;
            public string[] Options;
            public Round(string clip, string answer, string line, string mood, float pitch, params string[] options)
            { Clip = clip; Answer = answer; Line = line; LineMood = mood; Pitch = pitch; Options = options; }
        }

        static readonly Round[] Rounds1 =
        {
            new Round("snd_cat", "Cat", "lol it sounds so mad", "happy", 1f, "Cat", "Dog", "Duck", "Bell"),
            new Round("snd_drum", "Drum", null, null, 1f, "Trumpet", "Drum", "Bell", "Cat"),
            new Round("snd_dog", "Dog", "that sounds like biskit!!", "happy", 1f, "Duck", "Cat", "Dog", "Drum"),
            new Round("snd_bell", "Bell", null, null, 1f, "Bell", "Trumpet", "Drum", "Dog"),
            new Round("snd_duck", "Duck", "quack quack", "happy", 1f, "Cat", "Trumpet", "Duck", "Dog"),
            new Round("snd_laugh", "Laughing", "that kinda sounds like me", "neutral", 1f, "Laughing", "Crying", "Duck", "Bell"),
        };

        static readonly Round[] Rounds2 =
        {
            new Round("snd_dog_sad", "Dog", "is that biskit?", "unsure", 1f, "Dog", "Cat", "Duck", "Bell"),
            new Round("snd_door", "Door", "who slammed the door", "unsure", 1f, "Drum", "Door", "Bell", "Trumpet"),
            new Round("snd_cat_hiss", "Cat", "it sounds scared", "sad", 1f, "Duck", "Dog", "Cat", "Door"),
            new Round("snd_glass", "Glass", "uh oh", "unsure", 1f, "Bell", "Glass", "Drum", "Door"),
            new Round("snd_laugh", "Laughing", "why does it sound slow", "unsure", 0.72f, "Laughing", "Crying", "Duck", "Cat"),
            new Round("snd_cry", "Crying", "thats not funny", "sad", 1f, "Laughing", "Crying", "Dog", "Bell"),
        };

        static readonly Round[] Rounds3 =
        {
            new Round("snd_crash", "Car crash", "turn it down", "scared", 1f, "Car crash", "Drum", "Door", "Glass"),
            new Round("snd_cry_woman", "Crying", "that sounds like mom", "cry", 1f, "Laughing", "Crying", "Yelling", "Duck"),
            new Round("snd_yell", "Yelling", "stop", "scared", 1f, "Yelling", "Laughing", "Dog", "Bell"),
            new Round("snd_pain", "Hurting", "make it stop", "cry", 1f, "Laughing", "Crying", "Hurting", "Yelling"),
            new Round("snd_dog_sad", "Biskit", "BISKIT?", "scared", 0.8f, "Biskit", "Cat", "Duck", "Car crash"),
            new Round("snd_heartbeat", "Heartbeat", "is that me", "scared", 1f, "Drum", "Clock", "Heartbeat", "Door"),
        };

        // Day 4: twisted but not all the way
        static readonly Round[] Rounds4 =
        {
            new Round("snd_dog_sad", "Dog", "thats biskit. hes been doing that all day", "sad", 1f, "Dog", "Dgo", "Duck", "Bell"),
            new Round("snd_door", "Door", "dad does that now", "tired", 1f, "Door", "Drum", "Door?", "Bell"),
            new Round("snd_glass", "Glass", "something broke", "sad", 1f, "Bell", "Glass", "Drum", "Glass"),
            new Round("snd_cry", "Crying", "is that me", "sad", 1f, "Laughing", "Crying", "Crying", "Dog"),
            new Round("snd_laugh", "Laughing", "nobody laughs like that here anymore", "tired", 0.6f, "Laughing", "Laughng", "Cat", "Duck"),
            new Round("snd_cry_woman", "Crying", "mom?", "scared", 1f, "Laughing", "Crying", "Yelling", "Duck"),
        };

        static Round[] Rounds => Day <= 2 ? Rounds1 : Day == 3 ? Rounds2 : Day == 4 ? Rounds4 : Rounds3;

        [Header("Sound game")]
        [SerializeField] Text header;
        [SerializeField] Button speaker;
        [SerializeField] Button[] options = new Button[4];

        static string ItemFor(string label)
        {
            // Day 4's mislabeled options ("Dgo", "Door?") still get a picture
            switch (label.TrimEnd('?'))
            {
                case "Dgo": return "biskit_hurt";
                case "Laughng": return "laugh";
            }
            switch (label.TrimEnd('?'))
            {
                case "Dog": return Level >= 2 ? "biskit_hurt" : "biskit";
                case "Biskit": return GameState.Flag("biskit_dead") ? "biskit_dead" : "biskit_hurt";
                case "Laughing": return "laugh";
                case "Crying": return "cry";
                case "Car crash": return "crash";
                case "Yelling": return "yell";
                case "Hurting": return "hurt";
                case "Heartbeat": return "heart";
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
            var speakerIcon = speaker.transform.Find("Icon");
            if (speakerIcon != null) PixelFit(speakerIcon.GetComponent<Image>());
            var rounds = Rounds;
            maxScore = rounds.Length;
            int picked = -1;
            string clip = null;
            float pitch = 1f;
            for (int i = 0; i < 4; i++) { int k = i; UI.On(options[i], () => { if (picked < 0) picked = k; }); }
            UI.On(speaker, () => PlayClue(clip, pitch));

            for (int r = 0; r < rounds.Length; r++)
            {
                var round = rounds[r];
                clip = round.Clip;
                pitch = round.Pitch;
                header.text = "Sound " + (r + 1) + " / " + rounds.Length;
                for (int i = 0; i < 4; i++) SetOption(options[i], ItemFor(round.Options[i]), Mangle(round.Options[i]));

                yield return new WaitForSeconds(0.5f);
                PlayClue(clip, pitch);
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

                Off();
                if (round.Line != null) Say(round.Line, round.LineMood);
                else Say(correct ? "yeah!!" : "aw", correct ? "happy" : "unsure");
                yield return new WaitForSeconds(round.Line != null && Level > 1 ? 2.4f : round.Answer == "Laughing" ? 2.6f : 1.5f);
            }
        }

        void PlayClue(string clip, float pitch)
        {
            if (string.IsNullOrEmpty(clip)) return;
            var c = AudioManager.I.Clip(clip);
            AudioManager.I.Duck(0.25f, c != null ? c.length / Mathf.Max(0.1f, pitch) + 0.4f : 1.5f);
            AudioManager.Play(clip, 1f, pitch);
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
