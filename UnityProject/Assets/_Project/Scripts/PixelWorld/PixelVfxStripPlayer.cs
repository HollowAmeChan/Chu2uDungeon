using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Lightweight 12 FPS sprite-strip VFX player (Slash Arc, Landing Dust, Hit Spark, Cast Aura)
    /// driven deterministically by ChibiArticulatedRig keyframes or Theater debug toggles.
    /// </summary>
    public sealed class PixelVfxStripPlayer : MonoBehaviour
    {
        [SerializeField] private Renderer quadRenderer;
        [SerializeField] private int columns = 6;
        [SerializeField] private int rows = 1;
        [SerializeField] private bool billboardToCamera = true;

        private MaterialPropertyBlock _mpb;
        private Camera _cachedWorldCamera;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColsId = Shader.PropertyToID("_Cols");
        private static readonly int RowsId = Shader.PropertyToID("_Rows");
        private static readonly int RowIndexId = Shader.PropertyToID("_RowIndex");
        private static readonly int FrameIndexId = Shader.PropertyToID("_FrameIndex");
        private static readonly int AnimTickId = Shader.PropertyToID("_AnimTick");

        public void Configure(Renderer targetRenderer, int cols, int rowCount, bool billboard = true)
        {
            quadRenderer = targetRenderer;
            columns = Mathf.Max(1, cols);
            rows = Mathf.Max(1, rowCount);
            billboardToCamera = billboard;
            Hide();
        }

        public void ShowFrame(int rowIndex, int frameIndex, int animTick = 0, Color? tintOverride = null)
        {
            if (quadRenderer == null) return;
            quadRenderer.enabled = true;
            _mpb ??= new MaterialPropertyBlock();
            quadRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(ColsId, columns);
            _mpb.SetFloat(RowsId, rows);
            _mpb.SetFloat(RowIndexId, Mathf.Clamp(rowIndex, 0, rows - 1));
            _mpb.SetFloat(FrameIndexId, Mathf.Clamp(frameIndex, 0, columns - 1));
            _mpb.SetFloat(AnimTickId, animTick);
            if (tintOverride.HasValue)
            {
                _mpb.SetColor(BaseColorId, tintOverride.Value);
            }
            quadRenderer.SetPropertyBlock(_mpb);
        }

        public void Hide()
        {
            if (quadRenderer != null) quadRenderer.enabled = false;
        }

        private void LateUpdate()
        {
            if (!billboardToCamera || quadRenderer == null || !quadRenderer.enabled) return;
            Camera cam = ResolveWorldCamera();
            if (cam == null) return;
            Vector3 toCam = cam.transform.position - transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 1e-4f)
            {
                transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }
        }

        private Camera ResolveWorldCamera()
        {
            if (_cachedWorldCamera != null && _cachedWorldCamera.isActiveAndEnabled && _cachedWorldCamera.cullingMask != 0)
                return _cachedWorldCamera;
            var mainCam = Camera.main;
            if (mainCam != null && mainCam.isActiveAndEnabled && mainCam.cullingMask != 0)
                return _cachedWorldCamera = mainCam;
            var director = FindFirstObjectByType<PixelCameraDirector>();
            if (director != null && director.TryGetComponent<Camera>(out var dirCam) && dirCam.isActiveAndEnabled)
                return _cachedWorldCamera = dirCam;
            foreach (var c in Camera.allCameras)
                if (c != null && c.isActiveAndEnabled && c.cullingMask != 0)
                    return _cachedWorldCamera = c;
            return null;
        }
    }
}
