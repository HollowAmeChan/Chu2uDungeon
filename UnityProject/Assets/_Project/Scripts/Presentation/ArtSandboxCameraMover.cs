using UnityEngine;
using UnityEngine.InputSystem;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Lightweight preview controller in ArtSandbox.unity to pan smoothly across the 3D scene
    /// and verify zero pixel-edge swimming across 320x180 / 480x270 / 640x360 presets.
    /// </summary>
    public class ArtSandboxCameraMover : MonoBehaviour
    {
        [SerializeField] private float panSpeed = 3.2f;
        [SerializeField] private FixedOriginPixelCamera pixelCamera;

        public void Configure(FixedOriginPixelCamera cam)
        {
            pixelCamera = cam;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.z += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.z -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

            if (move.sqrMagnitude > 0.001f)
            {
                transform.position += move.normalized * (panSpeed * Time.deltaTime);
            }

            if (pixelCamera != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) pixelCamera.SetPreset(FixedOriginPixelCamera.ResolutionPreset.Retro320x180);
                if (kb.digit2Key.wasPressedThisFrame) pixelCamera.SetPreset(FixedOriginPixelCamera.ResolutionPreset.Chibi384x216);
                if (kb.digit3Key.wasPressedThisFrame) pixelCamera.SetPreset(FixedOriginPixelCamera.ResolutionPreset.Refined480x270);
                if (kb.digit4Key.wasPressedThisFrame) pixelCamera.SetPreset(FixedOriginPixelCamera.ResolutionPreset.Crisp640x360);
                if (kb.spaceKey.wasPressedThisFrame) pixelCamera.SetSubPixelSmoothing(!pixelCamera.SubPixelSmoothingEnabled);
            }
        }
    }
}
