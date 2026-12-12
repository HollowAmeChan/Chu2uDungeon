using UnityEngine;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Top-level Zone 5 Free Sandbox debug UI view orchestrating the top toolbar, clear confirmation dialog,
    /// spawn picker modal, save/load modal, and floating actor inspector popup.
    /// </summary>
    public sealed class SandboxDebugUiView
    {
        private readonly SandboxWorldController _world;
        private readonly Font _font;

        private RectTransform _toolbarPanel;
        private RectTransform _confirmClearOverlay;
        private SandboxSpawnPickerModal _spawnModal;
        private SandboxLayoutSaveModal _saveModal;
        private SandboxActorInspectorPopup _inspectorPopup;

        private UnityEngine.UI.Image _spawnBtnBg;
        private UnityEngine.UI.Text _spawnBtnLabel;
        private UnityEngine.UI.Image _snapBtnBg;
        private UnityEngine.UI.Text _snapBtnLabel;
        private UnityEngine.UI.Image _gridBtnBg;
        private UnityEngine.UI.Text _gridBtnLabel;
        private UnityEngine.UI.Text _summaryLabel;
        private RectTransform _summaryRow;
        private bool _visible;
        private bool _spawnDrawerWantedOpen;
        private PixelResponsiveLayoutMode _layoutMode = PixelResponsiveLayoutMode.Desktop;

        public bool IsAnyModalOpen =>
            (_saveModal != null && _saveModal.IsOpen) ||
            (_confirmClearOverlay != null && _confirmClearOverlay.gameObject.activeSelf);

        public bool IsSpawnDrawerOpen => _spawnModal != null && _spawnModal.IsOpen;
        public bool HasSelectedAgent => _world != null && _world.SelectedAgent != null;

        public SandboxDebugUiView(RectTransform canvasRect, Font font, SandboxWorldController world)
        {
            _font = font;
            _world = world;

            BuildToolbar(canvasRect);
            BuildClearConfirmModal(canvasRect);
            _spawnModal = new SandboxSpawnPickerModal(canvasRect, font, world);
            _spawnModal.OnVisibilityChanged += open =>
            {
                if (_visible)
                    _spawnDrawerWantedOpen = open;
                if (open && _layoutMode == PixelResponsiveLayoutMode.MobilePortrait && _world != null && _world.SelectedAgent != null)
                    _world.SelectAgent(null);
                Refresh();
            };
            _saveModal = new SandboxLayoutSaveModal(canvasRect, font, world);
            _inspectorPopup = new SandboxActorInspectorPopup(canvasRect, font, world);

            if (_world != null)
            {
                _world.OnWorldChanged += Refresh;
                _world.OnSelectionChanged += OnSelectionChanged;
                _world.OnStatusNotification += (_, __) => Refresh();
            }

            SetActive(false);
        }

        public void ApplyResponsiveLayout(PixelResponsiveLayoutMode mode, Vector2 canvasSize, float topInset, float bottomInset)
        {
            _layoutMode = mode;
            if (_toolbarPanel != null)
            {
                if (mode == PixelResponsiveLayoutMode.Desktop)
                {
                    _toolbarPanel.anchorMin = new Vector2(0f, 1f);
                    _toolbarPanel.anchorMax = new Vector2(0f, 1f);
                    _toolbarPanel.pivot = new Vector2(0f, 1f);
                    _toolbarPanel.anchoredPosition = new Vector2(8f, -34f);
                    _toolbarPanel.sizeDelta = new Vector2(530f, 52f);
                    if (_summaryRow != null) _summaryRow.gameObject.SetActive(true);
                }
                else if (mode == PixelResponsiveLayoutMode.MobilePortrait)
                {
                    _toolbarPanel.anchorMin = new Vector2(0f, 1f);
                    _toolbarPanel.anchorMax = new Vector2(1f, 1f);
                    _toolbarPanel.pivot = new Vector2(0.5f, 1f);
                    _toolbarPanel.anchoredPosition = new Vector2(0f, -(topInset + 4f));
                    _toolbarPanel.sizeDelta = new Vector2(-12f, 34f);
                    if (_summaryRow != null) _summaryRow.gameObject.SetActive(false);
                }
                else
                {
                    float w = Mathf.Min(450f, Mathf.Max(260f, canvasSize.x - 16f));
                    _toolbarPanel.anchorMin = new Vector2(0f, 1f);
                    _toolbarPanel.anchorMax = new Vector2(0f, 1f);
                    _toolbarPanel.pivot = new Vector2(0f, 1f);
                    _toolbarPanel.anchoredPosition = new Vector2(6f, -(topInset + 4f));
                    _toolbarPanel.sizeDelta = new Vector2(w, 34f);
                    if (_summaryRow != null) _summaryRow.gameObject.SetActive(false);
                }
            }

            _spawnModal?.ApplyResponsiveLayout(mode, canvasSize, topInset, bottomInset);
            _inspectorPopup?.ApplyResponsiveLayout(mode, canvasSize, topInset, bottomInset);
            _saveModal?.ApplyResponsiveLayout(mode, canvasSize, topInset, bottomInset);
            Refresh();
        }

        public void RotateSelectedAgent(int stepDelta = 1)
        {
            SandboxActorAgent selected = _world != null ? _world.SelectedAgent : null;
            if (selected == null) return;
            selected.SetFacingStep16(selected.State.facingStep16 + stepDelta);
            _world.NotifyAgentStateEdited(selected);
        }

        public void DeleteSelectedAgent()
        {
            SandboxActorAgent selected = _world != null ? _world.SelectedAgent : null;
            if (selected == null) return;
            _world.DeleteAgent(selected);
        }

        public void SetActive(bool active)
        {
            _visible = active;
            if (_toolbarPanel != null)
                _toolbarPanel.gameObject.SetActive(active);

            if (!active)
            {
                CloseAllModals();
                _spawnModal?.SetOpen(false);
                _inspectorPopup?.BindAgent(null);
            }
            else
            {
                _spawnModal?.SetOpen(_spawnDrawerWantedOpen);
                _inspectorPopup?.BindAgent(_world != null ? _world.SelectedAgent : null);
                Refresh();
            }
        }

        public void CloseAllModals()
        {
            _saveModal?.Close();
            if (_confirmClearOverlay != null)
                _confirmClearOverlay.gameObject.SetActive(false);
        }

        public void ToggleSpawnDrawer()
        {
            _spawnModal?.Toggle();
            Refresh();
        }

        public void OpenSpawnModal()
        {
            _spawnModal?.Open();
            Refresh();
        }

        public void OpenSaveModal()
        {
            CloseAllModals();
            _saveModal?.Open();
        }

        public void Refresh()
        {
            if (_world == null)
                return;

            if (_spawnBtnLabel != null)
            {
                bool drawerOpen = _spawnModal != null && _spawnModal.IsOpen;
                _spawnBtnLabel.text = _layoutMode == PixelResponsiveLayoutMode.MobilePortrait ? "+ 生成" : "+ 生成角色/粉丝";
                SandboxUiStyle.SetButtonVisualState(_spawnBtnBg, _spawnBtnLabel, drawerOpen);
            }

            if (_snapBtnLabel != null)
            {
                _snapBtnLabel.text = $"吸附: {SandboxSpaceGrid.GetSnapModeLabel(_world.SnapMode)}";
                SandboxUiStyle.SetButtonVisualState(_snapBtnBg, _snapBtnLabel, _world.SnapMode != SandboxGridSnapMode.Off);
            }

            if (_gridBtnLabel != null)
            {
                _gridBtnLabel.text = _world.ShowGridLines ? "格线: 开" : "格线: 关";
                SandboxUiStyle.SetButtonVisualState(_gridBtnBg, _gridBtnLabel, _world.ShowGridLines);
            }

            if (_summaryLabel != null)
            {
                string status = string.IsNullOrEmpty(_world.LastStatusMessage)
                    ? "左键点击选人/长按拖拽移位 · 右键旋转 · WASD(Shift加速)平移 · Del删 · R转"
                    : _world.LastStatusMessage;
                _summaryLabel.text = $"实体 {_world.ActorCount} | {status}";
                _summaryLabel.color = _world.LastStatusIsWarning
                    ? new Color(0.95f, 0.72f, 0.72f, 1f)
                    : SandboxUiStyle.MutedText;
            }

            if (_visible)
                _inspectorPopup?.RefreshValues();
        }

        private void OnSelectionChanged(SandboxActorAgent agent)
        {
            if (_visible)
            {
                if (agent != null && _layoutMode == PixelResponsiveLayoutMode.MobilePortrait && _spawnModal != null && _spawnModal.IsOpen)
                    _spawnModal.SetOpen(false);
                _inspectorPopup?.BindAgent(agent);
            }
        }

        private void BuildToolbar(RectTransform canvasRect)
        {
            _toolbarPanel = SandboxUiStyle.CreateRect("SandboxToolbar", canvasRect);
            _toolbarPanel.anchorMin = new Vector2(0f, 1f);
            _toolbarPanel.anchorMax = new Vector2(0f, 1f);
            _toolbarPanel.pivot = new Vector2(0f, 1f);
            _toolbarPanel.anchoredPosition = new Vector2(8f, -34f);
            _toolbarPanel.sizeDelta = new Vector2(530f, 52f);
            SandboxUiStyle.AddPanelBackground(_toolbarPanel, SandboxUiStyle.WindowBg, withBorder: true, raycastTarget: true);

            var btnRow = SandboxUiStyle.CreateRect("Buttons", _toolbarPanel);
            btnRow.anchorMin = new Vector2(0f, 1f);
            btnRow.anchorMax = new Vector2(1f, 1f);
            btnRow.pivot = new Vector2(0.5f, 1f);
            btnRow.anchoredPosition = new Vector2(0f, -5f);
            btnRow.sizeDelta = new Vector2(-10f, 24f);
            var hlg = btnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            SandboxUiStyle.CreateButton(btnRow, _font, "+ 生成角色/粉丝", ToggleSpawnDrawer, out _spawnBtnBg, out _spawnBtnLabel, 11);
            SandboxUiStyle.CreateButton(btnRow, _font, "吸附: 0.5m", () => _world?.CycleSnapMode(), out _snapBtnBg, out _snapBtnLabel, 11);
            SandboxUiStyle.CreateButton(btnRow, _font, "格线: 开", () =>
            {
                if (_world != null) _world.SetShowGridLines(!_world.ShowGridLines);
            }, out _gridBtnBg, out _gridBtnLabel, 11);
            SandboxUiStyle.CreateButton(btnRow, _font, "布景存读档", OpenSaveModal, out _, out _, 11);
            SandboxUiStyle.CreateButton(btnRow, _font, "清空场地", OpenClearConfirm, out var clrBg, out var clrLbl, 11);
            SandboxUiStyle.SetButtonVisualState(clrBg, clrLbl, active: false, danger: true);

            var infoRt = SandboxUiStyle.CreateRect("SummaryRow", _toolbarPanel);
            _summaryRow = infoRt;
            infoRt.anchorMin = new Vector2(0f, 0f);
            infoRt.anchorMax = new Vector2(1f, 0f);
            infoRt.pivot = new Vector2(0.5f, 0f);
            infoRt.anchoredPosition = new Vector2(0f, 3f);
            infoRt.sizeDelta = new Vector2(-10f, 18f);
            _summaryLabel = SandboxUiStyle.CreateLabel(infoRt, _font, "实体 0", 10, TextAnchor.MiddleLeft, SandboxUiStyle.MutedText);
        }

        private void BuildClearConfirmModal(RectTransform canvasRect)
        {
            _confirmClearOverlay = SandboxUiStyle.CreateRect("SandboxClearConfirmOverlay", canvasRect);
            _confirmClearOverlay.anchorMin = Vector2.zero;
            _confirmClearOverlay.anchorMax = Vector2.one;
            _confirmClearOverlay.offsetMin = _confirmClearOverlay.offsetMax = Vector2.zero;
            var bg = _confirmClearOverlay.gameObject.AddComponent<UnityEngine.UI.Image>();
            bg.color = SandboxUiStyle.BackdropOverlay;
            var btn = _confirmClearOverlay.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => _confirmClearOverlay.gameObject.SetActive(false));

            var card = SandboxUiStyle.CreateRect("ConfirmCard", _confirmClearOverlay);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(280f, 110f);
            SandboxUiStyle.AddPanelBackground(card, SandboxUiStyle.WindowBg, withBorder: true, raycastTarget: true);

            var msgRt = SandboxUiStyle.CreateRect("Msg", card);
            msgRt.anchorMin = new Vector2(0f, 1f);
            msgRt.anchorMax = new Vector2(1f, 1f);
            msgRt.pivot = new Vector2(0.5f, 1f);
            msgRt.anchoredPosition = new Vector2(0f, -12f);
            msgRt.sizeDelta = new Vector2(-16f, 44f);
            SandboxUiStyle.CreateLabel(msgRt, _font, "确定清空自由区场地上的全部角色与粉丝吗？\n（不影响已保存的布景存档）", 11, TextAnchor.MiddleCenter);

            var btnRow = SandboxUiStyle.CreateRect("Actions", card);
            btnRow.anchorMin = new Vector2(0f, 0f);
            btnRow.anchorMax = new Vector2(1f, 0f);
            btnRow.pivot = new Vector2(0.5f, 0f);
            btnRow.anchoredPosition = new Vector2(0f, 12f);
            btnRow.sizeDelta = new Vector2(-24f, 26f);
            var hlg = btnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            SandboxUiStyle.CreateButton(btnRow, _font, "取消", () => _confirmClearOverlay.gameObject.SetActive(false), out _, out _, 11);
            SandboxUiStyle.CreateButton(btnRow, _font, "确认清空", () =>
            {
                _world?.ClearAllActors();
                _confirmClearOverlay.gameObject.SetActive(false);
            }, out var yesBg, out var yesLbl, 11);
            SandboxUiStyle.SetButtonVisualState(yesBg, yesLbl, active: false, danger: true);

            _confirmClearOverlay.gameObject.SetActive(false);
        }

        private void OpenClearConfirm()
        {
            if (_world == null || _world.ActorCount == 0)
            {
                _world?.ClearAllActors();
                return;
            }
            CloseAllModals();
            if (_confirmClearOverlay != null)
            {
                _confirmClearOverlay.gameObject.SetActive(true);
                _confirmClearOverlay.SetAsLastSibling();
            }
        }
    }
}
