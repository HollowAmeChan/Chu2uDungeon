using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Minimal gray-frame floating & draggable inspector popup shown when clicking a SandboxActorAgent.
    /// Exposes position, 16-dir facing, scale, hot variant swap, animations, expressions, emotion bubbles,
    /// FriendsWine 120 BPM overlay, props/special toggles, and Phase 2 AI placeholder slots.
    /// </summary>
    public sealed class SandboxActorInspectorPopup
    {
        private static readonly float[] ScalePresets = { 0.6f, 0.8f, 1.0f, 1.25f, 1.6f };

        private readonly SandboxWorldController _world;
        private readonly Font _font;
        private readonly List<Action> _refreshActions = new List<Action>();
        private readonly List<SandboxActorDefinition> _variantScratch = new List<SandboxActorDefinition>();

        private RectTransform _root;
        private RectTransform _content;
        private UnityEngine.UI.Text _titleLabel;
        private UnityEngine.UI.Text _idMetaLabel;
        private UnityEngine.UI.Text _coordLabel;
        private UnityEngine.UI.Text _facingLabel;
        private SandboxActorAgent _boundAgent;
        private string _builtForActorId;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public SandboxActorInspectorPopup(RectTransform canvasRect, Font font, SandboxWorldController world)
        {
            _font = font;
            _world = world;
            BuildShell(canvasRect);
        }

        public void ApplyResponsiveLayout(PixelResponsiveLayoutMode mode, Vector2 canvasSize, float topInset, float bottomInset)
        {
            if (_root == null) return;
            if (mode == PixelResponsiveLayoutMode.Desktop)
            {
                _root.anchorMin = new Vector2(1f, 1f);
                _root.anchorMax = new Vector2(1f, 1f);
                _root.pivot = new Vector2(1f, 1f);
                _root.anchoredPosition = new Vector2(-8f, -110f);
                _root.sizeDelta = new Vector2(316f, Mathf.Min(540f, Mathf.Max(260f, canvasSize.y - 122f)));
            }
            else if (mode == PixelResponsiveLayoutMode.MobilePortrait)
            {
                float h = Mathf.Clamp(canvasSize.y * 0.46f, 220f, Mathf.Max(220f, canvasSize.y - topInset - bottomInset - 72f));
                _root.anchorMin = new Vector2(0f, 0f);
                _root.anchorMax = new Vector2(1f, 0f);
                _root.pivot = new Vector2(0.5f, 0f);
                _root.anchoredPosition = new Vector2(0f, bottomInset + 6f);
                _root.sizeDelta = new Vector2(-12f, h);
            }
            else
            {
                float w = Mathf.Clamp(canvasSize.x * 0.38f, 260f, 320f);
                float h = Mathf.Max(180f, canvasSize.y - topInset - bottomInset - 14f);
                _root.anchorMin = new Vector2(1f, 1f);
                _root.anchorMax = new Vector2(1f, 1f);
                _root.pivot = new Vector2(1f, 1f);
                _root.anchoredPosition = new Vector2(-6f, -(topInset + 6f));
                _root.sizeDelta = new Vector2(w, h);
            }
        }

        public void BindAgent(SandboxActorAgent agent)
        {
            _boundAgent = agent;
            if (_boundAgent == null || _boundAgent.State == null)
            {
                if (_root != null)
                    _root.gameObject.SetActive(false);
                _builtForActorId = null;
                return;
            }

            if (_root != null && !_root.gameObject.activeSelf)
                _root.gameObject.SetActive(true);

            if (!string.Equals(_builtForActorId, _boundAgent.ActorId, StringComparison.Ordinal))
            {
                RebuildBodyForAgent(_boundAgent);
                _builtForActorId = _boundAgent.ActorId;
            }

            RefreshValues();
        }

        public void RefreshValues()
        {
            if (_boundAgent == null || _boundAgent.State == null || !IsOpen)
                return;

            SandboxActorState s = _boundAgent.State;
            SandboxActorDefinition def = _boundAgent.Definition;
            if (_titleLabel != null)
            {
                string cat = def != null && !string.IsNullOrWhiteSpace(def.projectGroupLabel)
                    ? def.projectGroupLabel
                    : (def != null ? SandboxActorCatalog.GetCategoryLabel(def.category) : "实体");
                string name = def != null ? def.displayName : s.actorId;
                _titleLabel.text = $"[{cat}] {name}";
            }
            if (_idMetaLabel != null)
            {
                string idStr = def != null ? def.actorId : s.actorId;
                string projStr = def != null && !string.IsNullOrWhiteSpace(def.displayProjectLabel)
                    ? $" · {def.displayProjectLabel}"
                    : string.Empty;
                _idMetaLabel.text = $"ID: {idStr}{projStr}";
            }
            if (_coordLabel != null)
                _coordLabel.text = $"坐标 X:{s.localPosition.x:0.00}m  Z:{s.localPosition.y:0.00}m";
            if (_facingLabel != null)
                _facingLabel.text = $"{s.facingStep16 * 22.5f:0.#}° ({s.facingStep16}/16)";

            for (int i = 0; i < _refreshActions.Count; i++)
                _refreshActions[i]?.Invoke();
        }

        private void BuildShell(RectTransform canvasRect)
        {
            _root = SandboxUiStyle.CreateRect("SandboxActorInspectorPopup", canvasRect);
            _root.anchorMin = new Vector2(1f, 1f);
            _root.anchorMax = new Vector2(1f, 1f);
            _root.pivot = new Vector2(1f, 1f);
            _root.anchoredPosition = new Vector2(-8f, -110f);
            _root.sizeDelta = new Vector2(316f, 540f);
            SandboxUiStyle.AddPanelBackground(_root, SandboxUiStyle.WindowBg, withBorder: true, raycastTarget: true);

            // Draggable Header Bar
            var header = SandboxUiStyle.CreateRect("DragHeader", _root);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, -4f);
            header.sizeDelta = new Vector2(-8f, 24f);
            SandboxUiStyle.AddPanelBackground(header, SandboxUiStyle.CardBg, withBorder: true, raycastTarget: true);
            var dragger = header.gameObject.AddComponent<SandboxDraggablePanel>();
            dragger.targetPanel = _root;
            dragger.boundsContainer = canvasRect;

            var hlg = header.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(4, 3, 2, 2);
            hlg.spacing = 3f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            var titleBox = SandboxUiStyle.CreateRect("TitleBox", header);
            titleBox.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            _titleLabel = SandboxUiStyle.CreateLabel(titleBox, _font, "角色状态", 11, TextAnchor.MiddleLeft);

            SandboxUiStyle.CreateButton(header, _font, "复制", () => { if (_boundAgent != null) _world?.DuplicateAgent(_boundAgent); }, out _, out _, 10, 34f);
            SandboxUiStyle.CreateButton(header, _font, "聚焦", () => { if (_boundAgent != null) _world?.FocusCameraOnAgent(_boundAgent); }, out _, out _, 10, 34f);
            SandboxUiStyle.CreateButton(header, _font, "删除", () => { if (_boundAgent != null) _world?.DeleteAgent(_boundAgent); }, out var delBg, out var delLbl, 10, 34f);
            SandboxUiStyle.SetButtonVisualState(delBg, delLbl, active: false, danger: true);
            SandboxUiStyle.CreateButton(header, _font, "×", () => _world?.SelectAgent(null), out _, out _, 10, 22f);

            // Scrollable Body
            var scrollRt = SandboxUiStyle.CreateVerticalScrollView(_root, out _, out _content, SandboxUiStyle.WindowBg);
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(4f, 4f);
            scrollRt.offsetMax = new Vector2(-4f, -32f);

            _root.gameObject.SetActive(false);
        }

        private void RebuildBodyForAgent(SandboxActorAgent agent)
        {
            _refreshActions.Clear();
            if (_content == null) return;
            for (int i = _content.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_content.GetChild(i).gameObject);

            ISandboxRigAdapter adapter = agent.RigAdapter;
            SandboxActorDefinition def = agent.Definition;

            // 1. Identity, Space, Facing & Scale
            var idRt = SandboxUiStyle.CreateRect("EntityIdMetaLabel", _content);
            idRt.sizeDelta = new Vector2(0f, 17f);
            idRt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 17f;
            _idMetaLabel = SandboxUiStyle.CreateLabel(idRt, _font, "ID: -", 9, TextAnchor.MiddleLeft, new Color(0.62f, 0.90f, 0.82f));

            SandboxUiStyle.CreateSectionHeader(_content, _font, "空间位姿、16向朝向与体型缩放");
            var coordRt = SandboxUiStyle.CreateRect("CoordLabel", _content);
            coordRt.sizeDelta = new Vector2(0f, 18f);
            coordRt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 18f;
            _coordLabel = SandboxUiStyle.CreateLabel(coordRt, _font, "坐标 X:0.00m Z:0.00m", 10, TextAnchor.MiddleLeft, SandboxUiStyle.MutedText);

            var facingRow = SandboxUiStyle.CreateRow(_content, "FacingRow", 21f);
            SandboxUiStyle.CreateButton(facingRow, _font, "< -22.5°", () => RotateAgent(-1), out _, out _, 10, 56f);
            var fBox = SandboxUiStyle.CreateRect("FacingBox", facingRow);
            fBox.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            _facingLabel = SandboxUiStyle.CreateLabel(fBox, _font, "180° (8/16)", 10, TextAnchor.MiddleCenter);
            SandboxUiStyle.CreateButton(facingRow, _font, "+22.5° >", () => RotateAgent(1), out _, out _, 10, 56f);

            var quickDirRow = SandboxUiStyle.CreateRow(_content, "QuickDirRow", 20f);
            SandboxUiStyle.CreateButton(quickDirRow, _font, "面朝", FaceTowardCamera, out _, out _, 10);
            (string lbl, int step)[] cardinals = { ("北(0)", 0), ("东(4)", 4), ("南(8)", 8), ("西(12)", 12) };
            for (int i = 0; i < cardinals.Length; i++)
            {
                int s = cardinals[i].step;
                AddStateButton(quickDirRow, cardinals[i].lbl, () => SetFacing(s),
                    () => _boundAgent != null && _boundAgent.State.facingStep16 == s, 10);
            }

            var scaleRow = SandboxUiStyle.CreateRow(_content, "ScaleRow", 20f);
            for (int i = 0; i < ScalePresets.Length; i++)
            {
                float sc = ScalePresets[i];
                AddStateButton(scaleRow, $"{sc:0.##}x", () => SetScale(sc),
                    () => _boundAgent != null && Mathf.Abs(_boundAgent.State.scale - sc) < 0.03f, 10);
            }

            // 2. Sibling Costume / Species Variant Hot-Swap (supports personaId for Characters AND speciesGroupId for Fans!)
            if (def != null && _world != null && _world.catalog != null)
            {
                string siblingKey = def.category != SandboxActorCategory.Fan && !string.IsNullOrWhiteSpace(def.personaId)
                    ? def.personaId
                    : def.speciesGroupId;
                if (!string.IsNullOrWhiteSpace(siblingKey))
                {
                    _world.catalog.GetVariantSiblings(siblingKey, _variantScratch);
                    if (_variantScratch.Count > 1)
                    {
                        string swapHeader = def.category != SandboxActorCategory.Fan
                            ? $"同人物衣装热切换 ({_variantScratch.Count}套)"
                            : $"同物种变体热切换 ({def.speciesGroupId} · {_variantScratch.Count})";
                        SandboxUiStyle.CreateSectionHeader(_content, _font, swapHeader);
                        BuildWrappedGrid(_variantScratch.Count, 2, (idx, row) =>
                        {
                            SandboxActorDefinition v = _variantScratch[idx];
                            string targetId = v.actorId;
                            string btnTitle = def.category != SandboxActorCategory.Fan && !string.IsNullOrWhiteSpace(v.costumeDisplayName)
                                ? v.costumeDisplayName
                                : v.displayName;
                            AddStateButton(row, btnTitle, () => SwapVariant(targetId),
                                () => _boundAgent != null && string.Equals(_boundAgent.ActorId, targetId, StringComparison.Ordinal), 10);
                        });
                    }
                }
            }

            // 3. Animations / Motions
            if (adapter != null)
            {
                string[] animLabels = adapter.GetAnimLabels();
                string animTitle = adapter.IsChibi ? "人形动作库 (21 套)" : "粉丝专属动作集";
                SandboxUiStyle.CreateSectionHeader(_content, _font, animTitle);

                var playCtrlRow = SandboxUiStyle.CreateRow(_content, "PlayCtrl", 20f);
                if (adapter.SupportsLoopAndSpeed)
                {
                    AddStateButton(playCtrlRow, "循环", () => MutateState(s => s.loopAnim = !s.loopAnim),
                        () => _boundAgent != null && _boundAgent.State.loopAnim, 10);
                }
                AddStateButton(playCtrlRow, "暂停", () => MutateState(s => s.paused = !s.paused),
                    () => _boundAgent != null && _boundAgent.State.paused, 10);
                SandboxUiStyle.CreateButton(playCtrlRow, _font, "单步+", () =>
                {
                    if (_boundAgent == null) return;
                    _boundAgent.State.paused = true;
                    _boundAgent.ApplyStateChanges();
                    _boundAgent.RigAdapter?.StepSingleFrame(1);
                    RefreshValues();
                }, out _, out _, 10);

                if (adapter.SupportsLoopAndSpeed)
                {
                    float[] speeds = { 0.5f, 1.0f, 1.5f };
                    for (int i = 0; i < speeds.Length; i++)
                    {
                        float spd = speeds[i];
                        AddStateButton(playCtrlRow, $"{spd:0.#}x", () => MutateState(s => s.playbackSpeed = spd),
                            () => _boundAgent != null && Mathf.Abs(_boundAgent.State.playbackSpeed - spd) < 0.05f, 10);
                    }
                }

                BuildWrappedGrid(animLabels.Length, 2, (idx, row) =>
                {
                    AddStateButton(row, animLabels[idx], () => MutateState(s => s.animIndex = idx, forceAnimRestart: true),
                        () => _boundAgent != null && _boundAgent.State.animIndex == idx, 10);
                });

                // 4. Expressions
                string[] exprLabels = adapter.GetExpressionLabels();
                SandboxUiStyle.CreateSectionHeader(_content, _font, $"表情 ({exprLabels.Length} 槽位)");
                var exprAutoRow = SandboxUiStyle.CreateRow(_content, "ExprAuto", 20f);
                AddStateButton(exprAutoRow, "表情自动 / 默认 (-1)", () => MutateState(s => s.expressionIndex = -1),
                    () => _boundAgent != null && _boundAgent.State.expressionIndex < 0, 10);

                BuildWrappedGrid(exprLabels.Length, 4, (idx, row) =>
                {
                    AddStateButton(row, exprLabels[idx], () => MutateState(s => s.expressionIndex = idx),
                        () => _boundAgent != null && _boundAgent.State.expressionIndex == idx, 9);
                });
            }

            // 5. Emotion Bubbles (8 bubbles + Auto + Off)
            SandboxUiStyle.CreateSectionHeader(_content, _font, "头顶情绪泡泡 (主播与粉丝通用)");
            BuildWrappedGrid(PixelTheaterCatalog.BubbleNames.Length, 5, (idx, row) =>
            {
                int bVal = idx - 1;
                AddStateButton(row, PixelTheaterCatalog.BubbleNames[idx], () => MutateState(s => s.emotionBubbleId = bVal),
                    () => _boundAgent != null && _boundAgent.State.emotionBubbleId == bVal, 10);
            });

            // 6. Additive Overlay + Props / Species Toggles
            SandboxUiStyle.CreateSectionHeader(_content, _font, "叠加演出、武器道具与物种特化");
            var overlayRow = SandboxUiStyle.CreateRow(_content, "OverlayRow", 21f);
            AddStateButton(overlayRow, "朋友的酒 120 BPM",
                () => MutateState(s => s.additiveOverlayId = s.additiveOverlayId == 1 ? 0 : 1),
                () => _boundAgent != null && _boundAgent.State.additiveOverlayId == 1, 10);

            if (adapter != null && adapter.SupportsWeaponProps)
            {
                var propRow = SandboxUiStyle.CreateRow(_content, "PropRow", 20f);
                AddStateButton(propRow, "右手专武", () => MutateState(s => s.showRightHandProp = !s.showRightHandProp),
                    () => _boundAgent != null && _boundAgent.State.showRightHandProp, 10);
                AddStateButton(propRow, "头顶道具", () => MutateState(s => s.showOverheadItem = !s.showOverheadItem),
                    () => _boundAgent != null && _boundAgent.State.showOverheadItem, 10);

                var castRow = SandboxUiStyle.CreateRow(_content, "CastRow", 20f);
                AddStateButton(castRow, "施法:蓝", () => MutateState(s => s.castTargetSide = 0),
                    () => _boundAgent != null && _boundAgent.State.castTargetSide == 0, 10);
                AddStateButton(castRow, "施法:红", () => MutateState(s => s.castTargetSide = 1),
                    () => _boundAgent != null && _boundAgent.State.castTargetSide == 1, 10);
            }

            if (adapter != null && (adapter.HasSpecialToggleA || adapter.HasSpecialToggleB))
            {
                var specRow = SandboxUiStyle.CreateRow(_content, "SpecialRow", 20f);
                if (adapter.HasSpecialToggleA)
                {
                    AddStateButton(specRow, adapter.SpecialToggleALabel,
                        () => MutateState(s => s.specialToggleA = !s.specialToggleA),
                        () => _boundAgent != null && _boundAgent.State.specialToggleA, 10);
                }
                if (adapter.HasSpecialToggleB)
                {
                    AddStateButton(specRow, adapter.SpecialToggleBLabel,
                        () => MutateState(s => s.specialToggleB = !s.specialToggleB),
                        () => _boundAgent != null && _boundAgent.State.specialToggleB, 10);
                }
            }

            // 7. Phase 2 AI Behavior Placeholder Slot
            SandboxUiStyle.CreateSectionHeader(_content, _font, "行为大脑 (二期生活感 AI 预留)");
            string affText = (def != null && !string.IsNullOrEmpty(def.affiliatedStreamerId))
                ? $"  | 亲缘主播: {def.affiliatedStreamerId}"
                : string.Empty;
            var aiStatusRt = SandboxUiStyle.CreateRect("AiStatus", _content);
            aiStatusRt.sizeDelta = new Vector2(0f, 18f);
            aiStatusRt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 18f;
            SandboxUiStyle.CreateLabel(aiStatusRt, _font, $"当前: 手动摆拍 (manual){affText}", 10, TextAnchor.MiddleLeft, SandboxUiStyle.MutedText);

            var aiPlaceholderRow = SandboxUiStyle.CreateRow(_content, "AiPlaceholder", 20f);
            string[] phase2Modes = { "二期:漫游", "二期:跟随", "二期:社交", "二期:POI" };
            for (int i = 0; i < phase2Modes.Length; i++)
            {
                SandboxUiStyle.CreateButton(aiPlaceholderRow, _font, phase2Modes[i], null, out var dBg, out var dLbl, 9);
                SandboxUiStyle.SetButtonVisualState(dBg, dLbl, active: false, danger: false, disabled: true);
            }
        }

        private void BuildWrappedGrid(int totalCount, int cols, Action<int, RectTransform> populateCell)
        {
            int rows = (totalCount + cols - 1) / cols;
            for (int r = 0; r < rows; r++)
            {
                var row = SandboxUiStyle.CreateRow(_content, "GridRow_" + r, 20f);
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx < totalCount)
                        populateCell(idx, row);
                    else
                        SandboxUiStyle.CreateRect("Spacer", row);
                }
            }
        }

        private void AddStateButton(RectTransform row, string title, Action onClick, Func<bool> isActive, int fontSize)
        {
            SandboxUiStyle.CreateButton(row, _font, title, onClick, out var bg, out var lbl, fontSize);
            _refreshActions.Add(() => SandboxUiStyle.SetButtonVisualState(bg, lbl, isActive != null && isActive()));
        }

        private void MutateState(Action<SandboxActorState> mutator, bool forceAnimRestart = false)
        {
            if (_boundAgent == null || _boundAgent.State == null)
                return;
            mutator(_boundAgent.State);
            _boundAgent.ApplyStateChanges(forceAnimRestart: forceAnimRestart);
            _world?.NotifyAgentStateEdited(_boundAgent);
            RefreshValues();
        }

        private void RotateAgent(int deltaStep)
        {
            if (_boundAgent == null) return;
            _boundAgent.SetFacingStep16(_boundAgent.State.facingStep16 + deltaStep);
            _world?.NotifyAgentStateEdited(_boundAgent);
            RefreshValues();
        }

        private void SetFacing(int step16)
        {
            if (_boundAgent == null) return;
            _boundAgent.SetFacingStep16(step16);
            _world?.NotifyAgentStateEdited(_boundAgent);
            RefreshValues();
        }

        private void FaceTowardCamera()
        {
            if (_boundAgent == null || _world == null || _world.director == null)
                return;
            Camera cam = _world.director.WorldCamera;
            if (cam == null) return;

            Vector3 toCam = cam.transform.position - _boundAgent.transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude < 1e-4f) return;

            float yaw = Mathf.Atan2(toCam.x, toCam.z) * Mathf.Rad2Deg;
            int step = Mathf.RoundToInt(yaw / 22.5f);
            SetFacing(step);
        }

        private void SetScale(float scale)
        {
            if (_boundAgent == null) return;
            _boundAgent.SetScale(scale);
            _world?.NotifyAgentStateEdited(_boundAgent);
            RefreshValues();
        }

        private void SwapVariant(string targetActorId)
        {
            if (_boundAgent == null || _world == null)
                return;
            if (string.Equals(_boundAgent.ActorId, targetActorId, StringComparison.Ordinal))
                return;

            _world.ReplaceAgentVariant(_boundAgent, targetActorId);
            _builtForActorId = null;
            BindAgent(_boundAgent);
        }
    }
}
