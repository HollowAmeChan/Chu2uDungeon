using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chu2uDungeon.PixelWorld
{
    [RequireComponent(typeof(Light))]
    public sealed class DirectionalShadowSnapper : MonoBehaviour
    {
        public PixelCameraDirector director;
        public Camera worldCamera;
        private Camera appliedCamera;
        public bool snap = true;
        public float shadowFrustumSize = 24f;
        Vector3 initial;
        void OnEnable()
        {
            initial = transform.position;
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }
        void Begin(ScriptableRenderContext context, Camera cam)
        {
            if (!snap || cam != (worldCamera ? worldCamera : director ? director.GetComponent<Camera>() : null) || !PixelCameraRegistry.TryGet(cam, out var active)) return;
            var urp = UniversalRenderPipeline.asset;
            if (!urp) return;
            int atlas = urp.mainLightShadowmapResolution;
            int tile = urp.shadowCascadeCount == 1 ? atlas : atlas / 2;
            var axes = transform.rotation;
            appliedCamera = cam;
            var center = active.Focus;
            var error = PixelGrid.Residual(center-active.FixedGridOrigin,axes,shadowFrustumSize/tile);
            transform.position = center - axes*(Vector3)error - transform.forward*shadowFrustumSize;
            // URP computes a separate projection for each cascade. Align the actual caster and receiver coordinates too.
            Shader.SetGlobalVector("_Chu2uShadowGrid",new Vector4(tile,atlas,urp.shadowCascadeCount == 2 ? atlas / 2 : atlas,1));
            Shader.SetGlobalVector("_Chu2uShadowOrigin",active.FixedGridOrigin);
        }
        void End(ScriptableRenderContext context, Camera cam)
        {
            if (cam == appliedCamera) ResetGrid();
        }
        void ResetGrid()
        {
            if (!appliedCamera) return;
            appliedCamera = null;
            Shader.SetGlobalVector("_Chu2uShadowOrigin",Vector4.zero);
            Shader.SetGlobalVector("_Chu2uShadowGrid",Vector4.zero);
            transform.position = initial;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            ResetGrid();
        }
    }
}
