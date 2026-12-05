using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Emperor.BlockGridZen
{
    /// <summary>
    /// Captures touch/mouse drag events on a 3-slot piece tray well and routes them to BlockGridZenApp.
    /// </summary>
    public class TrayPieceDragHandler : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler
    {
        public int SlotIndex { get; set; }
        public Action<int, PointerEventData> OnBeginDragSlot;
        public Action<int, PointerEventData> OnDragSlot;
        public Action<int, PointerEventData> OnEndDragSlot;

        private bool _dragging;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_dragging)
            {
                _dragging = true;
                OnBeginDragSlot?.Invoke(SlotIndex, eventData);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!_dragging)
            {
                _dragging = true;
                OnBeginDragSlot?.Invoke(SlotIndex, eventData);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragging)
            {
                OnDragSlot?.Invoke(SlotIndex, eventData);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragging)
            {
                _dragging = false;
                OnEndDragSlot?.Invoke(SlotIndex, eventData);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_dragging)
            {
                _dragging = false;
                OnEndDragSlot?.Invoke(SlotIndex, eventData);
            }
        }
    }
}
