using UnityEngine;
using UnityEngine.UI;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// High-resolution uGUI overlay in ArtSandbox.unity showing live fixed-origin pixel canvas metrics
    /// (completely decoupled from the low-res 3D RenderTexture).
    /// </summary>
    public class ArtSandboxHud : MonoBehaviour
    {
        [SerializeField] private FixedOriginPixelCamera pixelCamera;
        [SerializeField] private Text statusText;

        public void Configure(FixedOriginPixelCamera cam, Text label)
        {
            pixelCamera = cam;
            statusText = label;
        }

        private void LateUpdate()
        {
            if (pixelCamera == null || statusText == null) return;
            Vector2 err = pixelCamera.SubPixelErrorPixels;
            statusText.text =
                $"CHU2U DUNGEON :: ART SANDBOX  |  Canvas: {pixelCamera.PixelWidth}x{pixelCamera.PixelHeight}  |  " +
                $"1px = {pixelCamera.UnitsPerPixel:F4}m  |  SubPx Smooth: {(pixelCamera.SubPixelSmoothingEnabled ? "ON" : "OFF")}  |  " +
                $"Residual: ({err.x:+0.00;-0.00}, {err.y:+0.00;-0.00})px\n" +
                $"[WASD] Pan Camera (Verify Zero Pixel Shimmer)   [1] 320x180   [2] 480x270   [3] 640x360   [Space] Toggle SubPx Smooth";
        }
    }
}
