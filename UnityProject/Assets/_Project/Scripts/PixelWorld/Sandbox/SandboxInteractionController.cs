using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Handles Zone 5 pointer selection vs drag state machine (<6px mouse click / <12px touch tap,
    /// drag to move actor, ground tap to deselect), keyboard shortcuts (Del delete, R rotate 22.5 deg),
    /// and UI-hover raycast blocking. Coordinates with PixelCameraDirector so dragging an actor suppresses
    /// single-finger camera pan while dragging empty floor pans smoothly and 2-finger pinch/twist always wins.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public sealed class SandboxInteractionController : MonoBehaviour
    {
        public const float DragThresholdPixels = 6.0f;
        public const float TouchDragThresholdPixels = 12.0f;

        public SandboxWorldController worldController;
        public PixelCameraDirector director;
        public bool isSandboxActive;

        private SandboxActorAgent _pointerDownAgent;
        private Vector2 _pointerDownScreenPos;
        private bool _pendingGroundClick;
        private bool _isDragging;
        private int _activeTouchId = int.MinValue;
        private float _lastTouchTime = -10f;

        public bool IsDragging => _isDragging;

        private void Update()
        {
            if (!isSandboxActive || worldController == null || director == null)
            {
                CancelActivePointer();
                return;
            }

            HandleKeyboardShortcuts();
            if (!HandleTouchPointerStateMachine())
            {
                if (Time.unscaledTime - _lastTouchTime > 0.25f)
                    HandleMousePointerStateMachine();
            }
        }

        private void OnDisable()
        {
            CancelActivePointer();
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

        private bool HandleTouchPointerStateMachine()
        {
            Touchscreen ts = Touchscreen.current;
            if (ts == null)
                return false;

            int activeCount = 0;
            TouchControl singleTouch = null;
            TouchControl trackedTouch = null;

            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                TouchControl tc = touches[i];
                TouchPhase phase = tc.phase.ReadValue();
                if (phase == TouchPhase.None) continue;

                int id = tc.touchId.ReadValue();
                if (id == _activeTouchId)
                    trackedTouch = tc;

                if (phase != TouchPhase.Ended && phase != TouchPhase.Canceled)
                {
                    activeCount++;
                    if (singleTouch == null)
                        singleTouch = tc;
                }
            }

            if (activeCount > 0 || trackedTouch != null)
                _lastTouchTime = Time.unscaledTime;

            // Multi-touch (pinch/twist/two-finger tap): immediately yield to PixelCameraDirector.
            if (activeCount >= 2)
            {
                if (_isDragging && _pointerDownAgent != null)
                {
                    Vector2 finalXZ = worldController.SnapAndClampForDrag(_pointerDownAgent.State.localPosition);
                    _pointerDownAgent.ApplyLocalPositionDirect(finalXZ, resetSprings: true);
                    _pointerDownAgent.ToyReaction?.OnDropLand(_pointerDownAgent, finalXZ);
                    worldController.NotifyAgentStateEdited(_pointerDownAgent);
                }
                CancelActivePointer();
                return true;
            }

            // Tracked touch ended or vanished
            if (_activeTouchId != int.MinValue)
            {
                if (trackedTouch == null)
                {
                    CancelActivePointer();
                    return activeCount > 0;
                }

                TouchPhase phase = trackedTouch.phase.ReadValue();
                Vector2 pos = trackedTouch.position.ReadValue();

                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                {
                    if (_isDragging && _pointerDownAgent != null)
                    {
                        Vector2 finalXZ = worldController.SnapAndClampForDrag(_pointerDownAgent.State.localPosition);
                        _pointerDownAgent.ApplyLocalPositionDirect(finalXZ, resetSprings: true);
                        _pointerDownAgent.ToyReaction?.OnDropLand(_pointerDownAgent, finalXZ);
                        worldController.NotifyAgentStateEdited(_pointerDownAgent);
                    }
                    else if (phase == TouchPhase.Ended && _pointerDownAgent != null)
                    {
                        worldController.SelectAgent(_pointerDownAgent);
                        _pointerDownAgent.ToyReaction?.OnPoked(_pointerDownAgent);
                    }
                    else if (phase == TouchPhase.Ended && _pendingGroundClick &&
                             !PixelViewportRaycaster.IsScreenPointOverBlockingUi(pos))
                    {
                        worldController.SelectAgent(null);
                    }

                    CancelActivePointer();
                    return true;
                }

                // Ongoing single-finger drag
                if (_pointerDownAgent != null)
                {
                    if (!_isDragging && (pos - _pointerDownScreenPos).magnitude >= TouchDragThresholdPixels)
                    {
                        _isDragging = true;
                        worldController.SelectAgent(_pointerDownAgent);
                        _pointerDownAgent.ToyReaction?.OnPickUpStart(_pointerDownAgent);
                    }

                    if (_isDragging &&
                        PixelViewportRaycaster.TryScreenPointToWorldRay(director, pos, out Ray dragRay) &&
                        PixelViewportRaycaster.TryRaycastGroundPlane(dragRay, worldController.ZoneOrigin.y, out Vector3 worldHit))
                    {
                        Vector2 localXZ = SandboxSpaceGrid.WorldToLocalXZ(worldHit, worldController.ZoneOrigin);
                        Vector2 snappedXZ = worldController.SnapAndClampForDrag(localXZ);
                        _pointerDownAgent.ApplyLocalPositionDirect(snappedXZ, resetSprings: false);
                        _pointerDownAgent.ToyReaction?.OnPickUpDrag(_pointerDownAgent, snappedXZ);
                        worldController.NotifyAgentStateEdited(_pointerDownAgent);
                    }
                }
                else if (_pendingGroundClick && (pos - _pointerDownScreenPos).magnitude >= TouchDragThresholdPixels)
                {
                    // Finger is panning the camera across empty floor; do not treat release as deselect tap.
                    _pendingGroundClick = false;
                }

                return true;
            }

            // New single-finger touch began
            if (activeCount == 1 && singleTouch != null && singleTouch.phase.ReadValue() == TouchPhase.Began)
            {
                Vector2 pos = singleTouch.position.ReadValue();
                if (PixelViewportRaycaster.IsScreenPointOverBlockingUi(pos))
                {
                    CancelActivePointer();
                    return true;
                }

                int id = singleTouch.touchId.ReadValue();
                if (PixelViewportRaycaster.TryScreenPointToWorldRay(director, pos, out Ray ray))
                {
                    if (PixelViewportRaycaster.TryPickSandboxActor(ray, out SandboxActorAgent hitAgent, out _, worldController))
                    {
                        _activeTouchId = id;
                        _pointerDownAgent = hitAgent;
                        _pointerDownScreenPos = pos;
                        _pendingGroundClick = false;
                        _isDragging = false;
                        director.SuppressSingleFingerTouch = true;
                    }
                    else
                    {
                        _activeTouchId = id;
                        _pointerDownAgent = null;
                        _pointerDownScreenPos = pos;
                        _pendingGroundClick = true;
                        _isDragging = false;
                        director.SuppressSingleFingerTouch = false;
                    }
                }
                return true;
            }

            return activeCount > 0;
        }

        private void HandleMousePointerStateMachine()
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
            _activeTouchId = int.MinValue;
            _pointerDownAgent = null;
            _pendingGroundClick = false;
            _isDragging = false;
            if (director != null)
                director.SuppressSingleFingerTouch = false;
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
