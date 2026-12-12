using System;
using System.Collections.Generic;
using Chu2uDungeon.Persistence;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Owns Zone 5 Free Sandbox lifecycle: spawning/removing SandboxActorAgents, managing SandboxSpaceGrid,
    /// reference grid rendering, and delegating layout save/load/import/export to Chu2uDungeon.Persistence.
    /// </summary>
    public sealed class SandboxWorldController : MonoBehaviour, ISandboxSocialQuery
    {
        public const int SoftActorLimit = 60;

        [Header("Catalog & Scene Wiring")]
        public SandboxActorCatalog catalog;
        public PixelCameraDirector director;
        public Transform actorsRoot;
        public GameObject gridOverlayObject;
        public MeshRenderer gridOverlayRenderer;
        public TextAsset[] builtInPresets = Array.Empty<TextAsset>();

        private readonly SandboxSpaceGrid _grid = new SandboxSpaceGrid();
        private readonly List<SandboxActorAgent> _agents = new List<SandboxActorAgent>();
        private readonly List<(Vector2 pos, float radius)> _occupancyScratch = new List<(Vector2, float)>();

        private SaveRepository<SandboxLayoutDtoV1> _saveRepository;
        private SandboxActorAgent _selectedAgent;
        private SandboxGridSnapMode _snapMode = SandboxGridSnapMode.HalfMeter;
        private bool _showGridLines = true;
        private int _currentFps = ActorAnimationClock.DefaultFps;
        private int _nextInstanceNumber = 1;
        private Texture2D _proceduralGridTexture;
        private Material _proceduralGridMaterial;

        public event Action OnWorldChanged;
        public event Action<SandboxActorAgent> OnSelectionChanged;
        public event Action<string, bool> OnStatusNotification; // (message, isWarning)

        public SandboxSpaceGrid SpaceGrid => _grid;
        public IReadOnlyList<SandboxActorAgent> Agents => _agents;
        public SandboxActorAgent SelectedAgent => _selectedAgent;
        public SandboxGridSnapMode SnapMode => _snapMode;
        public bool ShowGridLines => _showGridLines;
        public int ActorCount => _agents.Count;
        public Vector3 ZoneOrigin => transform.position;
        public string LastStatusMessage { get; private set; } = string.Empty;
        public bool LastStatusIsWarning { get; private set; }

        private void Awake()
        {
            EnsureActorsRoot();
            EnsureGridVisual();
            ApplyGridVisualState();
        }

        private void OnDestroy()
        {
            if (_proceduralGridMaterial != null) Destroy(_proceduralGridMaterial);
            if (_proceduralGridTexture != null) Destroy(_proceduralGridTexture);
        }

        public void SetClockFps(int fps)
        {
            _currentFps = fps;
            for (int i = 0; i < _agents.Count; i++)
            {
                if (_agents[i] != null)
                    _agents[i].SetClockFps(fps);
            }
        }

        public void SetSnapMode(SandboxGridSnapMode mode)
        {
            _snapMode = mode;
            ApplyGridVisualState();
            OnWorldChanged?.Invoke();
        }

        public void CycleSnapMode()
        {
            int next = ((int)_snapMode + 1) % 3;
            SetSnapMode((SandboxGridSnapMode)next);
        }

        public void SetShowGridLines(bool show)
        {
            _showGridLines = show;
            ApplyGridVisualState();
            OnWorldChanged?.Invoke();
        }

        public Vector2 SnapAndClampForDrag(Vector2 localXZ)
        {
            return SandboxSpaceGrid.SnapAndClampLocalXZ(localXZ, _snapMode);
        }

        public SandboxActorAgent SpawnActorNearFocus(string actorId, bool selectAfterSpawn = true)
        {
            Vector2 desired = Vector2.zero;
            if (director != null)
            {
                Vector2 focusLocal = SandboxSpaceGrid.WorldToLocalXZ(director.Focus, ZoneOrigin);
                desired = SandboxSpaceGrid.ClampLocalXZ(focusLocal, 0.5f);
            }
            return SpawnActor(actorId, desired, findNearestFreeSlot: true, selectAfterSpawn: selectAfterSpawn);
        }

        public SandboxActorAgent SpawnActor(
            string actorId,
            Vector2 desiredLocalXZ,
            bool findNearestFreeSlot = true,
            bool selectAfterSpawn = true,
            SandboxActorState explicitState = null)
        {
            if (catalog == null || !catalog.TryGetDefinition(actorId, out SandboxActorDefinition def) || def.prefab == null)
            {
                PublishStatus($"未找到角色定义: {actorId}", isWarning: true);
                return null;
            }

            EnsureActorsRoot();
            Vector2 spawnXZ = desiredLocalXZ;
            if (findNearestFreeSlot)
            {
                CollectOccupiedPositions(excludeAgent: null);
                spawnXZ = _grid.FindNearestFreeSpot(desiredLocalXZ, def.footprintRadius, _occupancyScratch, _snapMode);
            }
            else
            {
                spawnXZ = SandboxSpaceGrid.ClampLocalXZ(desiredLocalXZ, def.footprintRadius);
            }

            bool isFreshSpawn = explicitState == null;
            SandboxActorState state = explicitState ?? new SandboxActorState
            {
                instanceId = AllocateUniqueInstanceId(),
                actorId = def.actorId,
                localPosition = spawnXZ,
                facingStep16 = 8, // 180 deg faces standard ExploreOblique front-camera cleanly
                scale = Mathf.Clamp(def.defaultScale > 0f ? def.defaultScale : 1.0f, 0.5f, 2.0f),
                animIndex = 0,
                loopAnim = true,
                paused = false,
                playbackSpeed = 1.0f,
                expressionIndex = -1,
                emotionBubbleId = -1,
                additiveOverlayId = 0,
                showRightHandProp = true,
                showOverheadItem = false,
                castTargetSide = 0,
                brainModeId = "manual"
            };
            state.localPosition = spawnXZ;
            if (string.IsNullOrWhiteSpace(state.instanceId))
                state.instanceId = AllocateUniqueInstanceId();

            var agentGo = new GameObject($"Sandbox_{def.actorId}_{state.instanceId}");
            agentGo.transform.SetParent(actorsRoot, false);
            var agent = agentGo.AddComponent<SandboxActorAgent>();
            agent.Initialize(
                this,
                def,
                state,
                catalog.emotionBubbleMaterial,
                _currentFps,
                this,
                seedDefaultsFromRig: isFreshSpawn);

            _agents.Add(agent);
            if (_agents.Count >= SoftActorLimit)
            {
                PublishStatus($"当前场地已有 {_agents.Count} 个实体（建议不超过 {SoftActorLimit} 以保障流畅帧率）", isWarning: true);
            }

            if (selectAfterSpawn)
                SelectAgent(agent);

            OnWorldChanged?.Invoke();
            return agent;
        }

        public SandboxActorAgent DuplicateAgent(SandboxActorAgent source)
        {
            if (source == null || source.State == null)
                return null;

            SandboxActorState cloned = source.State.Clone(AllocateUniqueInstanceId());
            return SpawnActor(
                cloned.actorId,
                source.State.localPosition + new Vector2(0.8f, 0f),
                findNearestFreeSlot: true,
                selectAfterSpawn: true,
                explicitState: cloned);
        }

        public bool ReplaceAgentVariant(SandboxActorAgent agent, string targetActorId)
        {
            if (agent == null || catalog == null)
                return false;
            if (!catalog.TryGetDefinition(targetActorId, out SandboxActorDefinition newDef) || newDef.prefab == null)
                return false;

            agent.ReplaceVariant(newDef, catalog.emotionBubbleMaterial);
            OnWorldChanged?.Invoke();
            return true;
        }

        public void DeleteAgent(SandboxActorAgent agent)
        {
            if (agent == null)
                return;

            if (_selectedAgent == agent)
                SelectAgent(null);

            _agents.Remove(agent);
            if (Application.isPlaying)
                Destroy(agent.gameObject);
            else
                DestroyImmediate(agent.gameObject);

            OnWorldChanged?.Invoke();
        }

        public void ClearAllActors()
        {
            SelectAgent(null);
            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                SandboxActorAgent a = _agents[i];
                if (a != null)
                {
                    if (Application.isPlaying) Destroy(a.gameObject);
                    else DestroyImmediate(a.gameObject);
                }
            }
            _agents.Clear();
            OnWorldChanged?.Invoke();
        }

        public void SelectAgent(SandboxActorAgent agent)
        {
            if (_selectedAgent == agent)
                return;

            if (_selectedAgent != null)
                _selectedAgent.SetSelected(false);

            _selectedAgent = agent;
            if (_selectedAgent != null)
                _selectedAgent.SetSelected(true);

            OnSelectionChanged?.Invoke(_selectedAgent);
        }

        public void FocusCameraOnAgent(SandboxActorAgent agent)
        {
            if (director == null || agent == null)
                return;
            Vector3 worldPos = agent.transform.position;
            director.focus = new Vector3(worldPos.x, 0.35f, worldPos.z);
        }

        public void NotifyAgentStateEdited(SandboxActorAgent agent)
        {
            OnWorldChanged?.Invoke();
        }

        // =========================================================================
        // Persistence Integration (Save / Load / Built-in Presets / Portable JSON)
        // =========================================================================

        public void OverrideSaveRepositoryForTests(SaveRepository<SandboxLayoutDtoV1> customRepo)
        {
            _saveRepository = customRepo;
        }

        public SaveRepository<SandboxLayoutDtoV1> GetSaveRepository()
        {
            if (_saveRepository != null)
                return _saveRepository;

            ISaveStorageBackend storage = SavePaths.CreateDefaultSandboxLayoutStorage();
            var pipeline = new SaveMigrationPipeline(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion);
            var validator = new SandboxLayoutValidator(
                actorId => catalog != null && catalog.ContainsActorId(actorId));

            _saveRepository = new SaveRepository<SandboxLayoutDtoV1>(
                SandboxSaveFormats.LayoutFormatId,
                SandboxSaveFormats.CurrentLayoutSchemaVersion,
                storage,
                pipeline,
                validator);
            return _saveRepository;
        }

        public SandboxLayoutDtoV1 ExportCurrentLayoutDto(string layoutName)
        {
            var dto = new SandboxLayoutDtoV1
            {
                layoutName = string.IsNullOrWhiteSpace(layoutName) ? "Sandbox_Layout" : layoutName.Trim(),
                gridSnapMode = (int)_snapMode,
                showGridLines = _showGridLines,
                camera = new SandboxCameraBookmarkDto()
            };

            if (director != null)
            {
                Vector2 focusLocal = SandboxSpaceGrid.WorldToLocalXZ(director.Focus, ZoneOrigin);
                dto.camera = new SandboxCameraBookmarkDto
                {
                    hasValue = true,
                    focusLocalX = focusLocal.x,
                    focusLocalZ = focusLocal.y,
                    yawDegrees = director.CurrentYawDegrees,
                    tiltPresetIndex = (int)director.angle,
                    zoom = director.TargetZoom
                };
            }

            for (int i = 0; i < _agents.Count; i++)
            {
                SandboxActorAgent a = _agents[i];
                if (a != null)
                    dto.actors.Add(a.ExportDto());
            }

            return dto;
        }

        public SaveWriteResult SaveUserLayout(string userLabel, out string resolvedSlotKey)
        {
            resolvedSlotKey = SaveSlotKeyValidator.SanitizeToSlotKey(userLabel, "layout");
            SandboxLayoutDtoV1 dto = ExportCurrentLayoutDto(userLabel);
            SaveWriteResult res = GetSaveRepository().Save(resolvedSlotKey, dto);
            if (res.Success)
                PublishStatus($"已保存布景「{dto.layoutName}」（槽位 {resolvedSlotKey}，{_agents.Count} 个角色）", isWarning: false);
            else
                PublishStatus($"保存失败: {res.ErrorMessage}", isWarning: true);
            return res;
        }

        public SaveLoadResult<SandboxLayoutDtoV1> LoadUserLayout(string slotKey)
        {
            SaveLoadResult<SandboxLayoutDtoV1> result = GetSaveRepository().Load(slotKey);
            ApplyLoadResult(result, $"槽位 {slotKey}");
            return result;
        }

        public SaveLoadResult<SandboxLayoutDtoV1> LoadBuiltInPreset(int presetIndex)
        {
            if (builtInPresets == null || presetIndex < 0 || presetIndex >= builtInPresets.Length || builtInPresets[presetIndex] == null)
            {
                var log = new SaveDiagnosticLog();
                log.AddError("PresetNotFound", "Built-in preset is missing.");
                PublishStatus("内置预设不存在", isWarning: true);
                return SaveLoadResult<SandboxLayoutDtoV1>.NotFound(log);
            }

            SaveLoadResult<SandboxLayoutDtoV1> result = GetSaveRepository().LoadFromRawEnvelopeJson(builtInPresets[presetIndex].text);
            ApplyLoadResult(result, $"内置预设「{builtInPresets[presetIndex].name}」");
            return result;
        }

        public string ExportPortableJson(string layoutName = "Portable_Sandbox_Layout")
        {
            return GetSaveRepository().ExportPortableJson(ExportCurrentLayoutDto(layoutName));
        }

        public SaveLoadResult<SandboxLayoutDtoV1> ImportPortableJson(string rawJson)
        {
            SaveLoadResult<SandboxLayoutDtoV1> result = GetSaveRepository().LoadFromRawEnvelopeJson(rawJson);
            ApplyLoadResult(result, "导入 JSON");
            return result;
        }

        public IReadOnlyList<string> ListUserLayoutSlots()
        {
            return GetSaveRepository().ListSlotKeys();
        }

        public bool DeleteUserLayoutSlot(string slotKey)
        {
            bool deleted = GetSaveRepository().Delete(slotKey, includeBackup: true);
            if (deleted)
                PublishStatus($"已删除布景槽位: {slotKey}", isWarning: false);
            return deleted;
        }

        private void ApplyLoadResult(SaveLoadResult<SandboxLayoutDtoV1> result, string sourceLabel)
        {
            if (result == null || !result.IsSuccess || result.Value == null)
            {
                string err = result?.Diagnostics?.BuildSummary(SaveDiagnosticSeverity.Error) ?? "Unknown error";
                PublishStatus($"读取{sourceLabel}失败 ({result?.Status}): {err}", isWarning: true);
                return;
            }

            ApplyLayoutDto(result.Value);

            if (result.Status == SaveLoadStatus.RecoveredFromBackup)
            {
                PublishStatus($"主档已隔离，已从 .bak 自动恢复「{result.Value.layoutName}」", isWarning: true);
            }
            else if (result.HasWarnings)
            {
                string warnSummary = result.Diagnostics.BuildSummary(SaveDiagnosticSeverity.Warning);
                PublishStatus($"已加载「{result.Value.layoutName}」(含降级提示): {warnSummary}", isWarning: true);
            }
            else
            {
                PublishStatus($"已加载「{result.Value.layoutName}」（{result.Value.actors.Count} 个角色）", isWarning: false);
            }
        }

        public void ApplyLayoutDto(SandboxLayoutDtoV1 dto)
        {
            if (dto == null)
                return;

            ClearAllActors();
            SetSnapMode((SandboxGridSnapMode)Mathf.Clamp(dto.gridSnapMode, 0, 2));
            SetShowGridLines(dto.showGridLines);

            if (dto.actors != null)
            {
                for (int i = 0; i < dto.actors.Count; i++)
                {
                    SandboxActorRecordDto rec = dto.actors[i];
                    if (rec == null)
                        continue;

                    SandboxActorState state = SandboxActorState.FromDto(rec);
                    SpawnActor(
                        state.actorId,
                        state.localPosition,
                        findNearestFreeSlot: false,
                        selectAfterSpawn: false,
                        explicitState: state);
                }
            }

            if (director != null && dto.camera != null && dto.camera.hasValue)
            {
                Vector3 focusWorld = SandboxSpaceGrid.LocalXZToWorld(
                    new Vector2(dto.camera.focusLocalX, dto.camera.focusLocalZ),
                    ZoneOrigin,
                    0.35f);
                director.focus = focusWorld;
                director.SetYawDegrees(dto.camera.yawDegrees);
                director.angle = (PixelCameraAnglePreset)Mathf.Clamp(dto.camera.tiltPresetIndex, 0, 3);
                director.SetZoom(Mathf.Clamp(dto.camera.zoom, PixelGrid.MinZoom, PixelGrid.MaxZoom), instant: true);
            }

            OnWorldChanged?.Invoke();
        }

        // =========================================================================
        // ISandboxSocialQuery (Phase 2 Ready)
        // =========================================================================

        public SandboxActorAgent FindNearestActor(SandboxActorAgent self, float maxRadius)
        {
            if (self == null) return null;
            float maxSq = maxRadius * maxRadius;
            SandboxActorAgent best = null;
            float bestSq = float.MaxValue;
            Vector2 selfPos = self.State.localPosition;

            for (int i = 0; i < _agents.Count; i++)
            {
                SandboxActorAgent other = _agents[i];
                if (other == null || other == self) continue;
                float sq = (other.State.localPosition - selfPos).sqrMagnitude;
                if (sq <= maxSq && sq < bestSq)
                {
                    bestSq = sq;
                    best = other;
                }
            }
            return best;
        }

        public SandboxActorAgent FindAffiliatedStreamer(SandboxActorAgent fanAgent)
        {
            var fan = fanAgent?.Definition;
            if (fan == null || fan.category != SandboxActorCategory.Fan)
                return null;

            for (int i = 0; i < _agents.Count; i++)
            {
                SandboxActorAgent candidate = _agents[i];
                if (candidate == null || candidate.Definition == null ||
                    candidate.Definition.category == SandboxActorCategory.Fan)
                    continue;

                // Any costume of the same streamer qualifies. Older catalogs only carry an actor ID.
                if (!string.IsNullOrEmpty(fan.personaId)
                    ? string.Equals(candidate.Definition.personaId, fan.personaId, StringComparison.Ordinal)
                    : candidate.Definition.MatchesId(fan.affiliatedStreamerId))
                    return candidate;
            }
            return null;
        }

        public SandboxPoiSlot FindAvailablePoi(Vector2 fromLocalXZ, SandboxPoiRole preferredRole)
        {
            return null; // Phase 2 furniture/POI registry hook
        }

        // =========================================================================
        // Internals & Grid Visual
        // =========================================================================

        private void EnsureActorsRoot()
        {
            if (actorsRoot != null)
                return;
            Transform existing = transform.Find("Actors");
            if (existing != null)
            {
                actorsRoot = existing;
                return;
            }
            var go = new GameObject("Actors");
            go.transform.SetParent(transform, false);
            actorsRoot = go.transform;
        }

        private void EnsureGridVisual()
        {
            if (gridOverlayRenderer == null && gridOverlayObject != null)
                gridOverlayRenderer = gridOverlayObject.GetComponent<MeshRenderer>();

            if (gridOverlayRenderer == null)
                return;

            if (_proceduralGridTexture == null)
                _proceduralGridTexture = BuildGridTileTexture(32);

            if (_proceduralGridMaterial == null)
            {
                Shader shader = Shader.Find("Chu2u/PixelDecalTransparent");
                if (shader == null)
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                _proceduralGridMaterial = new Material(shader) { name = "M_SandboxGridOverlay_Runtime" };
                if (_proceduralGridMaterial.HasProperty("_BaseMap"))
                    _proceduralGridMaterial.SetTexture("_BaseMap", _proceduralGridTexture);
                else
                    _proceduralGridMaterial.mainTexture = _proceduralGridTexture;

                if (_proceduralGridMaterial.HasProperty("_BaseColor"))
                    _proceduralGridMaterial.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.55f));
                if (_proceduralGridMaterial.HasProperty("_Visibility"))
                    _proceduralGridMaterial.SetFloat("_Visibility", 1f);
                if (_proceduralGridMaterial.HasProperty("_EnableSphereDither"))
                    _proceduralGridMaterial.SetFloat("_EnableSphereDither", 0f);
                if (_proceduralGridMaterial.HasProperty("_DitherFade"))
                    _proceduralGridMaterial.SetFloat("_DitherFade", 1f);
            }

            gridOverlayRenderer.sharedMaterial = _proceduralGridMaterial;
        }

        private void ApplyGridVisualState()
        {
            if (gridOverlayObject != null && gridOverlayObject.activeSelf != _showGridLines)
                gridOverlayObject.SetActive(_showGridLines);

            if (_proceduralGridMaterial != null && _proceduralGridMaterial.HasProperty("_BaseMap"))
            {
                float tiles = _snapMode == SandboxGridSnapMode.HalfMeter ? 40f : 20f;
                _proceduralGridMaterial.SetTextureScale("_BaseMap", new Vector2(tiles, tiles));
            }
        }

        private void CollectOccupiedPositions(SandboxActorAgent excludeAgent)
        {
            _occupancyScratch.Clear();
            for (int i = 0; i < _agents.Count; i++)
            {
                SandboxActorAgent a = _agents[i];
                if (a == null || a == excludeAgent) continue;
                float radius = a.Definition != null ? a.Definition.footprintRadius : 0.35f;
                _occupancyScratch.Add((a.State.localPosition, radius * Mathf.Max(1f, a.State.scale)));
            }
        }

        private string AllocateUniqueInstanceId()
        {
            while (true)
            {
                string id = $"sb_{_nextInstanceNumber++:D4}_{Guid.NewGuid().ToString("N").Substring(0, 4)}";
                bool used = false;
                for (int i = 0; i < _agents.Count; i++)
                {
                    if (_agents[i] != null && string.Equals(_agents[i].InstanceId, id, StringComparison.Ordinal))
                    {
                        used = true;
                        break;
                    }
                }
                if (!used)
                    return id;
            }
        }

        private void PublishStatus(string message, bool isWarning)
        {
            LastStatusMessage = message ?? string.Empty;
            LastStatusIsWarning = isWarning;
            OnStatusNotification?.Invoke(LastStatusMessage, isWarning);
        }

        private static Texture2D BuildGridTileTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Tex_SandboxGridTile",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 line = new Color32(130, 140, 156, 115);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    pixels[y * size + x] = (x == 0 || y == 0) ? line : clear;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
