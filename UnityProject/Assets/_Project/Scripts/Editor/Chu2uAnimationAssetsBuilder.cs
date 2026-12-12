using System.Collections.Generic;
using System.IO;
using Chu2uDungeon.Core;
using Chu2uDungeon.Presentation;
using UnityEditor;
using UnityEngine;

namespace Chu2uDungeon.Editor
{
    /// <summary>
    /// Builds and maintains the universal 20-clip 12 FPS ChibiAnimLibrary,
    /// per-character ChibiAnimOverrideSets, and lightweight pixel-palette prop meshes.
    /// </summary>
    public static class Chu2uAnimationAssetsBuilder
    {
        private const string AnimRootDir = "Assets/_Project/Data/Animations";
        private const string BaseClipsDir = AnimRootDir + "/Base";
        private const string OverridesDir = AnimRootDir + "/Overrides";
        private const string LibraryPath = AnimRootDir + "/ChibiAnimLibrary_Default.asset";
        private const string PropsMeshDir = "Assets/_Project/Art/Models/Props";

        [MenuItem("Chu2u/Animation/Rebuild 20 Universal Clips & Props")]
        public static ChibiAnimLibrary BuildAllAnimationAssets()
        {
            Directory.CreateDirectory(Path.GetFullPath(BaseClipsDir));
            Directory.CreateDirectory(Path.GetFullPath(OverridesDir));
            Directory.CreateDirectory(Path.GetFullPath(PropsMeshDir));

            var lib = AssetDatabase.LoadAssetAtPath<ChibiAnimLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<ChibiAnimLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            var clips = new ChibiAnimClip[21];
            for (int i = 0; i < 21; i++)
            {
                var id = (ChibiAnimId)i;
                string clipPath = $"{BaseClipsDir}/Anim_{i:00}_{id}.asset";
                var template = ChibiDefaultAnimFactory.CreateClip(id, markRuntimeOnly: true);

                var asset = AssetDatabase.LoadAssetAtPath<ChibiAnimClip>(clipPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<ChibiAnimClip>();
                    CopyClipData(template, asset);
                    AssetDatabase.CreateAsset(asset, clipPath);
                }
                else
                {
                    CopyClipData(template, asset);
                    EditorUtility.SetDirty(asset);
                }
                Object.DestroyImmediate(template);
                clips[i] = asset;
            }

            lib.clips = clips;
            EditorUtility.SetDirty(lib);

            BuildCharacterOverrideSet(
                "KomatsuMidori",
                new[] { "16 温柔笑", "17 发呆", "18 发现星", "19 鼓脸", "20 花粉喷嚏", "21 治愈祈祷", "22 晕乎", "23 嚼嚼" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Chu2u",
                new[] { "16 豆眼吐舌", "17 鬼马Wink", "18 中二星眼", "19 邪魅猫笑", "20 电波过载", "21 打游死鱼", "22 震撼⊙⊙", "23 应援爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = (int)ChibiExpression.Battle },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = (int)ChibiExpression.Happy },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = (int)ChibiExpression.Starry },
                });

            BuildCharacterOverrideSet(
                "Sumire",
                new[] { "16 招牌大牙", "17 哥特冷眼", "18 小粉螈融", "19 优雅Wink", "20 腹黑微笑", "21 陶醉", "22 暗夜觉醒", "23 泪眼委屈" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 16 },
                });

            BuildCharacterOverrideSet(
                "Diudiu",
                new[] { "16 鼠咪嘴", "17 推镜光", "18 死鱼眼", "19 发芽星", "20 嚼奶酪", "21 害羞蹭", "22 漏电震", "23 蓝紫心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Buxianghuola",
                new[] { "16 兔耳灵动", "17 铃铛清响", "18 茶点微笑", "19 红脸害羞", "20 巫女祈福", "21 嚼嚼团子", "22 不响嘘嘘", "23 红宝爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Hazel",
                new[] { "16 死鱼眼", "17 眯眼说教", "18 XD大笑", "19 白圈震惊", "20 风纪驳回", "21 风纪通过", "22 喇叭喊话", "23 果冻陶醉" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Izayoi",
                new[] { "16 浣熊竖耳", "17 奉茶微笑", "18 元气认真", "19 金铃眨眼", "20 偷吃团子", "21 害羞女仆", "22 软乎蹭蹭", "23 粉色爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Mizuki",
                new[] { "16 实验好奇", "17 兔耳眨眼", "18 数据扫描", "19 试剂翻车", "20 兔兔甜笑", "21 机灵得意", "22 害羞研究", "23 樱粉爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Liko",
                new[] { "16 兔耳灵动", "17 咔哧胡萝卜", "18 外星射击", "19 暖橙星光", "20 元气眨眼", "21 兔兔害羞", "22 俏皮坏笑", "23 暖橙爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Kloa",
                new[] { "16 圣洁微笑", "17 腹黑眯眼", "18 慵懒微蔑", "19 圣洁祈祷", "20 小恶魔眨眼", "21 娇羞微醺", "22 恶魔觉醒", "23 金色爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "KuonRei",
                new[] { "16 数字开机", "17 无限眨眼", "18 温柔软笑", "19 系统宕机", "20 萌袖撒娇", "21 数据库专注", "22 治愈贴贴", "23 暖粉爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "XiaoRei",
                new[] { "16 蜜瓜开心", "17 汉堡嚼嚼", "18 贝雷帽眨眼", "19 迷糊困困", "20 书包害羞", "21 好奇瞪眼", "22 奶凶鼓腮", "23 薄荷粉心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Kioi",
                new[] { "16 提灯微笑", "17 雨夜发呆", "18 幽灵吓人", "19 静谧祈愿", "20 精灵眨眼", "21 轻纱微羞", "22 幽焰觉醒", "23 粉红爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "XiaoKioi",
                new[] { "16 呆滞盯", "17 喝奶开心", "18 幽灵吓人", "19 豆豆星星眼", "20 迷糊豆豆", "21 鼓腮奶凶", "22 萌萌眨眼", "23 粉红爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Mofu",
                new[] { "16 狗狗竖耳", "17 天使眨眼", "18 毛绒打盹", "19 啃骨嚼嚼", "20 狗狗慌张", "21 小犬坏笑", "22 毛绒害羞", "23 粉樱爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Nori",
                new[] { "16 酷飒坏笑", "17 朋克眨眼", "18 挑眉墨镜", "19 摇滚露齿", "20 辣妹调皮", "21 朋克脸红", "22 震惊炸毛", "23 绯红爱心" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 22 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            BuildCharacterOverrideSet(
                "Mei",
                new[] { "16 虎牙甜笑", "17 莓果眨眼", "18 鼓腮气呼", "19 鬼脸吐舌", "20 SOS慌张", "21 俏皮小牙", "22 玫瑰微羞", "23 星梦心眼" },
                new[]
                {
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.TalkNod, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.AttackMelee, expressionSlot = 21 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SkillCast, expressionSlot = 17 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LowHp, expressionSlot = 18 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.SurprisedJump, expressionSlot = 20 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.GetItem, expressionSlot = 16 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.LevelUp, expressionSlot = 19 },
                    new ChibiAnimOverrideSet.ExpressionOverride { animId = ChibiAnimId.Victory, expressionSlot = 23 },
                });

            EnsurePropMeshes();
            AssetDatabase.SaveAssets();
            return lib;
        }

        public static ChibiAnimOverrideSet LoadOverrideSet(string charName)
        {
            return AssetDatabase.LoadAssetAtPath<ChibiAnimOverrideSet>($"{OverridesDir}/Override_{charName}.asset");
        }

        public static Mesh GetCharacterWeaponMesh(string charName)
        {
            EnsurePropMeshes();
            string signatureObj = charName switch
            {
                "KomatsuMidori" => "Weapon_WateringCan.obj",
                "Sumire" => "Weapon_WisteriaGrimoire.obj",
                "Diudiu" => "Weapon_GiantSteelSpoon.obj",
                "Buxianghuola" => "Weapon_GreatGohei_Body.obj",
                "BuxianghuolaSwimsuit" => "Weapon_KaguraSuzu_Body.obj",
                "Hazel" => "Weapon_Megaphone.obj",
                "HazelSchool" => "Weapon_Megaphone.obj",
                "HazelChef" => "Weapon_Megaphone.obj",
                "HazelWhiteDress" => "Weapon_Megaphone.obj",
                "Izayoi" => "Weapon_IzayoiKatana.obj",
                "Liko" => "Weapon_LikoAlienPistol.obj",
                "Mizuki" => "Weapon_PrimogemCrystal.obj",
                "MizukiWitch" => "Weapon_PrimogemCrystal.obj",
                "MizukiJirai" => "Weapon_PrimogemCrystal.obj",
                "Kioi" => "Weapon_KioiLantern_Body.obj",
                "XiaoKioi" => "Weapon_XiaoKioiGuitar.obj",
                "Mei" => "Weapon_MeiScythe_Body.obj",
                _ => null
            };
            if (!string.IsNullOrEmpty(signatureObj))
            {
                Mesh sigMesh = Chu2uSignatureWeaponsBuilder.LoadPrimaryMesh(signatureObj);
                if (sigMesh != null) return sigMesh;
            }

            return AssetDatabase.LoadAssetAtPath<Mesh>($"{PropsMeshDir}/Mesh_Prop_StarWand.asset");
        }

        public static Mesh GetShieldMesh()
        {
            // Retired: Guard uses two-handed brace + front translucent hex Force-Field Barrier VFX (`GetGuardBarrierMesh()`).
            return null;
        }

        public static Mesh GetGuardBarrierMesh()
        {
            EnsurePropMeshes();
            return AssetDatabase.LoadAssetAtPath<Mesh>($"{PropsMeshDir}/Mesh_Vfx_GuardBarrier.asset");
        }

        public static Mesh GetOverheadItemMesh()
        {
            EnsurePropMeshes();
            return AssetDatabase.LoadAssetAtPath<Mesh>($"{PropsMeshDir}/Mesh_Prop_TreasureStarItem.asset");
        }

        public static Mesh GetAuraCylinderMesh()
        {
            EnsurePropMeshes();
            return AssetDatabase.LoadAssetAtPath<Mesh>($"{PropsMeshDir}/Mesh_Vfx_AuraCylinder.asset");
        }

        private static void CopyClipData(ChibiAnimClip src, ChibiAnimClip dst)
        {
            dst.animId = src.animId;
            dst.displayName = src.displayName;
            dst.wrapMode = src.wrapMode;
            dst.returnFallbackId = src.returnFallbackId;
            dst.loopStartFrame = src.loopStartFrame;
            dst.frames = (ChibiAnimKeyframe[])src.frames.Clone();
            dst.InvalidateCache();
        }

        private static void BuildCharacterOverrideSet(
            string charName,
            string[] uniqueLabels,
            ChibiAnimOverrideSet.ExpressionOverride[] exprOverrides)
        {
            string path = $"{OverridesDir}/Override_{charName}.asset";
            var set = AssetDatabase.LoadAssetAtPath<ChibiAnimOverrideSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ChibiAnimOverrideSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            set.characterId = charName;
            set.uniqueExpressionLabels = uniqueLabels;
            set.expressionOverrides = exprOverrides;
            set.clipOverrides ??= System.Array.Empty<ChibiAnimOverrideSet.ClipOverride>();
            EditorUtility.SetDirty(set);
        }

        private static void EnsurePropMeshes()
        {
            Directory.CreateDirectory(Path.GetFullPath(PropsMeshDir));
            SaveOrUpdateBoxMesh("Mesh_Prop_StarWand.asset", new[]
            {
                // Sleek grip + glowing purple shaft + big crisp yellow star/crystal head
                new BoxSpec(Vector3.zero, new Vector3(0.045f, 0.14f, 0.045f), Chu2uPalette.SwatchUV(0, 3)),
                new BoxSpec(new Vector3(0f, 0.22f, 0f), new Vector3(0.036f, 0.34f, 0.036f), Chu2uPalette.SwatchUV(1, 8)),
                new BoxSpec(new Vector3(0f, 0.43f, 0f), new Vector3(0.14f, 0.14f, 0.06f), Chu2uPalette.SwatchUV(0, 11)),
                new BoxSpec(new Vector3(0f, 0.43f, 0f), new Vector3(0.08f, 0.20f, 0.055f), Chu2uPalette.SwatchUV(0, 11)),
                new BoxSpec(new Vector3(0f, 0.43f, 0f), new Vector3(0.20f, 0.08f, 0.055f), Chu2uPalette.SwatchUV(1, 10)),
            });

            SaveOrUpdateBoxMesh("Mesh_Prop_LeafStaff.asset", new[]
            {
                // Botanist warm wooden staff + leaf wing + sunny yellow blossom core
                new BoxSpec(new Vector3(0f, 0.18f, 0f), new Vector3(0.042f, 0.46f, 0.042f), Chu2uPalette.SwatchUV(4, 6)),
                new BoxSpec(new Vector3(-0.07f, 0.40f, 0f), new Vector3(0.10f, 0.07f, 0.045f), Chu2uPalette.SwatchUV(2, 5)),
                new BoxSpec(new Vector3(0.07f, 0.40f, 0f), new Vector3(0.10f, 0.07f, 0.045f), Chu2uPalette.SwatchUV(2, 5)),
                new BoxSpec(new Vector3(0f, 0.46f, 0f), new Vector3(0.13f, 0.13f, 0.07f), Chu2uPalette.SwatchUV(2, 2)),
            });

            SaveOrUpdateBoxMesh("Mesh_Prop_ThornBlade.asset", new[]
            {
                // Gothic short blade: dark hilt + violet crossguard + silver-rose blade
                new BoxSpec(new Vector3(0f, 0.02f, 0f), new Vector3(0.046f, 0.14f, 0.046f), Chu2uPalette.SwatchUV(3, 1)),
                new BoxSpec(new Vector3(0f, 0.11f, 0f), new Vector3(0.15f, 0.045f, 0.06f), Chu2uPalette.SwatchUV(3, 3)),
                new BoxSpec(new Vector3(0f, 0.31f, 0f), new Vector3(0.075f, 0.36f, 0.036f), Chu2uPalette.SwatchUV(1, 11)),
                new BoxSpec(new Vector3(0f, 0.50f, 0f), new Vector3(0.045f, 0.07f, 0.032f), Chu2uPalette.SwatchUV(3, 4)),
            });

            SaveOrUpdateDrawstringClothPouchMesh("Mesh_Prop_TreasureStarItem.asset");
            SaveOrUpdateAuraCylinderMesh("Mesh_Vfx_AuraCylinder.asset");
            SaveOrUpdateGuardBarrierMesh("Mesh_Vfx_GuardBarrier.asset");
        }

        private static void SaveOrUpdateGuardBarrierMesh(string assetFileName)
        {
            string path = $"{PropsMeshDir}/{assetFileName}";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = false;
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetFileName) };
                created = true;
            }
            // Gently curved front translucent holographic force-field shield arc hovering cleanly ahead of braced hands!
            BuildGuardBarrierArcMesh(mesh, cols: 10, rows: 6, radius: 0.64f, halfArcDeg: 40f, height: 0.90f, baseY: 0.08f, zCenterOffset: -0.14f);
            if (created) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
        }

        private static void BuildGuardBarrierArcMesh(
            Mesh mesh, int cols, int rows, float radius, float halfArcDeg, float height, float baseY, float zCenterOffset)
        {
            var verts = new List<Vector3>((cols + 1) * (rows + 1));
            var norms = new List<Vector3>((cols + 1) * (rows + 1));
            var uvs = new List<Vector2>((cols + 1) * (rows + 1));
            var tris = new List<int>(cols * rows * 6);

            float halfRad = halfArcDeg * Mathf.Deg2Rad;
            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float y = baseY + v * height;
                // Gentle vertical dome bulge (+4.5 cm forward at vertical center) for crisp 3D holographic shield depth!
                float dome = Mathf.Sin(v * Mathf.PI) * 0.045f;
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float ang = Mathf.Lerp(-halfRad, halfRad, u);
                    float sx = Mathf.Sin(ang);
                    float cz = Mathf.Cos(ang);
                    float rad = radius + dome;
                    verts.Add(new Vector3(sx * rad, y, zCenterOffset + cz * rad));
                    norms.Add(new Vector3(sx, 0f, cz).normalized);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int bl = r * stride + c;
                    int br = bl + 1;
                    int tl = bl + stride;
                    int tr = tl + 1;
                    tris.Add(bl); tris.Add(tl); tris.Add(tr);
                    tris.Add(bl); tris.Add(tr); tris.Add(br);
                }
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        private static void SaveOrUpdateDrawstringClothPouchMesh(string assetFileName)
        {
            string path = $"{PropsMeshDir}/{assetFileName}";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = false;
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetFileName) };
                created = true;
            }
            BuildDrawstringClothPouchMesh(mesh);
            if (created) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
        }

        private static void SaveOrUpdateAuraCylinderMesh(string assetFileName)
        {
            string path = $"{PropsMeshDir}/{assetFileName}";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = false;
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetFileName) };
                created = true;
            }
            // Slightly taller gently-flared 18-sided seamless cylinder so staggered LevelUp pillars tower cleanly over character
            BuildAuraCylinderMesh(mesh, sides: 18, radiusBottom: 0.50f, radiusTop: 0.64f, height: 1.68f);
            if (created) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
        }

        private static void BuildAuraCylinderMesh(Mesh mesh, int sides, float radiusBottom, float radiusTop, float height)
        {
            var verts = new List<Vector3>((sides + 1) * 2);
            var norms = new List<Vector3>((sides + 1) * 2);
            var uvs = new List<Vector2>((sides + 1) * 2);
            var tris = new List<int>(sides * 6);

            for (int i = 0; i <= sides; i++)
            {
                float u = i / (float)sides;
                float ang = u * Mathf.PI * 2f;
                float sx = Mathf.Sin(ang);
                float cz = Mathf.Cos(ang);
                Vector3 n = new Vector3(sx, 0f, cz).normalized;

                verts.Add(new Vector3(sx * radiusBottom, 0f, cz * radiusBottom));
                norms.Add(n);
                uvs.Add(new Vector2(u, 0f));

                verts.Add(new Vector3(sx * radiusTop, height, cz * radiusTop));
                norms.Add(n);
                uvs.Add(new Vector2(u, 1f));
            }

            for (int i = 0; i < sides; i++)
            {
                int b0 = i * 2;
                int t0 = b0 + 1;
                int b1 = b0 + 2;
                int t1 = b0 + 3;
                tris.Add(b0); tris.Add(t0); tris.Add(t1);
                tris.Add(b0); tris.Add(t1); tris.Add(b1);
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// Builds a charming classic JRPG rounded drawstring linen cloth pouch:
        /// plump creamy-beige sack body + flared ruffled cloth neck opening + brown hemp cinching band,
        /// front rope knot, and twin hanging drawstring tails readable at 53 px/m.
        /// </summary>
        private static void BuildDrawstringClothPouchMesh(Mesh mesh)
        {
            var verts = new List<Vector3>(512);
            var norms = new List<Vector3>(512);
            var uvs = new List<Vector2>(512);
            var tris = new List<int>(768);

            Vector2 uvLinen = Chu2uPalette.SwatchUV(2, 6);       // #F9F4DF warm creamy linen body
            Vector2 uvLinenShade = Chu2uPalette.SwatchUV(4, 0);  // #ECEAE0 subtle underside & frill contrast
            Vector2 uvInside = Chu2uPalette.SwatchUV(4, 6);      // #B37B54 warm tan pouch interior
            Vector2 uvRope = Chu2uPalette.SwatchUV(2, 3);        // #7D6352 hemp rope cinch band & tails

            void AddFlatQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, Vector3 refOutward)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, refOutward) < 0f)
                {
                    (b, d) = (d, b);
                    n = Vector3.Cross(b - a, c - a);
                }
                n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(uv); uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
            }

            void AddFlatTri(Vector3 a, Vector3 b, Vector3 c, Vector2 uv, Vector3 refOutward)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, refOutward) < 0f)
                {
                    (b, c) = (c, b);
                    n = Vector3.Cross(b - a, c - a);
                }
                n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            // 1. Plump spherical sack + cinched waist + ruffled wavy cloth collar + inner hollow!
            const int sides = 12;
            // (y, r, pleat_amp, uv_below_to_here)
            var profile = new (float y, float r, float pleat, Vector2 uv)[]
            {
                (-0.105f, 0.055f, 0.000f, uvLinenShade), // flat resting base
                (-0.080f, 0.112f, 0.000f, uvLinenShade), // lower belly curve
                (-0.030f, 0.138f, 0.000f, uvLinen),      // widest plump belly!
                ( 0.025f, 0.122f, 0.004f, uvLinen),      // upper belly gathering toward neck
                ( 0.068f, 0.062f, 0.006f, uvLinen),      // cinched neck bottom
                ( 0.095f, 0.062f, 0.008f, uvLinen),      // cinched neck top
                ( 0.152f, 0.104f, 0.024f, uvLinen),      // flared ruffled frill crest!
                ( 0.140f, 0.062f, 0.012f, uvLinenShade), // inner rim lip
                ( 0.088f, 0.036f, 0.000f, uvInside),     // recessed dark pouch interior well
            };

            var rings = new Vector3[profile.Length][];
            for (int rIdx = 0; rIdx < profile.Length; rIdx++)
            {
                rings[rIdx] = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float ang = (i / (float)sides) * Mathf.PI * 2f;
                    // Alternating star pleat wave for adorable cloth gathers at neck & frill!
                    float pleatFactor = (i % 2 == 0) ? 1f : -1f;
                    float rad = profile[rIdx].r + profile[rIdx].pleat * pleatFactor;
                    float yWave = (rIdx == 6) ? (pleatFactor * 0.010f) : 0f;
                    rings[rIdx][i] = new Vector3(Mathf.Sin(ang) * rad, profile[rIdx].y + yWave, Mathf.Cos(ang) * rad);
                }
            }

