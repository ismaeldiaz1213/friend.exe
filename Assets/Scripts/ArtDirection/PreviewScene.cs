using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendExe
{
    /// <summary>Whose eyes the scene is seen through. Drives defaults only; every effect stays adjustable.</summary>
    public enum Perspective
    {
        /// <summary>PlayPal looking out of the monitor (the desktop wallpaper view).</summary>
        Computer,
        /// <summary>Fixed, elevated 1990s home security camera: outside, observing.</summary>
        Surveillance,
        /// <summary>Through Bahb's eyes: inside, intimate, subjective.</summary>
        FirstPerson,
        /// <summary>Shared consciousness: neither inside nor outside.</summary>
        Shared,
        /// <summary>Character gallery / comparison boards.</summary>
        Board,
    }

    /// <summary>
    /// A composition for the art-direction playground: low-resolution background/foreground layers plus
    /// characters placed in art pixels (top-left origin). Pure data - it never touches production scenes.
    /// </summary>
    [CreateAssetMenu(menuName = "friend.exe/Art Direction/Preview Scene", fileName = "PreviewScene")]
    public class PreviewScene : ScriptableObject
    {
        [Serializable]
        public class Layer
        {
            public string name;
            public Sprite sprite;
            [Tooltip("Optional overlay whose pixels appear as the Geometry control rises")]
            public Sprite geometry;
            public Vector2Int position;
            [Tooltip("Uses this palette instead of the look's palette (comparison boards)")]
            public PaletteProfile paletteOverride;
            [Tooltip("Drawn in front of characters")]
            public bool front;
            [Tooltip("Outline Horror: which rendering style shows this layer. Auto = the same art in both (the outline shader finds its edges).")]
            public LayerStyle style;
        }

        [Serializable]
        public class Cast
        {
            public CharacterDesign character;
            public Vector2Int position;
            [Tooltip("Exploration state 0-4 (see the character's states)")]
            public int state;
            [Tooltip("Optional expression override for this placement")]
            public string expression;
            public bool front;
            public string caption;
            [Tooltip("Outline Horror: pin this character to a style (boards that show both side by side). Auto = follow the look.")]
            public StyleOverride style;
            [Tooltip("Outline Horror: draw a flipped reflection below (a floor-line mirror)")]
            public bool reflection;
        }

        [Serializable]
        public class Caption
        {
            public string text;
            [Tooltip("Art pixels, top-left of the text box")]
            public Vector2Int position;
            public int width = 64;
        }

        public string label;
        [TextArea(2, 6)] public string notes;
        [Tooltip("Readable labels drawn at screen resolution over the art (boards)")]
        public List<Caption> labels = new List<Caption>();
        public Perspective perspective;
        public Vector2Int artSize = new Vector2Int(320, 180);
        public PaletteProfile palette;
        public Color backdrop = Color.black;
        public List<Layer> layers = new List<Layer>();
        public List<Cast> cast = new List<Cast>();
        [Tooltip("Outline Horror / Hidden Details: environmental Easter eggs and where they may sit")]
        public List<HiddenPlacement> hidden = new List<HiddenPlacement>();
        [Tooltip("Show captions under cast members (galleries)")]
        public bool captions;
        [Tooltip("Ignore the live face controls and always show each cast member's own state (galleries)")]
        public bool lockFaces;
    }
}
