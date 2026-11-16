using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The PlayPal Chat window: layout helper (edit-mode safe) plus the runtime helpers the
    /// scripts use to make Bahb type, show reply buttons and print system lines.
    /// Used by the desktop (Days 1-3) and the final act (EndingScene).
    /// Not a MonoBehaviour: the scene keeps the references in its own serialized fields.
    /// </summary>
    public class ChatView
    {
        // ------------------------------------------------------------ layout

        /// <summary>Build the chat window. Returns the window frame.</summary>
        public static RectTransform Layout(Transform stage, string title, out Image avatar, out RectTransform log,
                                           out RectTransform options, out Text typing, out Text status, out Image statusDot)
        {
            var win = UI.Window(stage, title, out var body, Art.Get("icon_playpal"));
            win.Place(838, 12, 430, 662);

            var head = UI.Bevel(body, UI.Sunken, "Header");
            head.RT().Place(0, 0, 414, 70);
            avatar = UI.Img(head.transform, Art.Get("bahb_neutral"), null, "Avatar");
            avatar.RT().Place(6, 4, 52, 62);
            UI.Label(head.transform, "Bahb", 20, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "Name").RT().Place(66, 8, 300, 28);
            statusDot = UI.Panel(head.transform, new Color32(26, 170, 42, 255), "OnlineDot");
            statusDot.RT().Place(68, 44, 10, 10);
            status = UI.Label(head.transform, "online", 14, UI.Gray, TextAnchor.UpperLeft, null, FontStyle.Normal, "Status");
            status.RT().Place(84, 38, 300, 22);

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
            return win;
        }

        // ------------------------------------------------------------ runtime

        readonly RectTransform log, options;
        readonly Text typing, status;
        readonly Image avatar, room, statusDot;
        readonly bool record;

        /// <summary>Index of the reply picked in the last <see cref="Choose"/>.</summary>
        public int Chosen { get; private set; } = -1;

        /// <param name="host">The scene that owns the chat (kept for API symmetry; coroutines are started by the caller).</param>
        /// <param name="room">Bahb's big sprite in the room (optional).</param>
        /// <param name="record">Save lines to GameState.ChatLog so they come back after a minigame.</param>
        public ChatView(MonoBehaviour host, RectTransform log, RectTransform options, Text typing, Image avatar,
                        Image room = null, Text status = null, Image statusDot = null, bool record = true)
        {
            this.log = log; this.options = options; this.typing = typing;
            this.avatar = avatar; this.room = room; this.status = status; this.statusDot = statusDot; this.record = record;
        }

        public void Clear() => UI.Clear(log);

        public void Restore()
        {
            foreach (var l in GameState.ChatLog) AddLine(l.Who, l.Text, false);
        }

        public Text AddLine(string who, string text, bool save = true)
        {
            if (save && record) GameState.Log(who, text);
            Text t;
            if (who == "bahb")
                t = UI.Label(log, BahbPrefix + text, 19, UI.Ink, TextAnchor.UpperLeft, Fonts.Kid, FontStyle.Normal, "Line");
            else if (who == "pal")
                t = UI.Label(log, "<color=#a02030>PlayPal:</color> " + text, 16, UI.Ink, TextAnchor.UpperLeft, Fonts.UIBold, FontStyle.Normal, "Line");
            else
                t = UI.Label(log, text, 14, new Color(0.45f, 0.45f, 0.45f), TextAnchor.UpperCenter, null, FontStyle.Italic, "Line");
            while (log.childCount > 24) Object.DestroyImmediate(log.GetChild(0).gameObject);
            return t;
        }

        const string BahbPrefix = "<b><color=#2050c0>Bahb:</color></b> ";

        /// <summary>
        /// Bahb types something, and PlayPal "corrects" it a moment later
        /// (shown with a small "edited by PlayPal" note). The saved log keeps only the edit.
        /// </summary>
        public IEnumerator BahbEdited(string text, string edited, string mood = "sad")
        {
            typing.text = "Bahb is typing...";
            yield return Keys(Mathf.Clamp(0.45f + text.Length * 0.035f, 0.6f, 2.0f));
            typing.text = "";
            SetMood(mood);
            var line = AddLine("bahb", text, false);
            AudioManager.Play("notify", 0.6f);
            yield return new WaitForSeconds(1.4f);
            AudioManager.Play("glitch", 0.35f);
            line.text = BahbPrefix + edited + "  <size=12><color=#909090>(edited by PlayPal)</color></size>";
            if (record) GameState.Log("bahb", edited);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>PlayPal writes on its own. Nobody picked this.</summary>
        public IEnumerator PalSays(string text)
        {
            ClearOptions();
            typing.text = "PlayPal is typing...";
            yield return new WaitForSeconds(1.6f);
            typing.text = "";
            AddLine("pal", text);
            AudioManager.Play("msg_pop", 0.6f, 0.8f);
            yield return new WaitForSeconds(0.6f);
        }

        public void Sys(string text) => AddLine("sys", text);

        /// <summary>Called with the face name (bahb_&lt;face&gt;) whenever the mood changes; for rooms not drawn with sprites.</summary>
        public System.Action<string> FaceChanged;

        public void SetMood(string mood)
        {
            var face = GameState.Face(mood);   // he looks normal until Day 4
            FaceChanged?.Invoke(face);
            var s = Art.Get("bahb_" + face);
            if (s == null) return;
            if (room != null) room.sprite = s;
            if (avatar != null) avatar.sprite = s;
        }

        public void SetStatus(string text, Color dot)
        {
            if (status != null) status.text = text;
            if (statusDot != null) statusDot.color = dot;
        }

        /// <summary>
        /// Bahb types a message. You can hear the keys. <paramref name="hesitate"/> makes him
        /// start, stop, and start again (Days 2-3).
        /// </summary>
        public IEnumerator Bahb(string text, string mood = "neutral", float hesitate = 0f)
        {
            typing.text = "Bahb is typing...";
            if (hesitate > 0f && Random.value < hesitate)
            {
                yield return Keys(0.5f + Random.value * 0.6f);
                typing.text = "";
                yield return new WaitForSeconds(0.8f + Random.value * 1.2f);
                typing.text = "Bahb is typing...";
            }
            yield return Keys(Mathf.Clamp(0.45f + text.Length * 0.035f, 0.6f, 2.0f));
            typing.text = "";
            SetMood(mood);
            AddLine("bahb", text);
            AudioManager.Play("notify", 0.6f);
            yield return new WaitForSeconds(0.35f);
        }

        IEnumerator Keys(float seconds)
        {
            for (float t = 0; t < seconds; t += 0.11f)
            {
                if (Random.value < 0.75f) AudioManager.Play("key", 0.18f, Random.Range(1.1f, 1.3f));
                yield return new WaitForSeconds(0.11f);
            }
        }

        /// <summary>"Bahb is typing..." that never turns into a message.</summary>
        public IEnumerator TypingOnly(float seconds)
        {
            typing.text = "Bahb is typing...";
            yield return Keys(seconds);
            typing.text = "";
        }

        /// <summary>Show reply buttons; sets <see cref="Chosen"/> and echoes the reply as PlayPal.</summary>
        public IEnumerator Choose(params string[] replies)
        {
            Chosen = -1;
            int picked = -1;
            UI.Clear(options);
            for (int i = 0; i < replies.Length; i++)
            {
                int k = i;
                var b = UI.Button(options, replies[i], () => picked = k, 16, FontStyle.Normal, "Reply " + (i + 1));
                float step = replies.Length > 2 ? 37f : 46f;   // three replies still fit in the box
                b.RT().Place(0, i * step, 414, step - 4);
                var t = b.GetComponentInChildren<Text>();
                t.alignment = TextAnchor.MiddleLeft;
                t.RT().Fill(14, 2, 8, 2);
            }
            AudioManager.Play("ui_open", 0.4f);
            while (picked < 0) yield return null;
            Chosen = picked;
            UI.Clear(options);
            AddLine("pal", replies[picked]);
            AudioManager.Play("msg_pop", 0.5f, 1.3f);
            yield return new WaitForSeconds(0.4f);
        }

        public void ClearOptions() => UI.Clear(options);
    }
}
