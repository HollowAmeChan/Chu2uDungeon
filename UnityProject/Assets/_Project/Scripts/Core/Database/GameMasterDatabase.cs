using System;
using System.Collections.Generic;
using UnityEngine;

namespace Chu2uDungeon.Core.Database
{
    [CreateAssetMenu(fileName = "GameMasterDatabase", menuName = "Chu2uDungeon/Database/Game Master Database")]
    public sealed class GameMasterDatabase : ScriptableObject
    {
        public List<CharacterDatabaseEntry> characters = new List<CharacterDatabaseEntry>();
        public List<MonsterDatabaseEntry> monsters = new List<MonsterDatabaseEntry>();
        public List<WeaponDatabaseEntry> weapons = new List<WeaponDatabaseEntry>();
        public List<ItemDatabaseEntry> items = new List<ItemDatabaseEntry>();

        private Dictionary<string, CharacterDatabaseEntry> _charById;
        private Dictionary<string, MonsterDatabaseEntry> _monsterById;
        private Dictionary<string, WeaponDatabaseEntry> _weaponById;
        private Dictionary<string, ItemDatabaseEntry> _itemById;
        private Dictionary<string, List<CharacterDatabaseEntry>> _charsByPersona;
        private Dictionary<string, List<MonsterDatabaseEntry>> _monstersByPersona;
        private Dictionary<string, List<WeaponDatabaseEntry>> _weaponsByEntity;
        private Dictionary<string, List<CharacterDatabaseEntry>> _charsByGroup;

        private void OnValidate() => InvalidateCache();

        /// <summary>Call after modifying serialized entries or replacing the master lists.</summary>
        public void InvalidateCache()
        {
            _charById = null;
            _monsterById = null;
            _weaponById = null;
            _itemById = null;
            _charsByPersona = null;
            _monstersByPersona = null;
            _weaponsByEntity = null;
            _charsByGroup = null;
        }

        private void EnsureCache()
        {
            if (_charById != null)
                return;

            _charById = new Dictionary<string, CharacterDatabaseEntry>(StringComparer.Ordinal);
            _monsterById = new Dictionary<string, MonsterDatabaseEntry>(StringComparer.Ordinal);
            _weaponById = new Dictionary<string, WeaponDatabaseEntry>(StringComparer.Ordinal);
            _itemById = new Dictionary<string, ItemDatabaseEntry>(StringComparer.Ordinal);
            _charsByPersona = new Dictionary<string, List<CharacterDatabaseEntry>>(StringComparer.Ordinal);
            _monstersByPersona = new Dictionary<string, List<MonsterDatabaseEntry>>(StringComparer.Ordinal);
            _weaponsByEntity = new Dictionary<string, List<WeaponDatabaseEntry>>(StringComparer.Ordinal);
            _charsByGroup = new Dictionary<string, List<CharacterDatabaseEntry>>(StringComparer.Ordinal);

            foreach (var entry in characters)
            {
                if (string.IsNullOrWhiteSpace(entry?.entityId))
                    continue;
                _charById[entry.entityId] = entry;
                foreach (string alias in entry.legacyIds ?? Array.Empty<string>())
                    AddAlias(_charById, alias, entry);
                AddToGroup(_charsByPersona, entry.personaId, entry);
                AddToGroup(_charsByGroup, entry.ProjectGroupKey, entry);
            }

            foreach (var entry in monsters)
            {
                if (string.IsNullOrWhiteSpace(entry?.monsterId))
                    continue;
                _monsterById[entry.monsterId] = entry;
                foreach (string alias in entry.legacyIds ?? Array.Empty<string>())
                    AddAlias(_monsterById, alias, entry);
                if (entry.IsFan)
                    AddToGroup(_monstersByPersona, entry.affiliatedPersonaId, entry);
            }

            foreach (var entry in weapons)
            {
                if (string.IsNullOrWhiteSpace(entry?.weaponId))
                    continue;
                _weaponById[entry.weaponId] = entry;
                AddAlias(_weaponById, entry.legacyWeaponId, entry);

                // Explicit costume bindings narrow ownership, e.g. Kioi's lantern vs XiaoKioi's guitar.
                if (entry.ownerEntityIds != null && entry.ownerEntityIds.Length > 0)
                {
                    foreach (string id in entry.ownerEntityIds)
                        AddToGroup(_weaponsByEntity, id, entry);
                    continue;
                }
                foreach (string persona in entry.ownerPersonaIds ?? Array.Empty<string>())
                {
                    if (persona != null && _charsByPersona.TryGetValue(persona, out var costumes))
                        foreach (var costume in costumes)
                            AddToGroup(_weaponsByEntity, costume.entityId, entry);
                }
            }

            foreach (var entry in items)
                if (!string.IsNullOrWhiteSpace(entry?.itemId))
                    _itemById[entry.itemId] = entry;
        }

        // A legacy ID must never shadow a permanent ID, regardless of insertion order.
        private static void AddAlias<T>(Dictionary<string, T> index, string alias, T entry)
        {
            if (!string.IsNullOrWhiteSpace(alias) && !index.ContainsKey(alias))
                index.Add(alias, entry);
        }

