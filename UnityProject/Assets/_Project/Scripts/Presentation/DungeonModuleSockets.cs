using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chu2uDungeon.Presentation
{
    public enum DungeonSocketSlot
    {
        // Standardized Floor / Chasm Sockets (9 anchors per 2m x 2m module)
        FloorCenter,
        FloorCornerNE,
        FloorCornerNW,
        FloorCornerSE,
        FloorCornerSW,
        FloorEdgeN,
        FloorEdgeS,
        FloorEdgeE,
        FloorEdgeW,

        // Standardized Wall Sockets (6 inward-facing anchors per 2m wall module)
        WallTopHang,
        WallCenter,
        WallLeft,
        WallRight,
        WallBaseLeft,
        WallBaseRight
    }

    [Serializable]
    public struct DungeonSocketEntry
    {
        public DungeonSocketSlot Slot;
        public Transform Anchor;
    }

    /// <summary>
    /// Standardized mount-point registry baked onto modular dungeon floor, chasm, and wall prefabs.
    /// Allows hanging vines, wall lanterns/torches/levers/posters, corner ferns, water reeds,
    /// floor decals, and interactive props to attach cleanly without hardcoded world offsets.
    /// </summary>
    public class DungeonModuleSockets : MonoBehaviour
    {
        [SerializeField] private List<DungeonSocketEntry> sockets = new List<DungeonSocketEntry>();

        public IReadOnlyList<DungeonSocketEntry> Sockets => sockets;

        public void SetSockets(List<DungeonSocketEntry> entries)
        {
            sockets = entries ?? new List<DungeonSocketEntry>();
        }

        public bool TryGetSocket(DungeonSocketSlot slot, out Transform anchor)
        {
            if (sockets != null)
            {
                for (int i = 0; i < sockets.Count; i++)
                {
                    if (sockets[i].Slot == slot && sockets[i].Anchor != null)
                    {
                        anchor = sockets[i].Anchor;
                        return true;
                    }
                }
            }
            anchor = null;
            return false;
        }

        public GameObject AttachPrefab(DungeonSocketSlot slot, GameObject propPrefab, Vector3 localEulerOffset = default, Vector3? localScaleOverride = null)
        {
            if (propPrefab == null || !TryGetSocket(slot, out Transform anchor)) return null;
            var instance = Instantiate(propPrefab, anchor);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(localEulerOffset);
            if (localScaleOverride.HasValue) instance.transform.localScale = localScaleOverride.Value;
            return instance;
        }
    }
}
