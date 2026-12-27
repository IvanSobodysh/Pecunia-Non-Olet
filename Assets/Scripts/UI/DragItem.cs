using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Pecunia.UI
{
    // Картку зі складу можна перетягнути в слот або просто клацнути.
    public sealed class DragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public RectTransform slot;
        public Action picked;
        GameObject ghost;

        public void OnBeginDrag(PointerEventData data)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            ghost = Instantiate(gameObject, canvas.transform);
            Destroy(ghost.GetComponent<DragItem>());
            var rect = (RectTransform)ghost.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = ((RectTransform)transform).rect.size;
            foreach (var graphic in ghost.GetComponentsInChildren<UnityEngine.UI.Graphic>())
                graphic.raycastTarget = false;
            Follow(data);
        }

        public void OnDrag(PointerEventData data)
        {
            Follow(data);
        }

        // Працює і для Overlay, і для Camera-полотна: картинка завжди під курсором.
        void Follow(PointerEventData data)
        {
            if (ghost == null)
                return;

            var parent = (RectTransform)ghost.transform.parent;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, data.position, data.pressEventCamera, out Vector3 world))
                ghost.transform.position = world;
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (ghost != null)
                Destroy(ghost);
            if (slot != null && slot.gameObject.activeInHierarchy
                && RectTransformUtility.RectangleContainsScreenPoint(slot, data.position, data.pressEventCamera))
                picked?.Invoke();
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (!data.dragging && slot != null && slot.gameObject.activeInHierarchy)
                picked?.Invoke();
        }

        void OnDisable()
        {
            if (ghost != null)
                Destroy(ghost);
        }
    }
}
