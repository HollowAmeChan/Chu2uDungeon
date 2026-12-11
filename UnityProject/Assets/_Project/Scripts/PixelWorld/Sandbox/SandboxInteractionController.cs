using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Handles Zone 5 left-click selection vs drag state machine (<6px click, >=6px drag, ground click deselect),
    /// keyboard shortcuts (Del delete, R rotate 22.5 deg), and UI-hover raycast blocking.
    /// Leaves right-click orbit, Q/E rotation, WASD panning, and scroll zoom in PixelCameraDirector untouched.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public sealed class SandboxInteractionController : MonoBehaviour
    {
        public const float DragThresholdPixels = 6.0f;

        public SandboxWorldController worldController;
        public PixelCameraDirector director;
        public bool isSandboxActive;

        private SandboxActorAgent _pointerDownAgent;
        private Vector2 _pointerDownScreenPos;
        private bool _pendingGroundClick;
        private bool _isDragging;

        public bool IsDragging => _isDragging;

        private void Update()
        {
            if (!isSandboxActive || worldController == null || director == null)
            {
                CancelActivePointer();
                return;
            }

            HandleKeyboardShortcuts();
            HandlePointerStateMachine();
        }

        private void HandleKeyboardShortcuts()
        {
            Keyboard k = Keyboard.current;
            if (k == null || IsTypingInInputField())
                return;

            SandboxActorAgent selected = worldController.SelectedAgent;
            if (selected == null)
                return;

            if (k.deleteKey.wasPressedThisFrame)
            {
                worldController.DeleteAgent(selected);
                return;
            }

            if (k.rKey.wasPressedThisFrame)
            {
                selected.SetFacingStep16(selected.State.facingStep16 + 1);
                worldController.NotifyAgentStateEdited(selected);
            }
        }

        private void HandlePointerStateMachine()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;

            Vector2 mousePos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (PixelViewportRaycaster.IsPointerOverBlockingUi())
                {
                    CancelActivePointer();
                    return;
                }

                if (PixelViewportRaycaster.TryScreenPointToWorldRay(director, mousePos, out Ray ray))
                {
                    if (PixelViewportRaycaster.TryPickSandboxActor(ray, out SandboxActorAgent hitAgent, out _, worldController))
                    {
                        _pointerDownAgent = hitAgent;
                        _pointerDownScreenPos = mousePos;
                        _pendingGroundClick = false;
                        _isDragging = false;
                    }
                    else
                    {
                        _pointerDownAgent = null;
                        _pointerDownScreenPos = mousePos;
                        _pendingGroundClick = true;
                        _isDragging = false;
                    }
                }
                return;
            }

            if (mouse.leftButton.isPressed)
            {
                if (_pointerDownAgent != null)
                {
                    if (!_isDragging && (mousePos - _pointerDownScreenPos).magnitude >= DragThresholdPixels)
                    {
                        _isDragging = true;
                        worldController.SelectAgent(_pointerDownAgent);
                        _pointerDownAgent.ToyReaction?.OnPickUpStart(_pointerDownAgent);
                    }

                    if (_isDragging &&
                        PixelViewportRaycaster.TryScreenPointToWorldRay(director, mousePos, out Ray dragRay) &&
                        PixelViewportRaycaster.TryRaycastGroundPlane(dragRay, worldController.ZoneOrigin.y, out Vector3 worldHit))
                    {
                        Vector2 localXZ = SandboxSpaceGrid.WorldToLocalXZ(worldHit, worldController.ZoneOrigin);
                        Vector2 snappedXZ = worldController.SnapAndClampForDrag(localXZ);
                        _pointerDownAgent.ApplyLocalPositionDirect(snappedXZ, resetSprings: false);
                        _pointerDownAgent.ToyReaction?.OnPickUpDrag(_pointerDownAgent, snappedXZ);
                        worldController.NotifyAgentStateEdited(_pointerDownAgent);
                    }
                }
                return;
            }

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (_isDragging && _pointerDownAgent != null)
                {
                    Vector2 finalXZ = worldController.SnapAndClampForDrag(_pointerDownAgent.State.localPosition);
                    _pointerDownAgent.ApplyLocalPositionDirect(finalXZ, resetSprings: true);
                    _pointerDownAgent.ToyReaction?.OnDropLand(_pointerDownAgent, finalXZ);
                    worldController.NotifyAgentStateEdited(_pointerDownAgent);
                }
                else if (_pointerDownAgent != null)
                {
                    worldController.SelectAgent(_pointerDownAgent);
                    _pointerDownAgent.ToyReaction?.OnPoked(_pointerDownAgent);
                }
                else if (_pendingGroundClick && !PixelViewportRaycaster.IsPointerOverBlockingUi())
                {
                    worldController.SelectAgent(null);
                }

                CancelActivePointer();
            }
        }

        private void CancelActivePointer()
        {
            _pointerDownAgent = null;
            _pendingGroundClick = false;
            _isDragging = false;
        }

        private static bool IsTypingInInputField()
        {
            EventSystem es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null)
                return false;
            return es.currentSelectedGameObject.GetComponent<InputField>() != null;
        }
    }
}
