using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The Desktop's room in the pixel-art direction: Bahb's basement bedroom and Bahb himself, drawn by an
    /// <see cref="ArtDirector"/> (art canvas -> point-filtered RenderTexture -> the wallpaper RawImage), plus
    /// Bahb's chat avatar as a <see cref="PixelCharacter"/>. Baked into Desktop.unity by DesktopScene.Layout;
    /// every asset is a serialized reference, so builds include the art, palettes and shaders.
    ///
    /// DesktopScene drives it with the same story state the old sprites had:
    ///   ShowDay(day)     the room's day variant (Looks/15-18, falling back to the nearest earlier day)
    ///   SetFace(face)    a production face name (bahb_&lt;face&gt;) -> rig expression ("grin" -> "too_wide")
    ///   BahbVisible      false once he disconnects
    ///   SetNight(on)     Day 5's momentary night flash -> palette swap
    ///   bob              idle bob amplitude in stage pixels (snapped to whole art pixels)
    /// Designers edit the looks/preview scenes in Assets/ArtDirection (also browsable in the playground).
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class DesktopRoom : MonoBehaviour
    {
        public const string WallpaperName = "Wallpaper (Bahb's room)";

        [Tooltip("Looks for Day 1..5 (index 0 = Day 1). Empty entries fall back to the previous day.")]
        public List<VisualProfile> days = new List<VisualProfile>();
        [Tooltip("Palette for Day 5's night flash")]
        public PaletteProfile nightPalette;
        public ArtDirector director;
        public PixelCharacter avatar;

        [Tooltip("Idle bob amplitude in stage pixels (snapped to whole art pixels)")]
        public float bob;

        public bool BahbVisible
        {
            get => visible;
            set { visible = value; ApplyVisibility(); }
        }

        public string Face => face;

        string face = "neutral";
        bool visible = true, night;
        PixelCharacter bobbing;
        Vector2 bobBase;

        // ================================================================ build (edit-mode safe)

        /// <summary>
        /// Builds the art rig under <paramref name="owner"/> and the wallpaper display at the back of the stage.
        /// Called from DesktopScene.Layout; replaces a previous build.
        /// </summary>
        public static DesktopRoom Build(Transform owner, RectTransform stage)
        {
            var old = owner.Find("Room Art");
            if (old != null) UI.Kill(old.gameObject);
            var root = new GameObject("Room Art");
            root.transform.SetParent(owner, false);

            var camGo = new GameObject("Art Camera", typeof(Camera));
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.position = new Vector3(10000, 0, -10);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.depth = -10;

            var cgo = new GameObject("Art Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            cgo.transform.SetParent(root.transform, false);
            var artCanvas = cgo.GetComponent<Canvas>();
            artCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            artCanvas.worldCamera = cam;
            artCanvas.planeDistance = 10;
            var content = UI.Node(cgo.transform, "Content (spawned from the look)");

            var disp = new GameObject(WallpaperName, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            disp.transform.SetParent(stage, false);
            disp.transform.SetAsFirstSibling();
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

            var room = root.AddComponent<DesktopRoom>();
            room.director = d;
            return room;
        }

        /// <summary>Turns the chat window's avatar slot into a pixel-art portrait (rig at 1:1, head and shoulders).</summary>
        public void BuildAvatar(Image slot, CharacterDesign design)
        {
            if (slot == null || design == null) return;
            var box = slot.RT();
            var go = slot.gameObject;
            UI.Kill(slot);
            go.AddComponent<RectMask2D>();
            var node = UI.Node(box, "Bahb (pixel art)");
            node.Place((box.rect.width - design.size.x) * 0.5f, 0, design.size.x, design.size.y);
            avatar = node.gameObject.AddComponent<PixelCharacter>();
            avatar.Build(design, director != null ? director.paletteShader : Shader.Find("FriendExe/PaletteMap"));
            ApplyAvatar();
        }

        // ================================================================ runtime API

        public void ShowDay(int day)
        {
            if (director == null || days.Count == 0) return;
            int i = Mathf.Clamp(day, 1, days.Count) - 1;
            while (i > 0 && days[i] == null) i--;
            if (days[i] == null) return;
            int k = director.presets.IndexOf(days[i]);
            if (k < 0)
            {
                director.presets.Add(days[i]);
                k = director.presets.Count - 1;
            }
            director.LoadPreset(k);
            ApplyFace();
            ApplyNight();
        }

        public void SetFace(string productionFace)
        {
            face = string.IsNullOrEmpty(productionFace) ? "neutral" : productionFace;
            ApplyFace();
        }

        public void SetNight(bool on)
        {
            night = on;
            ApplyNight();
        }

        /// <summary>Production face names (Art/bahb_*) -> Bahb rig expressions.</summary>
        public static string Expression(string productionFace)
        {
            switch (productionFace)
            {
                case "grin": return "too_wide";
                case "happy": case "neutral": case "unsure": case "sad": case "scared":
                case "cry": case "tired": case "still": return productionFace;
            }
            return "neutral";
        }

        // ================================================================ apply

        FaceParams FaceParams() => new FaceParams { expression = Expression(face), blink = BlinkMode.Natural };

        void ApplyFace()
        {
            if (director != null)
            {
                director.look.faceOverride = true;
                director.look.faceTarget = "bahb";
                director.look.faceState = -1;
                director.look.face = FaceParams();
                director.MarkDirty();
            }
            ApplyAvatar();
        }

        void ApplyAvatar()
        {
            if (avatar == null || avatar.design == null) return;
            var pal = avatar.design.palette;
            if (pal != null) avatar.SetColour(pal.Texture, pal.Texture, 0f, pal.Texture, 0f);
            avatar.SetFace(FaceParams());
        }

        void ApplyNight()
        {
            if (director == null) return;
            director.look.transitionPalette = nightPalette;
            director.look.transition = night && nightPalette != null ? 1f : 0f;
            director.MarkDirty();
        }

        void ApplyVisibility()
        {
            if (director == null) return;
            foreach (var pc in director.Characters)
                if (pc.Id == "bahb" && pc.gameObject.activeSelf != visible) pc.gameObject.SetActive(visible);
        }

        void OnEnable()
        {
            if (!Application.isPlaying) ApplyAvatar();   // editor preview colours (palettes are never serialized)
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || director == null) return;

            // the director rebuilds its characters when the look changes; keep Bahb's state on the new one
            PixelCharacter bahb = null;
            foreach (var pc in director.Characters) if (pc.Id == "bahb") bahb = pc;
            if (bahb == null) return;
            if (bahb != bobbing)
            {
                bobbing = bahb;
                bobBase = ((RectTransform)bahb.transform).anchoredPosition;
                ApplyVisibility();
            }

            // idle bob, in whole art pixels
            float k = 1280f / Mathf.Max(1, director.ArtSize.x);
            float y = Mathf.Round(Mathf.Sin(Time.time * 1.8f) * bob / k);
            ((RectTransform)bahb.transform).anchoredPosition = bobBase + new Vector2(0, y);
        }
    }
}
