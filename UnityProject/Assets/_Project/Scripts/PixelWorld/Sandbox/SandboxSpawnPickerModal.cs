using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Minimal gray-frame left-docked side drawer for spawning Streamers, SP Hidden characters, and Fans in Zone 5.
    /// Driven by GameMasterDatabase-synced SandboxActorCatalog with Category Tabs, Project/Gen Chips,
    /// Tag/ID live search, and 2-line permanent entityId cards.
    /// </summary>
    public sealed class SandboxSpawnPickerModal
    {
        private readonly SandboxWorldController _world;
        private readonly Font _font;
        private readonly List<SandboxActorDefinition> _filtered = new List<SandboxActorDefinition>();
        private readonly List<string> _groupKeys = new List<string>();
        private readonly List<string> _groupLabels = new List<string>();
        private readonly List<(string key, UnityEngine.UI.Image bg, UnityEngine.UI.Text lbl)> _groupChipVisuals =
            new List<(string, UnityEngine.UI.Image, UnityEngine.UI.Text)>();
        private readonly (int cat, UnityEngine.UI.Image bg, UnityEngine.UI.Text lbl)[] _tabVisuals =
            new (int, UnityEngine.UI.Image, UnityEngine.UI.Text)[4];

        private RectTransform _panel;
        private RectTransform _groupChipRow;
        private RectTransform _content;
        private UnityEngine.UI.InputField _searchInput;
        private UnityEngine.UI.Text _titleLabel;

        private int _categoryFilter = -1;
        private string _projectGroupFilter = string.Empty;
        private bool _groupChipsBuilt;

        public event Action<bool> OnVisibilityChanged;

        public bool IsOpen => _panel != null && _panel.gameObject.activeSelf;

        public SandboxSpawnPickerModal(RectTransform canvasRect, Font font, SandboxWorldController world)
        {
            _font = font;
            _world = world;
            Build(canvasRect);
        }

        public void Toggle() => SetOpen(!IsOpen);
        public void Open() => SetOpen(true);
        public void Close() => SetOpen(false);

        public void SetOpen(bool open)
        {
            if (_panel == null) return;
            bool changed = _panel.gameObject.activeSelf != open;
            _panel.gameObject.SetActive(open);
            if (open)
            {
                EnsureGroupChips();
                RebuildList();
            }
            if (changed)
                OnVisibilityChanged?.Invoke(open);
        }

        public void ApplyResponsiveLayout(PixelResponsiveLayoutMode mode, Vector2 canvasSize, float topInset, float bottomInset)
        {
            if (_panel == null) return;
            if (mode == PixelResponsiveLayoutMode.Desktop)
            {
                _panel.anchorMin = new Vector2(0f, 1f);
                _panel.anchorMax = new Vector2(0f, 1f);
                _panel.pivot = new Vector2(0f, 1f);
                _panel.anchoredPosition = new Vector2(8f, -90f);
                _panel.sizeDelta = new Vector2(308f, Mathf.Min(600f, Mathf.Max(260f, canvasSize.y - 102f)));
            }
            else if (mode == PixelResponsiveLayoutMode.MobilePortrait)
            {
                float h = Mathf.Clamp(canvasSize.y * 0.48f, 230f, Mathf.Max(230f, canvasSize.y - topInset - bottomInset - 72f));
                _panel.anchorMin = new Vector2(0f, 0f);
                _panel.anchorMax = new Vector2(1f, 0f);
                _panel.pivot = new Vector2(0.5f, 0f);
                _panel.anchoredPosition = new Vector2(0f, bottomInset + 6f);
                _panel.sizeDelta = new Vector2(-12f, h);
            }
            else
            {
                float w = Mathf.Clamp(canvasSize.x * 0.36f, 252f, 306f);
                float h = Mathf.Max(180f, canvasSize.y - topInset - bottomInset - 54f);
                _panel.anchorMin = new Vector2(0f, 1f);
                _panel.anchorMax = new Vector2(0f, 1f);
                _panel.pivot = new Vector2(0f, 1f);
                _panel.anchoredPosition = new Vector2(6f, -(topInset + 42f));
                _panel.sizeDelta = new Vector2(w, h);
            }
        }

        private void Build(RectTransform canvasRect)
        {
            _panel = SandboxUiStyle.CreateRect("SandboxSpawnDrawerPanel", canvasRect);
            _panel.anchorMin = new Vector2(0f, 1f);
            _panel.anchorMax = new Vector2(0f, 1f);
            _panel.pivot = new Vector2(0f, 1f);
            _panel.anchoredPosition = new Vector2(8f, -90f);
            _panel.sizeDelta = new Vector2(308f, 600f);
            SandboxUiStyle.AddPanelBackground(_panel, SandboxUiStyle.WindowBg, withBorder: true, raycastTarget: true);

            // Header
            var header = SandboxUiStyle.CreateRect("Header", _panel);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, -6f);
            header.sizeDelta = new Vector2(-12f, 24f);
            var hlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            var titleBox = SandboxUiStyle.CreateRect("TitleBox", header);
            titleBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _titleLabel = SandboxUiStyle.CreateLabel(titleBox, _font, "生成角色 / 粉丝", 11, TextAnchor.MiddleLeft);

            SandboxUiStyle.CreateButton(header, _font, "×", Close, out _, out _, fontSize: 11, fixedWidth: 24f);

            // Category Tabs
            var tabs = SandboxUiStyle.CreateRect("CategoryTabs", _panel);
            tabs.anchorMin = new Vector2(0f, 1f);
            tabs.anchorMax = new Vector2(1f, 1f);
            tabs.pivot = new Vector2(0.5f, 1f);
            tabs.anchoredPosition = new Vector2(0f, -34f);
            tabs.sizeDelta = new Vector2(-12f, 22f);
            var tHlg = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tHlg.spacing = 3f;
            tHlg.childControlWidth = true;
            tHlg.childForceExpandWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandHeight = true;

            (int cat, string title)[] tabDefs = { (-1, "全部"), (0, "主播"), (1, "SP隐藏"), (2, "粉丝") };
            for (int i = 0; i < tabDefs.Length; i++)
            {
                int cat = tabDefs[i].cat;
                SandboxUiStyle.CreateButton(
                    tabs, _font, tabDefs[i].title,
                    () => { _categoryFilter = cat; RebuildList(); },
                    out UnityEngine.UI.Image bg, out UnityEngine.UI.Text lbl, fontSize: 10);
                _tabVisuals[i] = (cat, bg, lbl);
            }

            // Project/Generation Filter Chip Row
            _groupChipRow = SandboxUiStyle.CreateRect("GroupFilterChips", _panel);
            _groupChipRow.anchorMin = new Vector2(0f, 1f);
            _groupChipRow.anchorMax = new Vector2(1f, 1f);
            _groupChipRow.pivot = new Vector2(0.5f, 1f);
            _groupChipRow.anchoredPosition = new Vector2(0f, -59f);
            _groupChipRow.sizeDelta = new Vector2(-12f, 20f);
            var gHlg = _groupChipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            gHlg.spacing = 2f;
            gHlg.childControlWidth = true;
            gHlg.childForceExpandWidth = true;
            gHlg.childControlHeight = true;
            gHlg.childForceExpandHeight = true;

            // Search Box (supports Chinese name, costume, entityId, legacyId, displayProjectLabel & tags!)
            _searchInput = SandboxUiStyle.CreateInputField(_panel, _font, "搜索名称 / 永久ID / 企划 / Tag...", 10);
            var searchRt = (RectTransform)_searchInput.transform;
            searchRt.anchorMin = new Vector2(0f, 1f);
            searchRt.anchorMax = new Vector2(1f, 1f);
            searchRt.pivot = new Vector2(0.5f, 1f);
            searchRt.anchoredPosition = new Vector2(0f, -83f);
            searchRt.sizeDelta = new Vector2(-12f, 24f);
            _searchInput.onValueChanged.AddListener(_ => RebuildList());

            // ScrollView
            var scrollRt = SandboxUiStyle.CreateVerticalScrollView(_panel, out _, out _content);
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(6f, 6f);
            scrollRt.offsetMax = new Vector2(-6f, -112f);

            _panel.gameObject.SetActive(false);
        }

        private void EnsureGroupChips()
        {
            if (_groupChipsBuilt || _groupChipRow == null || _world == null || _world.catalog == null)
                return;
            _groupChipsBuilt = true;
            _groupChipVisuals.Clear();
            for (int i = _groupChipRow.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_groupChipRow.GetChild(i).gameObject);

            _world.catalog.GetDistinctProjectGroups(_groupKeys, _groupLabels);
            AddGroupChip(string.Empty, "全期");
            for (int i = 0; i < _groupKeys.Count; i++)
            {
                string shortLbl = ShortenGroupLabel(_groupLabels[i]);
                AddGroupChip(_groupKeys[i], shortLbl);
            }
        }

        private void AddGroupChip(string groupKey, string label)
        {
            string captured = groupKey;
            SandboxUiStyle.CreateButton(
                _groupChipRow, _font, label,
                () => { _projectGroupFilter = captured; RebuildList(); },
                out UnityEngine.UI.Image bg, out UnityEngine.UI.Text lbl, fontSize: 9);
            _groupChipVisuals.Add((captured, bg, lbl));
        }

        private static string ShortenGroupLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return "其他";
            if (label.StartsWith("VR ", StringComparison.OrdinalIgnoreCase))
                return label.Substring(3).Replace("期", "");
            if (label.Contains("SP")) return "SP";
            return label.Length > 4 ? label.Substring(0, 4) : label;
        }

        private void RefreshTabs()
        {
            for (int i = 0; i < _tabVisuals.Length; i++)
                SandboxUiStyle.SetButtonVisualState(_tabVisuals[i].bg, _tabVisuals[i].lbl, _tabVisuals[i].cat == _categoryFilter);
            for (int i = 0; i < _groupChipVisuals.Count; i++)
                SandboxUiStyle.SetButtonVisualState(_groupChipVisuals[i].bg, _groupChipVisuals[i].lbl,
                    string.Equals(_groupChipVisuals[i].key, _projectGroupFilter, StringComparison.Ordinal));
        }

        public void RebuildList()
        {
            EnsureGroupChips();
            RefreshTabs();
            if (_content == null) return;

            for (int i = _content.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_content.GetChild(i).gameObject);

            if (_world == null || _world.catalog == null)
            {
                var empty = SandboxUiStyle.CreateRect("NoCatalog", _content);
                empty.sizeDelta = new Vector2(0f, 28f);
                SandboxUiStyle.CreateLabel(empty, _font, "未配置 SandboxActorCatalog", 11, TextAnchor.MiddleCenter, SandboxUiStyle.SemanticDanger);
                return;
            }

            string query = _searchInput != null ? _searchInput.text : string.Empty;
            _world.catalog.GetDefinitionsByCategory(_categoryFilter, _projectGroupFilter, null, query, _filtered);

            if (_titleLabel != null)
                _titleLabel.text = $"生成角色 / 粉丝 ({_filtered.Count})";

            if (_filtered.Count == 0)
            {
                var empty = SandboxUiStyle.CreateRect("Empty", _content);
                empty.sizeDelta = new Vector2(0f, 28f);
                SandboxUiStyle.CreateLabel(empty, _font, "无匹配角色或粉丝", 11, TextAnchor.MiddleCenter, SandboxUiStyle.MutedText);
                return;
            }

            for (int i = 0; i < _filtered.Count; i++)
            {
                SandboxActorDefinition def = _filtered[i];
                string badge = !string.IsNullOrWhiteSpace(def.projectGroupLabel)
                    ? def.projectGroupLabel
                    : SandboxActorCatalog.GetCategoryLabel(def.category);

                var itemRt = SandboxUiStyle.CreateRect("Item_" + def.actorId, _content);
                itemRt.sizeDelta = new Vector2(0f, 36f);
                SandboxUiStyle.AddPanelBackground(itemRt, SandboxUiStyle.ButtonNormal, withBorder: true, raycastTarget: true);
                var btn = itemRt.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = itemRt.GetComponent<UnityEngine.UI.Image>();
                btn.transition = Selectable.Transition.None;
                string capturedId = def.actorId;
                btn.onClick.AddListener(() =>
                {
                    _world.SpawnActorNearFocus(capturedId, selectAfterSpawn: true);
                });

                var topLine = SandboxUiStyle.CreateRect("TopLine", itemRt);
                topLine.anchorMin = new Vector2(0f, 0.45f);
                topLine.anchorMax = new Vector2(1f, 1f);
                topLine.offsetMin = new Vector2(6f, 0f);
                topLine.offsetMax = new Vector2(-6f, -1f);
                SandboxUiStyle.CreateLabel(topLine, _font, $"[{badge}] {def.displayName}", 11, TextAnchor.MiddleLeft);

                var subLine = SandboxUiStyle.CreateRect("SubLine", itemRt);
                subLine.anchorMin = new Vector2(0f, 0f);
                subLine.anchorMax = new Vector2(1f, 0.48f);
                subLine.offsetMin = new Vector2(6f, 1f);
                subLine.offsetMax = new Vector2(-6f, 0f);
                string subText = def.category == SandboxActorCategory.Fan && !string.IsNullOrWhiteSpace(def.affiliatedStreamerId)
                    ? $"{def.actorId} · 归属:{def.affiliatedStreamerId}"
                    : def.actorId;
                SandboxUiStyle.CreateLabel(subLine, _font, subText, 9, TextAnchor.MiddleLeft, SandboxUiStyle.MutedText);
            }
        }
    }
}
