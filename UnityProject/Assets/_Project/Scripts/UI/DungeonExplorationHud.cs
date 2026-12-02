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
                bool isSchemeA = playerController.ActiveControlScheme == DungeonPlayerController.ControlScheme.TapTurnThenStep;
                string schemeTag = isSchemeA ? "[A] 首按转身 · 同向迈步" : "[B] 一按转向并迈步";
                string wasdHint = isSchemeA
                    ? "  [WASD]       首按转头开视野 / 再按或长按前进\n"
                    : "  [WASD]       立即转向该方向并走 1 格\n";

                statusLabel.text =
                    $"POS: ({m.PlayerCoord.X}, {m.PlayerCoord.Y})   FACING: {m.PlayerFacing.ToShortLabel()}\n" +
                    $"TURN: {m.TurnCount}   CANVAS: {res}\n" +
                    $"MODE: {schemeTag}\n\n" +
                    "CONTROLS:\n" +
                    wasdHint +
                    "  [Shift+WASD] / [Q/E] 原地转身观察 (0回合)\n" +
                    "  [C+WASD] / [右键+WASD] 不转头平移/后撤\n" +
                    "  [F / Space]  交互宝箱 / 单向捷径\n" +
                    "  [Tab]        一键切换方案 A <-> 方案 B\n" +
                    "  [1/2/3/4]    像素档位 320/384/480/640\n\n" +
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
