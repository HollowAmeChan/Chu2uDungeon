using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Accurate screen-to-world raycaster accounting for PixelCameraDirector's RawImage + AspectRatioFitter +
    /// PixelViewport overscan buffer UV mapping and UI hover blocking (both mouse and multi-touch).
    /// </summary>
    public static class PixelViewportRaycaster
    {
        private static readonly List<RaycastResult> UiRaycastBuffer = new List<RaycastResult>(16);

        public static bool IsPointerOverBlockingUi(EventSystem eventSystem = null)
        {
            EventSystem es = eventSystem != null ? eventSystem : EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        public static bool IsScreenPointOverBlockingUi(Vector2 screenPos, EventSystem eventSystem = null)
        {
            EventSystem es = eventSystem != null ? eventSystem : EventSystem.current;
            if (es == null)
                return false;

            var data = new PointerEventData(es) { position = screenPos };
            UiRaycastBuffer.Clear();
            es.RaycastAll(data, UiRaycastBuffer);
            bool hit = UiRaycastBuffer.Count > 0;
            UiRaycastBuffer.Clear();
            return hit;
        }

        public static bool TryComputeBufferUV(
            Rect rect,
            Rect displayUvRect,
            Vector2 localPointInRect,
            PixelViewport viewport,
            Vector2 subpixelDelta,
            out Vector2 bufferUv)
        {
            bufferUv = default;
            if (rect.width <= 0f || rect.height <= 0f || viewport.Visible.y <= 0f)
                return false;
            if (!rect.Contains(localPointInRect))
                return false;

            Vector2 rectNormalized = Rect.PointToNormalized(rect, localPointInRect);
            Vector2 displayUv = Rect.NormalizedToPoint(displayUvRect, rectNormalized);
            bufferUv = viewport.BufferUV(displayUv, subpixelDelta);
            return true;
        }

        public static bool TryScreenPointToWorldRay(
            PixelCameraDirector director,
            Vector2 screenPos,
            out Ray ray)
        {
            ray = default;
            if (director == null)
                return false;

            Camera cam = director.WorldCamera;
            if (cam == null)
                return false;

            RawImage display = director.displayTarget;
            if (display != null && display.enabled && cam.targetTexture != null)
                return director.TryScreenPointToWorldRay(screenPos, out ray);

            ray = cam.ScreenPointToRay(screenPos);
            return true;
        }

        public static bool TryRaycastGroundPlane(Ray ray, float planeWorldY, out Vector3 worldPoint)
        {
            var plane = new Plane(Vector3.up, new Vector3(0f, planeWorldY, 0f));
            if (plane.Raycast(ray, out float enter) && enter >= 0f)
            {
                worldPoint = ray.GetPoint(enter);
                return true;
            }
            worldPoint = default;
            return false;
        }

        public static bool TryPickSandboxActor(
            Ray ray,
            out SandboxActorAgent agent,
            out float hitDistance,
            SandboxWorldController ownerFilter = null,
            float maxDistance = 250f)
        {
            agent = null;
            hitDistance = float.MaxValue;

            RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance, ~0, QueryTriggerInteraction.Collide);
            if (hits == null || hits.Length == 0)
                return false;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null || hit.distance >= hitDistance)
                    continue;

                SandboxActorAgent candidate = hit.collider.GetComponentInParent<SandboxActorAgent>();
                if (candidate == null)
                    continue;
                if (ownerFilter != null && candidate.OwnerWorld != ownerFilter)
                    continue;

                agent = candidate;
                hitDistance = hit.distance;
            }

            return agent != null;
        }
    }
}
