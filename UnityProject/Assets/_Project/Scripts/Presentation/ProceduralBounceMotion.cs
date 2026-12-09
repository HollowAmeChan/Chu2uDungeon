using Chu2uDungeon.PixelWorld;
using UnityEngine;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Procedural squash-and-stretch, hover, and rotation motion for unrigged monsters, Cosmic Cats,
    /// and early protagonist placeholders. Keeps the Visuals child lively with zero baked animation clips.
    /// </summary>
    public class ProceduralBounceMotion : MonoBehaviour
    {
        [SerializeField] private Transform targetVisual;
        [SerializeField] private float breathSpeed = 2.6f;
        [SerializeField] private float squashAmount = 0.06f;
        [SerializeField] private float hoverAmplitude = 0.04f;
        [SerializeField] private float swayAngleDegrees = 4f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;
        private Quaternion _baseLocalRot = Quaternion.identity;
        private bool _initialized;
        [SerializeField] private bool pixelAnimation = true;
        private readonly ActorAnimationClock clock = new ActorAnimationClock();
        private static readonly float[] StretchLevels = { .93f, 1f, 1.07f };

        public void Configure(Transform visual, float speed, float squash, float hover, float swayDeg, float phase)
        {
            targetVisual = visual;
            breathSpeed = speed;
            squashAmount = squash;
            hoverAmplitude = hover;
            swayAngleDegrees = swayDeg;
            phaseOffset = phase;
            CacheBaseTransform();
        }

        private void Awake()
        {
            CacheBaseTransform();
        }

        private void CacheBaseTransform()
        {
            if (targetVisual == null) targetVisual = transform;
            _baseLocalPos = targetVisual.localPosition;
            _baseLocalScale = targetVisual.localScale;
            _baseLocalRot = targetVisual.localRotation;
            _initialized = true;
        }

        private void Update() => Sample(Time.time);

        public void Sample(float time)
        {
            if (!_initialized) CacheBaseTransform();
            clock.Tick(time);
            float t = (pixelAnimation ? clock.SampledTime : time) * breathSpeed + phaseOffset;
            float wave = Mathf.Sin(t);

            float scaleY = 1f + wave * squashAmount;
            if (pixelAnimation) scaleY = PixelGrid.Nearest(scaleY, StretchLevels);
            float width = pixelAnimation ? 2f - scaleY : 1f / Mathf.Sqrt(Mathf.Max(.4f, scaleY));
            targetVisual.localScale = new Vector3(
                _baseLocalScale.x * width,
                _baseLocalScale.y * scaleY,
                _baseLocalScale.z * width
            );

            float hoverY = (wave * 0.5f + 0.5f) * hoverAmplitude;
            targetVisual.localPosition = _baseLocalPos + new Vector3(0f, hoverY, 0f);

            float swayZ = Mathf.Sin(t * 0.5f) * swayAngleDegrees;
            targetVisual.localRotation = _baseLocalRot * Quaternion.Euler(0f, 0f, swayZ);
        }
    }
}
