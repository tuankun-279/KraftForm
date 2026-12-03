using UnityEngine;
using UnityEngine.EventSystems;

namespace KraftForm.Game
{
    /// <summary>Passes the pointer events of a UI area (the map viewport) to the controller that owns it.</summary>
    public sealed class PointerForward : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IScrollHandler
    {
        public MapController Target;

        public void OnPointerDown(PointerEventData e) => Target.OnPointerDown(e);
        public void OnDrag(PointerEventData e) => Target.OnDrag(e);
        public void OnPointerUp(PointerEventData e) => Target.OnPointerUp(e);
        public void OnScroll(PointerEventData e) => Target.OnScroll(e);
    }
}
