using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Chu2uDungeon.Dungeon;
using Chu2uDungeon.MapDrawing;
using Chu2uDungeon.Presentation;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// Interactive Etrian Odyssey-style manual map drawing board on the right-hand high-res UI dock.
    /// Supports left-drag painting, right-drag erasing, edge-snapped symmetric wall lines, 8 pin stamps,
    /// tile memo selection, smooth player directional arrow, and strictly FOV-gated live FOE blips.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.RawImage))]
    public class DungeonMapBoardController : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerMoveHandler, IPointerExitHandler
    {
        [SerializeField] private DungeonPlayerController playerController;
        [SerializeField] private UnityEngine.UI.RawImage mapImage;
        [SerializeField] private RectTransform playerArrowRect;
        [SerializeField] private RectTransform foeBlipRect;
        [SerializeField] private RectTransform[] wanderingBlipRects;

        private DungeonMapTextureRenderer _renderer;
        private MapDrawingModel _boundMap;
        private bool _dirty = true;

        private MapToolMode _activeTool = MapToolMode.FloorBrush;
        private MapPaintColor _activeColor = MapPaintColor.FloorStandard;
        private MapPinType _activePin = MapPinType.TreasureClosed;

        private bool _isDragging;
        private PointerEventData.InputButton _dragButton;
        private GridCoord? _hoveredCell;
        private CardinalDirection? _hoveredWallEdge;
        private GridCoord? _selectedMemoCell;
        private GridCoord? _lastPaintedCell;
        private CardinalDirection? _lastPaintedWallDir;

        public event Action<GridCoord?> OnHoverChanged;
        public event Action<GridCoord> OnMemoCellSelected;
        public event Action OnToolStateChanged;

        public MapToolMode ActiveTool => _activeTool;
        public MapPaintColor ActiveColor => _activeColor;
        public MapPinType ActivePin => _activePin;
        public GridCoord? SelectedMemoCell => _selectedMemoCell;

        public void Configure(
            DungeonPlayerController controller,
            UnityEngine.UI.RawImage rawImg,
            RectTransform playerArrow,
            RectTransform foeBlip,
            RectTransform[] wanderingBlips = null)
        {
            playerController = controller;
            mapImage = rawImg;
            playerArrowRect = playerArrow;
            foeBlipRect = foeBlip;
            wanderingBlipRects = wanderingBlips;
        }

        public void SetTool(MapToolMode tool)
        {
            _activeTool = tool;
            _dirty = true;
            OnToolStateChanged?.Invoke();
        }

        public void SetPaintColor(MapPaintColor color)
        {
            _activeColor = color;
            _activeTool = MapToolMode.FloorBrush;
            _dirty = true;
            OnToolStateChanged?.Invoke();
        }

        public void SetPinType(MapPinType pin)
        {
            _activePin = pin;
            _activeTool = MapToolMode.PinStamp;
            _dirty = true;
            OnToolStateChanged?.Invoke();
        }

        public void SelectMemoCell(GridCoord coord)
        {
            _selectedMemoCell = coord;
            _dirty = true;
            OnMemoCellSelected?.Invoke(coord);
        }

        private void Awake()
        {
            if (mapImage == null) mapImage = GetComponent<UnityEngine.UI.RawImage>();
        }

        private void OnDestroy()
        {
            UnbindMap();
            _renderer?.Dispose();
            _renderer = null;
        }

        private void LateUpdate()
        {
            EnsureBound();
            if (_boundMap == null || _renderer == null) return;

            if (_dirty)
            {
                CardinalDirection? wallPreview = _activeTool == MapToolMode.WallPen ? _hoveredWallEdge : null;
                _renderer.Redraw(_boundMap, _hoveredCell, wallPreview, _selectedMemoCell);
                _dirty = false;
            }

            UpdateDynamicOverlays();
        }

        private void EnsureBound()
        {
            if (playerController == null || playerController.MapModel == null) return;
            if (_boundMap == playerController.MapModel && _renderer != null) return;

            UnbindMap();
            _boundMap = playerController.MapModel;
            _boundMap.OnMapChanged += HandleMapChanged;

            _renderer?.Dispose();
            _renderer = new DungeonMapTextureRenderer(_boundMap.Width, _boundMap.Height);
            if (mapImage != null)
            {
                mapImage.texture = _renderer.Texture;
            }

            // Ensure crisp runtime sprites for player arrow & live FOE blip
            if (playerArrowRect != null)
            {
                var img = playerArrowRect.GetComponent<UnityEngine.UI.Image>();
                if (img != null && img.sprite == null) img.sprite = DungeonMapTextureRenderer.CreatePlayerArrowSprite();
            }
            if (foeBlipRect != null)
            {
                var img = foeBlipRect.GetComponent<UnityEngine.UI.Image>();
                if (img != null && img.sprite == null) img.sprite = DungeonMapTextureRenderer.CreateFoeBlipSprite();
            }
            if (wanderingBlipRects != null)
            {
                Sprite wSpr = DungeonMapTextureRenderer.CreateWanderingBlipSprite();
                for (int i = 0; i < wanderingBlipRects.Length; i++)
                {
                    if (wanderingBlipRects[i] == null) continue;
                    var img = wanderingBlipRects[i].GetComponent<UnityEngine.UI.Image>();
                    if (img != null && img.sprite == null) img.sprite = wSpr;
                }
            }

            _dirty = true;
        }

        private void UnbindMap()
        {
            if (_boundMap != null)
            {
                _boundMap.OnMapChanged -= HandleMapChanged;
                _boundMap = null;
            }
        }

        private void HandleMapChanged()
        {
            _dirty = true;
        }

        private void UpdateDynamicOverlays()
        {
            if (playerController == null || playerController.Model == null || mapImage == null) return;
            var floor = playerController.Model;

            if (playerArrowRect != null)
            {
                Vector2 norm = new Vector2(
                    (floor.PlayerCoord.X + 0.5f) / floor.Width,
                    (floor.PlayerCoord.Y + 0.5f) / floor.Height
                );
                playerArrowRect.anchorMin = norm;
                playerArrowRect.anchorMax = norm;
                playerArrowRect.anchoredPosition = Vector2.zero;

                float targetZ = -floor.PlayerFacing.ToYawDegrees();
                float curZ = playerArrowRect.localEulerAngles.z;
                float nextZ = Mathf.MoveTowardsAngle(curZ, targetZ, 900f * Time.deltaTime);
                playerArrowRect.localEulerAngles = new Vector3(0f, 0f, nextZ);
            }

            if (foeBlipRect != null)
            {
                var foe = playerController.FoeModel;
                bool showFoe = foe != null && floor.GetVisibility(foe.Coord) == TileVisibilityState.VisibleInFacingFov;
                if (foeBlipRect.gameObject.activeSelf != showFoe)
                {
                    foeBlipRect.gameObject.SetActive(showFoe);
                }
                if (showFoe)
                {
                    Vector2 fNorm = new Vector2(
                        (foe.Coord.X + 0.5f) / floor.Width,
                        (foe.Coord.Y + 0.5f) / floor.Height
                    );
                    foeBlipRect.anchorMin = fNorm;
                    foeBlipRect.anchorMax = fNorm;
                    foeBlipRect.anchoredPosition = Vector2.zero;
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6.5f) * 0.14f;
                    foeBlipRect.localScale = Vector3.one * pulse;
                }
            }

            if (wanderingBlipRects != null)
            {
                var enemies = playerController.WanderingEnemies != null ? playerController.WanderingEnemies.Enemies : null;
                for (int i = 0; i < wanderingBlipRects.Length; i++)
                {
                    var rt = wanderingBlipRects[i];
                    if (rt == null) continue;
                    bool show = enemies != null && i < enemies.Count
                        && floor.GetVisibility(enemies[i].Coord) == TileVisibilityState.VisibleInFacingFov;
                    if (rt.gameObject.activeSelf != show) rt.gameObject.SetActive(show);
                    if (show)
                    {
                        var ec = enemies[i].Coord;
                        Vector2 wNorm = new Vector2((ec.X + 0.5f) / floor.Width, (ec.Y + 0.5f) / floor.Height);
                        rt.anchorMin = wNorm;
                        rt.anchorMax = wNorm;
                        rt.anchoredPosition = Vector2.zero;
                        float pulse = 0.92f + Mathf.Sin(Time.unscaledTime * 5.2f + i) * 0.12f;
                        rt.localScale = Vector3.one * pulse;
                    }
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            EnsureBound();
            if (_boundMap == null) return;
            if (eventData.button != PointerEventData.InputButton.Left && eventData.button != PointerEventData.InputButton.Right) return;

            if (!TryPointerToCell(eventData, out GridCoord coord, out CardinalDirection edge)) return;

            _isDragging = true;
            _dragButton = eventData.button;
            _lastPaintedCell = null;
            _lastPaintedWallDir = null;

            bool isErase = eventData.button == PointerEventData.InputButton.Right;
            if (_activeTool == MapToolMode.FloorBrush || _activeTool == MapToolMode.WallPen)
            {
                _boundMap.BeginStroke();
            }

            ApplyToolAt(coord, edge, isErase, isInitialClick: true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || _boundMap == null) return;
            if (!TryPointerToCell(eventData, out GridCoord coord, out CardinalDirection edge)) return;

            UpdateHover(coord, edge);
            bool isErase = _dragButton == PointerEventData.InputButton.Right;

            if (_activeTool == MapToolMode.FloorBrush || _activeTool == MapToolMode.WallPen)
            {
                ApplyToolAt(coord, edge, isErase, isInitialClick: false);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _lastPaintedCell = null;
            _lastPaintedWallDir = null;
            _boundMap?.EndStroke();
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (_boundMap == null) return;
            if (TryPointerToCell(eventData, out GridCoord coord, out CardinalDirection edge))
            {
                UpdateHover(coord, edge);
            }
            else
            {
                ClearHover();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ClearHover();
        }

        private void UpdateHover(GridCoord coord, CardinalDirection edge)
        {
            bool changed = !_hoveredCell.HasValue || _hoveredCell.Value != coord || !_hoveredWallEdge.HasValue || _hoveredWallEdge.Value != edge;
            if (!changed) return;

            bool cellChanged = !_hoveredCell.HasValue || _hoveredCell.Value != coord;
            _hoveredCell = coord;
            _hoveredWallEdge = edge;
            _dirty = true;
            if (cellChanged) OnHoverChanged?.Invoke(coord);
        }

        private void ClearHover()
        {
            if (!_hoveredCell.HasValue) return;
            _hoveredCell = null;
            _hoveredWallEdge = null;
            _dirty = true;
            OnHoverChanged?.Invoke(null);
        }

        private void ApplyToolAt(GridCoord coord, CardinalDirection edge, bool isErase, bool isInitialClick)
        {
            switch (_activeTool)
            {
                case MapToolMode.FloorBrush:
                    if (_lastPaintedCell.HasValue && _lastPaintedCell.Value == coord) return;
                    _lastPaintedCell = coord;
                    MapPaintColor targetColor = isErase ? MapPaintColor.None : _activeColor;
                    _boundMap.SetFloorColor(coord, targetColor, recordUndo: true);
                    break;

                case MapToolMode.WallPen:
                    if (_lastPaintedCell.HasValue && _lastPaintedCell.Value == coord && _lastPaintedWallDir == edge) return;
                    _lastPaintedCell = coord;
                    _lastPaintedWallDir = edge;
                    _boundMap.SetWallEdge(coord, edge, present: !isErase, recordUndo: true);
                    break;

                case MapToolMode.PinStamp:
                    if (!isInitialClick) return;
                    if (isErase)
                    {
                        _boundMap.SetPin(coord, MapPinType.None, recordUndo: true);
                    }
                    else
                    {
                        MapPinType cur = _boundMap.GetCell(coord).Pin;
                        MapPinType next = (cur == _activePin) ? MapPinType.None : _activePin;
                        _boundMap.SetPin(coord, next, recordUndo: true);
                    }
                    break;

                case MapToolMode.MemoNote:
                    if (!isInitialClick) return;
                    if (isErase)
                    {
                        _boundMap.SetMemo(coord, string.Empty, recordUndo: true);
                    }
                    else
                    {
                        SelectMemoCell(coord);
                    }
                    break;
            }
        }

        private bool TryPointerToCell(PointerEventData eventData, out GridCoord coord, out CardinalDirection nearestEdge)
        {
            coord = default;
            nearestEdge = CardinalDirection.North;
            if (mapImage == null || _boundMap == null) return false;

            RectTransform rt = mapImage.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                return false;
            }

            Rect r = rt.rect;
            if (r.width <= 1f || r.height <= 1f) return false;

            float u = (localPt.x - r.xMin) / r.width;
            float v = (localPt.y - r.yMin) / r.height;
            if (u < 0f || u >= 1f || v < 0f || v >= 1f) return false;

            float gx = u * _boundMap.Width;
            float gy = v * _boundMap.Height;
            int cx = Mathf.Clamp(Mathf.FloorToInt(gx), 0, _boundMap.Width - 1);
            int cy = Mathf.Clamp(Mathf.FloorToInt(gy), 0, _boundMap.Height - 1);
            coord = new GridCoord(cx, cy);

            // Fractional position inside [0, 1] cell determines nearest cardinal wall edge
            float fx = gx - cx;
            float fy = gy - cy;
            float dNorth = 1f - fy;
            float dSouth = fy;
            float dEast  = 1f - fx;
            float dWest  = fx;

            float minD = dNorth;
            nearestEdge = CardinalDirection.North;
            if (dSouth < minD) { minD = dSouth; nearestEdge = CardinalDirection.South; }
            if (dEast  < minD) { minD = dEast;  nearestEdge = CardinalDirection.East;  }
            if (dWest  < minD) { nearestEdge = CardinalDirection.West; }

            return true;
        }
    }
}
