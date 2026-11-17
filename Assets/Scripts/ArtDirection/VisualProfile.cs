using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendExe
{
    /// <summary>Which objects PlayPal's colour influence may touch (selective object-level recolouring).</summary>
    public enum InfluenceScope { Everything, EnvironmentOnly, CharactersOnly, BahbOnly, ParentsOnly }

    /// <summary>
    /// One complete look. Four independent storytelling channels plus rendering:
    ///   Colour       whose influence is present        (palette, transition, PlayPal influence)
    ///   Faces        how much individuality remains    (expression, abstraction, symmetry, borrowing)
    ///   Geometry     what is human vs artificial       (geometry reveal)
    ///   Perspective  where PlayPal exists              (framing, surveillance interface, effects)
    /// Values are preview parameters. "connection" in particular is a preview dial, not a gameplay meter.
    /// </summary>
    [Serializable]
    public class LookSettings
    {
        [Header("Colour - whose influence is present")]
        [Tooltip("Empty = the preview scene's own palette")]
        public PaletteProfile palette;
        public PaletteProfile transitionPalette;
        [Range(0, 1)] public float transition;
        [Tooltip("On: an ordered-dither dissolve (abrupt, pixel-art). Off: a smooth palette blend (gradual).")]
        public bool ditherTransition;
        public Signature signature = Signature.PlayPal;
        [Tooltip("How far the signature colour has spread (follows each artwork's contamination order)")]
        [Range(0, 1)] public float influence;
        [Tooltip("How strongly contaminated pixels take the signature colour")]
        [Range(0, 1)] public float influenceStrength = 1f;
        public InfluenceScope influenceScope = InfluenceScope.Everything;

        [Header("Geometry - what is human, what is artificial")]
        [Range(0, 1)] public float geometry;

        [Header("Faces - how much individuality remains")]
        [Tooltip("Apply the face controls below on top of each cast member's own state")]
        public bool faceOverride;
        [Tooltip("all, bahb, mom, dad, parents, biskit or playpal")]
        public string faceTarget = "all";
        [Tooltip("-1 = use the custom face below; 0-4 = that character's exploration state")]
        [Range(-1, 4)] public int faceState = -1;
        public FaceParams face = new FaceParams { expression = "" };

        [Header("Perspective - where PlayPal exists")]
        [Tooltip("Integer zoom keeps art pixels square and even")]
        [Range(1, 4)] public int framingZoom = 1;
        [Tooltip("Point to keep centred when zoomed (0-1 of the artwork)")]
        public Vector2 framingFocus = new Vector2(0.5f, 0.5f);
        public bool surveillanceHud;
        public string camLabel = "CAM 2   DINING RM";
        [Range(0, 1)] public float noise;
        [Tooltip("1 = full colour; lower = fewer levels, washed out (cheap camera)")]
        [Range(0, 1)] public float colorFidelity = 1f;
        [Range(0, 1)] public float chromaBleed;

        [Header("Rendering")]
        [Tooltip("1 = native art resolution, 2 = half, 4 = quarter")]
        [Range(1, 4)] public int pixelDivisor = 1;
        [Range(0, 1)] public float scanlines;
        [Range(0, 1)] public float glow;
        [Tooltip("Wide-angle lens / CRT curvature")]
        [Range(0, 1)] public float distortion;
        [Range(0, 1)] public float vignette;
        [Range(0, 1)] public float flicker;

        [Header("Connection - preview only")]
        [Range(0, 1)] public float connection;

        [Tooltip("Accessibility: caps noise, flicker, distortion and the Connection ghost")]
        public bool reduceEffects;

        [Header("Outline Horror / Hidden Details")]
        public OutlineSettings outline = new OutlineSettings();

        public LookSettings Clone()
        {
            var c = (LookSettings)MemberwiseClone();
            c.outline = outline != null ? outline.Clone() : new OutlineSettings();
            return c;
        }
    }

    /// <summary>A saved look for a preview scene - the presets the playground cycles through.</summary>
    [CreateAssetMenu(menuName = "friend.exe/Art Direction/Visual Profile", fileName = "Look")]
    public class VisualProfile : ScriptableObject
    {
        [Serializable]
        public class CastState
        {
            public string id;
            [Range(0, 4)] public int state;
            [Tooltip("Optional expression override")]
            public string expression;
        }

        public string label;
        public PreviewScene scene;
        public LookSettings look = new LookSettings();
        public List<CastState> cast = new List<CastState>();
        [TextArea(3, 10)] public string notes;
    }
}
