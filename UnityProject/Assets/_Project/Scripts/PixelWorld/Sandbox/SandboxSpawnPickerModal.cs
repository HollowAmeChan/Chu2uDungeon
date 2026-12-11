using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Minimal gray-frame left-docked side drawer for spawning Streamers, SP Hidden characters, and Fans in Zone 5.
    /// Non-modal (no fullscreen backdrop) so users can freely pick, drag, and arrange actors while keeping the drawer open.
    /// </summary>
    public sealed class SandboxSpawnPickerModal
    {
        private readonly SandboxWorldController _world;
        private readonly Font _font;
        private readonly List<SandboxActorDefinition> _filtered = new List<SandboxActorDefinition>();
        private readonly (int cat, UnityEngine.UI.Image bg, UnityEngine.UI.Text lbl)[] _tabVisuals =
            new (int, UnityEngine.UI.Image, UnityEngine.UI.Text)[4];

        private RectTransform _panel;
        private RectTransform _content;
        private UnityEngine.UI.InputField _searchInput;
        private UnityEngine.UI.Text _titleLabel;

        private int _categoryFilter = -1;

        public event Action<bool> OnVisibilityChanged;

        public bool IsOpen => _panel != null && _panel.gameObject.activeSelf;

        public SandboxSpawnPickerModal(RectTransform canvasRect, Font font, SandboxWorldController world)
        {
            _font = font;
            _world = world;
            Build(canvasRect);
        }

        public void Toggle()
        {
            SetOpen(!IsOpen);
        }

        public void Open()
        {
            SetOpen(true);
        }

        public void Close()
        {
            SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            if (_panel == null) return;
            bool changed = _panel.gameObject.activeSelf != open;
            _panel.gameObject.SetActive(open);
            if (open)
                RebuildList();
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
                _panel.sizeDelta = new Vector2(284f, Mathf.Min(590f, Mathf.Max(260f, canvasSize.y - 102f)));
            }
            else if (mode == PixelResponsiveLayoutMode.MobilePortrait)
            {
                float h = Mathf.Clamp(canvasSize.y * 0.46f, 220f, Mathf.Max(220f, canvasSize.y - topInset - bottomInset - 72f));
                _panel.anchorMin = new Vector2(0f, 0f);
                _panel.anchorMax = new Vector2(1f, 0f);
                _panel.pivot = new Vector2(0.5f, 0f);
                _panel.anchoredPosition = new Vector2(0f, bottomInset + 6f);
                _panel.sizeDelta = new Vector2(-12f, h);
            }
            else
            {
                float w = Mathf.Clamp(canvasSize.x * 0.34f, 236f, 286f);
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
            _panel.sizeDelta = new Vector2(284f, 590f);
            SandboxUiStyle.AddPanelBackground(_panel, SandboxUiStyle.WindowBg, withBorder: true, raycastTarget: true);

            // Header
            var header = SandboxUiStyle.CreateRect("Header", _panel);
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

            var titleBox = SandboxUiStyle.CreateRect("TitleBox", header);
            titleBox.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            _titleLabel = SandboxUiStyle.CreateLabel(titleBox, _font, "生成角色 / 粉丝", 11, TextAnchor.MiddleLeft);

            SandboxUiStyle.CreateButton(header, _font, "×", Close, out _, out _, fontSize: 11, fixedWidth: 24f);

            // Category Tabs
            var tabs = SandboxUiStyle.CreateRect("CategoryTabs", _panel);
            tabs.anchorMin = new Vector2(0f, 1f);
            tabs.anchorMax = new Vector2(1f, 1f);
            tabs.pivot = new Vector2(0.5f, 1f);
            tabs.anchoredPosition = new Vector2(0f, -34f);
            tabs.sizeDelta = new Vector2(-12f, 22f);
            var tHlg = tabs.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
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

            // Search Box
            _searchInput = SandboxUiStyle.CreateInputField(_panel, _font, "搜索名称或 actorId...", 11);
            var searchRt = (RectTransform)_searchInput.transform;
            searchRt.anchorMin = new Vector2(0f, 1f);
            searchRt.anchorMax = new Vector2(1f, 1f);
            searchRt.pivot = new Vector2(0.5f, 1f);
            searchRt.anchoredPosition = new Vector2(0f, -60f);
            searchRt.sizeDelta = new Vector2(-12f, 24f);
            _searchInput.onValueChanged.AddListener(_ => RebuildList());

            // ScrollView
            var scrollRt = SandboxUiStyle.CreateVerticalScrollView(_panel, out _, out _content);
            scrollRt.anchorMin = new Vector2(0f, 0f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.offsetMin = new Vector2(6f, 6f);
            scrollRt.offsetMax = new Vector2(-6f, -90f);

            _panel.gameObject.SetActive(false);
        }

        private void RefreshTabs()
        {
            for (int i = 0; i < _tabVisuals.Length; i++)
                SandboxUiStyle.SetButtonVisualState(_tabVisuals[i].bg, _tabVisuals[i].lbl, _tabVisuals[i].cat == _categoryFilter);
        }

        public void RebuildList()
        {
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
            _world.catalog.GetDefinitionsByCategory(_categoryFilter, _filtered, query);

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
                string catTag = SandboxActorCatalog.GetCategoryLabel(def.category);
                string text = $"[{catTag}] {def.displayName}";

                var itemRt = SandboxUiStyle.CreateRect("Item_" + def.actorId, _content);
                itemRt.sizeDelta = new Vector2(0f, 25f);
                SandboxUiStyle.AddPanelBackground(itemRt, SandboxUiStyle.ButtonNormal, withBorder: true, raycastTarget: true);
                var btn = itemRt.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = itemRt.GetComponent<UnityEngine.UI.Image>();
                btn.transition = Selectable.Transition.None;
                string capturedId = def.actorId;
                btn.onClick.AddListener(() =>
                {
                    _world.SpawnActorNearFocus(capturedId, selectAfterSpawn: true);
                });

                SandboxUiStyle.CreateLabel(itemRt, _font, " " + text, 11, TextAnchor.MiddleLeft);
            }
        }
    }
}
