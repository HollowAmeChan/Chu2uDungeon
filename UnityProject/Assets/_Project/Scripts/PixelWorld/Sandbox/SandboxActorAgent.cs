using Chu2uDungeon.Persistence;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    /// <summary>
    /// Unified entity shell wrapping any Streamer, SP Hidden, or Fan prefab inside Zone 5 Free Sandbox.
    /// Owns state, dual-track adapter, selection ring, pick collider, and Phase-2 interfaces.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class SandboxActorAgent : MonoBehaviour
    {
        private static Texture2D _sharedRingTexture;
        private static Material _sharedRingMaterial;

        private SandboxActorDefinition _definition;
        private SandboxActorState _state;
        private ISandboxRigAdapter _rigAdapter;
        private ISandboxLocomotion _locomotion;
        private ISandboxBrain _brain;
        private ISandboxToyReaction _toyReaction;
        private ISandboxSocialQuery _socialQuery;

        private Transform _overlayPivot;
        private Transform _bubbleAnchor;
        private GameObject _modelRoot;
        private GameObject _selectionRingGo;
        private CapsuleCollider _pickCollider;
        private int _currentFps = ActorAnimationClock.DefaultFps;
        private bool _isSelected;

        public SandboxActorDefinition Definition => _definition;
        public SandboxActorState State => _state;
        public ISandboxRigAdapter RigAdapter => _rigAdapter;
        public ISandboxLocomotion Locomotion => _locomotion;
        public ISandboxBrain Brain => _brain;
        public ISandboxToyReaction ToyReaction => _toyReaction;
        public Transform ModelRoot => _modelRoot != null ? _modelRoot.transform : null;
        public bool IsSelected => _isSelected;
        public string InstanceId => _state != null ? _state.instanceId : string.Empty;
        public string ActorId => _state != null ? _state.actorId : string.Empty;
        public SandboxWorldController OwnerWorld { get; private set; }

        public void Initialize(
            SandboxWorldController ownerWorld,
            SandboxActorDefinition definition,
            SandboxActorState initialState,
            Material emotionBubbleMaterial,
            int initialFps,
            ISandboxSocialQuery socialQuery = null,
            bool seedDefaultsFromRig = false)
        {
            OwnerWorld = ownerWorld;
            _definition = definition;
            _state = initialState ?? new SandboxActorState();
            _state.actorId = definition != null ? definition.actorId : _state.actorId;
            _currentFps = initialFps;
            _socialQuery = socialQuery;

            EnsureShellNodes();
            _locomotion = new TeleportSnapLocomotion(this);
            _brain = new ManualSandboxBrain();
            _toyReaction = new SandboxToyReactionDefault();

            BuildOrReplaceModel(definition, emotionBubbleMaterial, initialFps);
            if (seedDefaultsFromRig && _rigAdapter != null)
            {
                _state.specialToggleA = _rigAdapter.DefaultSpecialToggleA;
                _state.specialToggleB = _rigAdapter.DefaultSpecialToggleB;
            }
            ApplyTransformFromState(resetSprings: true);
            _rigAdapter?.ApplyState(_state, forceAnimRestart: true);
            SetSelected(false);
        }

        public void ReplaceVariant(SandboxActorDefinition newDefinition, Material emotionBubbleMaterial)
        {
            if (newDefinition == null || newDefinition.prefab == null)
                return;

            string previousActorId = _state != null ? _state.actorId : string.Empty;
            _definition = newDefinition;
            _state.actorId = newDefinition.actorId;

            BuildOrReplaceModel(newDefinition, emotionBubbleMaterial, _currentFps);
            if (_rigAdapter != null &&
                string.Equals(previousActorId, "CosmicCat_GhostWave", System.StringComparison.Ordinal) &&
                !string.Equals(newDefinition.actorId, "CosmicCat_GhostWave", System.StringComparison.Ordinal))
            {
                _state.specialToggleA = _rigAdapter.DefaultSpecialToggleA;
            }
            ApplyTransformFromState(resetSprings: true);
            _rigAdapter?.ApplyState(_state, forceAnimRestart: true);
        }

        public void ApplyStateChanges(bool forceAnimRestart = false, bool resetSprings = false)
        {
            ApplyTransformFromState(resetSprings);
            _rigAdapter?.ApplyState(_state, forceAnimRestart);
        }

        public void ApplyLocalPositionDirect(Vector2 localXZ, bool resetSprings = false)
        {
            if (_state == null)
                return;
            Vector2 prev = _state.localPosition;
            _state.localPosition = localXZ;
            transform.localPosition = new Vector3(localXZ.x, 0f, localXZ.y);
            if (resetSprings || (localXZ - prev).sqrMagnitude >= 0.35f * 0.35f)
                ResetSecondarySprings();
        }

        public void SetFacingStep16(int step16)
        {
            if (_state == null)
                return;
            _state.facingStep16 = ((step16 % 16) + 16) % 16;
            transform.localRotation = Quaternion.Euler(0f, _state.facingStep16 * 22.5f, 0f);
        }

        public void SetScale(float scale)
        {
            if (_state == null)
                return;
            _state.scale = Mathf.Clamp(scale, 0.5f, 2.0f);
            transform.localScale = Vector3.one * _state.scale;
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            if (_selectionRingGo != null && _selectionRingGo.activeSelf != selected)
                _selectionRingGo.SetActive(selected);

            if (selected)
                _brain?.OnSelected(this);
            else
                _brain?.OnDeselected(this);
        }

        public void SetClockFps(int fps)
        {
            _currentFps = fps;
            _rigAdapter?.SetClockFps(fps);
        }

        public void ResetSecondarySprings()
        {
            _rigAdapter?.OnTeleported();
        }

        public SandboxActorRecordDto ExportDto()
        {
            return _state != null ? _state.ToDto() : new SandboxActorRecordDto();
        }

        private void Update()
        {
            if (_state != null && _brain != null)
                _brain.TickBrain(this, _socialQuery, Time.deltaTime);
        }

        private void LateUpdate()
        {
            _rigAdapter?.TickOverlayAndSync(_state, Time.deltaTime, _currentFps);
        }

        private void ApplyTransformFromState(bool resetSprings)
        {
            if (_state == null)
                return;

            _state.facingStep16 = ((_state.facingStep16 % 16) + 16) % 16;
            _state.scale = Mathf.Clamp(_state.scale, 0.5f, 2.0f);

            transform.localPosition = new Vector3(_state.localPosition.x, 0f, _state.localPosition.y);
            transform.localRotation = Quaternion.Euler(0f, _state.facingStep16 * 22.5f, 0f);
            transform.localScale = Vector3.one * _state.scale;

            if (resetSprings)
                ResetSecondarySprings();
        }

        private void EnsureShellNodes()
        {
            if (_overlayPivot == null)
            {
                var pivotGo = new GameObject("OverlayPivot");
                pivotGo.transform.SetParent(transform, false);
                _overlayPivot = pivotGo.transform;
            }

            if (_bubbleAnchor == null)
            {
                var bubbleGo = new GameObject("BubbleAnchor");
                bubbleGo.transform.SetParent(transform, false);
                _bubbleAnchor = bubbleGo.transform;
            }

            if (_pickCollider == null)
            {
                _pickCollider = gameObject.GetComponent<CapsuleCollider>();
                if (_pickCollider == null)
                    _pickCollider = gameObject.AddComponent<CapsuleCollider>();
                _pickCollider.isTrigger = true;
            }

            if (_selectionRingGo == null)
            {
                _selectionRingGo = CreateSelectionRingQuad(transform);
            }
        }

        private void BuildOrReplaceModel(
            SandboxActorDefinition def,
            Material emotionBubbleMaterial,
            int fps)
        {
            if (_modelRoot != null)
            {
                if (Application.isPlaying) Destroy(_modelRoot);
                else DestroyImmediate(_modelRoot);
                _modelRoot = null;
            }

            if (def != null && def.prefab != null)
            {
                _modelRoot = Instantiate(def.prefab, _overlayPivot, false);
                _modelRoot.name = "ModelRoot";
                _modelRoot.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                _modelRoot.transform.localScale = Vector3.one;
            }
            else
            {
                _modelRoot = new GameObject("EmptyModelFallback");
                _modelRoot.transform.SetParent(_overlayPivot, false);
            }

            if (_modelRoot.GetComponent<IPixelTheaterRig>() != null)
                _rigAdapter = new ChibiSandboxRigAdapter();
            else
                _rigAdapter = new MascotSandboxRigAdapter();

            _rigAdapter.Initialize(
                _modelRoot,
                def,
                transform,
                _overlayPivot,
                _bubbleAnchor,
                emotionBubbleMaterial,
                fps);

            // Resize pick capsule & selection ring proportionally to actor footprint
            float radius = def != null ? Mathf.Max(0.28f, def.footprintRadius) : 0.35f;
            float height = def != null ? Mathf.Max(0.75f, def.pickHeight) : 1.25f;
            _pickCollider.radius = radius;
            _pickCollider.height = height;
            _pickCollider.center = new Vector3(0f, height * 0.5f, 0f);

            if (_selectionRingGo != null)
            {
                float ringSize = Mathf.Max(0.82f, radius * 2.5f);
                _selectionRingGo.transform.localScale = new Vector3(ringSize, ringSize, 1f);
            }
        }

        private static GameObject CreateSelectionRingQuad(Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "SelectionRing";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.014f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = GetOrCreateSelectionRingMaterial();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        private static Material GetOrCreateSelectionRingMaterial()
        {
            if (_sharedRingMaterial != null)
                return _sharedRingMaterial;

            if (_sharedRingTexture == null)
                _sharedRingTexture = BuildPixelRingTexture(32);

            Shader shader = Shader.Find("Chu2u/PixelDecalTransparent");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");

            _sharedRingMaterial = new Material(shader) { name = "M_SandboxSelectionRing_Runtime" };
            if (_sharedRingMaterial.HasProperty("_BaseMap"))
                _sharedRingMaterial.SetTexture("_BaseMap", _sharedRingTexture);
            else
                _sharedRingMaterial.mainTexture = _sharedRingTexture;

            if (_sharedRingMaterial.HasProperty("_BaseColor"))
                _sharedRingMaterial.SetColor("_BaseColor", Color.white);
            if (_sharedRingMaterial.HasProperty("_Visibility"))
                _sharedRingMaterial.SetFloat("_Visibility", 1f);
            if (_sharedRingMaterial.HasProperty("_EnableSphereDither"))
                _sharedRingMaterial.SetFloat("_EnableSphereDither", 0f);
            if (_sharedRingMaterial.HasProperty("_DitherFade"))
                _sharedRingMaterial.SetFloat("_DitherFade", 1f);

            return _sharedRingMaterial;
        }

        private static Texture2D BuildPixelRingTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Tex_SandboxSelectionRing",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32 transparent = new Color32(0, 0, 0, 0);
            Color32 darkEdge = new Color32(30, 32, 36, 220);
            Color32 limeRing = new Color32(212, 218, 123, 255); // Matches Chu2uPalette.Chu2uLime

            float half = (size - 1) * 0.5f;
            float outerR = half - 0.5f;
            float innerR = half - 3.6f;

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= outerR && d >= innerR)
                    {
                        bool border = d > outerR - 1.0f || d < innerR + 0.9f;
                        pixels[y * size + x] = border ? darkEdge : limeRing;
                    }
                    else
                    {
                        pixels[y * size + x] = transparent;
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
