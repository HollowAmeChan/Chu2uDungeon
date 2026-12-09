using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Chu2uDungeon.PixelWorld
{
    [RequireComponent(typeof(Camera))]
    public sealed class PixelTransformManager : MonoBehaviour
    {
        public bool includeSceneNodes;
        public PixelPolicyNode[] nodes;
        readonly List<PixelPolicyNode> ordered = new List<PixelPolicyNode>();
        readonly Dictionary<Transform, PoseScale> originals = new Dictionary<Transform, PoseScale>();
        public readonly struct PoseScale
        {
            public readonly Vector3 worldPosition;
            readonly Vector3 position, scale;
            readonly Quaternion rotation;
            public PoseScale(Transform t) { worldPosition=t.position; position=t.localPosition; rotation=t.localRotation; scale=t.localScale; }
            public void Restore(Transform t) { t.SetLocalPositionAndRotation(position,rotation); t.localScale=scale; }
        }
        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            Restore();
        }
        void Begin(ScriptableRenderContext context, Camera cam)
        {
            if (cam.gameObject != gameObject || !PixelCameraRegistry.TryGet(cam, out var dir)) return;
            ApplyPolicies(dir.FixedGridOrigin, cam.transform.rotation, dir.WorldUnitsPerPixel);
        }
        static int HierarchyDepth(Transform t)
        {
            int depth = 0;
            while (t.parent) { depth++; t=t.parent; }
            return depth;
        }
        public void ApplyPolicies(Vector3 origin, Quaternion axes, float units)
        {
            Restore();
            if (includeSceneNodes)
            {
                foreach (var node in PixelPolicyNode.Active)
                    if (node.gameObject.scene == gameObject.scene) Collect(node);
            }
            else if (nodes != null)
            {
                foreach (var node in nodes) Collect(node);
            }
            void Collect(PixelPolicyNode node)
            {
                if (!node || !node.isActiveAndEnabled || originals.ContainsKey(node.Visual)) return;
                originals.Add(node.Visual,new PoseScale(node.Visual));
                ordered.Add(node);
            }
            ordered.Sort(static (a,b) => HierarchyDepth(a.Visual).CompareTo(HierarchyDepth(b.Visual)));
            foreach (var node in ordered)
            {
                // A continuous child stays at its logical world position. Only an inheriting child follows the parent grid.
                if (node.positionMode != PixelPositionMode.InheritParentGrid && node.Visual.position != originals[node.Visual].worldPosition)
                    node.Visual.position = originals[node.Visual].worldPosition;
                node.Apply(origin, axes, units);
            }
        }
        void End(ScriptableRenderContext context, Camera cam)
        {
            if (cam.gameObject == gameObject) Restore();
        }
        public void Restore()
        {
            foreach (var pair in originals) if (pair.Key) pair.Value.Restore(pair.Key);
            originals.Clear();
            ordered.Clear();
        }
    }
}
