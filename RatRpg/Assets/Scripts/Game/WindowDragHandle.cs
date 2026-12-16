using UnityEngine;
using UnityEngine.EventSystems;

namespace RatRpg.Unity
{
    /// <summary>
    /// Drag this (the battle header) to move a frameless window (E's WindowTools.BeginDrag/Drag/EndDrag).
    /// Buttons on top of it keep their clicks: the event system gives the press to the topmost target.
    /// </summary>
    public sealed class WindowDragHandle : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public static bool Enabled = true; // off with a normal frame: the title bar moves the window

        public void OnPointerDown(PointerEventData eventData) { if (Enabled) WindowTools.BeginDrag(); }
        public void OnDrag(PointerEventData eventData) { if (Enabled) WindowTools.Drag(); }
        public void OnPointerUp(PointerEventData eventData) { if (Enabled) WindowTools.EndDrag(); }
    }
}
