using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Finalized fixed North-Up overhead DRPG controller:
    /// - [W/A/S/D] or Arrows: immediately turn toward screen direction and step 1 tile (1 turn; blocked still turns & opens vision at 0 turn cost)
    /// - [Shift + WASD]: lock current facing and strafe / backstep 1 tile (1 turn, never collides with Ctrl+S / Ctrl+W!)
    /// - [Q / E]: rotate 90 deg CCW / CW in place (0 turns, dedicated look-around keys)
    /// - [Space] or [R]: Wait 1 turn in place (advances turn counter for patrolling FOEs & radar timing)
    /// - [F] or [Enter]: interact with prop or one-way shortcut in front / underfoot
    /// - [1 / 2 / 3 / 4]: switch fixed-origin pixel canvas presets live
    /// </summary>
    public class DungeonPlayerController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private DungeonScenePresenter presenter;
        [SerializeField] private Transform heroTransform;
        [SerializeField] private FixedOriginPixelCamera pixelCamera;

        [Header("Movement & Vision Tuning")]
        [SerializeField] private int fovRange = 5;
        [SerializeField] private float fovHalfConeDegrees = 56f;
        [SerializeField] private float stepDuration = 0.13f;
        [SerializeField] private float stepHopHeight = 0.16f;
        [SerializeField] private float turnSpeedDegPerSec = 900f;
        [SerializeField] private float holdStepRepeatDelay = 0.04f;
        [SerializeField] private float holdStrafeRepeatDelay = 0.08f;

        private DungeonFloorModel _model;
        private bool _isStepping;
        private float _stepTimer;
        private Vector3 _stepStartPos;
        private Vector3 _stepEndPos;
        private float _bumpTimer;
        private Vector3 _bumpDir;
        private float _waitPulseTimer;
        private float _targetYaw;

        // Key-hold & 1-slot input buffer state
        private bool _hasHeldDir;
        private CardinalDirection _heldDir;
        private float _holdTimer;

        private bool _hasBufferedDir;
        private CardinalDirection _bufferedDir;
        private bool _bufferedStrafeLock;

        private string _lastToast = "WASD 转向并移动 | Shift+WASD 锁朝向平移 | Q/E 原地转身(0回合) | Space 原地待机(1回合) | F 交互";

        public event Action<string> OnStateChanged;
        public event Action<int> OnTurnAdvanced;

        public DungeonFloorModel Model => _model;
        public string LastToast => _lastToast;

        public void Configure(DungeonScenePresenter scenePresenter, Transform hero, FixedOriginPixelCamera cam)
        {
            presenter = scenePresenter;
            heroTransform = hero;
            pixelCamera = cam;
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

            // Shift + WASD strictly locks current facing while moving (WebGL & Unity Editor safe!)
            bool strafeLockHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

            // Buffer a fresh directional tap during the 0.13s hop so rapid cornering never drops inputs
            if (_isStepping)
            {
                if (TryGetPressedDirection(kb, out CardinalDirection queuedDir))
                {
                    _hasBufferedDir = true;
                    _bufferedDir = queuedDir;
                    _bufferedStrafeLock = strafeLockHeld;
                }
                return;
            }

            // Execute buffered tap immediately upon landing
            if (_hasBufferedDir)
            {
                CardinalDirection execDir = _bufferedDir;
                bool execStrafeLock = _bufferedStrafeLock;
                _hasBufferedDir = false;
                ExecuteDirectionalPress(execDir, execStrafeLock);
                return;
            }

            // Dedicated in-place look-around (0 turns)
            if (kb.qKey.wasPressedThisFrame) { _hasHeldDir = false; TurnLeft(); return; }
            if (kb.eKey.wasPressedThisFrame) { _hasHeldDir = false; TurnRight(); return; }

            // Wait 1 turn in place (for dodging / timing patrolling FOEs)
            if (kb.spaceKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame)
            {
                _hasHeldDir = false;
                WaitOneTurn();
                return;
            }

            // Interact with chests, beacons, switches, or one-way shortcuts
            if (kb.fKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                _hasHeldDir = false;
                Interact();
                return;
            }

            // 1. Fresh directional press
            if (TryGetPressedDirection(kb, out CardinalDirection pressedDir))
            {
                ExecuteDirectionalPress(pressedDir, strafeLockHeld);
                return;
            }

            // 2. Smooth key-hold continuation
            if (_hasHeldDir && IsDirectionHeld(kb, _heldDir))
            {
                _holdTimer += Time.deltaTime;
                float requiredDelay = strafeLockHeld ? holdStrafeRepeatDelay : holdStepRepeatDelay;
                if (_holdTimer >= requiredDelay)
                {
                    _holdTimer = 0f;
                    bool moved = strafeLockHeld ? StepDirection(_heldDir) : TurnAndStep(_heldDir);
                    if (!moved) _hasHeldDir = false;
                }
                return;
            }

            // 3. Key rollover: smooth transition when rolling from one held direction onto another
            if (TryGetAnyHeldDirection(kb, out CardinalDirection rolloverDir))
            {
                if (!_hasHeldDir || rolloverDir != _heldDir)
                {
                    ExecuteDirectionalPress(rolloverDir, strafeLockHeld);
                }
            }
            else
            {
                _hasHeldDir = false;
                _holdTimer = 0f;
            }
        }

        private void ExecuteDirectionalPress(CardinalDirection targetDir, bool strafeLockHeld)
        {
            _hasHeldDir = true;
            _heldDir = targetDir;
            _holdTimer = 0f;

            bool moved = strafeLockHeld ? StepDirection(targetDir) : TurnAndStep(targetDir);
            if (!moved) _hasHeldDir = false;
        }

        /// <summary>
        /// Turns toward moveDir immediately (sweeping directional vision even if blocked!), then steps 1 tile.
        /// </summary>
        public bool TurnAndStep(CardinalDirection moveDir)
        {
            if (_model == null || presenter == null) return false;

            if (_model.PlayerFacing != moveDir)
            {
                _model.SetFacing(moveDir);
                _targetYaw = _model.PlayerFacing.ToYawDegrees();
                DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
                presenter.RefreshVisibility();
            }

            return StepDirection(moveDir);
        }

        /// <summary>
        /// Steps 1 tile in moveDir WITHOUT changing facing direction (used by Shift+WASD strafe/backstep).
        /// </summary>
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
            OnTurnAdvanced?.Invoke(_model.TurnCount);
            NotifyState($"移动至 {_model.PlayerCoord}，面朝 {_model.PlayerFacing.ToShortLabel()}（第 {_model.TurnCount} 回合）");
            return true;
        }

        /// <summary>
        /// Passes 1 dungeon turn in place without moving or rotating — essential for timing FOE patrols.
        /// </summary>
        public void WaitOneTurn()
        {
            if (_model == null || presenter == null) return;
            _model.WaitOneTurn();
            _waitPulseTimer = 0.16f;
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            presenter.RefreshVisibility();
            OnTurnAdvanced?.Invoke(_model.TurnCount);
            NotifyState($"原地待机 1 回合（第 {_model.TurnCount} 回合 · 观察周围动向）");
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
            else if (_waitPulseTimer > 0f)
            {
                // Subtle cute vertical pulse so pressing Space (Wait 1 Turn) feels tactile in-world
                _waitPulseTimer = Mathf.Max(0f, _waitPulseTimer - Time.deltaTime);
                float pulse = Mathf.Sin((_waitPulseTimer / 0.16f) * Mathf.PI);
                Vector3 basePos = presenter.GridToWorld(_model.PlayerCoord);
                heroTransform.position = basePos + new Vector3(0f, pulse * 0.08f, 0f);
                heroTransform.localScale = new Vector3(1f + pulse * 0.06f, 1f - pulse * 0.06f, 1f + pulse * 0.06f);
                if (_waitPulseTimer <= 0f)
                {
                    heroTransform.position = basePos;
                    heroTransform.localScale = Vector3.one;
                }
            }
        }

        private void NotifyState(string toast)
        {
            _lastToast = toast;
            OnStateChanged?.Invoke(toast);
        }
    }
}
