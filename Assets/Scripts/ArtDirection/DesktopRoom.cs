using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// The Desktop's room: a <see cref="PixelStage"/> showing Bahb's basement bedroom with Bahb in it (one look per day),
    /// plus Bahb's chat avatar as a 1:1 <see cref="PixelCharacter"/>. Baked into Desktop.unity by DesktopScene.Layout.
    ///
    /// DesktopScene drives it with the same story state the old sprites had:
    ///   ShowDay(day)     the room's day variant (Looks/15-18, falling back to the nearest earlier day)
    ///   SetFace(face)    a production face name (bahb_&lt;face&gt;) -> rig expression ("grin" -> "too_wide")
    ///   BahbVisible      false once he disconnects
    ///   SetNight(on)     Day 5's momentary night flash -> palette swap
    ///   bob              idle bob amplitude in stage pixels (snapped to whole art pixels)
    /// </summary>
    public class DesktopRoom : PixelStage
    {
        public const string WallpaperName = "Wallpaper (Bahb's room)";

        public PixelCharacter avatar;

        string face = "neutral";

        public bool BahbVisible
        {
            get => IsVisible("bahb");
            set => SetVisible("bahb", value);
        }

        public string Face => face;

        /// <summary>Builds the art rig under <paramref name="owner"/> and the wallpaper display at the back of the stage.</summary>
        public static DesktopRoom Build(Transform owner, RectTransform stage) =>
            Build<DesktopRoom>(owner, stage, "Room Art", WallpaperName);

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

        public void SetFace(string productionFace)
        {
            face = string.IsNullOrEmpty(productionFace) ? "neutral" : productionFace;
            SetFace("bahb", face);
            ApplyAvatar();
        }

        public void SetNight(bool on) => SetAlt(on);

        /// <summary>Production face names (Art/bahb_*) -> Bahb rig expressions.</summary>
        public static string Expression(string productionFace)
        {
            ProductionFaces.Map("bahb", productionFace, out _, out var e);
            return e ?? "neutral";
        }

        void ApplyAvatar()
        {
            if (avatar == null || avatar.design == null) return;
            var pal = avatar.design.palette;
            if (pal != null) avatar.SetColour(pal.Texture, pal.Texture, 0f, pal.Texture, 0f);
            avatar.SetFace(new FaceParams { expression = Expression(face), blink = BlinkMode.Natural });
        }

        void OnEnable()
        {
            if (!Application.isPlaying) ApplyAvatar();   // editor preview colours (palettes are never serialized)
        }
    }
}
