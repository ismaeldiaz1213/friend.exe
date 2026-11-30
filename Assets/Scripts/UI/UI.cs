using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// UI toolkit with a Windows-95-ish look (bevelled grey buttons, navy title bars).
    /// Every helper here is safe to call in EDIT mode: the scene layouts are built with
    /// these functions by the "friend.exe > Rebuild Scene Layouts" editor tool and saved
    /// into the .unity files, so everything is visible/editable in the Hierarchy.
    ///
    /// Layout uses a top-left origin:  rt.Place(x, y, w, h)
    /// UI sprites live in Assets/Resources/Art/UI (9-slice borders set by ArtImportSettings).
    /// </summary>
    public static class UI
    {
        public static readonly Color Face = new Color32(192, 192, 192, 255);
        public static readonly Color Navy = new Color32(0, 0, 128, 255);
        public static readonly Color Teal = new Color32(0, 128, 128, 255);
        public static readonly Color Ink = new Color32(20, 16, 24, 255);
        public static readonly Color Gray = new Color32(110, 110, 110, 255);

        public static Sprite Raised => Art.Get("UI/ui_raised");
        public static Sprite RaisedWhite => Art.Get("UI/ui_raised_white");
        public static Sprite Sunken => Art.Get("UI/ui_sunken");
        public static Sprite SunkenGray => Art.Get("UI/ui_sunken_gray");
        public static Sprite TitleGradient => Art.Get("UI/ui_titlebar");
        public static Sprite White => Art.Get("UI/ui_white");
        public static Sprite Check => Art.Get("UI/ui_check");
        public static Sprite Dot => Art.Get("UI/ui_dot");
        public static Texture ScanTexture => Resources.Load<Texture2D>("Art/UI/ui_scanline");

        // ---------------------------------------------------------------- layout

        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280, 720);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return c;
        }

        /// <summary>The fixed 1280x720 design area, centred in a canvas (letterboxed on other aspects).</summary>
        public static RectTransform Stage(Transform canvas, string name = "Stage")
        {
            var stage = Node(canvas, name);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(1280, 720);
            return stage;
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>
        /// Position a box relative to the parent's top-left corner (x right, y down).
        /// The pivot is the box centre so rotation/scale effects look right;
        /// anchoredPosition is therefore (x + w/2, -(y + h/2)).
        /// </summary>
        public static RectTransform Place(this RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x + w * 0.5f, -(y + h * 0.5f));
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Move a Place()d box so its centre sits at (cx, cy) in top-left coordinates.</summary>
        public static void SetCenter(this RectTransform rt, float cx, float cy) => rt.anchoredPosition = new Vector2(cx, -cy);

        /// <summary>Stretch to fill the parent with optional insets.</summary>
        public static RectTransform Fill(this RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform RT(this Component c) => (RectTransform)c.transform;

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Kill(t.GetChild(i).gameObject);
        }

        /// <summary>Destroy that works in both edit mode and play mode.</summary>
        public static void Kill(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o);
            else UnityEngine.Object.DestroyImmediate(o);
        }

        // ---------------------------------------------------------------- widgets

        public static Image Img(Transform parent, Sprite s, Color? color = null, string name = "Image", bool keepAspect = true)
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = s;
            img.color = color ?? Color.white;
            img.preserveAspect = keepAspect;
            img.raycastTarget = false;
            return img;
        }

        public static Image Panel(Transform parent, Color color, string name = "Panel")
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = White;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Bevel(Transform parent, Sprite bevel, string name = "Bevel")
        {
            var img = Node(parent, name).gameObject.AddComponent<Image>();
            img.sprite = bevel;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.5f;   // 2 canvas units per bevel pixel
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size = 16, Color? color = null,
                                 TextAnchor align = TextAnchor.UpperLeft, Font font = null, FontStyle style = FontStyle.Normal,
                                 string name = "Text")
        {
            var t = Node(parent, name).gameObject.AddComponent<Text>();
            font = font != null ? font : Fonts.UI;
            // Use the real bold font files instead of Unity's fake bold.
            if (style == FontStyle.Bold && font == Fonts.UI) { font = Fonts.UIBold; style = FontStyle.Normal; }
            if (style == FontStyle.Bold && font == Fonts.Kid) { font = Fonts.KidBold; style = FontStyle.Normal; }
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color ?? Ink;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Grey bevelled push button. onClick is optional (runtime only; baked scenes wire buttons in Begin()).</summary>
        public static Button Button(Transform parent, string label, Action onClick = null, int fontSize = 16,
                                    FontStyle style = FontStyle.Normal, string name = null)
        {
            var img = Bevel(parent, Raised, name ?? "Button " + label);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { pressedSprite = SunkenGray };
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            if (!string.IsNullOrEmpty(label))
            {
                var t = Label(img.transform, label, fontSize, Ink, TextAnchor.MiddleCenter, null, style, "Label");
                t.RT().Fill(4, 2, 4, 2);
            }
            if (onClick != null) On(b, onClick);
            return b;
        }

        /// <summary>Hook up a click handler at runtime.</summary>
        public static void On(Button b, Action a)
        {
            if (b != null) b.onClick.AddListener(() => a());
        }

        /// <summary>White card-style button with an icon (and optional caption underneath).</summary>
        public static Button IconButton(Transform parent, Sprite icon, string caption, float inset = 12f, string name = null)
        {
            var b = Button(parent, null, null, 16, FontStyle.Normal, name ?? "IconButton " + caption);
            ((Image)b.targetGraphic).sprite = RaisedWhite;
            var ic = Img(b.transform, icon, null, "Icon");
            ic.RT().Fill(inset, inset, inset, caption != null ? inset + 30 : inset);
            if (caption != null)
            {
                var t = Label(b.transform, caption, 18, Ink, TextAnchor.LowerCenter, null, FontStyle.Bold, "Caption");
                t.RT().Fill(4, 4, 4, 8);
            }
            return b;
        }

        public static void SetLabel(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null) t.text = text;
        }

        /// <summary>Win95 window: bevelled frame, gradient title bar, optional close button. Returns the frame; body = client area.</summary>
        public static RectTransform Window(Transform parent, string title, out RectTransform body, out Button close,
                                           bool closable = false, Sprite icon = null)
        {
            var frame = Bevel(parent, Raised, "Window - " + title);
            frame.raycastTarget = true; // block clicks behind the window
            var rt = frame.RT();

            var bar = Img(rt, TitleGradient, null, "TitleBar", false);
            var brt = bar.RT();
            brt.anchorMin = new Vector2(0, 1); brt.anchorMax = new Vector2(1, 1); brt.pivot = new Vector2(0.5f, 1);
            brt.offsetMin = new Vector2(6, -34); brt.offsetMax = new Vector2(-6, -6);

            float textX = 8;
            if (icon != null)
            {
                var ic = Img(brt, icon, null, "Icon");
                ic.RT().Place(4, 2, 24, 24);
                textX = 32;
            }
            var t = Label(brt, title, 16, Color.white, TextAnchor.MiddleLeft, null, FontStyle.Bold, "Title");
            t.RT().Fill(textX, 0, 40, 0);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;

            close = null;
            if (closable)
            {
                close = Button(brt, "x", null, 16, FontStyle.Bold, "CloseButton");
                var xrt = close.RT();
                xrt.anchorMin = xrt.anchorMax = new Vector2(1, 0.5f);
                xrt.pivot = new Vector2(1, 0.5f);
                xrt.anchoredPosition = new Vector2(-3, 0);
                xrt.sizeDelta = new Vector2(26, 22);
            }

            body = Node(rt, "Body");
            body.Fill(8, 40, 8, 8);
            return rt;
        }

        public static RectTransform Window(Transform parent, string title, out RectTransform body, Sprite icon = null)
            => Window(parent, title, out body, out _, false, icon);

        /// <summary>Full-screen click blocker with a dim colour.</summary>
        public static Image Blocker(Transform parent, float alpha = 0.35f)
        {
            var p = Panel(parent, new Color(0, 0, 0, alpha), "Blocker");
            p.raycastTarget = true;
            p.RT().Fill(-2000, -2000, -2000, -2000);
            return p;
        }

        public static Slider Slider(Transform parent, float value, string name = "Slider")
        {
            var root = Node(parent, name);
            var hit = Panel(root, new Color(0, 0, 0, 0), "HitArea");
            hit.raycastTarget = true;
            hit.RT().Fill();
            var track = Bevel(root, Sunken, "Track");
            var trt = track.RT();
            trt.anchorMin = new Vector2(0, 0.5f); trt.anchorMax = new Vector2(1, 0.5f);
            trt.sizeDelta = new Vector2(0, 10);
            trt.anchoredPosition = Vector2.zero;

            var area = Node(root, "HandleArea");
            area.Fill(10, 0, 10, 0);
            var handle = Bevel(area, Raised, "Handle");
            handle.raycastTarget = true;
            handle.RT().sizeDelta = new Vector2(20, 0);

            var s = root.gameObject.AddComponent<Slider>();
            s.handleRect = handle.RT();
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1;
            s.value = value;
            var nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav;
            return s;
        }

        public static Toggle Checkbox(Transform parent, string label, bool value)
        {
            var root = Node(parent, "Checkbox " + label);
            var box = Bevel(root, Sunken, "Box");
            box.raycastTarget = true;
            box.RT().Place(0, 2, 24, 24);
            var mark = Img(box.transform, Check, Color.black, "Check");
            mark.RT().Fill(5, 4, 5, 4);
            var t = Label(root, label, 16, Ink, TextAnchor.MiddleLeft);
            t.RT().Fill(34, 0, 0, 0);
            var tg = root.gameObject.AddComponent<Toggle>();
            tg.targetGraphic = box;
            tg.graphic = mark;
            tg.isOn = value;
            var nav = tg.navigation; nav.mode = Navigation.Mode.None; tg.navigation = nav;
            return tg;
        }

        /// <summary>Runtime-only modal message box. Buttons are (label, action) pairs.</summary>
        public static RectTransform MessageBox(Transform stage, string title, string message, params (string label, Action action)[] buttons)
            => MessageBox(stage, title, message, 460, 210, 110, buttons);

        /// <summary>Runtime-only modal message box with a chosen window size and button width.</summary>
        public static RectTransform MessageBox(Transform stage, string title, string message, float w, float h, float bw,
                                               params (string label, Action action)[] buttons)
        {
            var root = Node(stage, "MessageBox");
            root.Fill();
            Blocker(root, 0.15f);
            var win = Window(root, title, out var body, Art.Get("icon_computer"));
            win.Place((1280 - w) / 2, (720 - h) / 2 - 20, w, h);
            var t = Label(body, message, 16, Ink, TextAnchor.UpperLeft);
            t.RT().Fill(12, 12, 12, 56);
            if (buttons == null || buttons.Length == 0) buttons = new (string, Action)[] { ("OK", null) };
            float gap = 12;
            float total = buttons.Length * bw + (buttons.Length - 1) * gap;
            float x0 = (w - 16 - total) / 2;
            for (int i = 0; i < buttons.Length; i++)
            {
                var a = buttons[i].action;
                var b = Button(body, buttons[i].label, () =>
                {
                    AudioManager.Play("ui_close", 0.5f);
                    UnityEngine.Object.Destroy(root.gameObject);
                    a?.Invoke();
                });
                b.RT().Place(x0 + i * (bw + gap), h - 48 - 44, bw, 34);
            }
            AudioManager.Play("ding", 0.6f);
            return root;
        }

        /// <summary>Show a baked window with its open sound + pop.</summary>
        public static void Show(MonoBehaviour host, GameObject window)
        {
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            AudioManager.Play("ui_open", 0.6f);
            Transform frame = window.transform;
            foreach (Transform c in window.transform)
                if (c.name.StartsWith("Window")) { frame = c; break; }
            host.StartCoroutine(Pop(frame, 0.15f));
        }

        public static void Hide(GameObject window)
        {
            if (window.activeSelf) AudioManager.Play("ui_close", 0.5f);
            window.SetActive(false);
        }

        // ---------------------------------------------------------------- tiny tweens

        public static IEnumerator Tween(float duration, Action<float> step, bool unscaled = false)
        {
            for (float t = 0; t < duration; t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime)
            {
                step(Mathf.Clamp01(t / duration));
                yield return null;
            }
            step(1f);
        }

        /// <summary>Quick horizontal shake, used for "nope" feedback.</summary>
        public static IEnumerator Shake(RectTransform rt, float amount = 8f, float duration = 0.25f)
        {
            var start = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (rt == null) yield break;
                rt.anchoredPosition = start + new Vector2(Mathf.Sin(t * 70f) * amount * (1 - t / duration), 0);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = start;
        }

        /// <summary>Scale "pop" in from 0 -> 1 with a little overshoot (unscaled time, works while paused).</summary>
        public static IEnumerator Pop(Transform tr, float duration = 0.22f)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                if (tr == null) yield break;
                float k = t / duration;
                tr.localScale = Vector3.one * (k < 0.7f ? Mathf.Lerp(0, 1.12f, k / 0.7f) : Mathf.Lerp(1.12f, 1f, (k - 0.7f) / 0.3f));
                yield return null;
            }
            if (tr != null) tr.localScale = Vector3.one;
        }
    }

    /// <summary>Typewriter text with optional voice blips. Click/space finishes the line instantly.</summary>
    public static class Typer
    {
        public static IEnumerator Type(Text t, string full, string blip = null, float cps = -1f,
                                       float pitch = 1f, float pitchJitter = 0f, bool skippable = true)
        {
            if (cps <= 0) cps = Settings.CharsPerSecond;
            t.text = "";
            yield return null; // don't let the click that started this line also skip it
            float acc = 0;
            int i = 0;
            while (i < full.Length)
            {
                if (skippable && Inp.Confirm) break;
                acc += Time.unscaledDeltaTime * cps;
                while (acc >= 1f && i < full.Length)
                {
                    acc -= 1f;
                    i++;
                    if (blip != null && i % 2 == 0 && !char.IsWhiteSpace(full[i - 1]))
                        AudioManager.Play(blip, 0.5f, pitch + UnityEngine.Random.Range(-pitchJitter, pitchJitter));
                }
                t.text = full.Substring(0, i);
                yield return null;
            }
            t.text = full;
        }
    }
}
