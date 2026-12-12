using System;
using System.Collections.Generic;
using Chu2uDungeon.Core.Database;
using Chu2uDungeon.PixelWorld.Sandbox;
using UnityEngine;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld
{
    /// <summary>
    /// Floating, draggable, responsive entity details popup shown when clicking any Zone 1 character
    /// or Zone 2 fan/monster model in PixelStabilityLab. Displays full GameMasterDatabase metadata
    /// and offers 1-click jumps to Action Theater, affiliated streamers/fans, sibling costumes, and Free Sandbox.
    /// </summary>
    public sealed class PixelLabEntityPopup
    {
        public sealed class Callbacks
        {
            public Action<string> OnSendCharacterToTheater;
            public Action<string> OnFocusBayEntity;
            public Action<string> OnFocusCloseupEntity;
            public Action<string> OnJumpToAffiliatedFans;
            public Action<string> OnJumpToAffiliatedStreamer;
            public Action<string> OnSpawnInSandbox;
            public Action OnClosed;
        }

        private readonly Font _font;
        private readonly Callbacks _callbacks;
        private readonly List<CharacterDatabaseEntry> _charScratch = new List<CharacterDatabaseEntry>();
        private readonly List<MonsterDatabaseEntry> _monScratch = new List<MonsterDatabaseEntry>();

        private RectTransform _root;
        private RectTransform _content;
        private Text _headerTitleLabel;
        private Text _liveStatusLabel;
        private Text _pauseBtnLabel;
        private Image _pauseBtnBg;

        private PixelLabDirectory _directory;
        private GameMasterDatabase _db;
        private PixelLabClickableEntity _boundClickable;
        private string _boundEntityId;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;
        public string BoundEntityId => _boundEntityId;
        public PixelLabClickableEntity BoundClickable => _boundClickable;

        public PixelLabEntityPopup(RectTransform canvasRect, Font font, Callbacks callbacks)
        {
            _font = font;
            _callbacks = callbacks ?? new Callbacks();
            BuildShell(canvasRect);
        }

        public void ApplyResponsiveLayout(PixelResponsiveLayoutMode mode, Vector2 canvasSize, float topInset, float bottomInset)
        {
            if (_root == null) return;
            if (mode == PixelResponsiveLayoutMode.Desktop)
            {
                _root.anchorMin = new Vector2(0f, 1f);
                _root.anchorMax = new Vector2(0f, 1f);
                _root.pivot = new Vector2(0f, 1f);
                _root.anchoredPosition = new Vector2(10f, -38f);
                _root.sizeDelta = new Vector2(320f, Mathf.Min(460f, Mathf.Max(260f, canvasSize.y - 54f)));
            }
            else if (mode == PixelResponsiveLayoutMode.MobilePortrait)
            {
                float h = Mathf.Clamp(canvasSize.y * 0.44f, 220f, Mathf.Max(220f, canvasSize.y - topInset - bottomInset - 72f));
                _root.anchorMin = new Vector2(0f, 0f);
                _root.anchorMax = new Vector2(1f, 0f);
                _root.pivot = new Vector2(0.5f, 0f);
                _root.anchoredPosition = new Vector2(0f, bottomInset + 6f);
                _root.sizeDelta = new Vector2(-12f, h);
            }
            else
            {
                float w = Mathf.Clamp(canvasSize.x * 0.36f, 260f, 320f);
                float h = Mathf.Max(180f, canvasSize.y - topInset - bottomInset - 14f);
                _root.anchorMin = new Vector2(0f, 1f);
                _root.anchorMax = new Vector2(0f, 1f);
                _root.pivot = new Vector2(0f, 1f);
                _root.anchoredPosition = new Vector2(6f, -(topInset + 6f));
                _root.sizeDelta = new Vector2(w, h);
            }
        }

        public void Show(PixelLabClickableEntity clickable, PixelLabDirectory directory)
        {
            if (clickable == null || string.IsNullOrWhiteSpace(clickable.entityId))
            {
                Close(notify: true);
                return;
            }

            _boundClickable = clickable;
            _boundEntityId = clickable.entityId;
            _directory = directory;
            _db = directory != null ? directory.masterDatabase : null;

            if (_root != null)
            {
                _root.gameObject.SetActive(true);
                _root.SetAsLastSibling();
            }

            RebuildBody();
            RefreshLiveStatus();
        }

        public void Close(bool notify = true)
        {
            bool wasOpen = IsOpen || _boundClickable != null;
            _boundClickable = null;
            _boundEntityId = null;
            _liveStatusLabel = null;
            _pauseBtnLabel = null;
            _pauseBtnBg = null;
            if (_root != null)
                _root.gameObject.SetActive(false);
            if (wasOpen && notify)
                _callbacks.OnClosed?.Invoke();
        }

        public void RefreshLiveStatus()
        {
            if (!IsOpen || _boundClickable == null)
                return;

            var carousel = _boundClickable.mascotCarousel;
            if (_liveStatusLabel != null)
            {
                if (carousel != null)
                {
                    string modeText = carousel.IsCarousel
                        ? (carousel.IsPaused ? "轮播(已暂停)" : "轮播中")
                        : "静置对照";
                    _liveStatusLabel.text = $"状态: {modeText} · 动作: {carousel.CurrentMotionLabel} · 表情: {carousel.CurrentExpressionLabel}";
                }
                else
                {
                    _liveStatusLabel.text = $"点击槽位: {(string.IsNullOrWhiteSpace(_boundClickable.slotLabel) ? "标准展位" : _boundClickable.slotLabel)}";
                }
            }

            if (_pauseBtnLabel != null && carousel != null)
            {
                _pauseBtnLabel.text = carousel.IsPaused ? "继续轮播" : "暂停轮播";
                if (_pauseBtnBg != null)
                    SandboxUiStyle.SetButtonVisualState(_pauseBtnBg, _pauseBtnLabel, active: carousel.IsPaused);
            }
        }

        private void BuildShell(RectTransform canvasRect)
        {
            _root = SandboxUiStyle.CreateRect("LabEntityInspectorPopup", canvasRect);
            _root.anchorMin = new Vector2(0f, 1f);
            _root.anchorMax = new Vector2(0f, 1f);
            _root.pivot = new Vector2(0f, 1f);
            _root.anchoredPosition = new Vector2(10f, -38f);
            _root.sizeDelta = new Vector2(320f, 440f);
            SandboxUiStyle.AddPanelBackground(_root, SandboxUiStyle.WindowBg, withBorder: true, raycastTarget: true);

            // Draggable Header Bar
            var header = SandboxUiStyle.CreateRect("DragHeader", _root);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, -4f);
            header.sizeDelta = new Vector2(-8f, 26f);
            SandboxUiStyle.AddPanelBackground(header, SandboxUiStyle.CardBg, withBorder: true, raycastTarget: true);
            var dragger = header.gameObject.AddComponent<SandboxDraggablePanel>();
            dragger.targetPanel = _root;
            dragger.boundsContainer = canvasRect;

            var hlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(6, 4, 2, 2);
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            var titleBox = SandboxUiStyle.CreateRect("TitleBox", header);
            titleBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            _headerTitleLabel = SandboxUiStyle.CreateLabel(titleBox, _font, "实体详情", 11, TextAnchor.MiddleLeft);

            SandboxUiStyle.CreateButton(header, _font, "聚焦", () =>
            {
                if (!string.IsNullOrEmpty(_boundEntityId))
                    _callbacks.OnFocusCloseupEntity?.Invoke(_boundEntityId);
            }, out _, out _, 10, 38f);
            SandboxUiStyle.CreateButton(header, _font, "×", () => Close(notify: true), out _, out _, 11, 24f);

            var scrollRt = SandboxUiStyle.CreateVerticalScrollView(_root, out _, out _content, SandboxUiStyle.WindowBg);
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(4f, 4f);
            scrollRt.offsetMax = new Vector2(-4f, -34f);

            _root.gameObject.SetActive(false);
        }

        private void RebuildBody()
        {
            _liveStatusLabel = null;
            _pauseBtnLabel = null;
            _pauseBtnBg = null;

            if (_content == null) return;
            for (int i = _content.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_content.GetChild(i).gameObject);

            if (_boundClickable == null) return;

            LabBayRecord bay = null;
            _directory?.TryGetBay(_boundEntityId, out bay);

            CharacterDatabaseEntry charEntry = null;
            MonsterDatabaseEntry monEntry = null;
            bool isChar = _db != null && _db.TryGetCharacter(_boundEntityId, out charEntry);
            bool isMon = !isChar && _db != null && _db.TryGetMonster(_boundEntityId, out monEntry);

            // Header title
            if (_headerTitleLabel != null)
            {
                if (isChar)
                {
                    string cat = charEntry.IsSpHidden ? "SP隐藏" : "角色";
                    _headerTitleLabel.text = $"[{cat}] {charEntry.displayName}";
                }
                else if (isMon)
                {
                    string cat = monEntry.isBoss ? "粉丝Boss" : "粉丝";
                    _headerTitleLabel.text = $"[{cat}] {monEntry.displayName}";
                }
                else
                {
                    _headerTitleLabel.text = $"[实体] {(bay != null ? bay.displayName : _boundEntityId)}";
                }
            }

            // 1. Primary Action Bar (Jump to Theater / Streamer / Sandbox)
            if (isChar)
            {
                var primaryRow = SandboxUiStyle.CreateRow(_content, "PrimaryActions", 26f);
                SandboxUiStyle.CreateButton(primaryRow, _font, "▶ 送演播台试演", () =>
                {
                    string id = charEntry.entityId;
                    Close(notify: true);
                    _callbacks.OnSendCharacterToTheater?.Invoke(id);
                }, out var theaterBg, out var theaterLbl, 11);
                SandboxUiStyle.SetButtonVisualState(theaterBg, theaterLbl, active: true);

                SandboxUiStyle.CreateButton(primaryRow, _font, "自由沙盒生成", () =>
                {
                    string id = charEntry.entityId;
                    Close(notify: true);
                    _callbacks.OnSpawnInSandbox?.Invoke(id);
                }, out _, out _, 10, 96f);

                var secondRow = SandboxUiStyle.CreateRow(_content, "SecondaryActions", 22f);
                SandboxUiStyle.CreateButton(secondRow, _font, "特写聚焦", () =>
                {
                    _callbacks.OnFocusCloseupEntity?.Invoke(charEntry.entityId);
                }, out _, out _, 10);

                _monScratch.Clear();
                _db.GetMonstersByPersona(charEntry.personaId, _monScratch);
                if (_monScratch.Count > 0)
                {
                    SandboxUiStyle.CreateButton(secondRow, _font, $"关联粉丝 ({_monScratch.Count})", () =>
                    {
                        string pid = charEntry.personaId;
                        Close(notify: true);
                        _callbacks.OnJumpToAffiliatedFans?.Invoke(pid);
                    }, out _, out _, 10);
                }
            }
            else if (isMon)
            {
                string ownerCharId = ResolvePrimaryCharacterIdForPersona(monEntry.affiliatedPersonaId);
                var primaryRow = SandboxUiStyle.CreateRow(_content, "PrimaryActions", 26f);
                SandboxUiStyle.CreateButton(primaryRow, _font, "▶ 自由沙盒生成", () =>
                {
                    string id = monEntry.monsterId;
                    Close(notify: true);
                    _callbacks.OnSpawnInSandbox?.Invoke(id);
                }, out var sbBg, out var sbLbl, 11);
                SandboxUiStyle.SetButtonVisualState(sbBg, sbLbl, active: true);

                if (!string.IsNullOrEmpty(ownerCharId))
                {
                    SandboxUiStyle.CreateButton(primaryRow, _font, "主播进演播台", () =>
                    {
                        Close(notify: true);
                        _callbacks.OnSendCharacterToTheater?.Invoke(ownerCharId);
                    }, out _, out _, 10, 96f);

                    var secondRow = SandboxUiStyle.CreateRow(_content, "SecondaryActions", 22f);
                    SandboxUiStyle.CreateButton(secondRow, _font, "跳到归属主播展位", () =>
                    {
                        string pid = monEntry.affiliatedPersonaId;
                        Close(notify: true);
                        _callbacks.OnJumpToAffiliatedStreamer?.Invoke(pid);
                    }, out _, out _, 10);
                }
            }

            // 2. Live Slot / Carousel Playback Readout
            SandboxUiStyle.CreateSectionHeader(_content, _font, "当前展位与播放状态");
            _liveStatusLabel = AddInfoLine("SlotStatus", "加载中...", new Color(0.68f, 0.94f, 0.86f), 10, 28f);

            var carousel = _boundClickable.mascotCarousel;
            if (carousel != null && carousel.IsCarousel)
            {
                var ctrlRow = SandboxUiStyle.CreateRow(_content, "CarouselCtrl", 22f);
                SandboxUiStyle.CreateButton(ctrlRow, _font, "< 上一动作", () =>
                {
                    carousel.StepCarousel(-1);
                    RefreshLiveStatus();
                }, out _, out _, 10);
                SandboxUiStyle.CreateButton(ctrlRow, _font, "暂停轮播", () =>
                {
                    carousel.SetPaused(!carousel.IsPaused);
                    RefreshLiveStatus();
                }, out _pauseBtnBg, out _pauseBtnLabel, 10);
                SandboxUiStyle.CreateButton(ctrlRow, _font, "下一动作 >", () =>
                {
                    carousel.StepCarousel(1);
                    RefreshLiveStatus();
                }, out _, out _, 10);
            }

            // 3. Master Database Identity Metadata
            SandboxUiStyle.CreateSectionHeader(_content, _font, "主数据库档案 (GameMasterDatabase)");
            AddInfoLine("EntityId", $"永久 ID: {_boundEntityId}", new Color(0.64f, 0.95f, 0.88f), 9, 18f);

            if (isChar)
            {
                AddInfoLine("PersonaId", $"人物 ID: {charEntry.personaId}", SandboxUiStyle.ButtonText, 9, 18f);
                AddInfoLine("Project", $"企划分组: {charEntry.displayProjectLabel}  |  衣装: {charEntry.costumeDisplayName}", SandboxUiStyle.ButtonText, 10, 20f);
                if (bay != null)
                    AddInfoLine("GridBay", $"展位网格: Zone 1 · 列{bay.columnIndex:00}-行{bay.rowIndex:00} ({bay.columnGroupLabel})", SandboxUiStyle.MutedText, 10, 18f);

                string weaponText = ResolveWeaponName(charEntry.defaultWeaponId);
                AddInfoLine("Weapon", $"默认专武: {weaponText}", SandboxUiStyle.ButtonText, 10, 18f);

                _monScratch.Clear();
                _db.GetMonstersByPersona(charEntry.personaId, _monScratch);
                if (_monScratch.Count > 0)
                    AddInfoLine("Fans", $"关联粉丝: {_monScratch[0].speciesDisplayName} ({_monScratch.Count} 形态)", new Color(0.64f, 0.86f, 0.98f), 10, 18f);
                else
                    AddInfoLine("Fans", "关联粉丝: 暂无登记", SandboxUiStyle.MutedText, 10, 18f);

                AddTagsBlock(charEntry.tags);

                // 4. Sibling Costumes quick jump
                _charScratch.Clear();
                _db.GetCharactersByPersona(charEntry.personaId, _charScratch);
                if (_charScratch.Count > 1)
                {
                    SandboxUiStyle.CreateSectionHeader(_content, _font, $"同人物其他衣装 ({_charScratch.Count} 套)");
                    for (int i = 0; i < _charScratch.Count; i += 2)
                    {
                        var row = SandboxUiStyle.CreateRow(_content, $"SiblingRow_{i}", 22f);
                        for (int k = 0; k < 2 && (i + k) < _charScratch.Count; k++)
                        {
                            var sib = _charScratch[i + k];
                            string sibId = sib.entityId;
                            bool isSelf = string.Equals(sibId, charEntry.entityId, StringComparison.Ordinal);
                            string btnLabel = string.IsNullOrWhiteSpace(sib.costumeDisplayName) ? sib.displayName : sib.costumeDisplayName;
                            SandboxUiStyle.CreateButton(row, _font, btnLabel, () =>
                            {
                                _callbacks.OnFocusBayEntity?.Invoke(sibId);
                            }, out var bg, out var lbl, 10);
                            SandboxUiStyle.SetButtonVisualState(bg, lbl, active: isSelf);
                        }
                    }
                }
            }
            else if (isMon)
            {
                string ownerLabel = ResolvePersonaName(monEntry.affiliatedPersonaId);
                AddInfoLine("Owner", $"归属主播: {ownerLabel} ({(string.IsNullOrWhiteSpace(monEntry.affiliatedPersonaId) ? "WILD" : monEntry.affiliatedPersonaId)})", SandboxUiStyle.ButtonText, 9, 20f);
                string bossTag = monEntry.isBoss ? "Boss 精英" : "普通形态";
                AddInfoLine("Species", $"物种组: {monEntry.speciesDisplayName} ({monEntry.variantCode}) · {bossTag} · 缩放 {monEntry.defaultScale:0.##}x", SandboxUiStyle.ButtonText, 10, 20f);
                if (bay != null)
                    AddInfoLine("GridBay", $"展位网格: Zone 2 · 列{bay.columnIndex:00}-行{bay.rowIndex:00} ({bay.columnGroupLabel})", SandboxUiStyle.MutedText, 10, 18f);

                AddTagsBlock(monEntry.tags);
            }
        }

        private Text AddInfoLine(string name, string text, Color color, int fontSize, float height)
        {
            var rt = SandboxUiStyle.CreateRect(name, _content);
            rt.sizeDelta = new Vector2(0f, height);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            var lbl = SandboxUiStyle.CreateLabel(rt, _font, text, fontSize, TextAnchor.MiddleLeft, color);
            lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
            lbl.verticalOverflow = VerticalWrapMode.Overflow;
            return lbl;
        }

        private void AddTagsBlock(string[] tags)
        {
            if (tags == null || tags.Length == 0)
                return;
            string joined = "#" + string.Join("  #", tags);
            AddInfoLine("Tags", $"标签: {joined}", new Color(0.76f, 0.84f, 0.90f), 9, 28f);
        }

        private string ResolveWeaponName(string weaponId)
        {
            if (_db != null && !string.IsNullOrWhiteSpace(weaponId) && _db.TryGetWeapon(weaponId, out var w))
                return w.isPlaceholder ? $"{w.displayName} (占位)" : w.displayName;
            return "通用占位";
        }

        private string ResolvePersonaName(string personaId)
        {
            if (_db == null || string.IsNullOrWhiteSpace(personaId))
                return "野生怪物";
            _charScratch.Clear();
            _db.GetCharactersByPersona(personaId, _charScratch);
            return _charScratch.Count > 0 ? _charScratch[0].displayName : personaId;
        }

        private string ResolvePrimaryCharacterIdForPersona(string personaId)
        {
            if (_db == null || string.IsNullOrWhiteSpace(personaId))
                return string.Empty;
            _charScratch.Clear();
            _db.GetCharactersByPersona(personaId, _charScratch);
            return _charScratch.Count > 0 ? _charScratch[0].entityId : string.Empty;
        }
    }
}
