using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Opening: the computer boots, and a parent runs the "PlayPal Setup" wizard,
    /// typing in Bahb's details and PlayPal's instructions. The player is PlayPal,
    /// so all they can do is press Next. Each wizard page is its own GameObject
    /// under Wizard/Body/Pages.
    /// </summary>
    public class SetupScene : SceneBase
    {
        [Header("Boot")]
        [SerializeField] Image background;
        [SerializeField] GameObject bootScreen;
        [SerializeField] Text bootText;

        [Header("Wizard")]
        [SerializeField] GameObject wizard;
        [SerializeField] Text heading;
        [SerializeField] Button backButton, nextButton, cancelButton;
        [SerializeField] GameObject pageWelcome, pageChild, pagePrompt, pageAck, pageConnect, pageProgress;
        [SerializeField] Text nameField, ageField, likesField, dislikesField, promptField, connectText;
        [SerializeField] Image progressFill;
        [SerializeField] Text progressStatus;

        bool advance;

        protected override void Layout()
        {
            background = UI.Panel(stage, UI.Teal, "Desktop");
            background.RT().Fill(-400, -200, -400, -200);

            var boot = UI.Panel(stage, Color.black, "BootScreen");
            boot.RT().Fill(-400, -200, -400, -200);
            bootScreen = boot.gameObject;
            bootText = UI.Label(boot.transform, "", 18, new Color(0.75f, 0.75f, 0.75f), TextAnchor.UpperLeft, Fonts.Mono, FontStyle.Normal, "BootText");
            bootText.RT().Fill(460, 250, 460, 250);

            // wizard window
            var root = UI.Node(stage, "Wizard");
            root.Fill();
            wizard = root.gameObject;
            var win = UI.Window(root, "PlayPal Setup", out var body, Art.Get("icon_playpal"));
            win.Place(300, 120, 680, 460);

            var side = UI.Panel(body, new Color32(0, 96, 112, 255), "SideBanner");
            side.RT().Place(0, 0, 190, 352);
            var mascotSlot = UI.Img(side.transform, null, null, "PlayPal");
            mascotSlot.RT().Place(15, 90, 160, 160);
            PixelPortrait.Build(mascotSlot, PixelStage.Asset<CharacterDesign>("Characters/playpal.asset"), 2, 16, "playpal");   // pixel-art PlayPal, 2x

            heading = UI.Label(body, "Welcome to PlayPal!", 22, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "Heading");
            heading.RT().Place(210, 6, 440, 40);

            var pages = UI.Node(body, "Pages");
            pages.Place(210, 52, 446, 296);

            pageWelcome = TextPage(pages, "Page1 Welcome",
                "PlayPal is a friend who is always there.\n\n" +
                "This wizard will set up PlayPal for your child.\n\n" +
                "Click Next to continue.").gameObject;

            var child = Page(pages, "Page2 Child");
            pageChild = child.gameObject;
            nameField = Field(child, "Child's name:", 0);
            ageField = Field(child, "Age:", 64);
            likesField = Field(child, "Likes:", 128);
            dislikesField = Field(child, "Doesn't like:", 192);

            var prompt = Page(pages, "Page3 Prompt");
            pagePrompt = prompt.gameObject;
            UI.Label(prompt, "What should PlayPal know?", 16).RT().Place(0, 0, 446, 26);
            promptField = Box(prompt, 0, 32, 446, 150);

            pageAck = TextPage(pages, "Page4 Acknowledge", "PlayPal, do you understand your instructions?").gameObject;
            connectText = TextPage(pages, "Page5 Connect", "");
            pageConnect = connectText.gameObject;

            var prog = Page(pages, "Page6 Progress");
            pageProgress = prog.gameObject;
            var bar = UI.Bevel(prog, UI.Sunken, "ProgressBar");
            bar.RT().Place(0, 80, 440, 34);
            progressFill = UI.Panel(bar.transform, UI.Navy, "Fill");
            progressFill.RT().Place(4, 4, 0, 26);
            progressStatus = UI.Label(prog, "Dialing...", 16, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, "Status");
            progressStatus.RT().Place(0, 130, 440, 30);

            UI.Bevel(body, UI.Sunken, "Separator").RT().Place(0, 360, 664, 4);
            backButton = UI.Button(body, "< Back", null, 16, FontStyle.Normal, "BackButton");
            backButton.RT().Place(286, 374, 110, 32);
            backButton.GetComponentInChildren<Text>().color = new Color(0.55f, 0.55f, 0.55f);
            nextButton = UI.Button(body, "Next >", null, 16, FontStyle.Normal, "NextButton");
            nextButton.RT().Place(400, 374, 110, 32);
            cancelButton = UI.Button(body, "Cancel", null, 16, FontStyle.Normal, "CancelButton");
            cancelButton.RT().Place(540, 374, 110, 32);

            foreach (var p in new[] { pageChild, pagePrompt, pageAck, pageConnect, pageProgress }) p.SetActive(false);
            wizard.SetActive(false);
        }

        RectTransform Page(Transform parent, string name)
        {
            var p = UI.Node(parent, name);
            p.Fill();
            return p;
        }

        Text TextPage(Transform parent, string name, string text)
        {
            var t = UI.Label(parent, text, 17, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, name);
            t.RT().Fill();
            return t;
        }

        Text Field(Transform page, string label, float y)
        {
            UI.Label(page, label, 16, UI.Ink, TextAnchor.MiddleLeft).RT().Place(0, y, 130, 34);
            return Box(page, 132, y, 300, 34);
        }

        Text Box(Transform page, float x, float y, float w, float h)
        {
            var b = UI.Bevel(page, UI.Sunken, "Field");
            b.RT().Place(x, y, w, h);
            var t = UI.Label(b.transform, "", 16, UI.Ink, TextAnchor.UpperLeft, Fonts.Mono, FontStyle.Normal, "Value");
            t.RT().Fill(8, 7, 8, 4);
            return t;
        }

        // ================================================================ runtime

        protected override void Begin()
        {
            // No music during setup (Run() stops it at boot): just the computer running.
            // The music starts on the desktop, once Bahb picks up.
            AudioManager.I.SetMuffled(false);
            AudioManager.I.StopAmbience();
            UI.On(nextButton, () => advance = true);
            UI.On(backButton, () => AudioManager.Play("ui_error"));
            UI.On(cancelButton, () => AudioManager.Play("ui_error"));   // you can't cancel. it just beeps.
            StartCoroutine(Run());
        }

        void ShowPage(GameObject page)
        {
            foreach (var p in new[] { pageWelcome, pageChild, pagePrompt, pageAck, pageConnect, pageProgress })
                p.SetActive(p == page);
        }

        IEnumerator Run()
        {
            // --- boot -----------------------------------------------------------
            bootScreen.SetActive(true);
            wizard.SetActive(false);
            AudioManager.I.Music.Stop();
            AudioManager.I.SetComputerHum(true, 0.7f);
            AudioManager.Play("hdd", 0.8f);
            string[] lines =
            {
                "PlayPal Home BIOS v1.0",
                "Memory test ........ 640K OK",
                "Detecting family members ... 3 found",
                "Detecting pets ............. 1 found",
                "Loading PLAYPAL.SYS",
                "",
                "Starting up...",
            };
            string acc = "";
            yield return new WaitForSeconds(0.6f);
            foreach (var l in lines)
            {
                acc += l + "\n";
                bootText.text = acc;
                AudioManager.Play("key", 0.4f);
                if (l.StartsWith("Loading")) AudioManager.Play("hdd", 0.6f);
                yield return new WaitForSeconds(l.Length == 0 ? 0.2f : 0.34f);
            }
            yield return new WaitForSeconds(0.6f);
            bootScreen.SetActive(false);
            AudioManager.Play("startup");
            yield return new WaitForSeconds(1.6f);

            // --- wizard ---------------------------------------------------------
            UI.Show(this, wizard);

            heading.text = "Welcome to PlayPal!";
            ShowPage(pageWelcome);
            yield return WaitNext();

            heading.text = "About your child";
            ShowPage(pageChild);
            foreach (var f in new[] { nameField, ageField, likesField, dislikesField }) f.text = "";
            nextButton.interactable = false;
            yield return new WaitForSeconds(0.6f);
            yield return Parent(nameField, "Bahb");
            yield return Parent(ageField, "9");
            yield return Parent(likesField, "dogs, candy, drawing");
            yield return Parent(dislikesField, "being alone");
            nextButton.interactable = true;
            yield return WaitNext();

            heading.text = "Instructions for PlayPal";
            ShowPage(pagePrompt);
            promptField.text = "";
            nextButton.interactable = false;
            yield return new WaitForSeconds(0.8f);
            yield return Parent(promptField, "You are about to speak to Bahb. He needs a friend for the summer. Make no mistakes.");
            yield return new WaitForSeconds(0.6f);
            // The trial: the parents promised Bahb he can try PlayPal until it ends. Failing it means deletion.
            yield return Parent(promptField, "\n\nYou will be assessed for " + GameState.Days +
                                " days. We told him he can try you until then. If you are not right for him, you will be deleted.", promptField.text);
            yield return new WaitForSeconds(0.5f);
            nextButton.interactable = true;
            yield return WaitNext();

            heading.text = "Instructions received";
            ShowPage(pageAck);
            UI.SetLabel(nextButton, "Yes");
            AudioManager.Play("ding", 0.6f);
            yield return WaitNext();

            heading.text = "Ready to connect";
            connectText.text =
                "PlayPal will now connect to Bahb.\n\n" +
                "Trial period:   " + GameState.Days + " days\n" +
                "Assessment:     daily, by FAMILY (D:)\n" +
                "Not right for Bahb:   PlayPal is deleted\n\n" +
                "Tokens are earned by playing games together.\n" +
                "Coming to dinner with Bahb: " + GameState.ConnectionCost + " tokens.";
            ShowPage(pageConnect);
            UI.SetLabel(nextButton, "Connect");
            yield return WaitNext();
            nextButton.interactable = false;

            // The first connection: ~20 seconds of nothing but the modem.
            // The music starts for the first time once Bahb is on the other end.
            heading.text = "Connecting...";
            ShowPage(pageProgress);
            AudioManager.I.StopMusic(1.2f);
            yield return new WaitForSecondsRealtime(1.6f);
            AudioManager.Play("dialup_long", 0.9f);

            // Statuses timed to dialup_long (a real modem recording, see Tools/get_audio.py):
            // dial tone 0.2s, DTMF 1.2s, calling tones 4.7s, answer 8.2s, 2100 Hz 12.2s, handshake 15.7s.
            (float at, string text, float bar)[] steps =
            {
                (0.0f, "Waiting for dial tone...", 0.03f),
                (1.2f, "Dialing 555-0192...", 0.10f),
                (4.6f, "Ringing...", 0.18f),
                (8.2f, "Remote computer answered.", 0.30f),
                (12.2f, "Verifying user name and password...", 0.42f),
                (15.7f, "Negotiating...", 0.60f),
                (18.4f, "Logging on to network...", 0.88f),
                (19.9f, "Connected to: BAHB", 1.00f),
            };
            float shown = 0f;
            int step = 0;
            for (float t = 0; t < 21f; t += Time.unscaledDeltaTime)
            {
                while (step < steps.Length - 1 && t >= steps[step + 1].at) step++;
                progressStatus.text = steps[step].text;
                shown = Mathf.MoveTowards(shown, steps[step].bar, Time.unscaledDeltaTime * 0.12f);  // crawls, then stalls
                progressFill.RT().Place(4, 4, 432 * shown, 26);
                yield return null;
            }
            GameState.Save();
            Scenes.Go(Scenes.Desktop);   // the desktop starts the music again
        }

        /// <summary>The parent types. Perfectly evenly. No mistakes.</summary>
        IEnumerator Parent(Text field, string text, string already = "")
        {
            for (int i = 1; i <= text.Length; i++)
            {
                field.text = already + text.Substring(0, i) + "_";
                if (text[i - 1] != ' ') AudioManager.Play("key", 0.5f, 1f);
                yield return new WaitForSeconds(0.085f);
            }
            field.text = already + text;
            yield return new WaitForSeconds(0.35f);
        }

        IEnumerator WaitNext()
        {
            advance = false;
            while (!advance) yield return null;
            advance = false;
        }
    }
}
