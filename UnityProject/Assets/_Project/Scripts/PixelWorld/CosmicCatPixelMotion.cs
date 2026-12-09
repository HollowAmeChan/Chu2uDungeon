using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public sealed class CosmicCatPixelMotion : MonoBehaviour
    {
        public enum MotionType { PatrolHop, IdleSquashBreath, TurntableSpin, GiantFoeLunge }
        public MotionType motion;
        public ActorAnimationClock clock = new ActorAnimationClock();
        public Transform visualRoot, fxRoot;
        public Material live, jelly, solid;
        public bool comparison;
        Renderer[] bodies;
        Vector3 origin;
        void Awake() { origin = transform.localPosition; }
        public void SetSolid(bool enabled)
        {
            if (!visualRoot) return;
            if (bodies == null) bodies = visualRoot.GetComponentsInChildren<Renderer>(true);
            foreach (var r in bodies)
            {
                var materials = r.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                    if (materials[slot] == live || materials[slot] == jelly || materials[slot] == solid)
                        materials[slot] = enabled && !comparison ? solid : jelly;
                r.sharedMaterials = materials;
            }
        }
        void Update()
        {
            clock.Tick(Time.timeSinceLevelLoad);
            float t = clock.SampledTime, u = clock.ContinuousTime;
            float height = 0, stretch = 1, yaw = 0;
            switch (motion)
            {
                case MotionType.PatrolHop:
                    // Layer 1 (Programmatic root translation only): smooth world-space locomotion; root rotation NEVER rotates continuously!
                    transform.localPosition = origin + new Vector3(Mathf.Sin(u)*.85f,0,Mathf.Cos(u)*.34f);
                    transform.localRotation = Quaternion.identity;
                    // Layer 2 (Unified 12 FPS art/pose layer): quantized 16-dir facing + hop + squash in lockstep!
                    yaw = PixelGrid.Angle(Mathf.Atan2(Mathf.Cos(t)*.85f,-Mathf.Sin(t)*.34f)*Mathf.Rad2Deg, 22.5f);
                    height = Mathf.Abs(Mathf.Sin(t*4))*.26f;
                    stretch = .90f + height*.85f;
                    break;
                case MotionType.IdleSquashBreath:
                    stretch += Mathf.Sin(t*2.4f)*.10f;
                    height = .04f + .035f*Mathf.Sin(t*2);
                    if (fxRoot) fxRoot.localPosition = new Vector3(.42f*Mathf.Cos(u*3),1.2f+.12f*Mathf.Sin(u*4),.42f*Mathf.Sin(u*3));
                    break;
                case MotionType.TurntableSpin:
                    yaw = PixelGrid.Angle(t*32, 22.5f);
                    break;
                case MotionType.GiantFoeLunge:
                    float phase = Mathf.Repeat(t,3)/3;
                    stretch = phase < .55f ? .9f : phase < .7f ? 1.12f : 1;
                    transform.localPosition = origin + Vector3.back * (.75f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((phase-.55f)/.45f)));
                    break;
            }
            visualRoot.localRotation = Quaternion.Euler(0,yaw,0);
            visualRoot.localPosition = Vector3.up*height;
            float width = 1 / Mathf.Sqrt(stretch);
            visualRoot.localScale = new Vector3(width,stretch,width);
        }
    }
}
