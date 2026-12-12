using System;
using System.Collections.Generic;
using Chu2uDungeon.Core.Database;
using UnityEngine;

namespace Chu2uDungeon.PixelWorld.Sandbox
{
    public enum SandboxActorCategory
    {
        Streamer = 0,
        SpHidden = 1,
        Fan = 2
    }

    [Flags]
    public enum SandboxCapabilityFlags
    {
        None              = 0,
        UniversalAnim21   = 1 << 0,
        MascotMotionSet   = 1 << 1,
        DualExpression24  = 1 << 2,
        MascotExpressions = 1 << 3,
        EmotionBubbles    = 1 << 4,
        AdditiveOverlay   = 1 << 5,
        SignatureWeapon   = 1 << 6,
        CastSideColor     = 1 << 7,
        VariantGroup      = 1 << 8,
        SpecialToggle     = 1 << 9,
    }

    [Serializable]
    public sealed class SandboxActorDefinition
    {
        public string actorId;
        public string personaId;
        public string projectCode;
        public int generation;
        public string projectGroupKey;
        public string projectGroupLabel;
        public string displayProjectLabel;
        public string displayName;
        public string costumeDisplayName;
        public string[] legacyIds = Array.Empty<string>();
        public string[] tags = Array.Empty<string>();
        public string defaultWeaponId;
        public int sortOrder;
        public SandboxActorCategory category;
        public string speciesGroupId;
        public string affiliatedStreamerId;
        public GameObject prefab;
        public float footprintRadius = 0.35f;
        public float pickHeight = 1.25f;
        public float defaultScale = 1.0f;
        public SandboxCapabilityFlags capabilities;

        public bool HasCapability(SandboxCapabilityFlags flag) => (capabilities & flag) == flag;

        public bool MatchesId(string id) =>
            !string.IsNullOrWhiteSpace(id) &&
            (string.Equals(actorId, id, StringComparison.Ordinal) ||
             (legacyIds != null && Array.IndexOf(legacyIds, id) >= 0));

        public bool MatchesSearch(string query) =>
            string.IsNullOrWhiteSpace(query) ||
            EntitySearch.Contains(displayName, query) || EntitySearch.Contains(costumeDisplayName, query) ||
            EntitySearch.Contains(actorId, query) || EntitySearch.Contains(personaId, query) ||
            EntitySearch.Contains(displayProjectLabel, query) || EntitySearch.Contains(projectGroupKey, query) ||
            EntitySearch.Contains(projectGroupLabel, query) || EntitySearch.ContainsAny(legacyIds, query) ||
            EntitySearch.ContainsAny(tags, query);
    }

    [CreateAssetMenu(
        fileName = "SandboxActorCatalog",
        menuName = "Chu2uDungeon/PixelLab/Sandbox Actor Catalog")]
    public sealed class SandboxActorCatalog : ScriptableObject
    {
        public Material emotionBubbleMaterial;
        public List<SandboxActorDefinition> definitions = new List<SandboxActorDefinition>();

        private Dictionary<string, SandboxActorDefinition> _lookup;

        public IReadOnlyList<SandboxActorDefinition> Definitions => definitions;

        private void OnValidate() => InvalidateCache();

        public void InvalidateCache()
        {
            _lookup = null;
        }

        private void EnsureCache()
        {
            if (_lookup != null)
                return;

            _lookup = new Dictionary<string, SandboxActorDefinition>(StringComparer.Ordinal);
            if (definitions == null)
                return;

            for (int i = 0; i < definitions.Count; i++)
            {
                SandboxActorDefinition def = definitions[i];
                if (def == null || string.IsNullOrWhiteSpace(def.actorId))
                    continue;

                _lookup[def.actorId] = def;
                if (def.legacyIds == null)
                    continue;
                foreach (string alias in def.legacyIds)
                {
                    // An alias may never shadow another definition's permanent ID.
                    if (!string.IsNullOrWhiteSpace(alias) && !_lookup.ContainsKey(alias))
                        _lookup.Add(alias, def);
                }
            }
        }

        public bool TryGetDefinition(string actorId, out SandboxActorDefinition definition)
        {
            definition = null;
            if (string.IsNullOrWhiteSpace(actorId))
                return false;

            EnsureCache();
            return _lookup.TryGetValue(actorId, out definition);
        }

        public bool ContainsActorId(string actorId)
        {
            return TryGetDefinition(actorId, out _);
        }

        public void GetDefinitionsByCategory(
            int categoryFilter,
            List<SandboxActorDefinition> output,
            string searchQuery = null)
        {
            GetDefinitionsByCategory(categoryFilter, null, null, searchQuery, output);
        }

        public void GetDefinitionsByCategory(
            int categoryFilter,
            string projectGroupKey,
            string tag,
            string searchQuery,
            List<SandboxActorDefinition> output)
        {
            output.Clear();
            if (definitions == null)
                return;

            string group = projectGroupKey?.Trim();
            string tagFilter = tag?.Trim();
            string needle = searchQuery?.Trim();

            for (int i = 0; i < definitions.Count; i++)
            {
                SandboxActorDefinition def = definitions[i];
                if (def == null || def.prefab == null)
                    continue;
                if (categoryFilter >= 0 && (int)def.category != categoryFilter)
                    continue;
                if (!string.IsNullOrEmpty(group) &&
                    !string.Equals(group, def.projectGroupKey, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrEmpty(tagFilter) && !EntitySearch.HasTag(def.tags, tagFilter))
                    continue;
                if (!def.MatchesSearch(needle))
                    continue;
                output.Add(def);
            }
        }

        public void GetVariantSiblings(string speciesGroupId, List<SandboxActorDefinition> output)
        {
            output.Clear();
            if (definitions == null || string.IsNullOrWhiteSpace(speciesGroupId))
                return;

            for (int i = 0; i < definitions.Count; i++)
            {
                SandboxActorDefinition def = definitions[i];
                if (def != null && def.prefab != null &&
                    (string.Equals(def.speciesGroupId, speciesGroupId, StringComparison.Ordinal) ||
                     (def.category != SandboxActorCategory.Fan &&
                      string.Equals(def.personaId, speciesGroupId, StringComparison.Ordinal))))
                {
                    output.Add(def);
                }
            }
        }

        public void GetDistinctProjectGroups(List<string> keys, List<string> labels)
        {
            keys.Clear();
            labels.Clear();
            if (definitions == null) return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < definitions.Count; i++)
            {
                SandboxActorDefinition def = definitions[i];
                if (def == null || def.prefab == null || string.IsNullOrWhiteSpace(def.projectGroupKey))
                    continue;
                if (!seen.Add(def.projectGroupKey))
                    continue;
                keys.Add(def.projectGroupKey);
                labels.Add(!string.IsNullOrWhiteSpace(def.projectGroupLabel)
                    ? def.projectGroupLabel
                    : def.projectGroupKey);
            }
        }

        public static string GetCategoryLabel(SandboxActorCategory category)
        {
            switch (category)
            {
                case SandboxActorCategory.Streamer: return "主播";
                case SandboxActorCategory.SpHidden: return "SP隐藏";
                case SandboxActorCategory.Fan:      return "粉丝";
                default:                            return "其他";
            }
        }
    }
}
