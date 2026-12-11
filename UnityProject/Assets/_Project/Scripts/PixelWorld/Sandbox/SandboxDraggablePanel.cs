using UnityEngine;
using UnityEngine.EventSystems;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Simple drag-handle component allowing floating debug windows to be repositioned by dragging their header bar.
    /// </summary>
    public sealed class SandboxDraggablePanel : MonoBehaviour, IDragHandler
    {
        public RectTransform targetPanel;
        public RectTransform boundsContainer;

        public void OnDrag(PointerEventData eventData)
        {
            if (targetPanel == null)
                return;

            float scaleFactor = 1f;
            Canvas canvas = targetPanel.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.scaleFactor > 0.001f)
                scaleFactor = canvas.scaleFactor;

            Vector2 next = targetPanel.anchoredPosition + eventData.delta / scaleFactor;
            if (boundsContainer != null)
            {
                Rect bounds = boundsContainer.rect;
                next.x = Mathf.Clamp(next.x, -bounds.width + 80f, 0f);
                next.y = Mathf.Clamp(next.y, -bounds.height + 80f, -32f);
            }
            targetPanel.anchoredPosition = next;
        }
    }
}
