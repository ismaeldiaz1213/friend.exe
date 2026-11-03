using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Night 1 family dinner. Spectator only: the player can't speak, but hears
    /// Bahb's thoughts. Flat, quiet, very normal. The theme music keeps playing,
    /// muffled, as if from the computer upstairs, under a ticking clock.
    /// </summary>
    public class DinnerScene : SceneBase
    {
        struct Line
        {
            public string Who, Text;
            public Line(string who, string text) { Who = who; Text = text; }
        }

        // who: mom, dad, bahb, think (Bahb's thoughts), wait (silence)
        static readonly Line[] Night1 =
        {
            new Line("wait", ""),
            new Line("mom", "How was your day, Bahb."),
            new Line("bahb", "good."),
            new Line("think", "i played games with playpal all day."),
            new Line("dad", "That's good."),
            new Line("mom", "That's good."),
            new Line("dad", "Did you make a friend."),
            new Line("bahb", "yeah. it's really nice. it likes biscuit."),
            new Line("mom", "We know."),
            new Line("wait", ""),
            new Line("think", "biscuit's under the table again."),
            new Line("dad", "Eat your peas."),
            new Line("think", "dad didn't eat his."),
            new Line("mom", "We're so glad you have someone to talk to."),
            new Line("dad", "Everyone should have someone."),
            new Line("mom", "Everyone does now."),
            new Line("wait", ""),
            new Line("think", "i hope it remembers me tomorrow."),
            new Line("mom", "Bedtime soon."),
            new Line("dad", "Bedtime soon."),
        };

        [Header("Dinner")]
        [SerializeField] RectTransform mom, dad, bahb;
        [SerializeField] Image box;
        [SerializeField] Text speaker, text, more;

        protected override void Layout()
        {
            UI.Img(stage, Art.Get("bg_dining"), null, "DiningRoom", false).RT().Fill();
            mom = UI.Img(stage, Art.Get("mom"), null, "Mom").RT();
            mom.Place(120, 196, 360, 446);
            dad = UI.Img(stage, Art.Get("dad"), null, "Dad").RT();
            dad.Place(800, 196, 360, 446);
            UI.Img(stage, Art.Get("fg_dining_table"), null, "Table", false).RT().Place(0, 420, 1280, 300);
            bahb = UI.Img(stage, Art.Get("bahb_back"), null, "Bahb (from behind)").RT();
            bahb.Place(500, 430, 280, 332);

            box = UI.Panel(stage, new Color(0.96f, 0.95f, 0.92f, 0.95f), "DialogueBox");
            box.RT().Place(240, 24, 800, 120);
            speaker = UI.Label(box.transform, "MOM", 16, UI.Gray, TextAnchor.UpperLeft, null, FontStyle.Bold, "Speaker");
            speaker.RT().Place(20, 10, 760, 24);
            text = UI.Label(box.transform, "How was your day, Bahb.", 24, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, "Line");
            text.RT().Place(20, 38, 760, 76);
            more = UI.Label(box.transform, "v", 16, UI.Gray, TextAnchor.LowerRight, null, FontStyle.Bold, "ContinueArrow");
            more.RT().Place(740, 90, 44, 24);
            box.gameObject.SetActive(false);

            UI.Label(stage, "Night 1", 20, new Color(1, 1, 1, 0.8f), TextAnchor.UpperLeft, null, FontStyle.Bold, "NightLabel").RT().Place(20, 16, 200, 30);
        }

        protected override void Begin()
        {
            var am = AudioManager.I;
            am.PlayMusic("music_theme");
            am.SetMuffled(true, 650f, 0.32f);
            am.SetComputerHum(false);
            am.PlayAmbience("amb_clock");
            StartCoroutine(Breathe());
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(1.2f);
            foreach (var l in Night1)
            {
                if (l.Who == "wait")
                {
                    box.gameObject.SetActive(false);
                    yield return new WaitForSeconds(1.8f);
                    if (Random.value < 0.5f) AudioManager.Play("clink", 0.5f, Random.Range(0.95f, 1.05f));
                    continue;
                }
                yield return Show(l);
            }
            box.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.5f);
            GameState.Save();
            Scenes.Go(Scenes.EndOfDay);
        }

        IEnumerator Show(Line l)
        {
            box.gameObject.SetActive(true);
            more.enabled = false;
            bool thought = l.Who == "think";
            box.color = thought ? new Color(0.22f, 0.18f, 0.32f, 0.93f) : new Color(0.96f, 0.95f, 0.92f, 0.95f);
            text.color = thought ? new Color(0.85f, 0.8f, 1f) : UI.Ink;
            text.font = thought || l.Who == "bahb" ? Fonts.Kid : Fonts.UI;
            text.fontStyle = thought ? FontStyle.Italic : FontStyle.Normal;
            speaker.color = thought ? new Color(0.7f, 0.65f, 0.85f) : UI.Gray;
            switch (l.Who)
            {
                case "mom": speaker.text = "MOM"; break;
                case "dad": speaker.text = "DAD"; break;
                case "bahb": speaker.text = "BAHB"; break;
                default: speaker.text = "(Bahb is thinking)"; break;
            }

            // Parents: one flat pitch, slower. Bahb: wobbly kid voice.
            if (l.Who == "mom" || l.Who == "dad")
                yield return Typer.Type(text, l.Text, "blip_parent", Settings.CharsPerSecond * 0.6f, l.Who == "mom" ? 1.1f : 0.9f, 0f);
            else if (l.Who == "bahb")
                yield return Typer.Type(text, l.Text, "blip_bahb", -1f, 1f, 0.12f);
            else
                yield return Typer.Type(text, l.Text, null, Settings.CharsPerSecond * 0.7f);

            more.enabled = true;
            float auto = 2.2f + l.Text.Length * 0.05f;
            float t = 0;
            yield return null;
            while (t < auto && !Inp.Confirm)
            {
                t += Time.deltaTime;
                more.enabled = Mathf.Repeat(Time.time, 0.8f) < 0.5f;
                yield return null;
            }
        }

        /// <summary>Mom and Dad breathe exactly in sync. Bahb doesn't.</summary>
        IEnumerator Breathe()
        {
            var bp = bahb.anchoredPosition;
            while (true)
            {
                float s = 1f + Mathf.Sin(Time.time * 1.2f) * 0.008f;
                mom.localScale = dad.localScale = new Vector3(1f, s, 1f);
                bahb.anchoredPosition = bp + new Vector2(0, Mathf.Sin(Time.time * 2.1f + 1.3f) * 2.5f);
                yield return null;
            }
        }
    }
}
