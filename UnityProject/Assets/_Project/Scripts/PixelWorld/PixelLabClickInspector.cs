using System;
using Chu2uDungeon.Core.Database;
using Chu2uDungeon.PixelWorld.Sandbox;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Handles short-click / tap entity picking in Zone 1 (Characters) and Zone 2 (Fans & Monsters)
    /// using exact PixelCameraDirector overscan-aware raycasting, while ignoring drags, multi-touch,
    /// and uGUI pointer hits. Also renders a subtle ground selection halo under the currently inspected model.
    /// </summary>
    [DefaultExecutionOrder(118)]
    public sealed class PixelLabClickInspector : MonoBehaviour
    {
        public const float MouseClickMaxDragPx = 8.0f;
        public const float TouchTapMaxDragPx = 14.0f;

        public PixelCameraDirector director;
        public PixelLabDirectory labDirectory;
        public bool isInspectionEnabled;
        public bool restrictToZone;
        public LabZoneKind activeZoneFilter = LabZoneKind.Characters;

        public event Action<PixelLabClickableEntity> OnEntityClicked;
        public event Action OnEmptyGroundClicked;

        private bool _mouseDownTracking;
        private Vector2 _mouseDownPos;
        private int _activeTouchId = int.MinValue;
        private Vector2 _touchDownPos;
        private float _lastTouchTime = -10f;

        private GameObject _selectionRingGo;
        private Material _selectionRingMat;
        private Texture2D _selectionRingTex;
        private PixelLabClickableEntity _highlightedEntity;

        public PixelLabClickableEntity HighlightedEntity => _highlightedEntity;

        private void OnDisable()
        {
            CancelTracking();
            SetHighlightedEntity(null);
        }

        private void OnDestroy()
        {
            if (_selectionRingGo != null) Destroy(_selectionRingGo);
            if (_selectionRingMat != null) Destroy(_selectionRingMat);
            if (_selectionRingTex != null) Destroy(_selectionRingTex);
        }

        public void SetHighlightedEntity(PixelLabClickableEntity entity)
        {
            _highlightedEntity = entity;
            if (entity == null)
            {
                if (_selectionRingGo != null)
                    _selectionRingGo.SetActive(false);
                return;
            }

            EnsureSelectionRing();
            if (_selectionRingGo == null) return;

            _selectionRingGo.SetActive(true);
            Bounds b = entity.GetWorldPickBounds();
            float diameter = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * 1.15f, 0.72f, 2.2f);
            Vector3 pos = entity.transform.position;
            pos.y += 0.018f;
            _selectionRingGo.transform.position = pos;
            _selectionRingGo.transform.localScale = new Vector3(diameter, diameter, 1f);
        }

        private void Update()
        {
            if (!isInspectionEnabled || director == null || labDirectory == null)
            {
                CancelTracking();
                return;
            }

            if (_highlightedEntity != null && _selectionRingGo != null && _selectionRingGo.activeSelf)
            {
                Vector3 pos = _highlightedEntity.transform.position;
                pos.y += 0.018f;
                _selectionRingGo.transform.position = pos;
            }

            if (!HandleTouchTap())
            {
                if (Time.unscaledTime - _lastTouchTime > 0.25f)
                    HandleMouseClick();
            }
        }

        private void CancelTracking()
        {
            _mouseDownTracking = false;
            _activeTouchId = int.MinValue;
        }

        private bool HandleTouchTap()
        {
            Touchscreen ts = Touchscreen.current;
            if (ts == null) return false;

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
                    if (singleTouch == null) singleTouch = tc;
                }
            }

            if (activeCount > 0 || trackedTouch != null)
                _lastTouchTime = Time.unscaledTime;

            if (activeCount >= 2)
            {
                _activeTouchId = int.MinValue;
                return true;
            }

            if (_activeTouchId != int.MinValue)
            {
                if (trackedTouch == null)
                {
                    _activeTouchId = int.MinValue;
                    return activeCount > 0;
                }

                TouchPhase phase = trackedTouch.phase.ReadValue();
                Vector2 pos = trackedTouch.position.ReadValue();
                if (phase == TouchPhase.Ended)
                {
                    if ((pos - _touchDownPos).magnitude <= TouchTapMaxDragPx &&
                        !PixelViewportRaycaster.IsScreenPointOverBlockingUi(pos))
                    {
                        DispatchPickAtScreenPoint(pos);
                    }
                    _activeTouchId = int.MinValue;
                    return true;
                }
                if (phase == TouchPhase.Canceled)
                {
                    _activeTouchId = int.MinValue;
                    return true;
                }
                return true;
            }

            if (activeCount == 1 && singleTouch != null && singleTouch.phase.ReadValue() == TouchPhase.Began)
            {
                Vector2 pos = singleTouch.position.ReadValue();
                if (!PixelViewportRaycaster.IsScreenPointOverBlockingUi(pos))
                {
                    _activeTouchId = singleTouch.touchId.ReadValue();
                    _touchDownPos = pos;
                }
                return true;
            }

            return activeCount > 0;
        }

        private void HandleMouseClick()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pos = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (PixelViewportRaycaster.IsPointerOverBlockingUi() ||
                    PixelViewportRaycaster.IsScreenPointOverBlockingUi(pos))
                {
                    _mouseDownTracking = false;
                    return;
                }
                _mouseDownTracking = true;
                _mouseDownPos = pos;
                return;
            }

            if (mouse.leftButton.wasReleasedThisFrame && _mouseDownTracking)
            {
                _mouseDownTracking = false;
                if ((pos - _mouseDownPos).magnitude <= MouseClickMaxDragPx &&
                    !PixelViewportRaycaster.IsScreenPointOverBlockingUi(pos))
                {
                    DispatchPickAtScreenPoint(pos);
                }
            }
        }

        public bool DispatchPickAtScreenPoint(Vector2 screenPos)
        {
            if (director == null || labDirectory == null)
                return false;
            if (!PixelViewportRaycaster.TryScreenPointToWorldRay(director, screenPos, out Ray ray))
                return false;

            if (labDirectory.TryPickClickableEntity(ray, restrictToZone, activeZoneFilter, out var hit, out _))
            {
                SetHighlightedEntity(hit);
                OnEntityClicked?.Invoke(hit);
                return true;
            }

            SetHighlightedEntity(null);
            OnEmptyGroundClicked?.Invoke();
            return false;
        }

        private void EnsureSelectionRing()
        {
            if (_selectionRingGo != null) return;

            _selectionRingGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _selectionRingGo.name = "LabEntitySelectionRing";
            _selectionRingGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Destroy(_selectionRingGo.GetComponent<Collider>());

            _selectionRingTex = BuildRingTexture(48);
            Shader shader = Shader.Find("Chu2u/PixelDecalTransparent") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _selectionRingMat = new Material(shader);
            if (_selectionRingMat.HasProperty("_BaseMap")) _selectionRingMat.SetTexture("_BaseMap", _selectionRingTex);
            if (_selectionRingMat.HasProperty("_BaseColor")) _selectionRingMat.SetColor("_BaseColor", new Color(0.36f, 0.96f, 0.82f, 0.92f));
            if (_selectionRingMat.HasProperty("_Visibility")) _selectionRingMat.SetFloat("_Visibility", 1f);
            if (_selectionRingMat.HasProperty("_EnableSphereDither")) _selectionRingMat.SetFloat("_EnableSphereDither", 0f);
            if (_selectionRingMat.HasProperty("_DitherFade")) _selectionRingMat.SetFloat("_DitherFade", 1f);

            var mr = _selectionRingGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _selectionRingMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _selectionRingGo.SetActive(false);
        }

        private static Texture2D BuildRingTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "LabSelectionRingTex"
            };
            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    bool onRing = r >= 0.78f && r <= 0.95f;
                    pixels[y * size + x] = onRing ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
