using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Art-direction playground (Assets/ArtDirection/ArtPlayground.unity, not in Build Settings).
    /// Open it from "friend.exe > Art Direction > Open Playground" and press Play.
    ///
    ///   Tab            hide / show the panels (clean screenshots)
    ///   Left / Right   previous / next preset          1-9, 0   jump to a preset
    ///
    /// In Edit Mode, select "Scene Controller" and edit the ArtDirector inspector instead - the Game view updates live.
    /// Nothing here changes production scenes, gameplay or save data.
    /// </summary>
    public class ArtPlaygroundScene : SceneBase
    {
        enum Kind { Slider, Cycle, Toggle }

        struct Spec
        {
            public int page; public string key, label; public Kind kind;
            public Spec(int p, string k, string l, Kind kd) { page = p; key = k; label = l; kind = kd; }
        }

        static readonly string[] PageNames = { "Colour", "Faces", "Space", "Screen", "Outline", "Anomaly", "Hidden" };

        static readonly Spec[] Specs =
        {
            new Spec(0, "preset", "Preset", Kind.Cycle),
            new Spec(0, "palette", "Palette", Kind.Cycle),
            new Spec(0, "transPal", "Fade to", Kind.Cycle),
            new Spec(0, "transition", "Fade amount", Kind.Slider),
            new Spec(0, "dither", "Dithered fade", Kind.Toggle),
            new Spec(0, "influence", "PlayPal influence", Kind.Slider),
            new Spec(0, "strength", "Influence strength", Kind.Slider),
            new Spec(0, "signature", "Signature colour", Kind.Cycle),
            new Spec(0, "scope", "Influence affects", Kind.Cycle),

            new Spec(1, "target", "Character", Kind.Cycle),
            new Spec(1, "override", "Override faces", Kind.Toggle),
            new Spec(1, "state", "State", Kind.Cycle),
            new Spec(1, "expression", "Expression", Kind.Cycle),
            new Spec(1, "abstraction", "Abstraction", Kind.Slider),
            new Spec(1, "symmetry", "Symmetry", Kind.Toggle),
            new Spec(1, "borrow", "Borrow PlayPal face", Kind.Slider),
            new Spec(1, "blink", "Blinking", Kind.Cycle),

            new Spec(2, "geometry", "Geometry (artificial)", Kind.Slider),
            new Spec(2, "zoom", "Framing", Kind.Cycle),
            new Spec(2, "focusX", "Focus X", Kind.Slider),
            new Spec(2, "focusY", "Focus Y", Kind.Slider),
            new Spec(2, "hud", "Surveillance HUD", Kind.Toggle),
            new Spec(2, "noise", "Video noise", Kind.Slider),
            new Spec(2, "fidelity", "Colour fidelity", Kind.Slider),
            new Spec(2, "bleed", "Chroma bleed", Kind.Slider),

            new Spec(3, "res", "Pixel resolution", Kind.Cycle),
            new Spec(3, "scan", "Scanlines", Kind.Slider),
            new Spec(3, "glow", "Glow", Kind.Slider),
            new Spec(3, "distortion", "Lens distortion", Kind.Slider),
            new Spec(3, "vignette", "Vignette", Kind.Slider),
            new Spec(3, "flicker", "Flicker (slow)", Kind.Slider),
            new Spec(3, "connection", "Connection (preview)", Kind.Slider),
            new Spec(3, "reduce", "Reduce effects", Kind.Toggle),

            // ---- Outline Horror / Hidden Details (experimental; nothing here is canon)
            new Spec(4, "ostyle", "Character style", Kind.Cycle),
            new Spec(4, "oscope", "Outline applies to", Kind.Cycle),
            new Spec(4, "silhouette", "Silhouette only", Kind.Toggle),
            new Spec(4, "thick", "Edge thickness", Kind.Cycle),
            new Spec(4, "ocolors", "Own colour each", Kind.Toggle),
            new Spec(4, "inner", "Interior lines", Kind.Slider),
            new Spec(4, "faceKeep", "Keep face (0 none)", Kind.Slider),
            new Spec(4, "crt", "Outline CRT texture", Kind.Slider),
            new Spec(4, "shadows", "Wall shadows", Kind.Toggle),
            new Spec(4, "motion", "Idle sway (preview)", Kind.Toggle),

            new Spec(5, "day", "Day profile", Kind.Cycle),
            new Spec(5, "follow", "Scale by day", Kind.Toggle),
            new Spec(5, "intensity", "Anomaly intensity", Kind.Slider),
            new Spec(5, "recon", "Imperfect copy", Kind.Toggle),
            new Spec(5, "repeat", "Repetition / sync", Kind.Toggle),
            new Spec(5, "ident", "Identity bleed", Kind.Toggle),
            new Spec(5, "control", "Loss of control", Kind.Toggle),
            new Spec(5, "shmis", "Wrong shadows", Kind.Toggle),
            new Spec(5, "frag", "Fragmentation", Kind.Toggle),
            new Spec(5, "glitch", "Screen glitch (Day 5)", Kind.Toggle),

            new Spec(6, "eggs", "Easter eggs", Kind.Cycle),
            new Spec(6, "eggVis", "Strength (0 = day)", Kind.Slider),
            new Spec(6, "seed", "Placement seed", Kind.Cycle),
            new Spec(6, "second", "Second playthrough", Kind.Toggle),
        };

        static readonly string[] Targets = { "all", "bahb", "playpal", "mom", "dad", "parents", "biskit" };

        [Header("Playground")]
        [SerializeField] ArtDirector director;
        [SerializeField] GameObject panel, info;
        [SerializeField] Text infoTitle, infoNotes, hint;
        [SerializeField] GameObject[] pages = new GameObject[0];
        [SerializeField] Button[] tabs = new Button[0];
        [SerializeField] Button resetButton, hideButton;
        [SerializeField] List<string> keys = new List<string>();
        [SerializeField] List<Slider> sliders = new List<Slider>();
        [SerializeField] List<Text> values = new List<Text>();
        [SerializeField] List<Button> lefts = new List<Button>(), rights = new List<Button>();
        [SerializeField] List<Toggle> toggles = new List<Toggle>();

        bool syncing;
        RawImage overlayScanlines;
        bool overlayScanlinesWas;

        // ================================================================ layout (edit-mode safe)

        protected override void Layout()
        {
            // ---- art rig: camera + canvas rendering the low-resolution art into a texture
            foreach (Transform t in transform) if (t.name == "Art Camera" || t.name == "Art Canvas") UI.Kill(t.gameObject);
            var camGo = new GameObject("Art Camera", typeof(Camera));
            camGo.transform.SetParent(transform, false);
            camGo.transform.position = new Vector3(10000, 0, -10);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.depth = -10;

            var cgo = new GameObject("Art Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(transform, false);
            var artCanvas = cgo.GetComponent<Canvas>();
            artCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            artCanvas.worldCamera = cam;
            artCanvas.planeDistance = 10;
            artCanvas.pixelPerfect = false;
            var content = UI.Node(cgo.transform, "Content (spawned preview)");

            // ---- display + HUD + captions on the 1280x720 stage
            UI.Panel(stage, Color.black, "Backdrop").RT().Fill(-400, -400, -400, -400);
            var disp = new GameObject("Display", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            disp.transform.SetParent(stage, false);
            disp.raycastTarget = false;
            disp.RT().Fill();
            var fx = disp.gameObject.AddComponent<ScreenEffect>();

            var hud = UI.Node(stage, "Surveillance HUD");
            hud.Fill();
            var camT = HudText(hud, "CAM 2   DINING RM", 36, 26, TextAnchor.UpperLeft, "Camera");
            var timeT = HudText(hud, "18:42:07", 36, 640, TextAnchor.UpperLeft, "Time");
            var recT = HudText(hud, "● REC", 1100, 26, TextAnchor.UpperRight, "Rec");
            recT.color = new Color(1f, 0.3f, 0.3f, 0.75f);
            HudText(hud, "SP  ▶", 1100, 640, TextAnchor.UpperRight, "Tape");
            var caps = UI.Node(stage, "Captions");
            caps.Fill();

            // ---- info box
            var infoWin = UI.Window(stage, "Art Direction Playground", out var ib, Art.Get("icon_playpal"));
            infoWin.Place(12, 12, 470, 132);
            info = infoWin.gameObject;
            infoTitle = UI.Label(ib, "Preset", 15, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Bold, "Title");
            infoTitle.RT().Place(8, 4, 440, 22);
            infoNotes = UI.Label(ib, "", 13, UI.Ink, TextAnchor.UpperLeft, null, FontStyle.Normal, "Notes");
            infoNotes.RT().Place(8, 26, 440, 60);

            // ---- control panel
            var win = UI.Window(stage, "Look Controls", out var body, Art.Get("icon_computer"));
            win.Place(900, 176, 368, 536);
            panel = win.gameObject;
            tabs = new Button[PageNames.Length];
            pages = new GameObject[PageNames.Length];
            for (int p = 0; p < PageNames.Length; p++)
            {
                tabs[p] = UI.Button(body, PageNames[p], null, 13, FontStyle.Normal, "Tab " + PageNames[p]);
                tabs[p].RT().Place(4 + (p % 4) * 86, 2 + (p / 4) * 26, 82, 24);
                var pg = UI.Node(body, "Page " + PageNames[p]);
                pg.Place(0, 58, 352, 350);
                pages[p] = pg.gameObject;
            }
            keys.Clear(); sliders.Clear(); values.Clear(); lefts.Clear(); rights.Clear(); toggles.Clear();
            var rowY = new int[PageNames.Length];
            foreach (var s in Specs)
            {
                var pg = pages[s.page].transform;
                float y = rowY[s.page] * 33 + 2;
                rowY[s.page]++;
                keys.Add(s.key);
                var lab = UI.Label(pg, s.label, 13, UI.Ink, TextAnchor.MiddleLeft, Fonts.UIBold, FontStyle.Normal, s.key + " label");
                lab.RT().Place(8, y, 140, 28);
                Slider sl = null; Text val = null; Button l = null, r = null; Toggle tg = null;
                switch (s.kind)
                {
                    case Kind.Slider:
                        sl = UI.Slider(pg, 0, s.key);
                        sl.RT().Place(146, y, 160, 28);
                        val = UI.Label(pg, "0.00", 12, UI.Gray, TextAnchor.MiddleRight, Fonts.Mono, FontStyle.Normal, s.key + " value");
                        val.RT().Place(304, y, 42, 28);
                        break;
                    case Kind.Cycle:
                        l = UI.Button(pg, "<", null, 13, FontStyle.Bold, s.key + " prev");
                        l.RT().Place(146, y + 2, 24, 24);
                        r = UI.Button(pg, ">", null, 13, FontStyle.Bold, s.key + " next");
                        r.RT().Place(322, y + 2, 24, 24);
                        var box = UI.Bevel(pg, UI.Sunken, s.key + " box");
                        box.RT().Place(172, y + 2, 148, 24);
                        val = UI.Label(box.transform, "-", 13, UI.Ink, TextAnchor.MiddleCenter, null, FontStyle.Normal, "Value");
                        val.RT().Fill(4, 0, 4, 0);
                        val.horizontalOverflow = HorizontalWrapMode.Overflow;
                        break;
                    case Kind.Toggle:
                        tg = UI.Checkbox(pg, "", false);
                        tg.RT().Place(150, y + 1, 40, 28);
                        break;
                }
                sliders.Add(sl); values.Add(val); lefts.Add(l); rights.Add(r); toggles.Add(tg);
            }
            resetButton = UI.Button(body, "Reset look", null, 13, FontStyle.Normal, "Reset");
            resetButton.RT().Place(4, 412, 110, 28);
            hideButton = UI.Button(body, "Hide  [Tab]", null, 13, FontStyle.Normal, "Hide");
            hideButton.RT().Place(118, 412, 110, 28);
            hint = UI.Label(stage, "Tab: panels   ← →: presets   O: outline horror", 12, new Color(1, 1, 1, 0.6f), TextAnchor.LowerRight, null, FontStyle.Normal, "Hint");
            hint.RT().Place(900, 700, 368, 18);
            for (int p = 1; p < pages.Length; p++) pages[p].SetActive(false);

            // ---- director
            director = GetComponent<ArtDirector>();
            if (director == null) director = gameObject.AddComponent<ArtDirector>();
            director.artCamera = cam;
            director.artCanvas = artCanvas;
            director.content = content;
            director.display = disp;
            director.screen = fx;
            director.hud = hud.gameObject;
            director.hudCam = camT;
            director.hudTime = timeT;
            director.hudRec = recT;
            director.captions = caps;
            director.paletteShader = Shader.Find("FriendExe/PaletteMap");
            fx.shader = Shader.Find("FriendExe/ScreenFX");
            director.MarkDirty();
        }

        static Text HudText(Transform parent, string s, float x, float y, TextAnchor a, string n)
        {
            // restrained, like a 90s home camera's character generator: small, dim, out of the way
            var t = UI.Label(parent, s, 18, new Color(1, 1, 1, 0.72f), a, Fonts.Mono, FontStyle.Normal, n);
            t.RT().Place(a == TextAnchor.UpperRight ? x - 300 : x, y, 300, 30);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.85f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        // ================================================================ play mode

        protected override void Begin()
        {
            // the persistent overlay's own scanlines would double up with the art's
            foreach (var r in Overlay.I.GetComponentsInChildren<RawImage>(true))
                if (r.name == "Scanlines") { overlayScanlines = r; overlayScanlinesWas = r.enabled; r.enabled = false; }

            for (int p = 0; p < tabs.Length; p++)
            {
                int k = p;
                UI.On(tabs[p], () => ShowPage(k));
            }
            UI.On(resetButton, () => director.LoadPreset(director.presetIndex));
            UI.On(hideButton, () => SetPanels(false));
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                if (sliders[i] != null) sliders[i].onValueChanged.AddListener(v => { if (!syncing) SetSlider(key, v); });
                if (lefts[i] != null) UI.On(lefts[i], () => Cycle(key, -1));
                if (rights[i] != null) UI.On(rights[i], () => Cycle(key, +1));
                if (toggles[i] != null) toggles[i].onValueChanged.AddListener(v => { if (!syncing) SetToggle(key, v); });
            }
            director.Refreshed += Sync;
            if (director.scene == null) director.LoadPreset(0);
            director.MarkDirty();
            ShowPage(0);
        }

        void OnDestroy()
        {
            if (director != null) director.Refreshed -= Sync;
            if (overlayScanlines != null) overlayScanlines.enabled = overlayScanlinesWas;
        }

        void Update()
        {
            if (!Application.isPlaying || director == null) return;
            if (Inp.Pressed(Key.Tab)) SetPanels(!panel.activeSelf);
            if (Inp.Pressed(Key.RightArrow)) director.LoadPreset(director.presetIndex + 1);
            if (Inp.Pressed(Key.LeftArrow)) director.LoadPreset(director.presetIndex - 1);
            for (int i = 0; i < 10; i++)
                if (Inp.Pressed(Key.Digit1 + i))   // Digit1..Digit9, then Digit0
                    director.LoadPreset(i);
            if (Inp.Pressed(Key.O))                // jump to the Outline Horror / Hidden Details section
            {
                int k = director.presets.FindIndex(p => p != null && p.name.StartsWith("30_"));
                if (k >= 0) director.LoadPreset(k);
            }
        }

        public void SetPanels(bool on)
        {
            panel.SetActive(on);
            info.SetActive(on);
            hint.enabled = on;
        }

        public void ShowPage(int p)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == p);
                ((Image)tabs[i].targetGraphic).sprite = i == p ? UI.SunkenGray : UI.Raised;
            }
        }

        // ---------------------------------------------------------------- model access

        LookSettings L => director.look;

        float GetSlider(string k)
        {
            switch (k)
            {
                case "transition": return L.transition;
                case "influence": return L.influence;
                case "strength": return L.influenceStrength;
                case "abstraction": return L.face.abstraction;
                case "borrow": return L.face.borrow;
                case "geometry": return L.geometry;
                case "focusX": return L.framingFocus.x;
                case "focusY": return L.framingFocus.y;
                case "noise": return L.noise;
                case "fidelity": return L.colorFidelity;
                case "bleed": return L.chromaBleed;
                case "scan": return L.scanlines;
                case "glow": return L.glow;
                case "distortion": return L.distortion;
                case "vignette": return L.vignette;
                case "flicker": return L.flicker;
                case "connection": return L.connection;
                case "inner": return L.outline.innerDetail;
                case "faceKeep": return L.outline.faceKeep;
                case "crt": return L.outline.crt;
                case "intensity": return L.outline.intensity;
                case "eggVis": return Mathf.Max(0f, L.outline.eggVisibility);
            }
            return 0;
        }

        void SetSlider(string k, float v)
        {
            switch (k)
            {
                case "transition": L.transition = v; break;
                case "influence": L.influence = v; break;
                case "strength": L.influenceStrength = v; break;
                case "abstraction": FaceEdit(f => f.abstraction = v); break;
                case "borrow": FaceEdit(f => f.borrow = v); break;
                case "geometry": L.geometry = v; break;
                case "focusX": L.framingFocus.x = v; break;
                case "focusY": L.framingFocus.y = v; break;
                case "noise": L.noise = v; break;
                case "fidelity": L.colorFidelity = v; break;
                case "bleed": L.chromaBleed = v; break;
                case "scan": L.scanlines = v; break;
                case "glow": L.glow = v; break;
                case "distortion": L.distortion = v; break;
                case "vignette": L.vignette = v; break;
                case "flicker": L.flicker = v; break;
                case "connection": L.connection = v; break;
                case "inner": L.outline.innerDetail = v; break;
                case "faceKeep": L.outline.faceKeep = v; break;
                case "crt": L.outline.crt = v; break;
                case "intensity": L.outline.intensity = v; break;
                case "eggVis": L.outline.eggVisibility = v < 0.01f ? -1f : v; break;
            }
            director.MarkDirty();
        }

        void FaceEdit(Action<Box> edit)
        {
            // custom face: start from the targeted character's current face so edits feel continuous
            L.face = CurrentFace();
            L.faceOverride = true;
            L.faceState = -1;
            var b = new Box { f = L.face };
            edit(b);
            L.face = b.f;
        }

        class Box
        {
            public FaceParams f;
            public float abstraction { set => f.abstraction = value; }
            public float borrow { set => f.borrow = value; }
            public bool symmetry { set => f.symmetry = value; }
            public BlinkMode blink { set => f.blink = value; }
            public string expression { set => f.expression = value; }
        }

        /// <summary>The face the targeted character is showing right now (including any active override).</summary>
        FaceParams CurrentFace()
        {
            if (director.scene != null)
                foreach (var c in director.scene.cast)
                    if (c.character != null && ArtDirector.Targets(L.faceTarget, c.character.id))
                        return director.FaceFor(c);
            return L.face;
        }

        CharacterDesign TargetDesign()
        {
            if (director.scene == null) return null;
            foreach (var c in director.scene.cast)
                if (c.character != null && ArtDirector.Targets(L.faceTarget, c.character.id)) return c.character;
            return null;
        }

        bool GetToggle(string k)
        {
            switch (k)
            {
                case "override": return L.faceOverride;
                case "dither": return L.ditherTransition;
                case "symmetry": return L.face.symmetry && L.faceOverride && L.faceState < 0;
                case "hud": return L.surveillanceHud;
                case "reduce": return L.reduceEffects;
                case "silhouette": return L.outline.silhouetteOnly;
                case "ocolors": return L.outline.perCharacterColors;
                case "shadows": return L.outline.shadows;
                case "motion": return L.outline.motion;
                case "follow": return L.outline.followDay;
                case "recon": return L.outline.reconstruction;
                case "repeat": return L.outline.repetition;
                case "ident": return L.outline.identity;
                case "control": return L.outline.control;
                case "shmis": return L.outline.shadowMismatch;
                case "frag": return L.outline.fragmentation;
                case "glitch": return L.outline.screenGlitch;
                case "second": return L.outline.secondPlaythrough;
            }
            return false;
        }

        void SetToggle(string k, bool v)
        {
            switch (k)
            {
                case "override": L.faceOverride = v; break;
                case "dither": L.ditherTransition = v; break;
                case "symmetry": FaceEdit(f => f.symmetry = v); break;
                case "hud": L.surveillanceHud = v; break;
                case "reduce": L.reduceEffects = v; break;
                case "silhouette": L.outline.silhouetteOnly = v; break;
                case "ocolors": L.outline.perCharacterColors = v; break;
                case "shadows": L.outline.shadows = v; break;
                case "motion": L.outline.motion = v; break;
                case "follow": L.outline.followDay = v; break;
                case "recon": L.outline.reconstruction = v; break;
                case "repeat": L.outline.repetition = v; break;
                case "ident": L.outline.identity = v; break;
                case "control": L.outline.control = v; break;
                case "shmis": L.outline.shadowMismatch = v; break;
                case "frag": L.outline.fragmentation = v; break;
                case "glitch": L.outline.screenGlitch = v; break;
                case "second": L.outline.secondPlaythrough = v; break;
            }
            director.MarkDirty();
        }

        static T Step<T>(IList<T> list, T current, int dir)
        {
            if (list.Count == 0) return current;
            int i = list.IndexOf(current);
            return list[((i < 0 ? 0 : i + dir) % list.Count + list.Count) % list.Count];
        }

        void Cycle(string k, int dir)
        {
            switch (k)
            {
                case "preset":
                    director.LoadPreset(director.presetIndex + dir);
                    return;
                case "palette":
                {
                    var opts = new List<PaletteProfile> { null };
                    opts.AddRange(director.environmentPalettes);
                    L.palette = Step(opts, L.palette, dir);
                    break;
                }
                case "transPal":
                {
                    var opts = new List<PaletteProfile> { null };
                    opts.AddRange(director.environmentPalettes);
                    L.transitionPalette = Step(opts, L.transitionPalette, dir);
                    break;
                }
                case "signature": L.signature = L.signature == Signature.PlayPal ? Signature.Human : Signature.PlayPal; break;
                case "scope": L.influenceScope = (InfluenceScope)(((int)L.influenceScope + dir + 5) % 5); break;
                case "target":
                    L.faceTarget = Step(Targets, L.faceTarget, dir);
                    break;
                case "state":
                {
                    var before = CurrentFace();
                    int s = L.faceOverride ? L.faceState : -1;
                    s = (s + 1 + dir + 6) % 6 - 1;   // -1 (custom) .. 4
                    L.faceOverride = true;
                    L.faceState = s;
                    if (s < 0) L.face = before;
                    break;
                }
                case "expression":
                {
                    var d = TargetDesign();
                    if (d == null) break;
                    var names = d.expressions.ConvertAll(e => e.name);
                    var cur = CurrentFace().expression;
                    var next = Step(names, cur, dir);
                    FaceEdit(f => f.expression = next);
                    break;
                }
                case "blink":
                {
                    var b = (BlinkMode)(((int)CurrentFace().blink + dir + 3) % 3);
                    FaceEdit(f => f.blink = b);
                    break;
                }
                case "zoom": L.framingZoom = (L.framingZoom - 1 + dir + 4) % 4 + 1; break;
                case "ostyle": L.outline.style = L.outline.style == RenderStyle.Expressive ? RenderStyle.Outline : RenderStyle.Expressive; break;
                case "oscope": L.outline.scope = (InfluenceScope)(((int)L.outline.scope + dir + 5) % 5); break;
                case "thick": L.outline.thickness = (L.outline.thickness - 1 + dir + 3) % 3 + 1; break;
                case "day":
                    L.outline.day = (L.outline.day - 1 + dir + 5) % 5 + 1;
                    DayProfile.Defaults(L.outline, L.outline.day);   // each day starts from what it normally allows; toggle freely after
                    break;
                case "eggs": L.outline.eggs = (EggView)(((int)L.outline.eggs + dir + 4) % 4); break;
                case "seed": L.outline.eggSeed += dir; break;
                case "res":
                {
                    int[] opts = { 1, 2, 4 };
                    L.pixelDivisor = opts[((Array.IndexOf(opts, L.pixelDivisor) + dir) % 3 + 3) % 3];
                    break;
                }
            }
            director.MarkDirty();
        }

        string CycleText(string k)
        {
            switch (k)
            {
                case "preset": return (director.presetIndex + 1) + ". " + (director.CurrentPreset != null ? director.CurrentPreset.label : "-");
                case "palette": return L.palette != null ? L.palette.label : "Scene default";
                case "transPal": return L.transitionPalette != null ? L.transitionPalette.label : "(none)";
                case "signature": return L.signature == Signature.PlayPal ? "PlayPal purple" : "Human amber";
                case "scope": return L.influenceScope.ToString();
                case "target": return L.faceTarget;
                case "state":
                {
                    if (!L.faceOverride) return "(scene default)";
                    if (L.faceState < 0) return "Custom";
                    var d = TargetDesign();
                    return (L.faceState + 1) + ". " + (d != null && L.faceState < d.states.Count ? d.states[L.faceState].name : "");
                }
                case "expression": return CurrentFace().expression;
                case "blink": return CurrentFace().blink.ToString();
                case "zoom": return L.framingZoom + "x" + (L.framingZoom == 1 ? " (wide)" : L.framingZoom == 2 ? " (medium)" : " (close)");
                case "res": return L.pixelDivisor == 1 ? "Native" : L.pixelDivisor == 2 ? "1/2" : "1/4";
                case "ostyle": return L.outline.style.ToString();
                case "oscope": return L.outline.scope.ToString();
                case "thick": return L.outline.thickness + " px";
                case "day": return "Day " + L.outline.day + (L.outline.followDay ? "" : " (full)");
                case "eggs": return L.outline.eggs.ToString();
                case "seed": return L.outline.eggSeed.ToString();
            }
            return "";
        }

        void Sync()
        {
            if (!Application.isPlaying) return;
            syncing = true;
            for (int i = 0; i < keys.Count; i++)
            {
                var k = keys[i];
                if (sliders[i] != null)
                {
                    float v = k == "abstraction" ? CurrentFace().abstraction : k == "borrow" ? CurrentFace().borrow : GetSlider(k);
                    sliders[i].SetValueWithoutNotify(v);
                    values[i].text = v.ToString("0.00");
                }
                else if (toggles[i] != null)
                    toggles[i].SetIsOnWithoutNotify(k == "symmetry" ? CurrentFace().symmetry : GetToggle(k));
                else if (values[i] != null)
                    values[i].text = CycleText(k);
            }
            var p = director.CurrentPreset;
            infoTitle.text = p != null ? (director.presetIndex + 1) + ".  " + p.label : "(no preset)";
            infoNotes.text = p != null ? p.notes : "";
            syncing = false;
        }
    }
}
