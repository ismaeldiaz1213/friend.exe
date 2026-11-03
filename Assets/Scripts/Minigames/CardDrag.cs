using UnityEngine;
using UnityEngine.EventSystems;

namespace FriendExe
{
    /// <summary>Lets the player drag a card sideways; past the threshold it counts as a swipe.</summary>
    public class CardDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public System.Action<int> OnSwipe;
        public float threshold = 140f;
        RectTransform rt;
        Vector2 start;
        Canvas canvas;

        void Awake()
        {
            rt = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
        }

        public void OnBeginDrag(PointerEventData e) => start = rt.anchoredPosition;

        public void OnDrag(PointerEventData e)
        {
            if (!enabled) return;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            rt.anchoredPosition += new Vector2(e.delta.x / scale, 0);
            rt.localRotation = Quaternion.Euler(0, 0, -(rt.anchoredPosition.x - start.x) * 0.05f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!enabled) return;
            float dx = rt.anchoredPosition.x - start.x;
            if (Mathf.Abs(dx) > threshold) OnSwipe?.Invoke(dx > 0 ? 1 : -1);
            else
            {
                rt.anchoredPosition = start;
                rt.localRotation = Quaternion.identity;
            }
        }
    }
}
