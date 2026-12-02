using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Fixed North-Up overhead DRPG controller designed for sweeping directional vision cones.
    /// Supports live [Tab] A/B comparison between two fixed-camera schemes:
    /// - Scheme A (TapTurnThenStep, Default):
    ///   Pressing WASD/Arrows turns toward that screen direction first (0 turns, sweeps vision cone!),
    ///   then pressing again (or holding past a brief grace delay) steps forward with smooth continuous walk.
    /// - Scheme B (DirectTurnAndStep):
    ///   Pressing WASD/Arrows immediately turns toward that direction and steps 1 tile in one beat.
    /// Both schemes support:
    /// - [Q / E] or [Shift + WASD]: in-place look-around (0 turns, never steps)
    /// - [C + WASD] or [Right-Click + WASD]: lock-facing strafe / backstep (WebGL-safe; avoids Ctrl+W tab close!)
    /// - [F / Space]: interact with prop or one-way shortcut in front / underfoot
    /// - [1 / 2 / 3 / 4]: switch fixed-origin pixel canvas presets live
    /// </summary>
    public class DungeonPlayerController : MonoBehaviour
    {
        public enum ControlScheme
        {
            TapTurnThenStep = 0,
            DirectTurnAndStep = 1
        }

        [Header("Scene References")]
        [SerializeField] private DungeonScenePresenter presenter;
        [SerializeField] private Transform heroTransform;
        [SerializeField] private FixedOriginPixelCamera pixelCamera;

        [Header("Control Scheme & Feel")]
        [SerializeField] private ControlScheme controlScheme = ControlScheme.TapTurnThenStep;
        [SerializeField] private float holdTurnToStepDelay = 0.22f;
        [SerializeField] private float holdStepRepeatDelay = 0.04f;
        [SerializeField] private float holdStrafeRepeatDelay = 0.08f;

        [Header("Movement & Vision Tuning")]
        [SerializeField] private int fovRange = 5;
        [SerializeField] private float fovHalfConeDegrees = 56f;
        [SerializeField] private float stepDuration = 0.13f;
        [SerializeField] private float stepHopHeight = 0.16f;
        [SerializeField] private float turnSpeedDegPerSec = 900f;

        private DungeonFloorModel _model;
        private bool _isStepping;
        private float _stepTimer;
        private Vector3 _stepStartPos;
        private Vector3 _stepEndPos;
        private float _bumpTimer;
        private Vector3 _bumpDir;
        private float _targetYaw;

        // Key-hold & 1-slot input buffer state
        private bool _hasHeldDir;
        private CardinalDirection _heldDir;
        private float _holdTimer;
        private bool _heldTurnedFirst;

        private bool _hasBufferedDir;
        private CardinalDirection _bufferedDir;
        private bool _bufferedTurnLock;
        private bool _bufferedStrafeLock;

        private string _lastToast = "方案 A（首按转身，同向迈步）：轻按 WASD 先转头开视野（0回合），再按/长按前进；按 Tab 对比方案 B。";

        public event Action<string> OnStateChanged;

        public DungeonFloorModel Model => _model;
        public string LastToast => _lastToast;
        public ControlScheme ActiveControlScheme => controlScheme;

        public void Configure(DungeonScenePresenter scenePresenter, Transform hero, FixedOriginPixelCamera cam)
        {
            presenter = scenePresenter;
            heroTransform = hero;
            pixelCamera = cam;
        }

        public void SetControlScheme(ControlScheme scheme)
        {
            controlScheme = scheme;
            _hasHeldDir = false;
            _heldTurnedFirst = false;
            _holdTimer = 0f;
            _hasBufferedDir = false;

            string msg = scheme == ControlScheme.TapTurnThenStep
                ? "已切换至【方案 A · 首按转身，同向迈步】：未朝向时按 WASD 先 0 回合扫视野，再按或长按迈步。"
                : "已切换至【方案 B · 直接转向并迈步】：按 WASD 立即转头并走 1 格；Shift+WASD 或 Q/E 原地观察。";
            NotifyState(msg);
        }

        public void ToggleControlScheme()
        {
            SetControlScheme(controlScheme == ControlScheme.TapTurnThenStep
                ? ControlScheme.DirectTurnAndStep
                : ControlScheme.TapTurnThenStep);
        }

        private void Start()
        {
            InitializeRuntime();
        }

        public void InitializeRuntime()
        {
            if (presenter == null) return;
            _model = presenter.InitializeFloor();
            if (_model == null) return;

            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            presenter.RefreshVisibility();

            if (heroTransform != null)
            {
                heroTransform.position = presenter.GridToWorld(_model.PlayerCoord);
                _targetYaw = _model.PlayerFacing.ToYawDegrees();
                heroTransform.rotation = Quaternion.Euler(0f, _targetYaw, 0f);
            }

            if (pixelCamera != null)
            {
                pixelCamera.SnapCameraNow(instant: true);
            }

            NotifyState(_lastToast);
        }

        private void Update()
        {
            if (_model == null) return;

            UpdateHeroMotion();
            HandleInput();
        }

        private void HandleInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (pixelCamera != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) { pixelCamera.SetPreset(FixedOriginPixelCamera.ResolutionPreset.Retro320x180); NotifyState("像素画布切换为 320x180"); }
                if (kb.digit2Key.wasPressedThisFrame) { pixelCamera.SetPreset(FixedOriginPixelCamera.ResolutionPreset.Chibi384x216); NotifyState("像素画布切换为 384x216 (大头推荐)"); }
                if (kb.digit3Key.wasPressedThisFrame) { pixelCamera.SetPreset(FixedOriginPixelCamera.ResolutionPreset.Refined480x270); NotifyState("像素画布切换为 480x270"); }
                if (kb.digit4Key.wasPressedThisFrame) { pixelCamera.SetPreset(FixedOriginPixelCamera.ResolutionPreset.Crisp640x360); NotifyState("像素画布切换为 640x360"); }
            }

            if (kb.tabKey.wasPressedThisFrame)
            {
                ToggleControlScheme();
                return;
            }

            bool turnLockHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            bool strafeLockHeld = kb.cKey.isPressed || (Mouse.current != null && Mouse.current.rightButton.isPressed);

            // Buffer a fresh directional tap during the 0.13s hop so rapid cornering never drops inputs
            if (_isStepping)
            {
                if (TryGetPressedDirection(kb, out CardinalDirection queuedDir))
                {
                    _hasBufferedDir = true;
                    _bufferedDir = queuedDir;
                    _bufferedTurnLock = turnLockHeld;
                    _bufferedStrafeLock = strafeLockHeld;
                }
                return;
            }

            // Execute buffered tap immediately upon landing
            if (_hasBufferedDir)
            {
                CardinalDirection execDir = _bufferedDir;
                bool execTurnLock = _bufferedTurnLock;
                bool execStrafeLock = _bufferedStrafeLock;
                _hasBufferedDir = false;
                ExecuteDirectionalPress(execDir, execTurnLock, execStrafeLock);
                return;
            }

            if (kb.qKey.wasPressedThisFrame) { _hasHeldDir = false; TurnLeft(); return; }
            if (kb.eKey.wasPressedThisFrame) { _hasHeldDir = false; TurnRight(); return; }
            if (kb.fKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) { _hasHeldDir = false; Interact(); return; }

            // 1. Fresh directional press
            if (TryGetPressedDirection(kb, out CardinalDirection pressedDir))
            {
                ExecuteDirectionalPress(pressedDir, turnLockHeld, strafeLockHeld);
                return;
            }

            // 2. Smooth key-hold continuation
            if (_hasHeldDir && IsDirectionHeld(kb, _heldDir))
            {
                if (turnLockHeld)
                {
                    _holdTimer = 0f;
                    return;
                }

                _holdTimer += Time.deltaTime;
                if (strafeLockHeld)
                {
                    if (_holdTimer >= holdStrafeRepeatDelay)
                    {
                        _holdTimer = 0f;
                        if (!StepDirection(_heldDir)) _hasHeldDir = false;
                    }
                }
                else if (controlScheme == ControlScheme.TapTurnThenStep && _heldTurnedFirst)
                {
                    if (_holdTimer >= holdTurnToStepDelay)
                    {
                        _heldTurnedFirst = false;
                        _holdTimer = 0f;
                        if (!StepDirection(_heldDir)) _hasHeldDir = false;
                    }
                }
                else
                {
                    if (_holdTimer >= holdStepRepeatDelay)
                    {
                        _holdTimer = 0f;
                        bool moved = controlScheme == ControlScheme.DirectTurnAndStep
                            ? TurnAndStep(_heldDir)
                            : StepDirection(_heldDir);
                        if (!moved) _hasHeldDir = false;
                    }
                }
                return;
            }

            // 3. Key rollover: if player rolled smoothly from one direction key onto another while holding
            if (TryGetAnyHeldDirection(kb, out CardinalDirection rolloverDir))
            {
                if (!_hasHeldDir || rolloverDir != _heldDir)
                {
                    ExecuteDirectionalPress(rolloverDir, turnLockHeld, strafeLockHeld);
                }
            }
            else
            {
                _hasHeldDir = false;
                _heldTurnedFirst = false;
                _holdTimer = 0f;
            }
        }

        private void ExecuteDirectionalPress(CardinalDirection targetDir, bool turnLockHeld, bool strafeLockHeld)
        {
            _hasHeldDir = true;
            _heldDir = targetDir;
            _holdTimer = 0f;

            if (turnLockHeld)
            {
                _heldTurnedFirst = true;
                FaceDirection(targetDir, fromShiftLock: true);
                return;
            }

            if (strafeLockHeld)
            {
                _heldTurnedFirst = false;
                if (!StepDirection(targetDir)) _hasHeldDir = false;
                return;
            }

            if (controlScheme == ControlScheme.TapTurnThenStep)
            {
                if (_model.PlayerFacing != targetDir)
                {
                    _heldTurnedFirst = true;
                    FaceDirection(targetDir, fromShiftLock: false);
                }
                else
                {
                    _heldTurnedFirst = false;
                    if (!StepDirection(targetDir)) _hasHeldDir = false;
                }
            }
            else
            {
                _heldTurnedFirst = false;
                if (!TurnAndStep(targetDir)) _hasHeldDir = false;
            }
        }

        /// <summary>
        /// In-place facing change (0 dungeon turns). Immediately sweeps the directional vision cone.
        /// </summary>
        public void FaceDirection(CardinalDirection dir, bool fromShiftLock = false)
        {
            if (_model == null || presenter == null) return;
            _model.SetFacing(dir);
            _targetYaw = _model.PlayerFacing.ToYawDegrees();
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            presenter.RefreshVisibility();

            string suffix = fromShiftLock
                ? "（Shift 原地观察 · 0回合）"
                : "（0回合开视野，再按同方向或长按迈步）";
            NotifyState($"转向 {_model.PlayerFacing.ToShortLabel()} {suffix}");
        }

        /// <summary>
        /// Scheme B helper: turns toward moveDir first (sweeping vision even if blocked!), then steps 1 tile.
        /// </summary>
        public bool TurnAndStep(CardinalDirection moveDir)
        {
            if (_model == null || presenter == null) return false;

            bool turned = _model.PlayerFacing != moveDir;
            if (turned)
            {
                _model.SetFacing(moveDir);
                _targetYaw = _model.PlayerFacing.ToYawDegrees();
                DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
                presenter.RefreshVisibility();
            }

            return StepDirection(moveDir);
        }

        public bool StepDirection(CardinalDirection moveDir)
        {
            if (_model == null || presenter == null) return false;

            if (!_model.TryMove(moveDir, out string blockReason))
            {
                moveDir.ToDelta(out int bdx, out int bdy);
                _bumpDir = new Vector3(bdx, 0f, bdy);
                _bumpTimer = 0.14f;
                string hint = blockReason == "Chasm"
                    ? "前方是无法跨越的电波裂隙（但视线可以穿透观察对面！）。"
                    : blockReason == "LockedShortcutBackside"
                        ? "看起来像单向捷径的背面，需要绕到另一侧打通。"
                        : "前方有墙壁阻挡。";
                NotifyState(hint);
                return false;
            }

            _stepStartPos = heroTransform != null ? heroTransform.position : presenter.GridToWorld(_model.PlayerCoord);
            _stepEndPos = presenter.GridToWorld(_model.PlayerCoord);
            _stepTimer = 0f;
            _isStepping = true;

            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            presenter.RefreshVisibility();
            NotifyState($"移动至 {_model.PlayerCoord}，面朝 {_model.PlayerFacing.ToShortLabel()}（第 {_model.TurnCount} 回合）");
            return true;
        }

        public void TurnLeft()
        {
            if (_model == null || presenter == null) return;
            _model.RotateLeft();
            _targetYaw = _model.PlayerFacing.ToYawDegrees();
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            presenter.RefreshVisibility();
            NotifyState($"向左转身 → 面朝 {_model.PlayerFacing.ToShortLabel()}（0回合）");
        }

        public void TurnRight()
        {
            if (_model == null || presenter == null) return;
            _model.RotateRight();
            _targetYaw = _model.PlayerFacing.ToYawDegrees();
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            presenter.RefreshVisibility();
            NotifyState($"向右转身 → 面朝 {_model.PlayerFacing.ToShortLabel()}（0回合）");
        }

        public bool Interact()
        {
            if (_model == null || presenter == null) return false;
            bool ok = _model.TryInteractInFrontOrUnderfoot(out _, out _, out string msg);
            if (ok)
            {
                DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
                presenter.RefreshVisibility();
            }
            NotifyState(string.IsNullOrEmpty(msg) ? "眼前没有可交互的物体。" : msg);
            return ok;
        }

        private static bool TryGetPressedDirection(Keyboard kb, out CardinalDirection dir)
        {
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)    { dir = CardinalDirection.North; return true; }
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)  { dir = CardinalDirection.South; return true; }
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)  { dir = CardinalDirection.West;  return true; }
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) { dir = CardinalDirection.East;  return true; }
            dir = CardinalDirection.North;
            return false;
        }

        private static bool IsDirectionHeld(Keyboard kb, CardinalDirection dir)
        {
            switch (dir)
            {
                case CardinalDirection.North: return kb.wKey.isPressed || kb.upArrowKey.isPressed;
                case CardinalDirection.South: return kb.sKey.isPressed || kb.downArrowKey.isPressed;
                case CardinalDirection.West:  return kb.aKey.isPressed || kb.leftArrowKey.isPressed;
                default:                      return kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            }
        }

        private static bool TryGetAnyHeldDirection(Keyboard kb, out CardinalDirection dir)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    { dir = CardinalDirection.North; return true; }
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  { dir = CardinalDirection.South; return true; }
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  { dir = CardinalDirection.West;  return true; }
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) { dir = CardinalDirection.East;  return true; }
            dir = CardinalDirection.North;
            return false;
        }

        private void UpdateHeroMotion()
        {
            if (heroTransform == null) return;

            // Crisp yaw rotation
            float currentYaw = heroTransform.eulerAngles.y;
            float nextYaw = Mathf.MoveTowardsAngle(currentYaw, _targetYaw, turnSpeedDegPerSec * Time.deltaTime);
            heroTransform.rotation = Quaternion.Euler(0f, nextYaw, 0f);

            if (_isStepping)
            {
                _stepTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_stepTimer / Mathf.Max(0.01f, stepDuration));
                float smoothT = t * t * (3f - 2f * t);
                Vector3 pos = Vector3.Lerp(_stepStartPos, _stepEndPos, smoothT);
                pos.y += Mathf.Sin(t * Mathf.PI) * stepHopHeight;
                heroTransform.position = pos;
                if (t >= 1f)
                {
                    heroTransform.position = _stepEndPos;
                    _isStepping = false;
                }
            }
            else if (_bumpTimer > 0f)
            {
                _bumpTimer = Mathf.Max(0f, _bumpTimer - Time.deltaTime);
                float bumpWave = Mathf.Sin((_bumpTimer / 0.14f) * Mathf.PI) * 0.14f;
                heroTransform.position = presenter.GridToWorld(_model.PlayerCoord) + _bumpDir * bumpWave;
            }
        }

        private void NotifyState(string toast)
        {
            _lastToast = toast;
            OnStateChanged?.Invoke(toast);
        }
    }
}
