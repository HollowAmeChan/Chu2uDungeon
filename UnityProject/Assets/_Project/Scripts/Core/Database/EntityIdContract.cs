using System;
using System.Globalization;

namespace Chu2uDungeon.Core.Database
{
    public enum EntityTier { Standard = 0, SpHidden = 1 }
    public enum ItemCategory { Consumable = 0, Material = 1, KeyItem = 2, Accessory = 3, Special = 4 }
    public enum LabZoneKind { Characters = 0, FansAndMonsters = 1, Environments = 2, Theater = 3, FreeSandbox = 4 }

    public readonly struct ParsedCharacterId
    {
        public EntityTier Tier { get; }
        public string ProjectCode { get; }
        public string SubProjectCode { get; }
        public int Generation { get; }
        public string PersonaCode { get; }
        public string CostumeCode { get; }
        public string PersonaId { get; }

        internal ParsedCharacterId(EntityTier tier, string[] parts, int generation, string personaId)
        {
            Tier = tier;
            ProjectCode = parts[1];
            SubProjectCode = parts[2];
            Generation = generation;
            PersonaCode = parts[4];
            CostumeCode = parts.Length == 6 ? parts[5] : string.Empty;
            PersonaId = personaId;
        }
    }

    /// <summary>Builders normalize source codes. Parsers only accept canonical, uppercase IDs.</summary>
    public static class EntityIdContract
    {
        public static string BuildPersonaId(EntityTier tier, string projectCode, string subProjectCode,
            int generation, string personaCode)
        {
            string group = BuildProjectGroupKey(tier, projectCode, subProjectCode, generation);
            string prefix = tier == EntityTier.SpHidden ? "SP_NONE_NONE_00" : "STD_" + group;
            return prefix + "_" + Code(personaCode, nameof(personaCode));
        }

        public static string BuildCharacterEntityId(string personaId, string costumeCode)
        {
            if (!TryParsePersonaId(personaId, out _))
                throw new ArgumentException("Expected a canonical persona ID.", nameof(personaId));
            return personaId + "_" + Code(costumeCode, nameof(costumeCode));
        }

        public static string BuildMonsterId(string speciesCode, string variantCode) =>
            "MON_" + Code(speciesCode, nameof(speciesCode)) + "_" + Code(variantCode, nameof(variantCode), true);

        public static string BuildWeaponId(string code) => "WPN_" + Code(code, nameof(code), true);

        public static string BuildItemId(string categoryCode, string code)
        {
            string category = Code(categoryCode, nameof(categoryCode));
            if (category != "CONS" && category != "MAT" && category != "KEY" &&
                category != "ACC" && category != "SPEC")
                throw new ArgumentException("Unknown item category.", nameof(categoryCode));
            return "ITM_" + category + "_" + Code(code, nameof(code), true);
        }

        public static bool TryParseCharacterEntityId(string entityId, out ParsedCharacterId parsed) =>
            TryParse(entityId, true, out parsed);

        public static bool TryParsePersonaId(string personaId, out ParsedCharacterId parsed) =>
            TryParse(personaId, false, out parsed);

        private static bool TryParse(string id, bool hasCostume, out ParsedCharacterId parsed)
        {
            parsed = default;
            if (string.IsNullOrEmpty(id))
                return false;

            string[] parts = id.Split('_');
            if (parts.Length != (hasCostume ? 6 : 5) || (parts[0] != "STD" && parts[0] != "SP") ||
                !ValidCode(parts[1]) || !ValidCode(parts[2]) || !ValidCode(parts[4]) ||
                (hasCostume && !ValidCode(parts[5])))
                return false;

            string digits = parts[3];
            if (digits.Length != 2 || !IsDigit(digits[0]) || !IsDigit(digits[1]))
                return false;

            int generation = (digits[0] - '0') * 10 + (digits[1] - '0');
            EntityTier tier = parts[0] == "SP" ? EntityTier.SpHidden : EntityTier.Standard;
            if (tier == EntityTier.SpHidden && !IsHiddenGroup(parts[1], parts[2], generation))
                return false;

            string personaId = hasCostume ? id.Substring(0, id.LastIndexOf('_')) : id;
            parsed = new ParsedCharacterId(tier, parts, generation, personaId);
            return true;
        }

        public static string BuildProjectGroupKey(EntityTier tier, string projectCode, string subProjectCode,
            int generation)
        {
            if (generation < 0 || generation > 99)
                throw new ArgumentOutOfRangeException(nameof(generation));
            string project = Code(projectCode, nameof(projectCode));
            string sub = Code(subProjectCode, nameof(subProjectCode));
            if (tier == EntityTier.SpHidden)
            {
                if (!IsHiddenGroup(project, sub, generation))
                    throw new ArgumentException("SP personas must use NONE_NONE_00.");
                return "SP_NONE";
            }
            if (tier != EntityTier.Standard)
                throw new ArgumentOutOfRangeException(nameof(tier));

            return project + "_" + sub + "_" + generation.ToString("D2", CultureInfo.InvariantCulture);
        }

        public static string BuildProjectGroupLabel(EntityTier tier, string projectCode, string subProjectCode,
            int generation)
        {
            if (tier == EntityTier.SpHidden)
                return "SP 隐藏";

            string project = Code(projectCode, nameof(projectCode));
            string sub = Code(subProjectCode, nameof(subProjectCode));
            if (sub != "MAIN" && sub != "NONE")
                project += " " + sub;
            return generation == 0 ? project : project + " " + generation.ToString(CultureInfo.InvariantCulture) + "期";
        }

        private static bool IsHiddenGroup(string project, string sub, int generation) =>
            project == "NONE" && sub == "NONE" && generation == 0;

        private static string Code(string value, string parameterName, bool allowSegments = false)
        {
            string normalized = value?.ToUpperInvariant();
            if (!ValidCode(normalized, allowSegments))
                throw new ArgumentException("Expected a nonempty ASCII alphanumeric code.", parameterName);
            return normalized;
        }

        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        private static bool ValidCode(string value, bool allowSegments = false)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if ((c >= 'A' && c <= 'Z') || IsDigit(c))
                    continue;
                if (!allowSegments || c != '_' || i == 0 || i == value.Length - 1 || value[i - 1] == '_')
                    return false;
            }
            return true;
        }
    }
}
