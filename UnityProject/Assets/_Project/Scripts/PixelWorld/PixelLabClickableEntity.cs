using Chu2uDungeon.Core.Database;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Lightweight analytic pick target attached to every showcased model slot in Zone 1 & Zone 2.
    /// Avoids spawning hundreds of PhysX colliders while giving exact ray-vs-AABB selection via PixelCameraDirector.
    /// </summary>
    public sealed class PixelLabClickableEntity : MonoBehaviour
    {
        public string entityId;
        public string personaId;
        public LabZoneKind zoneKind;
        public string slotLabel;
        public bool isRawBaseline;
        public float pickRadius = 0.52f;
        public float pickHeight = 1.25f;
        public float pickCenterOffsetY = 0.58f;
        public PixelLabMascotCarousel mascotCarousel;

        public Bounds GetWorldPickBounds()
        {
            Vector3 s = transform.lossyScale;
            float maxXZ = Mathf.Max(0.45f, Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)));
            float scaleY = Mathf.Max(0.45f, Mathf.Abs(s.y));
            float r = Mathf.Max(0.28f, pickRadius * maxXZ);
            float h = Mathf.Max(0.42f, pickHeight * scaleY);
            Vector3 center = transform.position + Vector3.up * (pickCenterOffsetY * scaleY);
            return new Bounds(center, new Vector3(r * 2f, h, r * 2f));
        }

        public bool IntersectRay(Ray ray, out float distance)
        {
            Bounds b = GetWorldPickBounds();
            return b.IntersectRay(ray, out distance) && distance >= 0f;
        }
    }
}
