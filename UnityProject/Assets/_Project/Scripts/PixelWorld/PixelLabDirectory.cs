using System;
using System.Collections.Generic;
using Chu2uDungeon.Core.Database;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld
{
    [Serializable]
    public sealed class LabBayRecord
    {
        public string entityId;
        public string personaId;
        public string[] legacyIds = Array.Empty<string>();
        public string displayName;
        public string costumeDisplayName;
        public LabZoneKind zoneKind;
        public int columnIndex;
        public int rowIndex;
        public string columnGroupKey;
        public string columnGroupLabel;
        public Vector3 focusPosition;
        public Vector3 closeupPosition;
        public Vector3 bayCenterPosition;
        public Transform bayRoot;
        public Renderer plaqueRenderer;
    }

    [Serializable]
    public sealed class LabZoneAnchor
    {
        public LabZoneKind zoneKind;
        public Vector3 origin;
        public Vector3 overviewFocus;
        public Vector3 closeupFocus;
        public int columnCount;
        public int bayCount;
    }

    /// <summary>Scene-local positions for the displayed characters and their associated fans.</summary>
    [DisallowMultipleComponent]
    public sealed class PixelLabDirectory : MonoBehaviour
    {
        public GameMasterDatabase masterDatabase;
        public List<LabBayRecord> bays = new List<LabBayRecord>();
        public List<LabZoneAnchor> zoneAnchors = new List<LabZoneAnchor>();
        public List<GameObject> plaqueObjects = new List<GameObject>();
        public List<PixelLabClickableEntity> clickableEntities = new List<PixelLabClickableEntity>();

        [SerializeField] private bool plaquesVisible = true;
        public bool PlaquesVisible => plaquesVisible;

        private Dictionary<string, LabBayRecord> _byId;
        private Dictionary<string, List<LabBayRecord>> _byPersona;
        private Dictionary<LabZoneKind, List<LabBayRecord>> _byZone;
        private Dictionary<LabZoneKind, LabZoneAnchor> _anchors;

        private void OnValidate() => InvalidateCache();

        /// <summary>Call after editing the lists or their IDs from code.</summary>
        public void InvalidateCache()
        {
            _byId = null;
            _byPersona = null;
            _byZone = null;
            _anchors = null;
        }

        public bool TryGetBay(string idOrLegacy, out LabBayRecord record)
        {
            EnsureCache();
            record = null;
            return !string.IsNullOrWhiteSpace(idOrLegacy) && _byId.TryGetValue(idOrLegacy, out record);
        }

        public void GetBaysByZone(LabZoneKind zone, List<LabBayRecord> output)
        {
            output.Clear();
            EnsureCache();
            if (_byZone.TryGetValue(zone, out var records))
                output.AddRange(records);
        }

        /// <summary>Includes every displayed costume and fan linked to this persona.</summary>
        public void GetBaysByPersona(string personaIdOrCharId, List<LabBayRecord> output)
        {
            output.Clear();
            if (string.IsNullOrWhiteSpace(personaIdOrCharId)) return;

            EnsureCache();
            string personaId = personaIdOrCharId;
            if (_byId.TryGetValue(personaIdOrCharId, out var bay))
                personaId = bay.personaId;
            else if (masterDatabase != null && masterDatabase.TryGetCharacter(personaIdOrCharId, out var character))
                personaId = character.personaId;

            if (!string.IsNullOrEmpty(personaId) && _byPersona.TryGetValue(personaId, out var records))
                output.AddRange(records);
        }

        public bool TryGetZoneAnchor(LabZoneKind zone, out LabZoneAnchor anchor)
        {
            EnsureCache();
            return _anchors.TryGetValue(zone, out anchor);
        }

        public void SetPlaquesVisible(bool visible)
        {
            plaquesVisible = visible;
            if (plaqueObjects == null) return;
            foreach (var plaque in plaqueObjects)
                if (plaque != null && plaque.activeSelf != visible)
                    plaque.SetActive(visible);
        }

        public bool TryPickClickableEntity(
            Ray ray,
            bool filterByZone,
            LabZoneKind zoneFilter,
            out PixelLabClickableEntity picked,
            out float hitDistance)
        {
            picked = null;
            hitDistance = float.MaxValue;
            if (clickableEntities == null || clickableEntities.Count == 0)
                return false;

            for (int i = 0; i < clickableEntities.Count; i++)
            {
                var candidate = clickableEntities[i];
                if (candidate == null || !candidate.isActiveAndEnabled)
                    continue;
                if (filterByZone && candidate.zoneKind != zoneFilter)
                    continue;
                if (candidate.IntersectRay(ray, out float dist) && dist < hitDistance)
                {
                    hitDistance = dist;
                    picked = candidate;
                }
            }

            return picked != null;
        }

        private void EnsureCache()
        {
            if (_byId != null) return;
            _byId = new Dictionary<string, LabBayRecord>(StringComparer.Ordinal);
            _byPersona = new Dictionary<string, List<LabBayRecord>>(StringComparer.Ordinal);
            _byZone = new Dictionary<LabZoneKind, List<LabBayRecord>>();
            _anchors = new Dictionary<LabZoneKind, LabZoneAnchor>();

            if (zoneAnchors != null)
                foreach (var anchor in zoneAnchors)
                    if (anchor != null)
                        _anchors[anchor.zoneKind] = anchor;

            if (bays == null) return;
            foreach (var bay in bays)
            {
                if (bay == null || string.IsNullOrWhiteSpace(bay.entityId)) continue;
                _byId[bay.entityId] = bay;
                if (bay.legacyIds != null)
                    foreach (var alias in bay.legacyIds)
                        if (!string.IsNullOrWhiteSpace(alias))
                            _byId.TryAdd(alias, bay);

                AddToGroup(_byZone, bay.zoneKind, bay);
                if (!string.IsNullOrWhiteSpace(bay.personaId))
                    AddToGroup(_byPersona, bay.personaId, bay);
            }
        }

        private static void AddToGroup<TKey>(
            Dictionary<TKey, List<LabBayRecord>> index, TKey key, LabBayRecord bay)
        {
            if (!index.TryGetValue(key, out var records))
                index.Add(key, records = new List<LabBayRecord>());
            records.Add(bay);
        }
    }
}
