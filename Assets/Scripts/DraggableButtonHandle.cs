using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Snapple.Juice
{
    /// <summary>
    /// Zero-allocation drag handle for repositioning the main Tab 1 button within its tab bounds
    /// while Edit Mode is active.
    /// </summary>
    public class DraggableButtonHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Target & Bounds")]
        [SerializeField] private RectTransform targetRoot;
        [SerializeField] private RectTransform boundsContainer;
        [SerializeField] private float edgePadding = 16f;

        public event Action<Vector2> OnDragCompleted;

        private bool isEditMode;
        private bool isDragging;
        private Vector2 dragOffset;

        public bool IsEditMode => isEditMode;

        public void Configure(RectTransform target, RectTransform bounds)
        {
            targetRoot = target;
            boundsContainer = bounds;
        }

        private void Awake()
        {
            enabled = isEditMode;
        }

        public void SetEditMode(bool editing)
        {
            isEditMode = editing;
            enabled = editing;
            if (!isEditMode)
            {
                isDragging = false;
            }
        }

        public Vector2 ClampToBounds(Vector2 desiredPosition)
        {
            if (targetRoot == null || boundsContainer == null)
            {
                return desiredPosition;
            }

            Rect boundsRect = boundsContainer.rect;
            Vector2 halfSize = targetRoot.rect.size * 0.5f;

            float minX = boundsRect.xMin + halfSize.x + edgePadding;
            float maxX = boundsRect.xMax - halfSize.x - edgePadding;
            float minY = boundsRect.yMin + halfSize.y + edgePadding;
            float maxY = boundsRect.yMax - halfSize.y - edgePadding;

            if (minX > maxX)
            {
                float midX = (minX + maxX) * 0.5f;
                minX = midX;
                maxX = midX;
            }

            if (minY > maxY)
            {
                float midY = (minY + maxY) * 0.5f;
                minY = midY;
                maxY = midY;
            }

            desiredPosition.x = Mathf.Clamp(desiredPosition.x, minX, maxX);
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, minY, maxY);
            return desiredPosition;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!isEditMode || targetRoot == null || boundsContainer == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                boundsContainer,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                isDragging = true;
                dragOffset = targetRoot.anchoredPosition - localPoint;
                MobileHaptics.TriggerLightImpact();
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isEditMode || !isDragging || targetRoot == null || boundsContainer == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                boundsContainer,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                targetRoot.anchoredPosition = ClampToBounds(localPoint + dragOffset);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isDragging) return;
            isDragging = false;

            if (targetRoot != null)
            {
                targetRoot.anchoredPosition = ClampToBounds(targetRoot.anchoredPosition);
                OnDragCompleted?.Invoke(targetRoot.anchoredPosition);
            }

            MobileHaptics.TriggerLightImpact();
        }
    }
}

