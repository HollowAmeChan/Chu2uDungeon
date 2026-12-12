using System;
using UnityEngine;

namespace Chu2uDungeon.Core.Database
{
    /// <summary>Shared matching rules for the master database and its sandbox catalog.</summary>
    public static class EntitySearch
    {
        public static bool HasTag(string[] tags, string tag)
        {
            if (tags == null || string.IsNullOrWhiteSpace(tag))
                return false;
            foreach (string value in tags)
                if (string.Equals(value, tag, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        public static bool Contains(string value, string query) =>
            !string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(query) &&
            value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        public static bool ContainsAny(string[] values, string query)
        {
            if (values == null)
                return false;
            foreach (string value in values)
                if (Contains(value, query))
                    return true;
            return false;
        }
    }

    [Serializable]
    public sealed class CharacterDatabaseEntry
    {
        public string entityId;
        public string personaId;
        public EntityTier tier;
        public string projectCode = "NONE";
        public string subProjectCode = "NONE";
        public int generation;
        public string personaCode;
        public string costumeCode;
        public string displayName;
        public string costumeDisplayName;
        public string displayProjectLabel;
        public string[] legacyIds = Array.Empty<string>();
        public string[] tags = Array.Empty<string>();
        public GameObject prefab;
        public Mesh rawTripoMesh;
        public Material rawTripoMaterial;
        public float rawTripoRotationY = 90f;
        public string defaultWeaponId;
        public string secondaryWeaponId;
        public float footprintRadius = 0.36f;
        public float pickHeight = 1.30f;
        public float defaultScale = 1f;
        public bool isChibiMini;
        public int sortOrder;

        public bool IsSpHidden => tier == EntityTier.SpHidden;
        public string ProjectGroupKey =>
            EntityIdContract.BuildProjectGroupKey(tier, projectCode, subProjectCode, generation);
        public string ProjectGroupLabel =>
            EntityIdContract.BuildProjectGroupLabel(tier, projectCode, subProjectCode, generation);

        public bool HasTag(string tag) => EntitySearch.HasTag(tags, tag);

        public bool MatchesSearch(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return true;
            query = query.Trim();
            return EntitySearch.Contains(entityId, query) || EntitySearch.Contains(personaId, query) ||
                   EntitySearch.Contains(displayName, query) || EntitySearch.Contains(costumeDisplayName, query) ||
                   EntitySearch.Contains(displayProjectLabel, query) || EntitySearch.ContainsAny(legacyIds, query) ||
                   EntitySearch.ContainsAny(tags, query);
        }
    }

    [Serializable]
    public sealed class MonsterDatabaseEntry
    {
        public string monsterId;
        public string speciesGroupId;
        public string speciesDisplayName;
        public string displayName;
        public string variantCode;
        public string affiliatedPersonaId;
        public bool isBoss;
        public bool isWildMonster;
        public string[] legacyIds = Array.Empty<string>();
        public string[] tags = Array.Empty<string>();
        public GameObject prefab;
        public float footprintRadius = 0.34f;
        public float pickHeight = 1f;
        public float defaultScale = 1f;
        public bool defaultSpecialToggleA;
        public bool defaultSpecialToggleB;
        public int sortOrder;

        public bool IsFan => !isWildMonster && !string.IsNullOrWhiteSpace(affiliatedPersonaId);
        public bool HasTag(string tag) => EntitySearch.HasTag(tags, tag);

        public bool MatchesSearch(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return true;
            query = query.Trim();
            return EntitySearch.Contains(monsterId, query) || EntitySearch.Contains(displayName, query) ||
                   EntitySearch.Contains(speciesGroupId, query) || EntitySearch.Contains(speciesDisplayName, query) ||
                   EntitySearch.Contains(variantCode, query) || EntitySearch.Contains(affiliatedPersonaId, query) ||
                   EntitySearch.ContainsAny(legacyIds, query) || EntitySearch.ContainsAny(tags, query);
        }
    }

    [Serializable]
    public sealed class WeaponDatabaseEntry
    {
        public string weaponId;
        public string legacyWeaponId;
        public string displayName;
        public string slotName = "RightHand";
        public string[] ownerPersonaIds = Array.Empty<string>();
        public string[] ownerEntityIds = Array.Empty<string>();
        public GameObject weaponPrefab;
        public string[] tags = Array.Empty<string>();
        public bool isPlaceholder;
        public int sortOrder;
    }

    [Serializable]
    public sealed class ItemDatabaseEntry
    {
        public string itemId;
        public string displayName;
        public ItemCategory category;
        public string description;
        public int stackLimit = 1;
        public int baseCoinPrice;
        public string[] tags = Array.Empty<string>();
        public int sortOrder;
    }
}
