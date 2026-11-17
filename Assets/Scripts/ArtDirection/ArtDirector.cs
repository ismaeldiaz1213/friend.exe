using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Composes a PreviewScene with a LookSettings into a pixel-perfect low-resolution render:
    ///   art canvas (1 unit = 1 art pixel) -> art camera -> point-filtered RenderTexture -> RawImage + ScreenEffect.
    /// Works in Edit Mode (inspector changes preview immediately) and Play Mode (the playground panel).
    /// Preview content is spawned with DontSave, so nothing here is baked into the scene file.
    /// This is an art-direction tool: it never changes production scenes or gameplay.
    /// </summary>
    [ExecuteAlways]
    public class ArtDirector : MonoBehaviour
    {
        [Header("Baked references (built by ArtPlaygroundScene.Layout)")]
        public Camera artCamera;
        public Canvas artCanvas;
        public RectTransform content;
        public RawImage display;
        public ScreenEffect screen;
        public Shader paletteShader;
        public GameObject hud;
        public Text hudCam, hudTime, hudRec;
        public RectTransform captions;

        [Header("Presets (cycled by the playground panel)")]
        public List<VisualProfile> presets = new List<VisualProfile>();
        public int presetIndex;
        public List<PaletteProfile> environmentPalettes = new List<PaletteProfile>();

        [Header("Live - edit freely, the preview updates in Edit and Play Mode")]
        public PreviewScene scene;
        public LookSettings look = new LookSettings();
        public List<VisualProfile.CastState> cast = new List<VisualProfile.CastState>();

        public System.Action Refreshed;

        RenderTexture rt;
        PreviewScene built;
        int builtDivisor;
        bool dirty = true;
        internal readonly List<(PaletteImage img, PreviewScene.Layer layer, bool geo)> env = new List<(PaletteImage, PreviewScene.Layer, bool)>();
        internal readonly List<(PixelCharacter pc, PreviewScene.Cast cast)> chars = new List<(PixelCharacter, PreviewScene.Cast)>();
        OutlineRig rig;
        readonly Dictionary<string, Texture2D> derived = new Dictionary<string, Texture2D>();

        public VisualProfile CurrentPreset => presets.Count > 0 ? presets[Mathf.Clamp(presetIndex, 0, presets.Count - 1)] : null;
        public Vector2Int ArtSize => scene != null ? scene.artSize : new Vector2Int(320, 180);
        public IEnumerable<PixelCharacter> Characters { get { foreach (var c in chars) if (c.pc != null) yield return c.pc; } }

        public void LoadPreset(int i)
        {
            if (presets.Count == 0) return;
            presetIndex = (i % presets.Count + presets.Count) % presets.Count;
            var p = presets[presetIndex];
            scene = p.scene;
            look = p.look != null ? p.look.Clone() : new LookSettings();
            cast = new List<VisualProfile.CastState>();
            foreach (var c in p.cast) cast.Add(new VisualProfile.CastState { id = c.id, state = c.state, expression = c.expression });
            built = null;
            MarkDirty();
        }

        public void MarkDirty() => dirty = true;

        void OnEnable()
        {
            built = null;
            dirty = true;
        }

        void OnValidate() => dirty = true;

        void OnDisable()
        {
            if (rt != null)
            {
                if (artCamera != null) artCamera.targetTexture = null;
                rt.Release();
                UI.Kill(rt);
                rt = null;
            }
            foreach (var t in derived.Values) if (t != null) UI.Kill(t);
            derived.Clear();
        }

        void LateUpdate()
        {
            // stepped time for Day-5 fragmentation (re-rolled at most 2.5x a second; frozen in Edit Mode)
            Shader.SetGlobalFloat("_FxStep", Application.isPlaying ? Mathf.Floor(Time.unscaledTime * 2.5f) : 0f);
            if (dirty) Refresh();
            if (Application.isPlaying && hud != null && hud.activeSelf)
            {
                int s = 18 * 3600 + 42 * 60 + 7 + (int)Time.unscaledTime;
                if (hudTime != null) hudTime.text = string.Format("{0:00}:{1:00}:{2:00}", (s / 3600) % 24, (s / 60) % 60, s % 60);
                if (hudRec != null) hudRec.enabled = Mathf.Repeat(Time.unscaledTime, 1.6f) < 1.0f;   // slow, not a flash
            }
        }

        // ================================================================ build

        void Rebuild()
        {
            if (content == null) return;
            UI.Clear(content);
            env.Clear();
            chars.Clear();
            if (rig == null) rig = new OutlineRig(this);
            rig.Forget();
            var size = scene.artSize;
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.sizeDelta = size;

            foreach (var l in scene.layers) if (!l.front) AddLayer(l);
            foreach (var c in scene.cast) if (!c.front) AddCast(c);
            foreach (var l in scene.layers) if (l.front) AddLayer(l);
            foreach (var c in scene.cast) if (c.front) AddCast(c);
            foreach (Transform t in content) Hide(t.gameObject);
            BuildCaptions();
            built = scene;
        }

        internal static void Hide(GameObject go)
        {
            go.hideFlags = HideFlags.DontSave;
            foreach (Transform t in go.transform) Hide(t.gameObject);
        }

        void AddLayer(PreviewScene.Layer l)
        {
            foreach (var (sprite, geo) in new[] { (l.sprite, false), (l.geometry, true) })
            {
                if (sprite == null) continue;
                var img = UI.Img(content, sprite, null, (l.name ?? sprite.name) + (geo ? " (geometry)" : ""), false);
                img.RT().Place(l.position.x, l.position.y, sprite.rect.width, sprite.rect.height);
                var p = img.gameObject.AddComponent<PaletteImage>();
                p.shader = paletteShader;
                env.Add((p, l, geo));
            }
        }

        void AddCast(PreviewScene.Cast c)
        {
            if (c.character == null) return;
            var node = UI.Node(content, c.character.label + (string.IsNullOrEmpty(c.caption) ? "" : " - " + c.caption));
            node.Place(c.position.x, c.position.y, c.character.size.x, c.character.size.y);
            var pc = node.gameObject.AddComponent<PixelCharacter>();
            pc.Build(c.character, paletteShader);
            chars.Add((pc, c));
        }

        void BuildCaptions()
        {
            if (captions == null) return;
            UI.Clear(captions);
            float k = 1280f / scene.artSize.x;
            foreach (var cap in scene.labels)
            {
                var t = UI.Label(captions, cap.text, 15, new Color(1, 1, 1, 0.92f), TextAnchor.UpperCenter, Fonts.UIBold, FontStyle.Normal, "Caption");
                t.RT().Place(cap.position.x * k, cap.position.y * k, cap.width * k, 24);
                var sh = t.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.8f);
                sh.effectDistance = new Vector2(1, -1);
                Hide(t.gameObject);
            }
        }

        // ================================================================ apply

        public void Refresh()
        {
            dirty = false;
            if (scene == null || content == null || artCamera == null) return;
            int div = Mathf.Clamp(look.pixelDivisor, 1, 4);
            if (built != scene || content.childCount == 0 || (env.Count == 0 && chars.Count == 0)) Rebuild();
            EnsureTarget(div);

            // ---- colour
            Shader.SetGlobalFloat("_FxDitherTransition", look.ditherTransition ? 1f : 0f);
            var basePal = look.palette != null ? look.palette : scene.palette;
            var trans = look.transitionPalette;
            bool envInf = look.influenceScope == InfluenceScope.Everything || look.influenceScope == InfluenceScope.EnvironmentOnly;
            foreach (var (img, layer, geo) in env)
            {
                if (img == null) continue;
                var pal = layer.paletteOverride != null ? layer.paletteOverride : basePal;
                if (pal == null) continue;
                var b = layer.paletteOverride == null && trans != null ? trans.Texture : pal.Texture;
                img.Set(pal.Texture, b, layer.paletteOverride == null ? look.transition : 0f,
                        Derived(pal, look.signature, look.influenceStrength), envInf ? look.influence : 0f,
                        geo ? look.geometry : 1f);
            }

            // ---- faces + character colour
            foreach (var (pc, c) in chars)
            {
                if (pc == null || pc.design == null) continue;
                var d = pc.design;
                var f = FaceFor(c);
                bool inf = CharacterInfluenced(d.id);
                float contam = Mathf.Max(f.contamination, inf ? look.influence : 0f);
                var sig = f.contamination > 0 && f.signature != look.signature ? f.signature : look.signature;
                pc.SetFace(f);
                var pal = d.palette;
                if (pal != null) pc.SetColour(pal.Texture, pal.Texture, 0f, Derived(pal, sig, look.influenceStrength), contam);
            }

            // ---- perspective: integer framing
            var size = scene.artSize;
            int z = Mathf.Clamp(look.framingZoom, 1, 4);
            content.localScale = new Vector3(z, z, 1);
            float ox = Mathf.Clamp(size.x * 0.5f - look.framingFocus.x * size.x * z, size.x - size.x * z, 0);
            float oy = Mathf.Clamp(size.y * 0.5f - look.framingFocus.y * size.y * z, size.y - size.y * z, 0);
            content.anchoredPosition = new Vector2(Mathf.Round(ox), -Mathf.Round(oy));

            if (screen != null) screen.Apply(look, new Vector2(rt.width, rt.height));
            if (hud != null) hud.SetActive(look.surveillanceHud);
            if (hudCam != null) hudCam.text = look.camLabel;
            if (artCamera != null) artCamera.backgroundColor = scene.backdrop;
            if (captions != null) captions.gameObject.SetActive(scene.labels.Count > 0 && z == 1);

            // ---- outline horror / hidden details (no-ops for looks that leave them off; sets the outline backdrop)
            if (rig == null) rig = new OutlineRig(this);
            rig.Apply();

            if (!Application.isPlaying)
            {
                Canvas.ForceUpdateCanvases();
                artCamera.Render();
            }
            Refreshed?.Invoke();
        }

        public FaceParams FaceFor(PreviewScene.Cast c)
        {
            var d = c.character;
            int state = c.state;
            string expr = c.expression;
            if (!scene.lockFaces)
                foreach (var cs in cast)
                    if (cs.id == d.id)
                    {
                        state = cs.state;
                        if (!string.IsNullOrEmpty(cs.expression)) expr = cs.expression;
                    }
            var f = d.StateFace(state);
            if (!string.IsNullOrEmpty(expr)) f.expression = expr;
            if (!scene.lockFaces && look.faceOverride && Targets(look.faceTarget, d.id))
            {
                if (look.faceState >= 0) f = d.StateFace(look.faceState);
                else
                {
                    var keep = f.expression;
                    f = look.face;
                    if (string.IsNullOrEmpty(f.expression) || d.FindExpression(f.expression)?.name != f.expression) f.expression = keep;
                }
            }
            return f;
        }

        public static bool Targets(string target, string id)
        {
            if (string.IsNullOrEmpty(target) || target == "all") return true;
            if (target == "parents") return id == "mom" || id == "dad";
            return target == id;
        }

        bool CharacterInfluenced(string id)
        {
            switch (look.influenceScope)
            {
                case InfluenceScope.Everything:
                case InfluenceScope.CharactersOnly: return true;
                case InfluenceScope.BahbOnly: return id == "bahb";
                case InfluenceScope.ParentsOnly: return id == "mom" || id == "dad";
            }
            return false;
        }

        Texture2D Derived(PaletteProfile p, Signature sig, float strength)
        {
            string key = p.GetInstanceID() + "_" + sig + "_" + Mathf.RoundToInt(strength * 100) + "_" + p.ColorHash;   // (imageContentsHash is editor-only)
            if (derived.TryGetValue(key, out var t) && t != null) return t;
            t = PaletteProfile.MakeTex(p.name + "_" + sig);
            PaletteProfile.Fill(t, PaletteProfile.Tinted(p.colors, sig, strength));
            derived[key] = t;
            return t;
        }

        void EnsureTarget(int div)
        {
            var size = scene.artSize;
            int w = Mathf.Max(8, Mathf.CeilToInt(size.x / (float)div));
            int h = Mathf.Max(8, Mathf.CeilToInt(size.y / (float)div));
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null)
                {
                    artCamera.targetTexture = null;
                    rt.Release();
                    UI.Kill(rt);
                }
                rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
                {
                    name = "ArtDirection RT",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    useMipMap = false,
                    hideFlags = HideFlags.DontSave,
                };
                rt.Create();
            }
            artCamera.targetTexture = rt;
            if (display != null) display.texture = rt;
            artCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            artCanvas.worldCamera = artCamera;
            artCanvas.planeDistance = 10f;
            var scaler = artCanvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1f / div;
                scaler.referencePixelsPerUnit = 100;
            }
            builtDivisor = div;
        }
    }
}
