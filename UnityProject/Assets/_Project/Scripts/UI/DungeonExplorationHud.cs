using UnityEngine;
using UnityEngine.UI;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.Presentation;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// High-resolution uGUI exploration HUD decoupled from the low-res 3D pixel dungeon RenderTexture.
    /// Hosts the right-hand info dock (future M2 manual map drawing canvas) with live telemetry.
    /// </summary>
    public class DungeonExplorationHud : MonoBehaviour
    {
        [SerializeField] private DungeonPlayerController playerController;
        [SerializeField] private FixedOriginPixelCamera pixelCamera;
        [SerializeField] private Text headerLabel;
        [SerializeField] private Text statusLabel;
        [SerializeField] private Text toastLabel;

        public void Configure(DungeonPlayerController controller, FixedOriginPixelCamera cam, Text header, Text status, Text toast)
        {
            playerController = controller;
            pixelCamera = cam;
            headerLabel = header;
            statusLabel = status;
            toastLabel = toast;
        }

        private void OnEnable()
        {
            if (playerController != null)
            {
                playerController.OnStateChanged += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.OnStateChanged -= HandleStateChanged;
            }
        }

        private void Start()
        {
            RefreshText(playerController != null ? playerController.LastToast : string.Empty);
        }

        private void LateUpdate()
        {
            RefreshText(playerController != null ? playerController.LastToast : string.Empty);
        }

        private void HandleStateChanged(string toast)
        {
            RefreshText(toast);
        }

        private void RefreshText(string toast)
        {
            if (playerController == null || playerController.Model == null) return;
            var m = playerController.Model;

            if (headerLabel != null)
            {
                headerLabel.text = "1F :: SIGNAL ATRIUM  [M1 EXPLORATION]";
            }

            if (statusLabel != null)
            {
                string res = pixelCamera != null ? $"{pixelCamera.PixelWidth}x{pixelCamera.PixelHeight}" : "---";
                string mode = playerController.MoveRelativeToFacing ? "Facing-Rel" : "Screen-Rel";
                statusLabel.text =
                    $"POS: ({m.PlayerCoord.X}, {m.PlayerCoord.Y})   FACING: {m.PlayerFacing.ToShortLabel()}\n" +
                    $"TURN: {m.TurnCount}   CANVAS: {res}   MOVE: {mode}\n\n" +
                    "CONTROLS:\n" +
                    "  [W/A/S/D] Step (No Turn)\n" +
                    "  [Q / E]   Rotate 90 deg (0 Turn)\n" +
                    "  [F/Space] Interact Chest / Shortcut\n" +
                    "  [1/2/3/4] 320 / 384 / 480 / 640px\n" +
                    "  [R]       Toggle Screen/Facing Move\n\n" +
                    "RIGHT PANEL DOCK:\n" +
                    "  Reserved for M2 Manual Map Canvas";
            }

            if (toastLabel != null)
            {
                toastLabel.text = toast;
            }
        }
    }
}
