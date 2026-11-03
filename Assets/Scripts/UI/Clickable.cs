using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace FriendExe
{
    /// <summary>Generic click handler for plain images (no Button styling).</summary>
    public class Clickable : MonoBehaviour, IPointerClickHandler
    {
        public UnityEvent onClick = new UnityEvent();
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) onClick.Invoke();
        }
    }
}
