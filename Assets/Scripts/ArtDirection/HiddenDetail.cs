using System;
using UnityEngine;

namespace FriendExe
{
    public enum EggCondition
    {
        Always,
        /// <summary>Only when the framing is zoomed in (2x or closer): a detail you find by looking closely.</summary>
        ZoomedIn,
        /// <summary>Only in outline style (surveillance, memory): the same room seen the other way.</summary>
        OutlineOnly,
        /// <summary>Only in expressive style.</summary>
        ExpressiveOnly,
    }

    /// <summary>
    /// An environmental Easter egg: one small shape, a few percent lighter or darker than whatever it sits on.
    /// No pop-ups, no achievements, no dialogue - the player can miss every one of them.
    /// Placement is deterministic: the seed picks one of the anchors, so a given playthrough always has it in the same place.
    /// The sprite is white; its alpha is the tone. Nothing here reads or writes game state.
    /// </summary>
    [CreateAssetMenu(menuName = "friend.exe/Art Direction/Hidden Detail", fileName = "Egg")]
    public class HiddenDetail : ScriptableObject
    {
        public string id;
        [Tooltip("Master switch for this egg everywhere it is placed")]
        public bool enabled = true;
        [TextArea(2, 5)]
        [Tooltip("Designer note: what it means. Never shown to the player.")]
        public string meaning;
        public Sprite sprite;
        [Tooltip("Optional per-day artwork (index 0 = Day 1). A null entry uses the base sprite. e.g. a drawing whose proportions get more artificial.")]
        public Sprite[] dayArt = new Sprite[5];
        [Tooltip("Lighten (white tint) or darken (black tint) what is underneath")]
        public bool lighten = true;
        [Tooltip("Opacity of the tint at full strength. 0.06-0.14 is 'almost imperceptible'; the day then scales it down.")]
        [Range(0.02f, 0.3f)] public float contrast = 0.1f;
        public EggCondition condition;
        [Range(1, 5)] public int firstDay = 1;
        [Range(1, 5)] public int lastDay = 5;
        [Tooltip("An ordinary object (not an egg): drawn at full strength whenever eggs are on. Its detail is where it is, not that it is there.")]
        public bool ordinary;

        public Sprite SpriteForDay(int day)
        {
            if (dayArt != null && day >= 1 && day <= dayArt.Length && dayArt[day - 1] != null) return dayArt[day - 1];
            return sprite;
        }

        public bool ActiveOn(int day) => day >= firstDay && day <= lastDay;
    }

    /// <summary>One egg placed in a preview scene.</summary>
    [Serializable]
    public class HiddenPlacement
    {
        public HiddenDetail detail;
        [Tooltip("Switch this placement off without removing it")]
        public bool enabled = true;
        [Tooltip("Candidate positions (art pixels, top-left of the sprite). The seed picks one.")]
        public Vector2Int[] anchors = new Vector2Int[0];
        [Tooltip("If set (one per day), the egg is at this position on that day instead - an object that moves between days.")]
        public Vector2Int[] positionByDay = new Vector2Int[0];
        [Tooltip("-1 = follow the look. 0..1 pins this placement's strength (comparison boards).")]
        [Range(-1, 1)] public float strength = -1f;
        [Tooltip("Pins the design view for this placement (comparison boards). Auto = follow the look.")]
        public EggView viewOverride = EggView.Off;
        public bool useViewOverride;
        public bool front = true;

        /// <summary>Deterministic anchor choice: same seed + same egg = same place, always.</summary>
        public Vector2Int Position(int seed, int day)
        {
            if (positionByDay != null && positionByDay.Length > 0)
                return positionByDay[Mathf.Clamp(day - 1, 0, positionByDay.Length - 1)];
            if (anchors == null || anchors.Length == 0) return Vector2Int.zero;
            return anchors[Pick(seed, detail != null ? detail.id : "", anchors.Length)];
        }

        public static int Pick(int seed, string id, int count)
        {
            unchecked
            {
                uint h = 2166136261u ^ (uint)seed;      // FNV-1a over the id, seeded
                foreach (char ch in id) { h ^= ch; h *= 16777619u; }
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (int)(h % (uint)count);
            }
        }
    }
}
