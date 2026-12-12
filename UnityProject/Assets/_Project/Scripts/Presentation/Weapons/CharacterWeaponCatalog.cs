using System;
using UnityEngine;

namespace Chu2uDungeon.Presentation
{
    public enum WeaponEquipSlot
    {
        RightHand = 0,
        LeftHand = 1
    }

    /// <summary>
    /// Data-driven signature weapon / held prop specification supporting both multi-part Prefabs
    /// (with secondary PixelSpringBone chains such as KaguraSuzu's 5-color silk ribbons) and
    /// lightweight single-mesh fallbacks, plus per-weapon VFX tint & SFX tags.
    /// </summary>
    [Serializable]
    public sealed class WeaponDefinition
    {
        public string weaponId = "CosmicMic";
        public string displayName = "宇宙星辰麦克风";
        public WeaponEquipSlot slot = WeaponEquipSlot.RightHand;
        public GameObject weaponPrefab;
        public Mesh fallbackMesh;
        public Material fallbackMaterial;
        public Vector3 localPositionOffset = Vector3.zero;
        public Vector3 localEulerOffset = Vector3.zero;
        public Vector3 localScale = Vector3.one;
        public Color slashTintColor = Color.white;
        public Color castAccentColor = new Color(0.55f, 0.85f, 1f, 1f);
        public string sfxTag = "sfx_weapon_swing";
        public bool showDuringVictory = true;
    }

    /// <summary>
    /// Maps a character (or shared skin base such as Chu2u/Chu2uAlien or Buxianghuola/BuxianghuolaSwimsuit)
    /// to its default signature right-hand & left-hand weapon IDs.
    /// </summary>
    [Serializable]
    public sealed class CharacterWeaponBinding
    {
        public string characterId;
        public string defaultRightWeaponId;
        public string defaultLeftWeaponId = "";
    }

    /// <summary>
    /// Central data-driven Weapon Catalog ScriptableObject (Phase 2).
    /// Decouples character skins from signature weapons and supports runtime hot-swapping via ChibiArticulatedRig.EquipWeapon.
    /// </summary>
    [CreateAssetMenu(menuName = "Chu2uDungeon/Weapons/Character Weapon Catalog", fileName = "CharacterWeaponCatalog_Default")]
    public sealed class CharacterWeaponCatalog : ScriptableObject
    {
        public WeaponDefinition[] weapons = Array.Empty<WeaponDefinition>();
        public CharacterWeaponBinding[] characterBindings = Array.Empty<CharacterWeaponBinding>();

        public WeaponDefinition GetWeapon(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId) || weapons == null) return null;
            for (int i = 0; i < weapons.Length; i++)
            {
                var w = weapons[i];
                if (w != null && string.Equals(w.weaponId, weaponId, StringComparison.OrdinalIgnoreCase))
                    return w;
            }
            return null;
        }

        public bool TryResolveForCharacter(
            string charId,
            string baseCharId,
            out WeaponDefinition rightWeapon,
            out WeaponDefinition leftWeapon)
        {
            rightWeapon = null;
            leftWeapon = null;
            CharacterWeaponBinding binding = FindBinding(charId) ?? FindBinding(baseCharId);

            // Smart skin-prefix fallback (e.g., "BuxianghuolaSwimsuit" -> "Buxianghuola", "Chu2uAlien" -> "Chu2u")
            if (binding == null && !string.IsNullOrEmpty(charId) && characterBindings != null)
            {
                int bestLen = 0;
                for (int i = 0; i < characterBindings.Length; i++)
                {
                    var b = characterBindings[i];
                    if (b == null || string.IsNullOrEmpty(b.characterId)) continue;
                    if (charId.StartsWith(b.characterId, StringComparison.OrdinalIgnoreCase) && b.characterId.Length > bestLen)
                    {
                        binding = b;
                        bestLen = b.characterId.Length;
                    }
                }
            }

            if (binding != null)
            {
                rightWeapon = string.IsNullOrEmpty(binding.defaultRightWeaponId)
                    ? null
                    : GetWeapon(binding.defaultRightWeaponId);
                leftWeapon = string.IsNullOrEmpty(binding.defaultLeftWeaponId)
                    ? null
                    : GetWeapon(binding.defaultLeftWeaponId);
            }

            // Only fall back to PlaceholderWand when NEITHER hand has a signature weapon configured!
            // Characters with a LeftHand-only signature weapon (e.g. XiaoKioi's floating guitar) keep HandRSocket cleanly empty!
            if (rightWeapon == null && leftWeapon == null) rightWeapon = GetWeapon("PlaceholderWand");
            return rightWeapon != null || leftWeapon != null;
        }

        private CharacterWeaponBinding FindBinding(string id)
        {
            if (string.IsNullOrEmpty(id) || characterBindings == null) return null;
            for (int i = 0; i < characterBindings.Length; i++)
            {
                var b = characterBindings[i];
                if (b != null && string.Equals(b.characterId, id, StringComparison.OrdinalIgnoreCase))
                    return b;
            }
            return null;
        }
    }
}
