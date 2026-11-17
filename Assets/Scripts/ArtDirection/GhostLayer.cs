using UnityEngine;

namespace FriendExe
{
    /// <summary>
    /// A second drawing of a character: a shadow, a near-identical copy, a silhouette that lags or leads, holds a pose,
    /// or is somebody else's. Follows its owner's CharacterMotion with a time offset, in whole art pixels.
    /// Pulsing ghosts fade in and out in slow, quantised steps (a few per second at most, never a flash).
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class GhostLayer : MonoBehaviour
    {
        public CharacterMotion follow;
        public Vector2 offset;           // art pixels, y up
        public float lag;                // seconds behind the owner (negative = ahead of it)
        public float hold;               // > 0: the pose is only updated every `hold` seconds
        [Tooltip("Slow in/out: visible for `pulseOn` seconds every `pulsePeriod`")]
        public float pulsePeriod, pulseOn, pulseOffset;
        public float coverMax = 1f;
        public bool flipY;

        PaletteImage pal;
        Vector2 basePos;
        float lastCover = -1f;

        public void Setup(PaletteImage p, Vector2 anchored)
        {
            pal = p;
            basePos = anchored;
            transform.localScale = new Vector3(1f, flipY ? -1f : 1f, 1f);
            ((RectTransform)transform).anchoredPosition = anchored + offset;
            lastCover = -1f;
            Tick(CharacterMotion.Now);
        }

        void LateUpdate() => Tick(CharacterMotion.Now);

        void Tick(float t)
        {
            if (pal == null) return;
            var rt = (RectTransform)transform;
            float tt = hold > 0.01f ? Mathf.Floor(t / hold) * hold : t;
            var f = follow != null ? follow.OffsetAt(tt - lag) : Vector2.zero;
            rt.anchoredPosition = basePos + offset + (flipY ? new Vector2(f.x, -f.y) : f);

            if (pulsePeriod > 0.1f)
            {
                bool still = !Application.isPlaying && !CharacterMotion.PreviewTime.HasValue;   // Edit Mode: show the peak
                float u = still ? pulseOn * 0.5f : Mathf.Repeat(t + pulseOffset, pulsePeriod);
                float k = Mathf.Clamp01(1f - Mathf.Abs(u / Mathf.Max(0.1f, pulseOn) * 2f - 1f));    // 0 -> 1 -> 0 over pulseOn
                float cover = Mathf.Round(k * coverMax * 4f) / 4f;                                   // four slow steps
                if (!Mathf.Approximately(cover, lastCover))
                {
                    lastCover = cover;
                    var o = pal.outline;
                    o.cover = cover;
                    pal.SetOutline(o);
                    pal.Graphic.enabled = cover > 0.01f;
                }
            }
        }
    }
}
