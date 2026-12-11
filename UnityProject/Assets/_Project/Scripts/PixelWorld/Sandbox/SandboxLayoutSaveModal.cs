using System.Collections.Generic;
using Chu2uDungeon.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Gray-frame save/load modal for Zone 5 Free Sandbox:
    /// lists read-only built-in presets, persistent user slots, and portable JSON import/export with diagnostics.
    /// </summary>
    public sealed class SandboxLayoutSaveModal
    {
        private readonly SandboxWorldController _world;
        private readonly Font _font;

        private RectTransform _overlay;
        private RectTransform _modalCard;
        private RectTransform _slotsContent;
        private UnityEngine.UI.InputField _nameInput;
        private UnityEngine.UI.InputField _portableJsonInput;
        private UnityEngine.UI.Text _statusText;
        private UnityEngine.UI.Image _statusBanner;

        public bool IsOpen => _overlay != null && _overlay.gameObject.activeSelf;

        public SandboxLayoutSaveModal(RectTransform canvasRect, Font font, SandboxWorldController world)
        {
            _font = font;
            _world = world;
            Build(canvasRect);
        }

        public void Open()
        {
            if (_overlay == null) return;
            _overlay.gameObject.SetActive(true);
            _overlay.SetAsLastSibling();
            if (_nameInput != null && string.IsNullOrWhiteSpace(_nameInput.text))
                _nameInput.text = "My_Sandbox_Party";
            RefreshList();
            RefreshStatusBanner(_world != null ? _world.LastStatusMessage : string.Empty,
                _world != null && _world.LastStatusIsWarning);
        }

        public void Close()
        {
            if (_overlay != null)
                _overlay.gameObject.SetActive(false);
        }

        public void ApplyResponsiveLayout(PixelResponsiveLayoutMode mode, Vector2 canvasSize, float topInset, float bottomInset)
        {
            if (_modalCard == null) return;
            if (mode == PixelResponsiveLayoutMode.Desktop)
            {
                _modalCard.sizeDelta = new Vector2(460f, 520f);
            }
            else
            {
                float maxW = Mathf.Max(260f, canvasSize.x - 20f);
                float maxH = Mathf.Max(220f, canvasSize.y - topInset - bottomInset - 20f);
                _modalCard.sizeDelta = new Vector2(Mathf.Min(460f, maxW), Mathf.Min(520f, maxH));
            }
        }

        private void Build(RectTransform canvasRect)
        {
            _overlay = SandboxUiStyle.CreateRect("SandboxSaveModalOverlay", canvasRect);
            _overlay.anchorMin = Vector2.zero;
            _overlay.anchorMax = Vector2.one;
            _overlay.offsetMin = _overlay.offsetMax = Vector2.zero;
            var backdropImg = _overlay.gameObject.AddComponent<UnityEngine.UI.Image>();
            backdropImg.color = SandboxUiStyle.BackdropOverlay;
            var backdropBtn = _overlay.gameObject.AddComponent<UnityEngine.UI.Button>();
            backdropBtn.targetGraphic = backdropImg;
            backdropBtn.transition = Selectable.Transition.None;
            backdropBtn.onClick.AddListener(Close);

            var modal = SandboxUiStyle.CreateRect("SaveModalCard", _overlay);
            _modalCard = modal;
            modal.anchorMin = modal.anchorMax = modal.pivot = new Vector2(0.5f, 0.5f);
            modal.sizeDelta = new Vector2(460f, 520f);
            modal.anchoredPosition = Vector2.zero;
            SandboxUiStyle.AddPanelBackground(modal, SandboxUiStyle.WindowBg, withBorder: true, raycastTarget: true);

            // Header
            var header = SandboxUiStyle.CreateRect("Header", modal);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, -6f);
            header.sizeDelta = new Vector2(-12f, 24f);
            var hlg = header.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            var titleBox = SandboxUiStyle.CreateRect("Title", header);
            titleBox.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            SandboxUiStyle.CreateLabel(titleBox, _font, "布景存读档 (Chu2uDungeon.Persistence)", 12, TextAnchor.MiddleLeft);
            SandboxUiStyle.CreateButton(header, _font, "× 关闭", Close, out _, out _, fontSize: 10, fixedWidth: 52f);

            // Status / Diagnostic Banner
            var bannerRt = SandboxUiStyle.CreateRect("StatusBanner", modal);
            bannerRt.anchorMin = new Vector2(0f, 1f);
            bannerRt.anchorMax = new Vector2(1f, 1f);
            bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -34f);
            bannerRt.sizeDelta = new Vector2(-12f, 24f);
            _statusBanner = SandboxUiStyle.AddPanelBackground(bannerRt, SandboxUiStyle.CardBg, withBorder: true, raycastTarget: false);
            _statusText = SandboxUiStyle.CreateLabel(bannerRt, _font, "就绪", 10, TextAnchor.MiddleLeft, SandboxUiStyle.MutedText);

            // Save New / Overwrite Bar
            var saveRow = SandboxUiStyle.CreateRect("SaveBar", modal);
            saveRow.anchorMin = new Vector2(0f, 1f);
            saveRow.anchorMax = new Vector2(1f, 1f);
            saveRow.pivot = new Vector2(0.5f, 1f);
            saveRow.anchoredPosition = new Vector2(0f, -62f);
            saveRow.sizeDelta = new Vector2(-12f, 24f);
            var sHlg = saveRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            sHlg.spacing = 4f;
            sHlg.childControlWidth = true;
            sHlg.childForceExpandWidth = false;
            sHlg.childControlHeight = true;
            sHlg.childForceExpandHeight = true;

            _nameInput = SandboxUiStyle.CreateInputField(saveRow, _font, "输入布景名称...", 11);
            _nameInput.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            SandboxUiStyle.CreateButton(
                saveRow, _font, "保存当前布景",
                OnSaveClicked,
                out _, out _, fontSize: 11, fixedWidth: 100f);

            // Slots & Presets ScrollView
            var scrollRt = SandboxUiStyle.CreateVerticalScrollView(modal, out _, out _slotsContent);
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(6f, 146f);
            scrollRt.offsetMax = new Vector2(-6f, -92f);

            // Portable JSON Import / Export Panel (WebGL2 & Cross-machine friendly)
            var jsonBox = SandboxUiStyle.CreateRect("PortableJsonBox", modal);
            jsonBox.anchorMin = new Vector2(0f, 0f);
            jsonBox.anchorMax = new Vector2(1f, 0f);
            jsonBox.pivot = new Vector2(0.5f, 0f);
            jsonBox.anchoredPosition = new Vector2(0f, 6f);
            jsonBox.sizeDelta = new Vector2(-12f, 134f);
            SandboxUiStyle.AddPanelBackground(jsonBox, SandboxUiStyle.CardBg, withBorder: true, raycastTarget: true);

            var jsonActionRow = SandboxUiStyle.CreateRect("JsonButtons", jsonBox);
            jsonActionRow.anchorMin = new Vector2(0f, 1f);
            jsonActionRow.anchorMax = new Vector2(1f, 1f);
            jsonActionRow.pivot = new Vector2(0.5f, 1f);
            jsonActionRow.anchoredPosition = new Vector2(0f, -4f);
            jsonActionRow.sizeDelta = new Vector2(-8f, 22f);
            var jHlg = jsonActionRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            jHlg.spacing = 4f;
            jHlg.childControlWidth = true;
            jHlg.childForceExpandWidth = true;
            jHlg.childControlHeight = true;
            jHlg.childForceExpandHeight = true;

            SandboxUiStyle.CreateButton(jsonActionRow, _font, "导出 JSON 并复制", OnExportJsonClicked, out _, out _, 10);
            SandboxUiStyle.CreateButton(jsonActionRow, _font, "从下方 JSON 导入", OnImportJsonClicked, out _, out _, 10);

            _portableJsonInput = SandboxUiStyle.CreateInputField(
                jsonBox, _font, "在此粘贴 SaveEnvelope JSON 用于跨机/WebGL 导入，或点击上方导出...", 10, multiline: true);
            var pjRt = (RectTransform)_portableJsonInput.transform;
            pjRt.anchorMin = Vector2.zero;
            pjRt.anchorMax = Vector2.one;
            pjRt.offsetMin = new Vector2(4f, 4f);
            pjRt.offsetMax = new Vector2(-4f, -30f);

            _overlay.gameObject.SetActive(false);
        }

        private void OnSaveClicked()
        {
            if (_world == null) return;
            string label = _nameInput != null ? _nameInput.text : "Sandbox_Layout";
            if (string.IsNullOrWhiteSpace(label))
                label = "Sandbox_Layout";

            SaveWriteResult res = _world.SaveUserLayout(label, out _);
            RefreshStatusBanner(_world.LastStatusMessage, !res.Success || _world.LastStatusIsWarning);
            RefreshList();
        }

        private void OnExportJsonClicked()
        {
            if (_world == null) return;
            string label = _nameInput != null && !string.IsNullOrWhiteSpace(_nameInput.text)
                ? _nameInput.text
                : "Portable_Sandbox_Layout";
            string raw = _world.ExportPortableJson(label);
            if (_portableJsonInput != null)
                _portableJsonInput.text = raw;
            GUIUtility.systemCopyBuffer = raw;
            RefreshStatusBanner("已导出信封 JSON 至下方文本框并复制到剪贴板", false);
        }

        private void OnImportJsonClicked()
        {
            if (_world == null || _portableJsonInput == null) return;
            SaveLoadResult<SandboxLayoutDtoV1> res = _world.ImportPortableJson(_portableJsonInput.text);
            RefreshStatusBanner(_world.LastStatusMessage, !res.IsSuccess || res.HasWarnings || res.Status == SaveLoadStatus.RecoveredFromBackup);
            RefreshList();
        }

        public void RefreshList()
        {
            if (_slotsContent == null) return;
            for (int i = _slotsContent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_slotsContent.GetChild(i).gameObject);

            if (_world == null) return;

            // Built-in read-only presets
            if (_world.builtInPresets != null && _world.builtInPresets.Length > 0)
            {
                SandboxUiStyle.CreateSectionHeader(_slotsContent, _font, "项目内置只读预设 (Assets/_Project/Data/SandboxPresets)");
                for (int i = 0; i < _world.builtInPresets.Length; i++)
                {
                    TextAsset preset = _world.builtInPresets[i];
                    if (preset == null) continue;
                    int capturedIdx = i;
                    CreateRowItem(
                        $"[内置只读] {preset.name}",
                        primaryLabel: "加载",
                        onPrimary: () =>
                        {
                            SaveLoadResult<SandboxLayoutDtoV1> res = _world.LoadBuiltInPreset(capturedIdx);
                            RefreshStatusBanner(_world.LastStatusMessage, !res.IsSuccess || res.HasWarnings);
                        },
                        secondaryLabel: null,
                        onSecondary: null,
                        dangerLabel: null,
                        onDanger: null);
                }
            }

            // User local saves
            SandboxUiStyle.CreateSectionHeader(_slotsContent, _font, "用户本地布景存档 (Application.persistentDataPath)");
            IReadOnlyList<string> slots = _world.ListUserLayoutSlots();
            if (slots == null || slots.Count == 0)
            {
                var empty = SandboxUiStyle.CreateRect("NoSaves", _slotsContent);
                empty.sizeDelta = new Vector2(0f, 24f);
                SandboxUiStyle.CreateLabel(empty, _font, "暂无用户保存的布景槽位", 10, TextAnchor.MiddleLeft, SandboxUiStyle.MutedText);
                return;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                string slotKey = slots[i];
                CreateRowItem(
                    slotKey,
                    primaryLabel: "读取",
                    onPrimary: () =>
                    {
                        SaveLoadResult<SandboxLayoutDtoV1> res = _world.LoadUserLayout(slotKey);
                        RefreshStatusBanner(_world.LastStatusMessage, !res.IsSuccess || res.HasWarnings || res.Status == SaveLoadStatus.RecoveredFromBackup);
                    },
                    secondaryLabel: "覆盖",
                    onSecondary: () =>
                    {
                        SaveWriteResult wRes = _world.SaveUserLayout(slotKey, out _);
                        RefreshStatusBanner(_world.LastStatusMessage, !wRes.Success);
                        RefreshList();
                    },
                    dangerLabel: "删除",
                    onDanger: () =>
                    {
                        _world.DeleteUserLayoutSlot(slotKey);
                        RefreshStatusBanner(_world.LastStatusMessage, false);
                        RefreshList();
                    });
            }
        }

        private void CreateRowItem(
            string labelText,
            string primaryLabel, System.Action onPrimary,
            string secondaryLabel, System.Action onSecondary,
            string dangerLabel, System.Action onDanger)
        {
            var row = SandboxUiStyle.CreateRect("SlotRow", _slotsContent);
            row.sizeDelta = new Vector2(0f, 24f);
            SandboxUiStyle.AddPanelBackground(row, SandboxUiStyle.WindowBg, withBorder: true, raycastTarget: true);
            var hlg = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(4, 4, 2, 2);
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            var lblRt = SandboxUiStyle.CreateRect("SlotLabel", row);
            lblRt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            SandboxUiStyle.CreateLabel(lblRt, _font, labelText, 11, TextAnchor.MiddleLeft);

            if (!string.IsNullOrEmpty(primaryLabel))
                SandboxUiStyle.CreateButton(row, _font, primaryLabel, onPrimary, out _, out _, 10, 44f);
            if (!string.IsNullOrEmpty(secondaryLabel))
                SandboxUiStyle.CreateButton(row, _font, secondaryLabel, onSecondary, out _, out _, 10, 44f);
            if (!string.IsNullOrEmpty(dangerLabel))
            {
                SandboxUiStyle.CreateButton(row, _font, dangerLabel, onDanger, out var dBg, out var dLbl, 10, 44f);
                SandboxUiStyle.SetButtonVisualState(dBg, dLbl, active: false, danger: true);
            }
        }

        private void RefreshStatusBanner(string msg, bool isWarning)
        {
            if (_statusText == null || _statusBanner == null)
                return;

            if (string.IsNullOrEmpty(msg))
            {
                _statusText.text = "提示：所有用户布景安全保存于用户目录，内置预设保持只读";
                _statusText.color = SandboxUiStyle.MutedText;
                _statusBanner.color = SandboxUiStyle.CardBg;
                return;
            }

            _statusText.text = msg;
            _statusText.color = SandboxUiStyle.ButtonText;
            _statusBanner.color = isWarning ? SandboxUiStyle.SemanticDanger : SandboxUiStyle.SemanticGood;
        }
    }
}
