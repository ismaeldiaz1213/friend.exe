using UnityEngine;
using UnityEngine.UI;

namespace FriendExe
{
    /// <summary>
    /// Display pass for a low-resolution art render texture (FriendExe/ScreenFX on a RawImage):
    /// scanlines, glow, wide-angle distortion, vignette, slow flicker, analog noise, colour fidelity,
    /// chroma bleed and the Connection preview. Reusable on any RawImage; never serialized as a material.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RawImage))]
    public class ScreenEffect : MonoBehaviour, IMaterialModifier
    {
        public Shader shader;
        public Vector2 artSize = new Vector2(320, 180);
        [Range(0, 1)] public float scanlines, glow, distortion, vignette, flicker, noise, chromaBleed, connection, glitch;
        [Range(0, 1)] public float colorFidelity = 1f;
        public Color palColor = new Color32(0x96, 0x39, 0xD4, 255);
        public Color humanColor = new Color32(0xEE, 0x58, 0x1F, 255);

        Material mat;
        RawImage raw;

        public void Apply(LookSettings l, Vector2 size)
        {
            artSize = size;
            float cap = l.reduceEffects ? 0.25f : 1f;
            scanlines = l.scanlines;
            glow = l.glow;
            distortion = Mathf.Min(l.distortion, l.reduceEffects ? 0.35f : 1f);
            vignette = l.vignette;
            flicker = l.flicker * cap;
            noise = l.noise * (l.reduceEffects ? 0.4f : 1f);
            chromaBleed = l.chromaBleed;
            colorFidelity = l.colorFidelity;
            connection = l.connection * (l.reduceEffects ? 0.5f : 1f);

            // Outline style: a subtle CRT texture. Screen glitch: the overt effect, which OutlineSettings.Strength allows on Day 5 only.
            var o = l.outline;
            if (o != null)
            {
                if (o.IsOutline)
                {
                    scanlines = Mathf.Max(scanlines, o.crt * 0.25f);
                    noise = Mathf.Max(noise, o.crt * 0.05f * (l.reduceEffects ? 0.4f : 1f));
                    glow = Mathf.Max(glow, o.crt * 0.12f);
                }
                glitch = o.Strength(Anomaly.ScreenGlitch) * (l.reduceEffects ? 0.35f : 1f);
            }
            else glitch = 0f;
            Dirty();
        }

        public void Dirty()
        {
            if (raw == null) raw = GetComponent<RawImage>();
            raw.SetMaterialDirty();
        }

        public Material GetModifiedMaterial(Material baseMaterial)
        {
            if (shader == null) shader = Shader.Find("FriendExe/ScreenFX");
            if (shader == null) return baseMaterial;
            if (mat == null) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, name = "ScreenFX (" + name + ")" };
            mat.SetVector("_ArtSize", new Vector4(artSize.x, artSize.y, 0, 0));
            mat.SetFloat("_Scan", scanlines);
            mat.SetFloat("_Glow", glow);
            mat.SetFloat("_Barrel", distortion);
            mat.SetFloat("_Vignette", vignette);
            mat.SetFloat("_Flicker", flicker);
            mat.SetFloat("_Noise", noise);
            mat.SetFloat("_Fidelity", colorFidelity);
            mat.SetFloat("_Bleed", chromaBleed);
            mat.SetFloat("_Connection", connection);
            mat.SetFloat("_Glitch", glitch);
            mat.SetColor("_PalColor", palColor);
            mat.SetColor("_HumanColor", humanColor);
            return mat;
        }

        void Update()
        {
            // time drives slow effects only; set directly so the material isn't rebuilt every frame
            if (mat != null) mat.SetFloat("_FxTime", Application.isPlaying ? Time.unscaledTime : 0f);
        }

        void OnEnable() => Dirty();
        void OnDisable() => Dirty();

        void OnDestroy()
        {
            if (mat != null) UI.Kill(mat);
        }
    }
}
