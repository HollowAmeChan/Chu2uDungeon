using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Frameless world-space pixel label billboard that aligns cleanly to the active PixelCameraDirector
    /// after camera pose updates so text never suffers oblique floor foreshortening at 53 px/m.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(125)]
    public sealed class PixelLabBillboardLabel : MonoBehaviour
    {
        [Tooltip("When true, aligns parallel to the camera image plane (zero foreshortening at 34° pitch).")]
        public bool fullCameraFacing = true;

        [Tooltip("Fallback rotation used in Edit Mode before any runtime camera is active.")]
        public Vector3 fallbackEuler = new Vector3(34f, 14f, 0f);

        private static PixelCameraDirector s_cachedDirector;
        private static int s_lastLookupFrame = -1;

        private void OnEnable()
        {
            ApplyFacing();
        }

        private void LateUpdate()
        {
            ApplyFacing();
        }

        public void ApplyFacing()
        {
            Camera cam = ResolveCamera();
            if (cam == null)
            {
                transform.rotation = Quaternion.Euler(fallbackEuler);
                return;
            }

            if (fullCameraFacing)
            {
                transform.rotation = cam.transform.rotation;
            }
            else
            {
                Vector3 fwd = cam.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 1e-6f)
                    transform.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
            }
        }

        private static Camera ResolveCamera()
        {
            if (Application.isPlaying)
            {
                if (s_cachedDirector == null && s_lastLookupFrame != Time.frameCount)
                {
                    s_lastLookupFrame = Time.frameCount;
                    s_cachedDirector = FindFirstObjectByType<PixelCameraDirector>(FindObjectsInactive.Exclude);
                }
                if (s_cachedDirector != null && s_cachedDirector.WorldCamera != null)
                    return s_cachedDirector.WorldCamera;
            }
            return Camera.main;
        }
    }
}
