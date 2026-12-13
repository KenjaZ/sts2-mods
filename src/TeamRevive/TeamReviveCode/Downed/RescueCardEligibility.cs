using System;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace TeamRevive.Downed;

/// <summary>
/// 判断一张 AnyEnemy 单体牌是否属于“救援牌”。
/// 只按卡面 DynamicVar 类型判断，不要求当前值 &gt; 0：
/// - 普通攻击：DamageVar
/// - 计算伤害：CalculatedDamageVar（Body Slam / Times Up 等）
/// - 毒：PowerVar&lt;PoisonPower&gt;
/// - 灾厄：PowerVar&lt;DoomPower&gt;
/// - 计算灾厄：名称含 Doom 的 CalculatedVar（NoEscape）
///
/// 包含 OstyDamageVar（Osty 的伤害来源是玩家宠物，由 RescueSource 识别）。
/// 不包含 HpLossVar（多为自己/手牌结算，濒死队友不会触发）。
/// </summary>
internal static class RescueCardEligibility
{
    public static bool IsEligible(CardModel card)
    {
        foreach (var value in card.DynamicVars.Values)
        {
            switch (value)
            {
                case DamageVar:
                case CalculatedDamageVar:
                case OstyDamageVar:
                case PowerVar<PoisonPower>:
                case PowerVar<DoomPower>:
                    return true;
            }

            if (value is CalculatedVar &&
                value.Name.Contains("Doom", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
