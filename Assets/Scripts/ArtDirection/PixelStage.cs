using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// A production scene's illustrated layer in the pixel-art direction: an <see cref="ArtDirector"/> (art canvas ->
    /// point-filtered RenderTexture -> a RawImage on the stage) driven by a list of looks (Assets/ArtDirection/Looks).
    /// Built by a scene's Layout() with <see cref="Build{T}"/> (edit-mode safe); looks/palettes are serialized scene
    /// references, so builds include them without Resources loads.
    ///
    ///   ShowLook(i) / ShowDay(day)   pick a look (empty entries fall back to the previous one)
    ///   SetFace(id, face)            production face name (bahb_cry, mom_d4, playpal_wait ...) -> rig face
    ///   SetVisible(id, on)           hide/show a cast member (kept across look changes)
    ///   SetAlt(on)                   swap to <see cref="altPalette"/> (Day 5 flashes)
    ///   bob                          idle bob of <see cref="bobTarget"/> in stage pixels, snapped to art pixels
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class PixelStage : MonoBehaviour
    {
        [Tooltip("Looks in order (for day-driven scenes index 0 = Day 1). Empty entries fall back to the previous one.")]
        [FormerlySerializedAs("days")] public List<VisualProfile> looks = new List<VisualProfile>();
        [Tooltip("Palette for SetAlt (e.g. Day 5's night flash)")]
        [FormerlySerializedAs("nightPalette")] public PaletteProfile altPalette;
        public ArtDirector director;

        [Tooltip("Cast id that bobs")]
        public string bobTarget = "bahb";
        [Tooltip("Idle bob amplitude in stage pixels (snapped to whole art pixels)")]
        public float bob;

        readonly Dictionary<string, FaceParams> faces = new Dictionary<string, FaceParams>();
        readonly Dictionary<string, string> faceNames = new Dictionary<string, string>();
        readonly HashSet<string> hidden = new HashSet<string>();
        bool alt;
        PixelCharacter bobbing;
        Vector2 bobBase;
        int shown = -1;

        public int Shown => shown;
        public RawImage Display => director != null ? director.display : null;

        // ================================================================ build (edit-mode safe)

        /// <summary>
        /// Builds the art rig under <paramref name="owner"/> (named <paramref name="rigName"/>, replacing a previous build)
        /// and a RawImage display filling <paramref name="parent"/>. <paramref name="slot"/> keeps several rigs' cameras apart.
        /// </summary>
        public static T Build<T>(Transform owner, RectTransform parent, string rigName, string displayName, int slot = 0, bool atBack = true) where T : PixelStage
        {
            var old = owner.Find(rigName);
            if (old != null) UI.Kill(old.gameObject);
            var root = new GameObject(rigName);
            root.transform.SetParent(owner, false);

            var camGo = new GameObject("Art Camera", typeof(Camera));
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.position = new Vector3(10000 + slot * 2000, 0, -10);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.depth = -10 - slot;

            var cgo = new GameObject("Art Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(root.transform, false);
            var artCanvas = cgo.GetComponent<Canvas>();
            artCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            artCanvas.worldCamera = cam;
            artCanvas.planeDistance = 10;
            var content = UI.Node(cgo.transform, "Content (spawned from the look)");

            var disp = new GameObject(displayName, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            disp.transform.SetParent(parent, false);
            if (atBack) disp.transform.SetAsFirstSibling();
            disp.raycastTarget = false;
            disp.RT().Fill();
            var fx = disp.gameObject.AddComponent<ScreenEffect>();
            fx.shader = Shader.Find("FriendExe/ScreenFX");

            var d = root.AddComponent<ArtDirector>();
            d.artCamera = cam;
            d.artCanvas = artCanvas;
            d.content = content;
            d.display = disp;
            d.screen = fx;
            d.paletteShader = Shader.Find("FriendExe/PaletteMap");

            var stage = root.AddComponent<T>();
            stage.director = d;
            return stage;
        }

        /// <summary>Layout-time (editor) load of Assets/ArtDirection/&lt;path&gt;; null in players, where the baked reference is used.</summary>
        public static TAsset Asset<TAsset>(string path) where TAsset : Object
        {
#if UNITY_EDITOR
            var a = UnityEditor.AssetDatabase.LoadAssetAtPath<TAsset>("Assets/ArtDirection/" + path);
            if (a == null) Debug.LogWarning("[friend.exe] missing Assets/ArtDirection/" + path + " (friend.exe > Art Direction > Import Art)");
            return a;
#else
            return null;
#endif
        }

#if UNITY_EDITOR

        /// <summary>Editor-only (Layout): serialize these looks (Looks/&lt;name&gt;.asset) and preview the first.</summary>
        public void AssignLooks(params string[] lookNames)
        {
            looks = new List<VisualProfile>();
            foreach (var n in lookNames) looks.Add(string.IsNullOrEmpty(n) ? null : Asset<VisualProfile>("Looks/" + n + ".asset"));
            director.presets = new List<VisualProfile>();
            foreach (var p in looks)
                if (p != null && !director.presets.Contains(p)) director.presets.Add(p);
            if (director.presets.Count > 0) director.LoadPreset(0);
        }
#endif

        // ================================================================ runtime API

        public void ShowDay(int day) => ShowLook(day - 1);

        public void ShowLook(int index)
        {
            if (director == null || looks.Count == 0) return;
            int i = Mathf.Clamp(index, 0, looks.Count - 1);
            while (i > 0 && looks[i] == null) i--;
            if (looks[i] == null) return;
            int k = director.presets.IndexOf(looks[i]);
            if (k < 0)
            {
                director.presets.Add(looks[i]);
                k = director.presets.Count - 1;
            }
            shown = i;
            director.LoadPreset(k);
            director.Refresh();   // build now, so Character()/Layer() work straight away
            ApplyFaces();
            ApplyAlt();
            bobbing = null;
        }

        /// <summary>Production face name (bahb_cry, cry, mom_d4, playpal_wait ...) for cast member <paramref name="id"/>.</summary>
        public void SetFace(string id, string productionFace)
        {
            faceNames[id] = productionFace;
            faces.Remove(id);
            ApplyFaces();
        }

        /// <summary>Exact rig face for cast member <paramref name="id"/>.</summary>
        public void SetFace(string id, FaceParams f)
        {
            faces[id] = f;
            faceNames.Remove(id);
            ApplyFaces();
        }

        public string FaceName(string id) => faceNames.TryGetValue(id, out var n) ? n : null;

        public void SetVisible(string id, bool on)
        {
            if (on) hidden.Remove(id); else hidden.Add(id);
            ApplyVisibility();
        }

        public bool IsVisible(string id) => !hidden.Contains(id);

        public void SetAlt(bool on)
        {
            alt = on;
            ApplyAlt();
        }

        public PixelCharacter Character(string id)
        {
            if (director == null) return null;
            foreach (var pc in director.Characters) if (pc.Id == id) return pc;
            return null;
        }

        /// <summary>A layer of the current look by name (its sprite name), e.g. to nudge it; null if absent.</summary>
        public RectTransform Layer(string name)
        {
            if (director == null || director.content == null) return null;
            var t = director.content.Find(name);
            return t as RectTransform;
        }

        /// <summary>Opacity of a layer of the current look (fades, overlays that appear).</summary>
        public void SetLayerAlpha(string name, float a)
        {
            var t = Layer(name);
            if (t == null) return;
            foreach (var g in t.GetComponentsInChildren<Graphic>(true)) { var c = g.color; c.a = a; g.color = c; }
        }

        /// <summary>Opacity of a cast member (all of its layers).</summary>
        public void SetAlpha(string id, float a)
        {
            var pc = Character(id);
            if (pc == null) return;
            foreach (var g in pc.GetComponentsInChildren<Graphic>(true)) { var c = g.color; c.a = a; g.color = c; }
        }

        /// <summary>Tint of the whole picture (multiplies the display).</summary>
        public void SetTint(Color c)
        {
            if (Display != null) Display.color = c;
        }

        // ================================================================ apply

        void ApplyFaces()
        {
            if (director == null) return;
            director.cast.RemoveAll(c => faces.ContainsKey(c.id) || faceNames.ContainsKey(c.id));
            director.MarkDirty();
            // FaceFor() reads cast state/expression; full FaceParams go through the look's face override (one target).
            director.look.faceOverride = false;
            foreach (var kv in faceNames)
            {
                ProductionFaces.Map(kv.Key, kv.Value, out int state, out string expression);
                director.cast.Add(new VisualProfile.CastState { id = kv.Key, state = state, expression = expression });
            }
            foreach (var kv in faces)
            {
                director.look.faceOverride = true;
                director.look.faceTarget = kv.Key;
                director.look.faceState = -1;
                director.look.face = kv.Value;
            }
        }

        void ApplyAlt()
        {
            if (director == null) return;
            director.look.transitionPalette = altPalette;
            director.look.transition = alt && altPalette != null ? 1f : 0f;
            director.MarkDirty();
        }

        void ApplyVisibility()
        {
            if (director == null) return;
            foreach (var pc in director.Characters)
            {
                bool on = !hidden.Contains(pc.Id);
                if (pc.gameObject.activeSelf != on) pc.gameObject.SetActive(on);
            }
        }

        protected virtual void LateUpdate()
        {
            if (!Application.isPlaying || director == null) return;

            // the director rebuilds its characters when the look changes: re-apply visibility, re-anchor the bob
            var pc = Character(bobTarget);
            if (pc == null && hidden.Count == 0) return;
            if (pc != bobbing)
            {
                bobbing = pc;
                if (pc != null) bobBase = ((RectTransform)pc.transform).anchoredPosition;
                ApplyVisibility();
            }
            if (pc == null || bob <= 0f) return;

            float k = 1280f / Mathf.Max(1, director.ArtSize.x);
            float y = Mathf.Round(Mathf.Sin(Time.time * 1.8f) * bob / k);
            ((RectTransform)pc.transform).anchoredPosition = bobBase + new Vector2(0, y);
        }
    }
}
