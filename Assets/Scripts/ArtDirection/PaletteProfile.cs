using UnityEngine;

namespace FriendExe
{
    /// <summary>Which role layout a palette fills (environment art and character art use different role sets).</summary>
    public enum PaletteRoleSet { Environment, Character }

    /// <summary>Whose influence a contamination palette expresses.</summary>
    public enum Signature { PlayPal, Human }

    /// <summary>
    /// 16 semantic colours for role-indexed pixel art (see Tools/graphics/pixkit.py and PaletteMap.shader).
    /// Swapping a palette recolours artwork without regenerating it. Candidate colours, not locked.
    /// </summary>
    [CreateAssetMenu(menuName = "friend.exe/Art Direction/Palette", fileName = "Palette")]
    public class PaletteProfile : ScriptableObject
    {
        public static readonly string[] EnvironmentRoles =
        {
            "Void", "Background", "Background light", "Environment dark", "Environment", "Environment light",
            "Subject dark", "Subject", "Subject light", "Human", "Human light", "PlayPal", "PlayPal light",
            "Highlight", "Ink (outline)", "Warning",
        };

        public static readonly string[] CharacterRoles =
        {
            "Ink (outline)", "Skin dark", "Skin", "Skin light", "Hair dark", "Hair", "Clothing A dark", "Clothing A",
            "Clothing B dark", "Clothing B", "Accent", "Eye white", "Features", "Mouth", "PlayPal", "Highlight",
        };

        // Signature ramps used to derive contamination palettes (dark -> light).
        public static readonly Color32[] PlayPalRamp =
            { Hex(0x09070D), Hex(0x2A1440), Hex(0x4E1E73), Hex(0x9639D4), Hex(0xC98BEA), Hex(0xF1DDFB) };
        public static readonly Color32[] HumanRamp =
            { Hex(0x17100E), Hex(0x62443A), Hex(0xAC4A1F), Hex(0xEE581F), Hex(0xF59A52), Hex(0xF3D6A4) };

        public string label;
        public PaletteRoleSet roleSet;
        public Color[] colors = new Color[16];
        [TextArea] public string notes;

        [System.NonSerialized] Texture2D tex;
        [System.NonSerialized] int texHash;

        public static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public string[] RoleNames => roleSet == PaletteRoleSet.Character ? CharacterRoles : EnvironmentRoles;

        /// <summary>16x1 point-filtered lookup texture (rebuilt when colours change).</summary>
        public Texture2D Texture
        {
            get
            {
                int h = Hash(colors);
                if (tex == null || h != texHash)
                {
                    if (tex == null) tex = MakeTex(name);
                    Fill(tex, colors);
                    texHash = h;
                }
                return tex;
            }
        }

        /// <summary>Changes whenever a colour changes (cache key for derived palettes; works in builds).</summary>
        public int ColorHash => Hash(colors);

        void OnValidate() => texHash = 0;

        public static Texture2D MakeTex(string n)
        {
            return new Texture2D(16, 1, TextureFormat.RGBA32, false, false)
            {
                name = "pal_" + n,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
        }

        public static void Fill(Texture2D t, Color[] cols)
        {
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = cols != null && i < cols.Length ? cols[i] : Color.magenta;
            t.SetPixels(px);
            t.Apply(false);
        }

        static int Hash(Color[] cols)
        {
            unchecked
            {
                int h = 17;
                if (cols != null) foreach (var c in cols) h = h * 31 + c.GetHashCode();
                return h;
            }
        }

        /// <summary>
        /// Map every colour by luminance onto a signature ramp (PlayPal purple or human amber),
        /// blended by strength. This is how contamination palettes are derived.
        /// </summary>
        public static Color[] Tinted(Color[] src, Signature sig, float strength)
        {
            var ramp = sig == Signature.Human ? HumanRamp : PlayPalRamp;
            var outp = new Color[16];
            for (int i = 0; i < 16; i++)
            {
                var c = src != null && i < src.Length ? src[i] : Color.black;
                float lum = Mathf.Clamp01(0.299f * c.r + 0.587f * c.g + 0.114f * c.b);
                float t = lum * (ramp.Length - 1);
                int k = Mathf.Min((int)t, ramp.Length - 2);
                var rc = Color.Lerp(ramp[k], ramp[k + 1], t - k);
                outp[i] = Color.Lerp(c, rc, strength);
            }
            return outp;
        }
    }
}