            // Bottom cap
            Vector3 botCenter = new Vector3(0f, profile[0].y, 0f);
            for (int i = 0; i < sides; i++)
            {
                int ni = (i + 1) % sides;
                AddFlatTri(botCenter, rings[0][ni], rings[0][i], uvLinenShade, Vector3.down);
            }

            // Outer belly -> frill -> inner recessed well
            for (int rIdx = 0; rIdx < profile.Length - 1; rIdx++)
            {
                Vector2 segUv = profile[rIdx + 1].uv;
                bool isInnerWell = rIdx >= 6;
                float yMid = 0.5f * (profile[rIdx].y + profile[rIdx + 1].y);
                for (int i = 0; i < sides; i++)
                {
                    int ni = (i + 1) % sides;
                    Vector3 a = rings[rIdx][i];
                    Vector3 b = rings[rIdx][ni];
                    Vector3 c = rings[rIdx + 1][ni];
                    Vector3 d = rings[rIdx + 1][i];
                    Vector3 radial = (a + b + c + d) * 0.25f - new Vector3(0f, yMid, 0f);
                    if (isInnerWell) radial = -radial + Vector3.up * 0.05f;
                    AddFlatQuad(a, b, c, d, segUv, radial);
                }
            }

            // Inner well floor cap
            Vector3 innerCenter = new Vector3(0f, profile[profile.Length - 1].y, 0f);
            for (int i = 0; i < sides; i++)
            {
                int ni = (i + 1) % sides;
                AddFlatTri(innerCenter, rings[profile.Length - 1][i], rings[profile.Length - 1][ni], uvInside, Vector3.up);
            }