        private static void AddToGroup<T>(Dictionary<string, List<T>> groups, string key, T entry)
        {
            if (string.IsNullOrWhiteSpace(key))
                return;
            if (!groups.TryGetValue(key, out var list))
                groups.Add(key, list = new List<T>());
            list.Add(entry);
        }

        public bool TryGetCharacter(string idOrLegacy, out CharacterDatabaseEntry entry)
        {
            EnsureCache();
            return _charById.TryGetValue(idOrLegacy ?? string.Empty, out entry);
        }

        public bool TryGetMonster(string idOrLegacy, out MonsterDatabaseEntry entry)
        {
            EnsureCache();
            return _monsterById.TryGetValue(idOrLegacy ?? string.Empty, out entry);
        }

        public bool TryGetWeapon(string idOrLegacy, out WeaponDatabaseEntry entry)
        {
            EnsureCache();
            return _weaponById.TryGetValue(idOrLegacy ?? string.Empty, out entry);
        }

        public bool TryGetItem(string id, out ItemDatabaseEntry entry)
        {
            EnsureCache();
            return _itemById.TryGetValue(id ?? string.Empty, out entry);
        }

        public string ResolvePersonaId(string charIdOrLegacy)
        {
            if (string.IsNullOrWhiteSpace(charIdOrLegacy))
                return string.Empty;
            if (TryGetCharacter(charIdOrLegacy, out var character))
                return character.personaId ?? string.Empty;
            return _charsByPersona.ContainsKey(charIdOrLegacy) || _monstersByPersona.ContainsKey(charIdOrLegacy)
                ? charIdOrLegacy : string.Empty;
        }

        public void GetCharactersByPersona(string personaId, List<CharacterDatabaseEntry> output)
        {
            output.Clear();
            EnsureCache();
            if (_charsByPersona.TryGetValue(ResolvePersonaId(personaId), out var costumes))
                output.AddRange(costumes);
        }

        public void GetMonstersByPersona(string personaIdOrCharId, List<MonsterDatabaseEntry> output)
        {
            output.Clear();
            EnsureCache();
            if (_monstersByPersona.TryGetValue(ResolvePersonaId(personaIdOrCharId), out var fans))
                output.AddRange(fans);
        }

        public void GetWeaponsForCharacter(string charIdOrLegacy, List<WeaponDatabaseEntry> output)
        {
            output.Clear();
            if (TryGetCharacter(charIdOrLegacy, out var character) &&
                _weaponsByEntity.TryGetValue(character.entityId, out var owned))
                output.AddRange(owned);
        }

        /// <summary>Negative tier means all. Results follow the master list order.</summary>
        public void FilterCharacters(int tierFilter, string projectGroupKey, string tagFilter,
            string searchQuery, List<CharacterDatabaseEntry> output)
        {
            output.Clear();
            var source = characters;
            if (!string.IsNullOrWhiteSpace(projectGroupKey))
            {
                EnsureCache();
                if (!_charsByGroup.TryGetValue(projectGroupKey, out source))
                    return;
            }
            foreach (var entry in source)
            {
                if (entry == null || (tierFilter >= 0 && (int)entry.tier != tierFilter) ||
                    (!string.IsNullOrWhiteSpace(tagFilter) && !entry.HasTag(tagFilter)))
                    continue;
                if (entry.MatchesSearch(searchQuery))
                    output.Add(entry);
            }
        }

        /// <summary>Null booleans include both values. False selects wild monsters or non-bosses.</summary>
        public void FilterMonsters(string affiliatedPersonaFilter, bool? onlyFans, bool? onlyBoss,
            string tagFilter, string searchQuery, List<MonsterDatabaseEntry> output)
        {
            output.Clear();
            var source = monsters;
            if (!string.IsNullOrWhiteSpace(affiliatedPersonaFilter))
            {
                string personaId = ResolvePersonaId(affiliatedPersonaFilter);
                if (!_monstersByPersona.TryGetValue(personaId, out source))
                    return;
            }
            foreach (var entry in source)
            {
                if (entry == null || (onlyFans.HasValue && entry.IsFan != onlyFans.Value) ||
                    (onlyBoss.HasValue && entry.isBoss != onlyBoss.Value) ||
                    (!string.IsNullOrWhiteSpace(tagFilter) && !entry.HasTag(tagFilter)))
                    continue;
                if (entry.MatchesSearch(searchQuery))
                    output.Add(entry);
            }
        }

        public void GetDistinctCharacterGroupKeys(List<string> keys, List<string> labels)
        {
            keys.Clear();
            labels.Clear();
            EnsureCache();
            foreach (var group in _charsByGroup)
            {
                keys.Add(group.Key);
                labels.Add(group.Value[0].ProjectGroupLabel);
            }
        }

        public void GetAllTags(List<string> output)
        {
            output.Clear();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var character in characters) AddTags(character?.tags);
            foreach (var monster in monsters) AddTags(monster?.tags);
            foreach (var weapon in weapons) AddTags(weapon?.tags);
            foreach (var item in items) AddTags(item?.tags);

            void AddTags(string[] tags)
            {
                if (tags == null)
                    return;
                foreach (string tag in tags)
                    if (!string.IsNullOrWhiteSpace(tag) && seen.Add(tag))
                        output.Add(tag);
            }
        }
    }
}
