using System;
using System.Collections.Generic;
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
        public string displayName;
        public SandboxActorCategory category;
        public string speciesGroupId;
        public string affiliatedStreamerId;
        public GameObject prefab;
        public float footprintRadius = 0.35f;
        public float pickHeight = 1.25f;
        public float defaultScale = 1.0f;
        public SandboxCapabilityFlags capabilities;

        public bool HasCapability(SandboxCapabilityFlags flag) => (capabilities & flag) == flag;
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
                if (def != null && !string.IsNullOrWhiteSpace(def.actorId))
                    _lookup[def.actorId] = def;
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
            output.Clear();
            if (definitions == null)
                return;

            bool hasSearch = !string.IsNullOrWhiteSpace(searchQuery);
            string needle = hasSearch ? searchQuery.Trim() : null;

            for (int i = 0; i < definitions.Count; i++)
            {
                SandboxActorDefinition def = definitions[i];
                if (def == null || def.prefab == null)
                    continue;
                if (categoryFilter >= 0 && (int)def.category != categoryFilter)
                    continue;
                if (hasSearch)
                {
                    bool matchName = !string.IsNullOrEmpty(def.displayName) &&
                                     def.displayName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool matchId = !string.IsNullOrEmpty(def.actorId) &&
                                   def.actorId.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!matchName && !matchId)
                        continue;
                }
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
                    string.Equals(def.speciesGroupId, speciesGroupId, StringComparison.Ordinal))
                {
                    output.Add(def);
                }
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