            // 2. Hemp Rope Cinching Collar Band (thick readable dark-brown ring around y = 0.068..0.095)
            const float rRopeIn = 0.060f;
            const float rRopeOut = 0.080f;
            const float yRopeBot = 0.066f;
            const float yRopeTop = 0.096f;
            var ropeBot = new Vector3[sides];
            var ropeTop = new Vector3[sides];
            var ropeInBot = new Vector3[sides];
            var ropeInTop = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float ang = (i / (float)sides) * Mathf.PI * 2f;
                float sx = Mathf.Sin(ang), cz = Mathf.Cos(ang);
                ropeBot[i] = new Vector3(sx * rRopeOut, yRopeBot, cz * rRopeOut);
                ropeTop[i] = new Vector3(sx * rRopeOut, yRopeTop, cz * rRopeOut);
                ropeInBot[i] = new Vector3(sx * rRopeIn, yRopeBot, cz * rRopeIn);
                ropeInTop[i] = new Vector3(sx * rRopeIn, yRopeTop, cz * rRopeIn);
            }
            for (int i = 0; i < sides; i++)
            {
                int ni = (i + 1) % sides;
                Vector3 rad = (ropeBot[i] + ropeBot[ni]) * 0.5f - new Vector3(0f, yRopeBot, 0f);
                AddFlatQuad(ropeBot[i], ropeBot[ni], ropeTop[ni], ropeTop[i], uvRope, rad);
                AddFlatQuad(ropeTop[i], ropeTop[ni], ropeInTop[ni], ropeInTop[i], uvRope, Vector3.up);
                AddFlatQuad(ropeInBot[i], ropeInBot[ni], ropeBot[ni], ropeBot[i], uvRope, Vector3.down);
            }

