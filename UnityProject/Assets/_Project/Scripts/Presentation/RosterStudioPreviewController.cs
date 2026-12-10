using UnityEngine;
using UnityEngine.Rendering;
using Chu2uDungeon.Battle;
using Chu2uDungeon.PixelWorld;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Isolated offscreen High-Density Pixelated 3D Studio Turntable Renderer for Character Overview.
    /// Strictly preserves Chu2uDungeon's Experiment E pixel-art identity (never smooth HD MSAA!):
    /// - Orthographic mild top-down camera registered in PixelCameraRegistry
    /// - Point-filtered low-res RenderTexture (~86-97 px/m, ~1.6x denser than main world 53 px/m)
    /// - Full Experiment E 4-Step Toon + 4-Neighbor Material-Profile Inner Pixel Outline
    ///   (Hero 1.00 deep ink + soft internal lines / CosmicCat 0.50 white jelly / Fan 0.25 soft chromatic)
    /// - Unified 12 FPS ActorAnimationClock + quantized discrete rotation (zero 60fps sub-pixel crawl!)
    /// </summary>
    public class RosterStudioPreviewController : MonoBehaviour, IPixelCameraSource
    {
        [SerializeField] private ChibiMorphPrefabBank morphPrefabs = new ChibiMorphPrefabBank();
        [SerializeField] private int textureWidth = 136;
        [SerializeField] private int textureHeight = 152;
        [SerializeField] private float cameraPitchDeg = 14f;
        [SerializeField] private float discreteYawStepDeg = 11.25f;
        [SerializeField] private Color studioBackground = new Color(0.145f, 0.155f, 0.175f, 1f);

        private static readonly Vector3 StudioOrigin = new Vector3(0f, 820f, 0f);

        private Transform _studioRoot;
        private Camera _previewCam;
        private Light _studioKeyLight;
        private RenderTexture _renderTex;
        private GameObject _activeModel;
        private ChibiArticulatedRig _activeRig;
        private ProceduralBounceMotion _activeBounce;
        private PixelSpringBone[] _activeSprings;
        private FanMorphVariant _loadedVariant = (FanMorphVariant)(-1);
        private FanMascotSpecies _loadedSpecies = (FanMascotSpecies)(-1);

        private float _yawDegrees = 22.5f;
        private float _lastRenderedYaw = float.NaN;
        private bool _autoSpin = true;
        private float _animTime;
        private readonly ActorAnimationClock _clock = new ActorAnimationClock();

        // IPixelCameraSource — full Experiment E Pixel Outline + 4-Step Toon on preview RT!
        public Vector3 FixedGridOrigin => StudioOrigin;
        public Vector3 Focus => StudioOrigin + new Vector3(0f, 0.58f, 0f);
        public float WorldUnitsPerPixel => (_previewCam != null && textureHeight > 0)
            ? (2f * _previewCam.orthographicSize / textureHeight)
            : (1f / 96f);
        public bool LowResolution => true;
        public bool ShouldRenderPixelOutline => true;
        public PixelOutlineMode Outline => PixelOutlineMode.DepthAndCrease;
        public PixelOutlineSettings Settings { get; } = new PixelOutlineSettings
        {
            outerDilateOutline = false,
            internalLineStrength = 0.65f,
            depthThreshold = 0.14f,
            angleZCutoff = 0.62f,
            angleZScale = 1.6f,
            lineDarken = 0.20f,
            lineAlpha = 1f,
            outlineMaxDistance = 40f
        };

        public RenderTexture Texture => _renderTex;
        public int TextureWidth => textureWidth;
        public int TextureHeight => textureHeight;
        public bool AutoSpin
        {
            get => _autoSpin;
            set => _autoSpin = value;
        }

        public void ConfigurePrefabBank(ChibiMorphPrefabBank bank)
        {
            if (bank != null) morphPrefabs = bank;
        }

        public void EnsureInitialized()
        {
            if (_renderTex != null && _previewCam != null) return;

            _studioRoot = new GameObject("__RosterStudioStage").transform;
            _studioRoot.SetParent(transform, false);
            _studioRoot.position = StudioOrigin;

            var camGo = new GameObject("StudioPreviewCamera");
            camGo.transform.SetParent(_studioRoot, false);
            _previewCam = camGo.AddComponent<Camera>();
            _previewCam.orthographic = true;
            _previewCam.orthographicSize = 0.78f;
            _previewCam.nearClipPlane = 0.5f;
            _previewCam.farClipPlane = 14f;
            _previewCam.clearFlags = CameraClearFlags.SolidColor;
            _previewCam.backgroundColor = studioBackground;
            _previewCam.allowHDR = false;
            _previewCam.allowMSAA = false;
            _previewCam.enabled = false; // Rendered synchronously only while overview 3D preview is open

            PixelCameraRegistry.ConfigurePixelUrpCamera(_previewCam);

            _renderTex = new RenderTexture(textureWidth, textureHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "RT_Roster3DPixelPreview",
                antiAliasing = 1,
                filterMode = FilterMode.Point
            };
            _renderTex.Create();
            _previewCam.targetTexture = _renderTex;

            PixelCameraRegistry.Register(_previewCam, this);

            var keyGo = new GameObject("StudioKeyLight");
            keyGo.transform.SetParent(_studioRoot, false);
            keyGo.transform.rotation = Quaternion.Euler(34f, 152f, 0f);
            _studioKeyLight = keyGo.AddComponent<Light>();
            _studioKeyLight.type = LightType.Directional;
            _studioKeyLight.color = new Color(1.0f, 0.985f, 0.965f, 1f);
            _studioKeyLight.intensity = 1.15f;
            _studioKeyLight.shadows = LightShadows.None;
            _studioKeyLight.enabled = false;

            PositionCameraForTarget(targetY: 0.64f, orthoSize: 0.78f);
        }

        private void PositionCameraForTarget(float targetY, float orthoSize)
        {
            if (_previewCam == null) return;
            const float dist = 4.6f;
            float rad = cameraPitchDeg * Mathf.Deg2Rad;
            Vector3 localOffset = new Vector3(0f, Mathf.Sin(rad) * dist, Mathf.Cos(rad) * dist);
            Vector3 lookTarget = new Vector3(0f, targetY, 0f);
            _previewCam.transform.localPosition = lookTarget + localOffset;
            _previewCam.transform.localRotation = Quaternion.LookRotation(lookTarget - _previewCam.transform.localPosition, Vector3.up);
            _previewCam.orthographicSize = orthoSize;
        }

        public void ShowVariant(FanMorphVariant variant, FanMascotSpecies fallbackSpecies, bool resetYaw = false)
        {
            EnsureInitialized();
            if (resetYaw) _yawDegrees = 22.5f;

            if (_activeModel != null && _loadedVariant == variant && _loadedSpecies == fallbackSpecies)
            {
                ApplyQuantizedYaw();
                RenderNow();
                return;
            }

            if (_activeModel != null)
            {
                if (Application.isPlaying) Destroy(_activeModel);
                else DestroyImmediate(_activeModel);
                _activeModel = null;
                _activeRig = null;
                _activeBounce = null;
                _activeSprings = null;
            }

            _loadedVariant = variant;
            _loadedSpecies = fallbackSpecies;

            GameObject prefab = morphPrefabs != null ? morphPrefabs.ResolvePrefab(variant, fallbackSpecies) : null;
            if (prefab != null)
            {
                _activeModel = Instantiate(prefab, _studioRoot);
                _activeModel.name = $"Preview_{variant}";
            }
            else
            {
                _activeModel = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                _activeModel.transform.SetParent(_studioRoot, false);
            }

            bool isHumanoid = variant == FanMorphVariant.StreamerChu2u
                || variant == FanMorphVariant.StreamerKomatsuMidori
                || variant == FanMorphVariant.StreamerSumire;
            bool isEgg = variant == FanMorphVariant.PinkAxolotlHatchEggSakura;
            float scale = isHumanoid ? 1.0f : (isEgg ? 1.12f : 1.08f);

            _activeModel.transform.localPosition = Vector3.zero;
            _activeModel.transform.localScale = Vector3.one * scale;
            _lastRenderedYaw = float.NaN;
            ApplyQuantizedYaw();

            foreach (var r in _activeModel.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.ToLowerInvariant().Contains("shadow") ||
                    (r.sharedMaterial != null && r.sharedMaterial.name.ToLowerInvariant().Contains("shadow")))
                {
                    r.enabled = false;
                }
            }

            _activeRig = _activeModel.GetComponent<ChibiArticulatedRig>();
            if (_activeRig != null)
            {
                _activeRig.SetShowcaseDefaults(ChibiRigPose.Idle, ChibiExpression.Idle, detectWalk: false);
                _activeRig.SampleAtTime(0f);
            }
            _activeBounce = _activeModel.GetComponent<ProceduralBounceMotion>();
            _activeSprings = _activeModel.GetComponentsInChildren<PixelSpringBone>(true);
            for (int i = 0; i < _activeSprings.Length; i++)
            {
                if (_activeSprings[i] != null) _activeSprings[i].ResetState();
            }

            // Humanoid: 152px / (2 * 0.78m) = ~97 px/m (~1.8x denser than 53 px/m gameplay!)
            // Fan:      152px / (2 * 0.62m) = ~122 px/m with generous side/tail breathing room!
            if (isHumanoid)
                PositionCameraForTarget(targetY: 0.64f, orthoSize: 0.78f);
            else
                PositionCameraForTarget(targetY: 0.34f, orthoSize: 0.62f);

            RenderNow();
        }

        private bool ApplyQuantizedYaw()
        {
            if (_activeModel == null) return false;
            float step = Mathf.Max(1f, discreteYawStepDeg);
            float snapped = PixelGrid.Angle(_yawDegrees, step);
            bool changed = float.IsNaN(_lastRenderedYaw) || Mathf.Abs(Mathf.DeltaAngle(_lastRenderedYaw, snapped)) > 0.01f;
            _lastRenderedYaw = snapped;
            _activeModel.transform.localRotation = Quaternion.Euler(0f, snapped, 0f);
            return changed;
        }

        public void RotateByDrag(float deltaPixelsX)
        {
            _autoSpin = false;
            _yawDegrees = Mathf.Repeat(_yawDegrees - deltaPixelsX * 0.85f, 360f);
            if (ApplyQuantizedYaw())
            {
                StepPreviewSprings(1f / 30f);
                RenderNow();
            }
        }

        public void ResetOrbit()
        {
            _yawDegrees = 22.5f;
            _autoSpin = true;
            ApplyQuantizedYaw();
            RenderNow();
        }

        public void TickAndRender(float unscaledDt)
        {
            if (_activeModel == null || _previewCam == null) return;
            _animTime += unscaledDt;

            if (_autoSpin)
            {
                _yawDegrees = Mathf.Repeat(_yawDegrees + unscaledDt * 24f, 360f);
            }

            if (_activeRig != null)
            {
                _activeRig.SampleAtTime(_animTime);
            }
            else if (_activeBounce != null)
            {
                _activeBounce.Sample(_animTime);
            }

            float beat = _clock.Advance(_animTime);
            if (beat > 0f)
            {
                ApplyQuantizedYaw();
                StepPreviewSprings(beat);
                RenderNow();
            }
        }

        private void StepPreviewSprings(float dt)
        {
            if (_activeSprings == null) return;
            for (int i = 0; i < _activeSprings.Length; i++)
            {
                if (_activeSprings[i] != null)
                {
                    _activeSprings[i].StepSimulation(dt, _animTime);
                }
            }
        }

        public void RenderNow()
        {
            if (_previewCam == null || _renderTex == null || _activeModel == null) return;

            var sceneLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            var prevEnabled = new bool[sceneLights.Length];
            for (int i = 0; i < sceneLights.Length; i++)
            {
                prevEnabled[i] = sceneLights[i].enabled;
                sceneLights[i].enabled = sceneLights[i] == _studioKeyLight;
            }

            float prevRamp = Shader.GetGlobalFloat("_Chu2uPixelRampSteps");
            float prevShadow = Shader.GetGlobalFloat("_Chu2uShadowSteps");
            float prevOutline = Shader.GetGlobalFloat("_Chu2uPixelScreenOutlineActive");
            float prevBattle = Shader.GetGlobalFloat("_Chu2uBattleLighting");
            float prevDN = Shader.GetGlobalFloat("_Chu2uEnablePixelDepthNormals");

            // Full Experiment E Pixel Pipeline (4-Step Toon + 4-Neighbor Material-Profile Inner Pixel Outline!)
            Shader.SetGlobalFloat("_Chu2uPixelRampSteps", 4f);
            Shader.SetGlobalFloat("_Chu2uShadowSteps", 4f);
            Shader.SetGlobalFloat("_Chu2uPixelScreenOutlineActive", 1f);
            Shader.SetGlobalFloat("_Chu2uBattleLighting", 0f);
            Shader.SetGlobalFloat("_Chu2uEnablePixelDepthNormals", 1f);

            try
            {
                if (_studioKeyLight != null) _studioKeyLight.enabled = true;
                _previewCam.Render();
            }
            finally
            {
                if (_studioKeyLight != null) _studioKeyLight.enabled = false;
                for (int i = 0; i < sceneLights.Length; i++)
                {
                    if (sceneLights[i] != null && sceneLights[i] != _studioKeyLight)
                        sceneLights[i].enabled = prevEnabled[i];
                }
                Shader.SetGlobalFloat("_Chu2uPixelRampSteps", prevRamp);
                Shader.SetGlobalFloat("_Chu2uShadowSteps", prevShadow);
                Shader.SetGlobalFloat("_Chu2uPixelScreenOutlineActive", prevOutline);
                Shader.SetGlobalFloat("_Chu2uBattleLighting", prevBattle);
                Shader.SetGlobalFloat("_Chu2uEnablePixelDepthNormals", prevDN);
            }
        }

        private void OnDestroy()
        {
            if (_previewCam != null)
            {
                PixelCameraRegistry.Unregister(_previewCam, this);
                _previewCam.targetTexture = null;
            }
            if (_renderTex != null)
            {
                _renderTex.Release();
                if (Application.isPlaying) Destroy(_renderTex);
                else DestroyImmediate(_renderTex);
                _renderTex = null;
            }
        }
    }
}
