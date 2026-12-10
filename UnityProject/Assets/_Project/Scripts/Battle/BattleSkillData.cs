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

        // --- Hidden Support Slot Covenant Skills ---
        public static readonly BattleSkillData SupportVioletAmplify = new BattleSkillData
        {
            Id = "support_violet_amp",
            DisplayName = "【支援】紫波增幅",
            Description = "由助战宇宙猫连携授予：我方全体攻击力 +25% 持续 3 回合",
            SpCost = 4,
            PowerMultiplier = 0.25f,
            FlatBonus = 3,
            EffectKind = SkillEffectKind.BuffAttack,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        public static readonly BattleSkillData SupportViridisRegen = new BattleSkillData
        {
            Id = "support_viridis_regen",
            DisplayName = "【支援】绿芽舒缓",
            Description = "由植物园助战连携授予：回复我方全体生命值",
            SpCost = 5,
            PowerMultiplier = 1.15f,
            FlatBonus = 16,
            EffectKind = SkillEffectKind.Heal,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        public static readonly BattleSkillData SupportSumireVeil = new BattleSkillData
        {
            Id = "support_sumire_veil",
            DisplayName = "【支援】暮蓝护幕",
            Description = "由深渊助战连携授予：我方全体防御力 +28% 持续 3 回合",
            SpCost = 4,
            PowerMultiplier = 0.28f,
            FlatBonus = 3,
            EffectKind = SkillEffectKind.BuffDefense,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        // --- Komatsu Midori (小松绿) Signature Skills ---
        public static readonly BattleSkillData ViridisLeafSwipe = new BattleSkillData
        {
            Id = "komatsu_leaf_swipe",
            DisplayName = "嫩叶实验挥击",
            Description = "前排温和近战打击（无SP消耗）",
            SpCost = 0,
            PowerMultiplier = 0.98f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.PhysicalDamage,
            Pattern = TargetPattern.SingleUnit,
            TargetsAllies = false,
            IsMelee = true
        };

        public static readonly BattleSkillData PhotosynthesisWave = new BattleSkillData
        {
            Id = "komatsu_photo_heal",
            DisplayName = "光合复苏波",
            Description = "远程释放温室光波，为我方全体大幅回血",
            SpCost = 6,
            PowerMultiplier = 1.50f,
            FlatBonus = 22,
            EffectKind = SkillEffectKind.Heal,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        public static readonly BattleSkillData SporeMatrix = new BattleSkillData
        {
            Id = "komatsu_spore_matrix",
            DisplayName = "温室孢子矩阵",
            Description = "远程释放十字孢子电波，命中最多4格敌人",
            SpCost = 6,
            PowerMultiplier = 1.18f,
            FlatBonus = 4,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.CrossAdjacent,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData BotanicalBarrier = new BattleSkillData
        {
            Id = "komatsu_bio_barrier",
            DisplayName = "生态培养护盾",
            Description = "全队防御 +28% 持续 3 回合",
            SpCost = 5,
            PowerMultiplier = 0.28f,
            FlatBonus = 3,
            EffectKind = SkillEffectKind.BuffDefense,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        // --- Sumire (枝堇) Signature Skills ---
        public static readonly BattleSkillData SumireVinePierce = new BattleSkillData
        {
            Id = "sumire_vine_pierce",
            DisplayName = "紫藤暗刺",
            Description = "高速近战单体突刺（无SP消耗）",
            SpCost = 0,
            PowerMultiplier = 1.08f,
            FlatBonus = 3,
            EffectKind = SkillEffectKind.PhysicalDamage,
            Pattern = TargetPattern.SingleUnit,
            TargetsAllies = false,
            IsMelee = true
        };

        public static readonly BattleSkillData AbyssalNocturne = new BattleSkillData
        {
            Id = "sumire_abyss_nocturne",
            DisplayName = "深渊夜曲横扫",
            Description = "横扫敌方一整排的高速暗影电波",
            SpCost = 6,
            PowerMultiplier = 1.24f,
            FlatBonus = 4,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.EntireRow,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData ShadowColumnPierce = new BattleSkillData
        {
            Id = "sumire_shadow_pierce",
            DisplayName = "溶洞晶柱穿刺",
            Description = "纵列贯通敌方前排与后排（2格）",
            SpCost = 5,
            PowerMultiplier = 1.38f,
            FlatBonus = 4,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.ColumnPierce,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData TwilightVeil = new BattleSkillData
        {
            Id = "sumire_twilight_veil",
            DisplayName = "暮蓝共鸣帷幕",
            Description = "鼓舞全队攻击力 +26% 持续 3 回合",
            SpCost = 5,
            PowerMultiplier = 0.26f,
            FlatBonus = 3,
            EffectKind = SkillEffectKind.BuffAttack,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        // --- Chlorophyll & Pink Axolotl Fan Skills ---
        public static readonly BattleSkillData ChubbyPeck = new BattleSkillData
        {
            Id = "chloro_peck",
            DisplayName = "肥鸡萌啄",
            Description = "滚圆扑击敌方单体（无SP消耗）",
            SpCost = 0,
            PowerMultiplier = 0.96f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.PhysicalDamage,
            Pattern = TargetPattern.SingleUnit,
            TargetsAllies = false,
            IsMelee = true
        };

        public static readonly BattleSkillData SproutGuardSong = new BattleSkillData
        {
            Id = "chloro_sprout_guard",
            DisplayName = "叶绿光合护壁",
            Description = "提升我方全体防御力 2 回合",
            SpCost = 4,
            PowerMultiplier = 0.24f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.BuffDefense,
            Pattern = TargetPattern.AllSide,
            TargetsAllies = true,
            IsMelee = false
        };

        public static readonly BattleSkillData AxolotlBubbleShot = new BattleSkillData
        {
            Id = "axolotl_bubble",
            DisplayName = "深海泡泡点射",
            Description = "远程吐出电波水泡攻击单体（无SP消耗）",
            SpCost = 0,
            PowerMultiplier = 0.96f,
            FlatBonus = 2,
            EffectKind = SkillEffectKind.SignalDamage,
            Pattern = TargetPattern.SingleUnit,
            TargetsAllies = false,
            IsMelee = false
        };

        public static readonly BattleSkillData GillRippleHeal = new BattleSkillData
        {
            Id = "axolotl_gill_heal",
            DisplayName = "粉鳃涟漪治愈",
            Description = "舒缓全队精神与体力的治愈涟漪",
            SpCost = 5,
            PowerMultiplier = 1.25f,
            FlatBonus = 16,
            EffectKind = SkillEffectKind.Heal,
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
