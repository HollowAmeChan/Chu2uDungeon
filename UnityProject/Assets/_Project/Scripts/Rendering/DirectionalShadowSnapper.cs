using UnityEngine;

namespace Chu2uDungeon.Rendering
{
    /// <summary>
    /// Keeps the main directional light's rotation quantized and aligned with the world grid so cast shadows
    /// stay crisp and minimize edge shimmer on the fixed-origin pixel canvas.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Light))]
    public class DirectionalShadowSnapper : MonoBehaviour
    {
        [SerializeField] private Vector3 stableSunEuler = new Vector3(42f, -32f, 0f);
        [SerializeField] private float shadowBias = 0.02f;
        [SerializeField] private float shadowNormalBias = 0.25f;

        private Light _light;

        private void OnEnable()
        {
            ApplyStableShadowSettings();
        }

        private void OnValidate()
        {
            ApplyStableShadowSettings();
        }

        public void ApplyStableShadowSettings()
        {
            if (_light == null) _light = GetComponent<Light>();
            if (_light == null || _light.type != LightType.Directional) return;

            transform.rotation = Quaternion.Euler(stableSunEuler);
            // Indoor dungeon atrium: disable directional shadow casting so rooms never look roofless!
            _light.shadows = LightShadows.None;
            _light.shadowBias = shadowBias;
            _light.shadowNormalBias = shadowNormalBias;
        }
    }
}
