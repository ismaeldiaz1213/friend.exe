using System;
using UnityEngine;

namespace FriendExe
{
    /// <summary>Expressive: the cute, faced, palette-mapped characters. Outline: dark silhouettes, thin coloured edges, no faces.</summary>
    public enum RenderStyle { Expressive, Outline }

    /// <summary>Per-object override of the look's style.</summary>
    public enum StyleOverride { Auto, Expressive, Outline }

    /// <summary>Which style a layer is drawn in (Auto = the same art in both; the outline shader finds its edges).</summary>
    public enum LayerStyle { Auto, ExpressiveOnly, OutlineOnly }

    /// <summary>
    /// The independent anomaly channels. Each is one idea about an intelligence learning to reproduce a human world:
    ///   Reconstruction   almost-right silhouettes, objects that are slightly off (warp)
    ///   Repetition       near-identical shapes, synchronised movement
    ///   Identity         outlines and silhouettes migrating between people
    ///   Control          outlines that lag, lead, hold a pose; movement that turns mechanical (and reflections of an earlier pose)
    ///   Shadows          a shadow that is not quite its owner's; parents' shadows that match exactly
    ///   Fragmentation    Day 5: corrupted geometry, scattered duplicate silhouettes
    ///   ScreenGlitch     Day 5 only: the overt, screen-level effect. CLAUDE.md reserves it - Strength() returns 0 on any other day.
    /// </summary>
    public enum Anomaly { Reconstruction, Repetition, Identity, Control, Shadows, Fragmentation, ScreenGlitch }

    public enum EggView
    {
        /// <summary>Easter eggs are not drawn.</summary>
        Off,
        /// <summary>As designed: a few percent of contrast at most (scaled by the day). What a player would get.</summary>
        Subtle,
        /// <summary>Design view: every egg drawn at full contrast so you can see where and what they are.</summary>
        Visible,
        /// <summary>Design view: Visible plus a marker around each one.</summary>
        Locator,
    }

    /// <summary>
    /// Outline Horror / Hidden Details. Everything is a preview parameter (nothing here is canon or gameplay):
    /// the story is that something is learning to copy a human world; sometimes the copy is slightly wrong.
    /// </summary>
    [Serializable]
    public class OutlineSettings
    {
        // ---- the second rendering mode
        [Header("Rendering style")]
        public RenderStyle style = RenderStyle.Expressive;
        [Tooltip("Who is drawn in outline style. Environment layers marked OutlineOnly follow Everything / EnvironmentOnly.")]
        public InfluenceScope scope = InfluenceScope.Everything;
        [Tooltip("Black shapes only: no coloured edge")]
        public bool silhouetteOnly;
        [Range(1, 3)] public int thickness = 1;
        [Tooltip("On: each character keeps their own edge colour (Bahb amber, PlayPal purple, parents the same sand). Off: one colour for all.")]
        public bool perCharacterColors = true;
        public Color singleColor = new Color32(0xE2, 0xAD, 0x71, 255);
        [Tooltip("Interior lines kept inside silhouettes (hair, clothing seams, window bars)")]
        [Range(0, 1)] public float innerDetail = 0.6f;
        [Tooltip("0 = faceless. 0.34 keeps the eyes (as edge-coloured dots), 0.67 the mouth too. Faces are never removed from Expressive characters.")]
        [Range(0, 1)] public float faceKeep;
        [Tooltip("Subtle CRT texture for outline scenes (light scanlines + a little grain). Adds to the Screen page.")]
        [Range(0, 1)] public float crt = 0.4f;
        [Tooltip("Idle sway so lag, synchronisation and reflections are visible in a still frame sequence (preview only)")]
        public bool motion;
        [Tooltip("Idle sway amplitude in art pixels")]
        [Range(0, 4)] public float sway = 2.5f;

        // ---- anomalies
        [Header("Anomalies (subtle, in-world)")]
        [Range(1, 5)] public int day = 1;
        [Tooltip("On: every anomaly is scaled by what the day allows (Day 1 almost nothing ... Day 5 everything). Off: each is at full strength.")]
        public bool followDay = true;
        [Range(0, 1)] public float intensity = 1f;
        public bool reconstruction, repetition, identity, control, shadowMismatch, fragmentation;
        [Tooltip("Draw each character's shadow on the wall behind them (a normal shadow; the Shadows anomaly then makes it wrong)")]
        public bool shadows;
        [Header("Screen-level (Day 5 only)")]
        public bool screenGlitch;

        // ---- hidden details
        [Header("Hidden details")]
        public EggView eggs = EggView.Off;
        [Tooltip("-1 = from the day. 0..1 overrides (1 = the full designed contrast, still only a few percent).")]
        [Range(-1, 1)] public float eggVisibility = -1f;
        [Tooltip("Deterministic: the same seed always puts each egg on the same anchor")]
        public int eggSeed = 7892;
        [Tooltip("Design view only: what a second playthrough would notice - a touch more contrast")]
        public bool secondPlaythrough;

        public bool IsOutline => style == RenderStyle.Outline;

        /// <summary>Nothing from this feature is switched on - ArtDirector then leaves the scene exactly as it was (production scenes never opt in).</summary>
        public bool IsInert => style == RenderStyle.Expressive && !shadows && !motion && eggs == EggView.Off
                               && !(reconstruction || repetition || identity || control || shadowMismatch || fragmentation || screenGlitch);

        public OutlineSettings Clone() => (OutlineSettings)MemberwiseClone();

