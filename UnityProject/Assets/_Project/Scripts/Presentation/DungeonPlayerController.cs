using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.Rendering;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Etrian Odyssey Steam-inspired grid controller adapted for a fixed North-Up top-down pixel camera:
    /// - WASD / Arrows: move 1 tile without changing facing direction (world-relative by default; R toggles facing-relative)
    /// - Q / E: rotate character & directional vision cone 90 deg CCW / CW in place (0 turns consumed!)
    /// - F / Space: interact with prop or one-way shortcut in front / underfoot
    /// - 1 / 2 / 3 / 4: switch fixed-origin pixel canvas presets live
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
        [SerializeField] private float turnSpeedDegPerSec = 720f;
        [SerializeField] private bool moveRelativeToFacing = false;

        private DungeonFloorModel _model;
        private bool _isStepping;
        private float _stepTimer;
        private Vector3 _stepStartPos;
        private Vector3 _stepEndPos;
        private float _bumpTimer;
        private Vector3 _bumpDir;
        private float _targetYaw;
        private string _lastToast = "使用 WASD 移动（不转朝向），Q/E 原地转身观察四周，F 交互。";

        public event Action<string> OnStateChanged;

        public DungeonFloorModel Model => _model;
        public string LastToast => _lastToast;
        public bool MoveRelativeToFacing => moveRelativeToFacing;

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

            if (kb.rKey.wasPressedThisFrame)
            {
                moveRelativeToFacing = !moveRelativeToFacing;
                NotifyState(moveRelativeToFacing ? "移动模式：相对面朝方向（经典世界树平移）" : "移动模式：相对屏幕方向（固定北朝向）");
            }

            if (_isStepping) return;

            if (kb.qKey.wasPressedThisFrame) { TurnLeft(); return; }
            if (kb.eKey.wasPressedThisFrame) { TurnRight(); return; }
            if (kb.fKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) { Interact(); return; }

            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)    { StepInput(CardinalDirection.North); return; }
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)  { StepInput(CardinalDirection.South); return; }
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)  { StepInput(CardinalDirection.West); return; }
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) { StepInput(CardinalDirection.East); return; }
        }

        private void StepInput(CardinalDirection screenDir)
        {
            CardinalDirection moveDir = screenDir;
            if (moveRelativeToFacing)
            {
                int offset = (int)screenDir; // 0=Fwd, 1=Right, 2=Back, 3=Left
                moveDir = (CardinalDirection)(((int)_model.PlayerFacing + offset) & 3);
            }
            StepDirection(moveDir);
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
            NotifyState($"向左转身 → 面朝 {_model.PlayerFacing.ToShortLabel()}（不消耗回合）");
        }

        public void TurnRight()
        {
            if (_model == null || presenter == null) return;
            _model.RotateRight();
            _targetYaw = _model.PlayerFacing.ToYawDegrees();
            DungeonFovCalculator.RecomputeVisibility(_model, fovRange, fovHalfConeDegrees);
            presenter.RefreshVisibility();
            NotifyState($"向右转身 → 面朝 {_model.PlayerFacing.ToShortLabel()}（不消耗回合）");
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

        private void UpdateHeroMotion()
        {
            if (heroTransform == null) return;

            // Smooth yaw rotation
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