            // 3. Front Hemp Rope Knot + Twin Hanging Drawstring Tails (+Z & -Z so readable from both sides!)
            void AppendBox(Vector3 center, Vector3 size, Vector2 uv, float rotZDeg = 0f)
            {
                Quaternion rot = Quaternion.Euler(0f, 0f, rotZDeg);
                Vector3[] fn = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };
                Vector3[,] fc =
                {
                    { new Vector3(-0.5f, -0.5f,  0.5f), new Vector3( 0.5f, -0.5f,  0.5f), new Vector3( 0.5f,  0.5f,  0.5f), new Vector3(-0.5f,  0.5f,  0.5f) },
                    { new Vector3( 0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f,  0.5f, -0.5f), new Vector3( 0.5f,  0.5f, -0.5f) },
                    { new Vector3( 0.5f, -0.5f,  0.5f), new Vector3( 0.5f, -0.5f, -0.5f), new Vector3( 0.5f,  0.5f, -0.5f), new Vector3( 0.5f,  0.5f,  0.5f) },
                    { new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f,  0.5f), new Vector3(-0.5f,  0.5f,  0.5f), new Vector3(-0.5f,  0.5f, -0.5f) },
                    { new Vector3(-0.5f,  0.5f,  0.5f), new Vector3( 0.5f,  0.5f,  0.5f), new Vector3( 0.5f,  0.5f, -0.5f), new Vector3(-0.5f,  0.5f, -0.5f) },
                    { new Vector3(-0.5f, -0.5f, -0.5f), new Vector3( 0.5f, -0.5f, -0.5f), new Vector3( 0.5f, -0.5f,  0.5f), new Vector3(-0.5f, -0.5f,  0.5f) },
                };
                for (int f = 0; f < 6; f++)
                {
                    AddFlatQuad(
                        center + rot * Vector3.Scale(fc[f, 0], size),
                        center + rot * Vector3.Scale(fc[f, 1], size),
                        center + rot * Vector3.Scale(fc[f, 2], size),
                        center + rot * Vector3.Scale(fc[f, 3], size),
                        uv, rot * fn[f]);
                }
            }

            // Front rope knot (+Z) & dangling twin tails
            AppendBox(new Vector3(0f, 0.081f, 0.088f), new Vector3(0.048f, 0.042f, 0.040f), uvRope);
            AppendBox(new Vector3(-0.032f, 0.030f, 0.112f), new Vector3(0.026f, 0.095f, 0.026f), uvRope, rotZDeg: -22f);
            AppendBox(new Vector3( 0.032f, 0.030f, 0.112f), new Vector3(0.026f, 0.095f, 0.026f), uvRope, rotZDeg:  22f);

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        private readonly struct BoxSpec
        {
            public readonly Vector3 Center;
            public readonly Vector3 Size;
            public readonly Vector2 UV;

            public BoxSpec(Vector3 center, Vector3 size, Vector2 uv)
            {
                Center = center;
                Size = size;
                UV = uv;
            }
        }

        private static void SaveOrUpdateBoxMesh(string assetFileName, BoxSpec[] boxes)
        {
            string path = $"{PropsMeshDir}/{assetFileName}";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = false;
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetFileName) };
                created = true;
            }
            BuildFacetedBoxesMesh(mesh, boxes);
            if (created) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
        }

        private static void BuildFacetedBoxesMesh(Mesh mesh, BoxSpec[] boxes)
        {
            var verts = new List<Vector3>(boxes.Length * 24);
            var norms = new List<Vector3>(boxes.Length * 24);
            var uvs = new List<Vector2>(boxes.Length * 24);
            var tris = new List<int>(boxes.Length * 36);

            Vector3[] faceNormals =
            {
                Vector3.forward, Vector3.back,
                Vector3.right, Vector3.left,
                Vector3.up, Vector3.down
            };
            Vector3[,] faceCorners =
            {
                { new Vector3(-0.5f, -0.5f,  0.5f), new Vector3( 0.5f, -0.5f,  0.5f), new Vector3( 0.5f,  0.5f,  0.5f), new Vector3(-0.5f,  0.5f,  0.5f) },
                { new Vector3( 0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f,  0.5f, -0.5f), new Vector3( 0.5f,  0.5f, -0.5f) },
                { new Vector3( 0.5f, -0.5f,  0.5f), new Vector3( 0.5f, -0.5f, -0.5f), new Vector3( 0.5f,  0.5f, -0.5f), new Vector3( 0.5f,  0.5f,  0.5f) },
                { new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(-0.5f, -0.5f,  0.5f), new Vector3(-0.5f,  0.5f,  0.5f), new Vector3(-0.5f,  0.5f, -0.5f) },
                { new Vector3(-0.5f,  0.5f,  0.5f), new Vector3( 0.5f,  0.5f,  0.5f), new Vector3( 0.5f,  0.5f, -0.5f), new Vector3(-0.5f,  0.5f, -0.5f) },
                { new Vector3(-0.5f, -0.5f, -0.5f), new Vector3( 0.5f, -0.5f, -0.5f), new Vector3( 0.5f, -0.5f,  0.5f), new Vector3(-0.5f, -0.5f,  0.5f) },
            };

            foreach (var b in boxes)
            {
                for (int f = 0; f < 6; f++)
                {
                    int baseIdx = verts.Count;
                    Vector3 n = faceNormals[f];
                    for (int c = 0; c < 4; c++)
                    {
                        Vector3 corner = Vector3.Scale(faceCorners[f, c], b.Size) + b.Center;
                        verts.Add(corner);
                        norms.Add(n);
                        uvs.Add(b.UV);
                    }
                    tris.Add(baseIdx + 0);
                    tris.Add(baseIdx + 1);
                    tris.Add(baseIdx + 2);
                    tris.Add(baseIdx + 0);
                    tris.Add(baseIdx + 2);
                    tris.Add(baseIdx + 3);
                }
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }
    }
}
