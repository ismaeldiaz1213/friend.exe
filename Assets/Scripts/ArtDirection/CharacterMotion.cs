using UnityEngine;

namespace FriendExe
{
    /// <summary>
    /// Preview-only idle sway (whole art pixels, never smooth) so that the outline anomalies that depend on time -
    /// lag, lead, held poses, synchronisation, mechanical precision, reflections of an earlier pose - can be seen.
    /// Not used by production scenes. Does nothing in Edit Mode (the character sits at its authored position).
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class CharacterMotion : MonoBehaviour
    {
        public float amplitude = 2f;     // art pixels
        public float period = 4.2f;      // seconds
        public float phase;              // 0..1
        public bool mechanical;          // uniform, rule-straight movement instead of a human sway
        public bool active;

        /// <summary>Review only: pins the preview clock (seconds) so a still frame shows a chosen moment, in Edit Mode too. Null = real time.</summary>
        public static float? PreviewTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => PreviewTime = null;

        public static float Now => PreviewTime ?? (Application.isPlaying ? Time.time : 0f);

        Vector2 basePos;
        bool haveBase;

        public Vector2 BasePos => basePos;
        public bool HasBase => haveBase;

        public void Capture()
        {
            basePos = ((RectTransform)transform).anchoredPosition;
            haveBase = true;
        }

        /// <summary>Offset in art pixels at time t (x right, y up).</summary>
        public Vector2 OffsetAt(float t)
        {
            if (!active) return Vector2.zero;
            float u = t / Mathf.Max(0.1f, period) + phase;
            if (mechanical)
            {
                float tri = Mathf.Abs(Mathf.Repeat(u, 1f) * 2f - 1f) * 2f - 1f;   // triangle wave -1..1, constant speed
                return new Vector2(Mathf.Round(tri * amplitude), 0f);
            }
            float sx = Mathf.Sin(u * Mathf.PI * 2f);
            float sy = Mathf.Sin(u * Mathf.PI * 4f);
            return new Vector2(Mathf.Round(sx * amplitude), Mathf.Round(sy * amplitude * 0.4f));
        }

        public void Apply()
        {
            if (!haveBase) return;
            ((RectTransform)transform).anchoredPosition = basePos + OffsetAt(Now);
        }

        void LateUpdate() => Apply();
    }
}
