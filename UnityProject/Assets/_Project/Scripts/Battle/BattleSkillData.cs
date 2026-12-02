using System;
using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    [Serializable]
    public class BattleSkillData
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public int SpCost;
        public float PowerMultiplier;
        public int FlatBonus;
        public SkillEffectKind EffectKind;
        public TargetPattern Pattern;
        public bool TargetsAllies;
        public bool IsMelee;

        public string PatternShortLabel()
        {
            switch (Pattern)
            {
                case TargetPattern.SingleUnit:    return "单体";
                case TargetPattern.EntireRow:     return "横排";
                case TargetPattern.ColumnPierce:  return "纵列";
                case TargetPattern.CrossAdjacent: return "十字";
                case TargetPattern.AllSide:       return TargetsAllies ? "我方全体" : "敌方全体";
                default:                          return "自身";
            }
        }
    }

    /// <summary>
    /// Central data-driven skill catalog for Floor 1 Vertical Slice (Chu2u + 5-color Cosmic Cats + Support Covenant skills).
    /// </summary>
    public static class BattleSkillCatalog
    {
        // --- Chu2u (羽啾) Signature Skills ---
        public static readonly BattleSkillData GlowstickStrike = new BattleSkillData
        {
            Id = "chu2u_glowstick",
            DisplayName = "应援棒连击",
            Description = "前排近战单体打击（无SP消耗）",
            SpCost = 0,
            PowerMultiplier = 1.05f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.PhysicalDamage,
            Pattern = TargetPattern.SingleUnit,
            TargetsAllies = false,
            IsMelee = true
        };

        public static readonly BattleSkillData CatEarWaveSweep = new BattleSkillData
        {
            Id = "chu2u_wave_sweep",
            DisplayName = "猫耳电波扫射",
            Description = "横扫敌方一整排（最多6格）的远程电波冲击",
            SpCost = 6,
            PowerMultiplier = 1.15f,
            FlatBonus = 4,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.EntireRow,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData SpySignalBeam = new BattleSkillData
        {
            Id = "chu2u_spy_beam",
            DisplayName = "外星天线穿透",
            Description = "纵列穿透敌方前排与后排（2格）的高能电波",
            SpCost = 5,
            PowerMultiplier = 1.35f,
            FlatBonus = 4,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.ColumnPierce,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData StreamBarrier = new BattleSkillData
        {
            Id = "chu2u_stream_barrier",
            DisplayName = "直播间应援盾",
            Description = "提升我方全体防御力 3 回合",
            SpCost = 5,
            PowerMultiplier = 0.25f,
            FlatBonus = 3,
            EffectKind = SkillEffectKind.BuffDefense,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        // --- Cosmic Cat Ally Skills ---
        public static readonly BattleSkillData JellyHeadbutt = new BattleSkillData
        {
            Id = "cat_jelly_butt",
            DisplayName = "果冻弹跳头槌",
            Description = "前排单体物理冲撞（无SP消耗）",
            SpCost = 0,
            PowerMultiplier = 1.00f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.PhysicalDamage,
            Pattern = TargetPattern.SingleUnit,
            TargetsAllies = false,
            IsMelee = true
        };

        public static readonly BattleSkillData MintGuardPose = new BattleSkillData
        {
            Id = "cat_mint_guard",
            DisplayName = "薄荷软Q护壁",
            Description = "自身防御姿态并大幅提升全队本轮防线",
            SpCost = 4,
            PowerMultiplier = 0.22f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.BuffDefense,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        public static readonly BattleSkillData BlueLaserPierce = new BattleSkillData
        {
            Id = "cat_blue_pierce",
            DisplayName = "天蓝星轨光束",
            Description = "远程纵列穿透敌方前后排（2格）",
            SpCost = 5,
            PowerMultiplier = 1.25f,
            FlatBonus = 3,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.ColumnPierce,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData BlueberryHeal = new BattleSkillData
        {
            Id = "cat_blue_heal",
            DisplayName = "星尘薄荷应援",
            Description = "回复我方全体生命值",
            SpCost = 6,
            PowerMultiplier = 1.35f,
            FlatBonus = 18,
            EffectKind = SkillEffectKind.Heal,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        public static readonly BattleSkillData LemonCrossBurst = new BattleSkillData
        {
            Id = "cat_yellow_cross",
            DisplayName = "柠檬星爆十字",
            Description = "远程轰击敌方目标及其上下左右十字格（最多4格）",
            SpCost = 6,
            PowerMultiplier = 1.22f,
            FlatBonus = 4,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.CrossAdjacent,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData StarlightShot = new BattleSkillData
        {
            Id = "cat_star_shot",
            DisplayName = "星光远程点射",
            Description = "远程单体电波射击（后排无衰减，无SP消耗）",
            SpCost = 0,
            PowerMultiplier = 0.95f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.SingleUnit,
            TargetsAllies = false,
            IsMelee = false
        };

        // --- Hidden Support Slot Covenant Skill (unlocked when Purple Cosmic Cat is in Support!) ---
        public static readonly BattleSkillData SupportVioletAmplify = new BattleSkillData
        {
            Id = "support_violet_amp",
            DisplayName = "【支援】紫波增幅",
            Description = "由隐藏支援位宇宙猫发动：全队攻击力 +25% 持续 3 回合",
            SpCost = 4,
            PowerMultiplier = 0.25f,
            FlatBonus = 3,
            EffectKind = SkillEffectKind.BuffAttack,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        // --- Universal Guard ---
        public static readonly BattleSkillData GuardAction = new BattleSkillData
        {
            Id = "common_guard",
            DisplayName = "防御蓄力",
            Description = "本回合减伤 45% 并回复 4 SP",
            SpCost = 0,
            PowerMultiplier = 0f,
            FlatBonus = 4,
            EffectKind = SkillEffectKind.Guard,
            Pattern = TargetPattern.Self,
            TargetsAllies = true,
            IsMelee = false
        };

        // --- Enemy Giant Cosmic Cat Skills ---
        public static readonly BattleSkillData EnemyGiantSlam = new BattleSkillData
        {
            Id = "enemy_giant_slam",
            DisplayName = "巨猫泰山压顶",
            Description = "近战单体猛撞",
            SpCost = 0,
            PowerMultiplier = 1.0f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.PhysicalDamage,
            Pattern = TargetPattern.SingleUnit,
            TargetsAllies = false,
            IsMelee = true
        };

        public static readonly BattleSkillData EnemyStaticWave = new BattleSkillData
        {
            Id = "enemy_static_wave",
            DisplayName = "失控杂波横扫",
            Description = "远程电波横扫我方一整排",
            SpCost = 0,
            PowerMultiplier = 0.78f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.EntireRow,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData EnemyFoeCataclysm = new BattleSkillData
        {
            Id = "enemy_foe_cataclysm",
            DisplayName = "暴走红波震荡",
            Description = "FOE 专属强力远程十字震荡",
            SpCost = 0,
            PowerMultiplier = 1.12f,
            FlatBonus = 5,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.CrossAdjacent,
            TargetsAllies = false,
            IsMelee = false
        };
    }
}
