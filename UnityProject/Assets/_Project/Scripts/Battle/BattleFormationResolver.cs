using System.Collections.Generic;

namespace Chu2uDungeon.Battle
{
    public struct FormationSummary
    {
        public FormationId Id;
        public string DisplayName;
        public string BonusSummary;
        public float PhysicalAttackMult;
        public float BackSignalAttackMult;
        public float FrontDamageTakenMult;
        public float SpeedMult;
        public int BackSpRegenPerTurn;
        public float SupportAttackBonusPct;
        public float SupportMaxHpBonusPct;
        public int ActiveSupportCount;
    }

    /// <summary>
    /// Evaluates active Front/Back party layout + hidden Support slots (Labyrinth of Refrain style)
    /// to resolve formation bonuses and passive squad amplifications.
    /// </summary>
    public static class BattleFormationResolver
    {
        public static FormationSummary Evaluate(IReadOnlyList<BattleUnitState> playerUnits)
        {
            int frontAlive = 0;
            int backAlive = 0;
            int supportCount = 0;
            float supportAtk = 0f;
            float supportHp = 0f;

            if (playerUnits != null)
            {
                for (int i = 0; i < playerUnits.Count; i++)
                {
                    var u = playerUnits[i];
                    if (u.Side != BattleSide.Player) continue;
                    if (u.IsHiddenSupport)
                    {
                        supportCount++;
                        supportAtk += u.SupportAttackBonusPct;
                        supportHp += u.SupportMaxHpBonusPct;
                    }
                    else if (u.IsAlive)
                    {
                        if (u.Slot.Row == BattleRowKind.Front) frontAlive++;
                        else if (u.Slot.Row == BattleRowKind.Back) backAlive++;
                    }
                }
            }

            var result = new FormationSummary
            {
                Id = FormationId.FreeFormation,
                DisplayName = "自由散阵",
                BonusSummary = "标准阵型（无额外偏移）",
                PhysicalAttackMult = 1f + supportAtk,
                BackSignalAttackMult = 1f + supportAtk,
                FrontDamageTakenMult = 1f,
                SpeedMult = 1f,
                BackSpRegenPerTurn = 0,
                SupportAttackBonusPct = supportAtk,
                SupportMaxHpBonusPct = supportHp,
                ActiveSupportCount = supportCount
            };

            int totalActive = frontAlive + backAlive;
            if (totalActive == 1)
            {
                result.Id = FormationId.LoneSpyResonance;
                result.DisplayName = "单骑间谍共鸣";
                result.BonusSummary = "独战全属性+25%";
                result.PhysicalAttackMult *= 1.25f;
                result.BackSignalAttackMult *= 1.25f;
                result.FrontDamageTakenMult *= 0.80f;
                result.SpeedMult *= 1.25f;
            }
            else if (frontAlive >= 3)
            {
                result.Id = FormationId.AllOutRush;
                result.DisplayName = "全员突击阵";
                result.BonusSummary = "全队物理攻+22%";
                result.PhysicalAttackMult *= 1.22f;
            }
            else if (frontAlive >= 2 && backAlive >= 1)
            {
                result.Id = FormationId.CosmicAegis;
                result.DisplayName = "星猫护卫阵";
                result.BonusSummary = "前排减伤20% · 后排每回合+2SP";
                result.FrontDamageTakenMult *= 0.80f;
                result.BackSpRegenPerTurn = 2;
            }
            else if (frontAlive >= 1 && backAlive >= 2)
            {
                result.Id = FormationId.SignalSpearhead;
                result.DisplayName = "电波尖锋阵";
                result.BonusSummary = "后排电波技+18% · 全队速度+15%";
                result.BackSignalAttackMult *= 1.18f;
                result.SpeedMult *= 1.15f;
            }

            return result;
        }
    }
}