        // ------------------------------------------------------------------ outline colours
        public static readonly Color BahbColor = new Color32(0xEE, 0x58, 0x1F, 255);      // human amber
        public static readonly Color PlayPalColor = new Color32(0x96, 0x39, 0xD4, 255);   // PlayPal purple
        public static readonly Color ParentColor = new Color32(0xF3, 0xD6, 0xA4, 255);    // the same sand for both of them
        public static readonly Color BiskitColor = new Color32(0xE2, 0xAD, 0x71, 255);
        public static readonly Color RoomColor = new Color32(0x7A, 0x55, 0x46, 255);      // furniture: dim clay, quieter than any person
        public static readonly Color FillColor = new Color32(0x0C, 0x08, 0x12, 255);      // near-black, a breath of violet
        public static readonly Color Backdrop = new Color32(0x05, 0x03, 0x09, 255);
        public static readonly Color ShadowColor = new Color32(0x00, 0x00, 0x00, 255);

        public Color ColorFor(string id)
        {
            if (!perCharacterColors) return singleColor;
            switch (id)
            {
                case "bahb": return BahbColor;
                case "playpal": return PlayPalColor;
                case "mom":
                case "dad": return ParentColor;
                case "biskit": return BiskitColor;
            }
            return singleColor;
        }

        public Color EnvColor => perCharacterColors ? RoomColor : singleColor * 0.7f;

        // ------------------------------------------------------------------ strengths
        /// <summary>How hard an anomaly is applied, 0..1 (toggle x intensity x what the day allows).</summary>
        public float Strength(Anomaly a)
        {
            bool on;
            switch (a)
            {
                case Anomaly.Reconstruction: on = reconstruction; break;
                case Anomaly.Repetition: on = repetition; break;
                case Anomaly.Identity: on = identity; break;
                case Anomaly.Control: on = control; break;
                case Anomaly.Shadows: on = shadowMismatch; break;
                case Anomaly.Fragmentation: on = fragmentation; break;
                default: on = screenGlitch; break;
            }
            if (!on) return 0f;
            // production rule (CLAUDE.md): overt screen glitches are Day 5 only - however the toggles are set
            if (a == Anomaly.ScreenGlitch && day < 5) return 0f;
            return Mathf.Clamp01(intensity * (followDay ? DayProfile.Scale(day, a) : 1f));
        }

        /// <summary>Egg contrast 0..1 (1 = the designed maximum, which is itself only a few percent).</summary>
        public float EggStrength()
        {
            if (eggs == EggView.Off) return 0f;
            if (eggs == EggView.Visible || eggs == EggView.Locator) return 1f;
            float v = eggVisibility >= 0 ? eggVisibility : DayProfile.EggScale(day);
            return Mathf.Clamp01(v + (secondPlaythrough ? 0.2f : 0f));
        }
    }

    /// <summary>
    /// What each day allows, so the escalation follows the story instead of random malfunction.
    /// Day 1: nothing but hidden details. Day 2: slight repetition, tiny inconsistencies. Day 3: things are being reproduced
    /// (synchronised silhouettes, repeated poses, first identity confusion). Day 4: pronounced in selected illustrated scenes;
    /// PlayPal contaminates Bahb's world - still in-world, never a screen effect. Day 5: fragmentation, duplicates, overt glitches.
    /// </summary>
    public static class DayProfile
    {
        //                                   Recon  Repeat Identity Control Shadows Frag  Glitch
        static readonly float[,] Table =
        {
            /* Day 1 */ { 0.00f, 0.00f, 0.00f, 0.00f, 0.00f, 0.00f, 0f },   // innocence: nothing
            /* Day 2 */ { 0.35f, 0.22f, 0.00f, 0.00f, 0.35f, 0.00f, 0f },   // a pixel off here and there; parents sway in step
            /* Day 3 */ { 0.45f, 0.45f, 0.30f, 0.25f, 0.70f, 0.00f, 0f },   // the parents share one shadow; faint echoes
            /* Day 4 */ { 0.55f, 0.35f, 0.85f, 0.80f, 0.80f, 0.00f, 0f },   // identity + control lead: purple edge, lag, held pose, PlayPal moves first
            /* Day 5 */ { 1.00f, 1.00f, 1.00f, 1.00f, 1.00f, 1.00f, 1f },   // localized corruption; the screen glitch is a minor accent
        };

        static readonly float[] Eggs = { 0.45f, 0.5f, 0.6f, 0.75f, 0.9f };

        public static float Scale(int day, Anomaly a) => Table[Mathf.Clamp(day, 1, 5) - 1, (int)a];

        public static float EggScale(int day) => Eggs[Mathf.Clamp(day, 1, 5) - 1];

        /// <summary>Which anomaly toggles a day normally has switched on (designer shortcut).</summary>
        public static void Defaults(OutlineSettings o, int day)
        {
            o.day = day;
            o.followDay = true;
            o.reconstruction = day >= 2;
            o.repetition = day >= 2;
            o.identity = day >= 3;
            o.control = day >= 3;
            o.shadowMismatch = day >= 2;
            o.fragmentation = day >= 5;
            o.screenGlitch = day >= 5;
        }
    }

    /// <summary>What PaletteMap.shader needs to draw one object in outline style. mode 0 = expressive (palette mapped).</summary>
    public struct OutlineParams
    {
        public int mode;                     // 0 off, 1 silhouette + edge, 2 features
        public Color edge, edge2, fill;
        public float migrate;
        public int thickness;
        public bool silhouetteOnly;
        public int keepRole;                 // palette role index of interior lines (-1 none)
        public float inner;
        public uint solidMask;               // bit i = role i is solid
        public float warp, warpSeed, frag, erase;
        public float cover;                  // 0..1 dither coverage

        public static OutlineParams Off => new OutlineParams { mode = 0, cover = 1f, thickness = 1, keepRole = -1, solidMask = 0xFFFF };
    }
}
