using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Emperor.CarromClash
{
    /// <summary>
    /// Touch- and mouse-friendly drag-and-drop & tap-swap handler for 4-Player Private Table waiting seats.
    /// Drop targets are resolved hit-area-first via RectTransformUtility so nested text/badges never block drops.
    /// </summary>
    public sealed class CarromWaitSeatDragHandler : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public int SeatIndex;
        public bool CanDrag;
        public bool AllowTap;

        public Action<int, Vector2, Camera> OnDragBegan;
        public Action<int, Vector2, Camera> OnDragMoved;
        public Action<int, Vector2, Camera> OnDragEnded;
        public Action<int> OnSeatClicked;

        private bool _dragging;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!CanDrag || eventData == null) return;
            _dragging = true;
            OnDragBegan?.Invoke(SeatIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || eventData == null) return;
            OnDragMoved?.Invoke(SeatIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            Vector2 pos = eventData != null ? eventData.position : Vector2.zero;
            Camera cam = eventData != null ? eventData.pressEventCamera : null;
            OnDragEnded?.Invoke(SeatIndex, pos, cam);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_dragging || !AllowTap) return;
            if (eventData != null && eventData.dragging) return;
            OnSeatClicked?.Invoke(SeatIndex);
        }

        private void OnDisable()
        {
            if (_dragging)
            {
                _dragging = false;
                OnDragEnded?.Invoke(SeatIndex, Vector2.zero, null);
            }
        }
    }
}
