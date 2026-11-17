using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// A pixel-art character placed directly in Win95 UI (chat avatars, the PlayPal mascot, the minigame face):
    /// a <see cref="PixelCharacter"/> at an integer scale inside a masked slot. Faces use the old production
    /// sprite names via <see cref="ProductionFaces"/>. Built in Layout() with <see cref="Build"/> (edit-mode safe).
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class PixelPortrait : MonoBehaviour
    {
        public PixelCharacter character;
        [Tooltip("Production face name (bahb_happy, playpal_wait, ...)")]
        public string face;
        [Tooltip("Exploration state on top of the face (0 = innocent)")]
        public int state = -1;

        public string Face => face;

        /// <summary>
        /// Replaces <paramref name="slot"/>'s Image with the character at <paramref name="scale"/>x. The character is
        /// centred horizontally; <paramref name="top"/> is the stage-pixel offset of its top edge (negative crops
        /// above), so 64-px rigs show head and shoulders in small slots.
        /// </summary>
        public static PixelPortrait Build(Image slot, CharacterDesign design, int scale = 1, float top = 0, string startFace = null, bool mask = true)
        {
            if (slot == null || design == null) return null;
            var box = slot.RT();
            var go = slot.gameObject;
            UI.Kill(slot);
            if (mask) go.AddComponent<RectMask2D>();
            var node = UI.Node(box, design.label + " (pixel art)");
            float w = design.size.x, h = design.size.y;
            float cx = Mathf.Round(box.rect.width * 0.5f), cy = top + h * scale * 0.5f;
            node.Place(cx - w * 0.5f, cy - h * 0.5f, w, h);
            node.localScale = new Vector3(scale, scale, 1);
            var pc = node.gameObject.AddComponent<PixelCharacter>();
            pc.Build(design, Shader.Find("FriendExe/PaletteMap"));
            var p = go.AddComponent<PixelPortrait>();
            p.character = pc;
            p.face = startFace;
            p.Apply();
            return p;
        }

        public void SetFace(string productionFace)
        {
            face = productionFace;
            Apply();
        }

        public void SetFace(FaceParams f)
        {
            if (character == null) return;
            ApplyColour();
            character.SetFace(f);
        }

        public bool Visible
        {
            get => character != null && character.gameObject.activeSelf;
            set { if (character != null) character.gameObject.SetActive(value); }
        }

        void ApplyColour()
        {
            var pal = character.design.palette;
            if (pal != null) character.SetColour(pal.Texture, pal.Texture, 0f, pal.Texture, 0f);
        }

        public void Apply()
        {
            if (character == null || character.design == null) return;
            var d = character.design;
            ApplyColour();
            ProductionFaces.Map(d.id, face, out int s, out string expr);
            var f = d.StateFace(state >= 0 ? state : s);
            if (!string.IsNullOrEmpty(expr) && d.FindExpression(expr) != null) f.expression = expr;
            character.SetFace(f);
        }

        // palettes are runtime textures (never serialized): colour on every enable, in Edit and Play Mode
        void OnEnable() => Apply();
    }
}
