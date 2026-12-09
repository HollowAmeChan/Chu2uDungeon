using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    public sealed class PixelPolicyNode : MonoBehaviour
    {
        internal static readonly System.Collections.Generic.HashSet<PixelPolicyNode> Active = new();
        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        public Transform visualRoot;
        public PixelPositionMode positionMode;
        public PixelRotationMode rotationMode;
        public PixelScaleMode scaleMode;
        public float rotationStep = 15;
        public Vector3 fixedScale = Vector3.one;
        public float[] scaleLevels = { .90f,.95f,1f,1.06f,1.12f };
        public Transform Visual => visualRoot ? visualRoot : transform;
        public void Apply(Vector3 origin, Quaternion axes, float units)
        {
            var t = Visual;
            if (positionMode == PixelPositionMode.SnapToCameraGrid && units > 0)
                t.position -= axes * (Vector3)PixelGrid.Residual(t.position-origin,axes,units);
            // Parent policies have already been applied. InheritParentGrid retains the child's local offset.
            if (rotationMode != PixelRotationMode.Continuous)
            {
                var e = t.eulerAngles;
                float step = rotationMode == PixelRotationMode.Quantized8Dir ? 45 : rotationMode == PixelRotationMode.Quantized16Dir ? 22.5f : Mathf.Max(.01f,rotationStep);
                t.rotation = Quaternion.Euler(e.x,PixelGrid.Angle(e.y,step),e.z);
            }
            if (scaleMode == PixelScaleMode.Fixed) t.localScale = fixedScale;
            if (scaleMode == PixelScaleMode.DiscreteLevels)
            {
                var s = t.localScale;
                t.localScale = new Vector3(PixelGrid.Nearest(s.x,scaleLevels),PixelGrid.Nearest(s.y,scaleLevels),PixelGrid.Nearest(s.z,scaleLevels));
            }
        }
    }
}
